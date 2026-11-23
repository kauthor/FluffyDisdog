using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    public class UILoadingPopup:PopupMonoBehavior
    {
        public override PopupType type => PopupType.Loading;

        // 리소스 조립 시 셋 중 쓰는 것만 연결하면 됩니다. (모두 선택 사항)
        [SerializeField] private Slider progressSlider;      // Slider 방식
        [SerializeField] private Image progressFill;         // Image Type = Filled 방식
        [SerializeField] private TextMeshProUGUI txtPercent; // "57%" 표기

        [Tooltip("표시 값이 목표 값을 따라가는 속도 (초당 진행률, 1 = 1초에 0→100%)")]
        [SerializeField] private float fillSpeed = 1.5f;

        private float targetProgress;
        private float displayProgress;
        private int lastShownPercent = -1;

        public float DisplayProgress => displayProgress;

        public static UILoadingPopup NormalLoadStart()
        {
            var pop = PopupManager.I.GetPopup(PopupType.Loading);
            if (pop is UILoadingPopup stg)
            {
                stg.ResetProgress();
                stg.gameObject.SetActive(true);
                return stg;
            }

            return null;
        }

        /// <summary>
        /// 목표 진행률(0~1)을 설정합니다. 이전 값보다 작으면 무시되어 바가 뒤로 가지 않습니다.
        /// </summary>
        public void SetProgress(float progress)
        {
            targetProgress = Mathf.Max(targetProgress, Mathf.Clamp01(progress));
        }

        /// <summary>
        /// 진행률을 100%로 올리고, 바가 끝까지 차오를 때까지 기다립니다.
        /// 씬 전환 중 timeScale이 0이어도 멈추지 않도록 실시간 기준으로 동작합니다.
        /// </summary>
        public async UniTask CompleteAsync(float timeout = 1f)
        {
            SetProgress(1f);

            float elapsed = 0f;
            while (this != null && displayProgress < 1f && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            if (this != null)
                ApplyDisplay(1f);
        }

        private void ResetProgress()
        {
            targetProgress = 0f;
            lastShownPercent = -1;
            ApplyDisplay(0f);
        }

        private void Update()
        {
            if (displayProgress >= targetProgress)
                return;

            ApplyDisplay(Mathf.MoveTowards(displayProgress, targetProgress, fillSpeed * Time.unscaledDeltaTime));
        }

        private void ApplyDisplay(float value)
        {
            displayProgress = value;

            if (progressSlider != null)
                progressSlider.value = value;
            if (progressFill != null)
                progressFill.fillAmount = value;

            if (txtPercent != null)
            {
                int percent = Mathf.FloorToInt(value * 100f);
                if (percent != lastShownPercent)
                {
                    lastShownPercent = percent;
                    txtPercent.SetText("{0}%", percent);
                }
            }
        }
    }
}
