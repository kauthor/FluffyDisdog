using System;
using System.Collections.Generic;
using Script.FluffyDisdog.Managers;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace FluffyDisdog.UI
{
    public class UICardPackResultPopup:PopupMonoBehavior
    {
        public override PopupType type => PopupType.CardPackResult;


        [SerializeField] private CardPopupParts[] cards;
        [FormerlySerializedAs("btnSkipAndNext")] [SerializeField] private Button btnSkip;
        [SerializeField] private Button btnNext;

        [SerializeField] private Button pnlSkipArea;
        [SerializeField] private Button pnlNextArea;
        //[SerializeField] private Sprite[] skipOrNextSprite;
        [SerializeField] private OutlinedText cardSelectTextSkip;
        [SerializeField] private OutlinedText cardSelectTextNext;
        [SerializeField] private GameObject skipLine;
        [SerializeField] private GameObject nextLine;

        [SerializeField] private Button btnDeck;

        private ToolType[] packResults;

        private int selectLimit = 1;
        
        private List<int> selectedCards = new List<int>();

        private Action onCloseCb;
        
        public static PopupMonoBehavior OpenPopup(int gachaType, int cost, Action onClose=null)
        {
            var pop = PopupManager.I.GetPopup(PopupType.CardPackResult);
            if (pop is UICardPackResultPopup pack)
            {
                pack.Init(gachaType, cost, onClose);
                pack.gameObject.SetActive(true);
                //return pop;
            }

            return pop;
        }

        protected override void Awake()
        {
            base.Awake();
            btnSkip.onClick.RemoveAllListeners();
            btnSkip.onClick.AddListener(() =>
            {
                foreach (var card in selectedCards)
                {
                    DeckManager.I.TryAddDeck(cards[card].ToolType);
                }
                Close();
            });
            btnNext.onClick.RemoveAllListeners();
            btnNext.onClick.AddListener(() =>
            {
                foreach (var card in selectedCards)
                {
                    DeckManager.I.TryAddDeck(cards[card].ToolType);
                }
                Close();
            });
            btnDeck.onClick.RemoveAllListeners();
            btnDeck.onClick.AddListener(() =>
            {
                UIDeckListPopup.OpenPopup();
            });
        }

        private void Init(int gachaType, int cost, Action onClose=null)
        {
            // 보여 줄 장수·고를 장수는 06.PackData (Card_Show_Count, Card_Pick_Count). 데이터가 없으면 3장 중 1장. (E-3)
            var pack = ExcelManager.I.GetPackDataByGachaKey(gachaType);
            int showCount = Mathf.Clamp(pack != null && pack.cardShow > 0 ? pack.cardShow : 3, 1, cards.Length);
            var result = CutPack(gachaType, showCount);
            selectLimit = Mathf.Clamp(pack != null && pack.cardPick > 0 ? pack.cardPick : 1, 1, showCount);
            selectedCards.Clear();
            onCloseCb = onClose;
            if (result != null && result.Length > 0)
            {
                AccountManager.I.GoldConsume(cost);
                packResults = result;
                for (int i = 0; i < cards.Length; i++)
                {
                    if (result.Length <= i)
                    {
                        cards[i].gameObject.SetActive(false);
                        continue;
                    }
                    cards[i].gameObject.SetActive(true);
                    cards[i].Init(result[i],0);
                    cards[i].BindHandler(OnCardClicked);
                    cards[i].InitAsSelectable(()=>
                        selectedCards.Count < selectLimit);
                }
            }
            cardSelectTextSkip.SetText($"(0/{selectLimit})");
            cardSelectTextNext.SetText($"(0/{selectLimit})");
        }

        private ToolType[] CutPack(int gachaType, int count)
        {
            var ret = new List<ToolType>(count);
            for (int i = 0; i < count; i++)
            {
                var row = ExcelManager.I.ExecuteGacha(gachaType);
                if (row == null)
                    break;
                // 카드가 아닌 값(유물 키 등)이 나오면 건너뛴다. 유물 확률표는 RequestSystem에서 유물 보상으로 바꾼다. (A-2)
                if (Enum.TryParse(row.rewardValue, out ToolType tool) && Enum.IsDefined(typeof(ToolType), tool) && tool != ToolType.None)
                    ret.Add(tool);
                else
                    Debug.LogWarning($"[UICardPackResultPopup] 확률표 {gachaType}에서 카드가 아닌 값 '{row.rewardValue}'이 나왔습니다.");
            }
            return ret.ToArray();
        }

        private void OnCardClicked(ToolType t, CardPopupParts c)
        {
            var n = Array.IndexOf(cards, c);
            if (c.Selected)
            {
                if(selectedCards.Count < selectLimit)
                   selectedCards.Add(n);
            }
            else
            {
                selectedCards.Remove(n);
            }
            
            cardSelectTextSkip.SetText($"({selectedCards.Count}/{selectLimit})");
            cardSelectTextNext.SetText($"({selectedCards.Count}/{selectLimit})");
            bool activeSkip = selectedCards.Count <= 0;
            pnlSkipArea.gameObject.SetActive(activeSkip);
            pnlNextArea.gameObject.SetActive(!activeSkip);
        }

        public void MouseHoverSkip(bool hover)
        {
            skipLine.SetActive(hover);
        }
        public void MouseHoverNext(bool hover)
        {
            nextLine.SetActive(hover);
        }

        protected override void OnCloseClick()
        {
            base.OnCloseClick();
            onCloseCb?.Invoke();
        }
    }
}