using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using FluffyDisdog.Manager;
using Script.FluffyDisdog.Managers;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 스테이지 클리어 정산 팝업. (기획: 땅부수기2026 ch2 11p)
    /// 1) 정산: 목록이 한 줄씩 빠르게 올라오며 total이 바로바로 오른다. 클릭 시 즉시 완료.
    /// 2) 대기: △▽ 버튼으로 목록을 한 줄씩 넘겨 볼 수 있다. (버튼식, 스크롤 아님. 넘길 게 있을 때만 버튼 표시)
    /// 3) 지갑 이동: 클릭하면 코인이 지갑으로 들어간다. 최대 maxTransferTime(약 2초), 클릭 시 즉시 완료.
    /// 4) 완료: 클릭하면 닫히고 카드 보상 팝업으로 넘어간다.
    /// </summary>
    public class UIStageClearPopup:PopupMonoBehavior
    {
        public override PopupType type => PopupType.StageClear;

        private enum Step
        {
            Settling,
            Settled,
            Transferring,
            Done,
        }

        [SerializeField] private GoldCasher casher;
        [Tooltip("total 골드 표시")]
        [SerializeField] private OutlinedText txtGainedGold;

        [SerializeField] private GameObject[] CoinAnimPrefabs;
        [SerializeField] private Transform coinStartTr;
        [SerializeField] private Transform coinEndTr;
        [SerializeField] private GameObject coinShineAnim;
        [Tooltip("화면 전체 클릭 영역")]
        [SerializeField] private Button btnOut;

        [SerializeField] private GameObject coinSparklePrefab;

        [Header("정산 목록")]
        [Tooltip("목록 줄 슬롯. 위 → 아래 순서로 넣는다. 슬롯 수 = 한 화면에 보이는 줄 수")]
        [SerializeField] private UIStageClearGoldRow[] rowSlots;
        [SerializeField] private Button btnPageUp;
        [SerializeField] private Button btnPageDown;
        [SerializeField] private string stageClearLabel = "Stage Clear";
        [SerializeField] private string perfectBonusLabel = "x1.5 score";

        [Header("획득 카드 수")]
        [Tooltip("카드 아이콘이 들어갈 부모 (HorizontalLayoutGroup 권장)")]
        [SerializeField] private Transform cardIconRoot;
        [SerializeField] private Image cardIconPrefab;
        [SerializeField] private Sprite normalCardIcon;
        [Tooltip("고레어 카드 보상용 아이콘 (리소스 준비 전엔 비워 두면 일반 아이콘 사용)")]
        [SerializeField] private Sprite highRareCardIcon;

        [FoldoutGroup("To PD")]
        [Tooltip("첫 줄이 올라오기 전 대기 시간")]
        [SerializeField] private float firstRowDelay = 0.2f;

        [FoldoutGroup("To PD")]
        [Tooltip("목록 한 줄이 올라오는 간격. 템포는 매우 빠르게")]
        [SerializeField] private float rowInterval = 0.12f;

        [FoldoutGroup("To PD")]
        [SerializeField] private SoundDesc rowSfx = SoundDesc.StageClearRowSfx;

        [FoldoutGroup("To PD")]
        [Tooltip("지갑 이동 연출 속도 (초당 골드). 금액이 작으면 그만큼 빨리 끝난다")]
        [SerializeField] private float transferGoldPerSecond = 1000f;

        [FoldoutGroup("To PD")]
        [SerializeField] private float minTransferTime = 0.4f;

        [FoldoutGroup("To PD")]
        [Tooltip("지갑 이동 연출 최대 시간. 금액이 커도 이 시간 안에 끝나도록 줄어드는 양을 키운다")]
        [SerializeField] private float maxTransferTime = 2.0f;

        /// <summary>
        /// 이것은 코인의 경로들
        /// </summary>
        [FoldoutGroup("To PD")]
        [SerializeField] private Ease[] easeCases;

        /// <summary>
        /// 이것은 코인 생성 주기
        /// </summary>
        [FoldoutGroup("To PD")]
        [SerializeField] private float coinTerm=0.1f;

        /// <summary>
        /// 이것은 코인 수명
        /// </summary>
        [FoldoutGroup("To PD")]
        [SerializeField] private float coinDuration=0.5f;

        private Step step;
        private List<StageGoldRow> report = new List<StageGoldRow>();
        private Sprite[] rowIcons = new Sprite[0];
        private int revealedCount;
        private int windowEnd; // 화면에 보이는 마지막 줄(미포함) 인덱스. 아래 정렬.
        private int shownTotal;
        private int gainGold;
        private int goalGold;
        private int startCasherGold;

        private Coroutine flowCoroutine;
        private readonly List<Sequence> seqs = new List<Sequence>();
        private readonly List<GameObject> currentcoins = new List<GameObject>();
        private readonly List<GameObject> currentSparkles = new List<GameObject>();
        private readonly List<Image> cardIcons = new List<Image>();

        public static void OpenPopup(List<StageGoldRow> report, int cardRewardCount = 1, int highRareCardCount = 0)
        {
            var pop = PopupManager.I.GetPopup(PopupType.StageClear);
            if (pop is UIStageClearPopup clr)
            {
                clr.Init(report, cardRewardCount, highRareCardCount);
            }
        }

        /// <summary>
        /// 골드 표기. 9999까지는 그대로, 넘으면 1000 단위로 K (소수점 버림), 9999K 넘으면 M.
        /// </summary>
        public static string FormatAmount(int amount)
        {
            if (amount <= 9999)
                return amount.ToString();
            if (amount <= 9999999)
                return $"{amount / 1000}K";
            return $"{amount / 1000000}M";
        }

        public static string FormatGold(int amount) => $"{FormatAmount(amount)} G";

        protected override void Awake()
        {
            base.Awake();
            btnOut.onClick.RemoveAllListeners();
            btnOut.onClick.AddListener(OnOutClick);
            if (btnPageUp != null)
            {
                btnPageUp.onClick.RemoveAllListeners();
                btnPageUp.onClick.AddListener(() => MoveWindow(-1));
            }
            if (btnPageDown != null)
            {
                btnPageDown.onClick.RemoveAllListeners();
                btnPageDown.onClick.AddListener(() => MoveWindow(1));
            }
        }

        private void Init(List<StageGoldRow> newReport, int cardRewardCount, int highRareCardCount)
        {
            SoundManager.I.PlaySFX(SoundDesc.StageClearSfx);
            StopFlow();
            ClearCoins();

            report = newReport ?? new List<StageGoldRow>();
            gainGold = StageGoldLedger.Total(report);
            startCasherGold = AccountManager.I.Gold;
            goalGold = startCasherGold + gainGold;
            casher.SyncGold(startCasherGold);

            // 지갑에는 바로 넣고, 화면의 지갑 숫자(casher)만 연출로 따라 올린다.
            AccountManager.I.AddGold(gainGold);

            revealedCount = 0;
            windowEnd = 0;
            SetShownTotal(0);
            LoadRowIcons();
            RefreshRows();
            SetupCardIcons(cardRewardCount, highRareCardCount);

            gameObject.SetActive(true);
            step = Step.Settling;
            if (coinShineAnim != null)
                coinShineAnim.SetActive(true);
            flowCoroutine = StartCoroutine(SettleRoutine());
        }

        #region 1. 정산

        private IEnumerator SettleRoutine()
        {
            yield return new WaitForSecondsRealtime(firstRowDelay);

            for (int i = 0; i < report.Count; i++)
            {
                RevealRow(i);
                SoundManager.I.PlaySFX(rowSfx);
                yield return new WaitForSecondsRealtime(rowInterval);
            }

            FinishSettling();
        }

        private void RevealRow(int index)
        {
            revealedCount = index + 1;
            windowEnd = revealedCount; // 정산 중엔 항상 최신 줄을 따라간다.
            SetShownTotal(shownTotal + report[index].Amount);
            RefreshRows();
        }

        private void FinishSettling()
        {
            StopFlow();
            revealedCount = report.Count;
            windowEnd = revealedCount;
            SetShownTotal(gainGold);
            RefreshRows();
            if (coinShineAnim != null)
                coinShineAnim.SetActive(false);
            step = Step.Settled;
        }

        #endregion

        #region 목록 표시 / △▽

        private int SlotCount => rowSlots != null ? rowSlots.Length : 0;

        private void MoveWindow(int delta)
        {
            if (step == Step.Settling)
                FinishSettling();

            int min = Mathf.Min(SlotCount, revealedCount);
            windowEnd = Mathf.Clamp(windowEnd + delta, min, revealedCount);
            RefreshRows();
        }

        /// <summary>
        /// 공개된 줄 중 windowEnd 앞쪽 SlotCount개를 슬롯 아래쪽부터 채운다.
        /// </summary>
        private void RefreshRows()
        {
            int slots = SlotCount;
            int start = Mathf.Max(0, windowEnd - slots);
            int visible = windowEnd - start;
            int offset = slots - visible;

            for (int s = 0; s < slots; s++)
            {
                var slot = rowSlots[s];
                if (slot == null)
                    continue;

                int rowIndex = start + (s - offset);
                if (s < offset || rowIndex >= windowEnd)
                {
                    slot.Hide();
                    continue;
                }

                var row = report[rowIndex];
                slot.Show(GetRowLabel(row), rowIcons[rowIndex], row.Amount);
            }

            if (btnPageUp != null)
                btnPageUp.gameObject.SetActive(start > 0);
            if (btnPageDown != null)
                btnPageDown.gameObject.SetActive(windowEnd < revealedCount);
        }

        private string GetRowLabel(StageGoldRow row)
        {
            switch (row.Source)
            {
                case StageGoldSource.StageClear:
                    return stageClearLabel;
                case StageGoldSource.PerfectBonus:
                    return perfectBonusLabel;
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// 유물·카드 줄의 아이콘을 미리 불러온다. 불러오는 대로 화면을 갱신한다.
        /// </summary>
        private void LoadRowIcons()
        {
            rowIcons = new Sprite[report.Count];
            for (int i = 0; i < report.Count; i++)
            {
                int index = i;
                var row = report[i];
                string address = null;
                string key = null;

                if (row.Source == StageGoldSource.Relic)
                {
                    address = ResourceAddress.RelicIcon;
                    key = $"Relic{row.SourceId}";
                }
                else if (row.Source == StageGoldSource.Card)
                {
                    var data = ExcelManager.I.GetToolExcelData((ToolType)row.SourceId);
                    if (data != null)
                    {
                        address = ResourceAddress.CardIllust;
                        key = data.CardImgId;
                    }
                }

                if (address == null || string.IsNullOrEmpty(key))
                    continue;

                var requestedReport = report;
                ResourceLoadManager.I.LoadSpriteAtlasResource(address, key, sprite =>
                {
                    // 그 사이 팝업이 다른 정산으로 다시 열렸으면 무시
                    if (this == null || !ReferenceEquals(requestedReport, report) || sprite == null)
                        return;
                    sprite.texture.filterMode = FilterMode.Point;
                    rowIcons[index] = sprite;
                    RefreshRows();
                }).Forget();
            }
        }

        #endregion

        #region 획득 카드 수

        private void SetupCardIcons(int count, int highRareCount)
        {
            if (cardIconRoot == null || cardIconPrefab == null)
                return;

            while (cardIcons.Count < count)
                cardIcons.Add(Instantiate(cardIconPrefab, cardIconRoot));

            for (int i = 0; i < cardIcons.Count; i++)
            {
                bool active = i < count;
                cardIcons[i].gameObject.SetActive(active);
                if (!active)
                    continue;

                // 고레어 보상은 앞쪽부터 차별화된 아이콘으로 표시
                bool highRare = i < highRareCount && highRareCardIcon != null;
                var sprite = highRare ? highRareCardIcon : normalCardIcon;
                if (sprite != null)
                    cardIcons[i].sprite = sprite;
            }
        }

        #endregion

        #region 3. 지갑 이동

        private IEnumerator TransferRoutine()
        {
            float duration = gainGold <= 0
                ? 0f
                : Mathf.Clamp(gainGold / Mathf.Max(1f, transferGoldPerSecond), minTransferTime, maxTransferTime);

            float elapsed = 0f;
            float coinTemp = 0f;
            float soundTemp = 0f;

            while (elapsed < duration)
            {
                float t = elapsed / duration;
                int moved = (int)(gainGold * t);
                casher.SyncGold(startCasherGold + moved);
                SetShownTotal(gainGold - moved);

                yield return null;
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                coinTemp += dt;
                soundTemp += dt;

                if (coinTemp > coinTerm)
                {
                    coinTemp = 0f;
                    SpawnCoin();
                }

                if (soundTemp > 0.15f)
                {
                    SoundManager.I.PlaySFX(SoundDesc.CoinSfx, true);
                    soundTemp = 0f;
                }
            }

            FinishTransfer();
        }

        private void SpawnCoin()
        {
            if (CoinAnimPrefabs == null || CoinAnimPrefabs.Length == 0 || coinStartTr == null || coinEndTr == null)
                return;

            var newCoin = Instantiate(CoinAnimPrefabs[Random.Range(0, CoinAnimPrefabs.Length)], coinStartTr);
            var seq1 = DOTween.Sequence().Append(newCoin.transform.DOMoveX(coinEndTr.position.x, coinDuration)
                .SetEase(RandomEase()));
            var seq2 = DOTween.Sequence().Append(newCoin.transform.DOMoveY(coinEndTr.position.y, coinDuration)
                .SetEase(RandomEase()));
            seq2.onComplete += () =>
            {
                if (step != Step.Transferring || newCoin == null)
                    return;
                newCoin.SetActive(false);
                if (coinSparklePrefab == null)
                    return;
                var newSparkle = Instantiate(coinSparklePrefab, coinEndTr);
                newSparkle.transform.position = coinEndTr.position + new Vector3(Random.Range(-40.0f, 40.0f), Random.Range(-40.0f, 40.0f));
                currentSparkles.Add(newSparkle);
            };

            currentcoins.Add(newCoin);
            seqs.Add(seq1);
            seqs.Add(seq2);
        }

        private Ease RandomEase()
            => easeCases != null && easeCases.Length > 0 ? easeCases[Random.Range(0, easeCases.Length)] : Ease.Linear;

        private void FinishTransfer()
        {
            StopFlow();
            casher.SyncGold(goalGold);
            SetShownTotal(0);
            ClearCoins();
            step = Step.Done;
        }

        #endregion

        private void SetShownTotal(int value)
        {
            shownTotal = value;
            txtGainedGold.SetText(FormatGold(value));
        }

        private void StopFlow()
        {
            if (flowCoroutine != null)
            {
                StopCoroutine(flowCoroutine);
                flowCoroutine = null;
            }
        }

        private void ClearCoins()
        {
            foreach (var seq in seqs)
                seq?.Kill();
            seqs.Clear();
            foreach (var coin in currentcoins)
                if (coin != null) Destroy(coin);
            currentcoins.Clear();
            foreach (var sparkle in currentSparkles)
                if (sparkle != null) Destroy(sparkle);
            currentSparkles.Clear();
        }

        private void OnDisable()
        {
            StopFlow();
            ClearCoins();
        }

        protected override void OnCloseClick()
        {
            base.OnCloseClick();

            UIStageRewardPopup.OpenPopup(() =>
            {
                //TileGameManager.I.GoNextLevel();
                UIManager.I.ChangeView(UIType.Store);
            });
        }

        private void OnOutClick()
        {
            switch (step)
            {
                case Step.Settling:
                    FinishSettling();
                    break;
                case Step.Settled:
                    step = Step.Transferring;
                    flowCoroutine = StartCoroutine(TransferRoutine());
                    break;
                case Step.Transferring:
                    FinishTransfer();
                    break;
                case Step.Done:
                    Close();
                    break;
            }
        }
    }
}
