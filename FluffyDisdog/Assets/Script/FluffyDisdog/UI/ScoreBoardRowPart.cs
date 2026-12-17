using System;
using System.Globalization;
using Script.FluffyDisdog.TileClass;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 점수 정보표 한 줄: [아이콘] [기본 점수] x [배율] (+고정) [별]
    /// 태그 탭·타일 탭 공용. (예전 ScoreBoardTagPart — 같은 GUID라 기존 프리팹 연결이 유지된다)
    /// </summary>
    public class ScoreBoardRowPart : MonoBehaviour
    {
        [SerializeField] private Image imgIcon;
        [SerializeField] private TextMeshProUGUI txtBaseScore;
        [SerializeField] private TextMeshProUGUI txtMulti;
        [Tooltip("선택: 곱한 뒤 더해지는 고정 점수 (+N). 0이면 숨김")]
        [SerializeField] private TextMeshProUGUI txtFlat;

        [SerializeField] private Button btnBookmark;
        [Tooltip("즐겨찾기 켜짐 표시 (노란 별)")]
        [SerializeField] private Image imgBookmark;
        [Tooltip("선택: 즐겨찾기 꺼짐 표시 (어두운 별)")]
        [SerializeField] private GameObject bookmarkOff;

        private bool isBookmark;
        private Action<bool> onBookmarkToggled;

        private void Awake()
        {
            if (btnBookmark != null)
            {
                btnBookmark.onClick.RemoveAllListeners();
                btnBookmark.onClick.AddListener(() =>
                {
                    SetBookmark(!isBookmark);
                    onBookmarkToggled?.Invoke(isBookmark);
                });
            }
        }

        public void Bind(ScoreRowValue value, bool bookmarked, Action<bool> onToggled)
        {
            onBookmarkToggled = onToggled;
            SetValue(value);
            SetBookmark(bookmarked);
        }

        /// <summary>
        /// 아이콘에 마우스를 올리면 뜨는 정보창. 아이콘이 없으면 줄 전체에 붙는다.
        /// </summary>
        public UIHoverInfoTarget HoverTarget
        {
            get
            {
                var go = imgIcon != null ? imgIcon.gameObject : gameObject;
                if (imgIcon != null)
                    imgIcon.raycastTarget = true;
                return UIHoverInfoTarget.GetOrAdd(go);
            }
        }

        public void SetIcon(Sprite icon)
        {
            if (imgIcon == null)
                return;
            imgIcon.enabled = icon != null;
            imgIcon.sprite = icon;
        }

        public void SetValue(ScoreRowValue value)
        {
            float b = value.Implemented ? value.Base : 0f;
            float m = value.Implemented ? value.Multi : 0f;

            if (txtBaseScore != null)
                txtBaseScore.SetText(FormatBase(b));
            if (txtMulti != null)
                txtMulti.SetText(FormatMulti(m));

            if (txtFlat != null)
            {
                bool showFlat = value.Implemented && value.Flat != 0;
                txtFlat.gameObject.SetActive(showFlat);
                if (showFlat)
                    txtFlat.SetText(value.Flat > 0 ? $"+{FormatBase(value.Flat)}" : FormatBase(value.Flat));
            }
        }

        private void SetBookmark(bool on)
        {
            isBookmark = on;
            if (imgBookmark != null)
                imgBookmark.gameObject.SetActive(on);
            if (bookmarkOff != null)
                bookmarkOff.SetActive(!on);
        }

        /// <summary>9,999,999,999 처럼 세 자리마다 쉼표</summary>
        public static string FormatBase(float value)
            => Math.Round((double)value).ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>999.9 처럼 소수 첫째 자리까지 (정수면 소수점 없이)</summary>
        public static string FormatMulti(float value)
            => Math.Round((double)value, 1).ToString("0.#", CultureInfo.InvariantCulture);
    }
}
