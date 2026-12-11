using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 스테이지 클리어 정산 목록의 한 줄. [아이콘 또는 이름] [수치]
    /// 글자는 OutlinedText(외곽선 텍스트)와 TextMeshProUGUI 중 쓰는 것 하나만 연결하면 된다.
    /// </summary>
    public class UIStageClearGoldRow : MonoBehaviour
    {
        [SerializeField] private Image imgIcon;

        [Header("이름 (Stage Clear, x1.5 score 등). 둘 중 하나만 연결")]
        [SerializeField] private OutlinedText txtLabel;
        [SerializeField] private TextMeshProUGUI tmpLabel;

        [Header("수치. 둘 중 하나만 연결")]
        [SerializeField] private OutlinedText txtValue;
        [SerializeField] private TextMeshProUGUI tmpValue;

        public void Show(string label, Sprite icon, int amount)
        {
            gameObject.SetActive(true);

            bool hasIcon = icon != null;
            if (imgIcon != null)
            {
                imgIcon.gameObject.SetActive(hasIcon);
                if (hasIcon)
                    imgIcon.sprite = icon;
            }

            // 아이콘이 있는 줄(유물·카드)은 이름 없이 아이콘만 보여준다.
            string labelText = hasIcon ? string.Empty : label;
            SetText(txtLabel, tmpLabel, labelText);
            SetText(txtValue, tmpValue, UIStageClearPopup.FormatAmount(amount));
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private static void SetText(OutlinedText outlined, TextMeshProUGUI tmp, string text)
        {
            bool visible = !string.IsNullOrEmpty(text);
            if (outlined != null)
            {
                outlined.gameObject.SetActive(visible);
                if (visible)
                    outlined.SetText(text);
            }
            if (tmp != null)
            {
                tmp.gameObject.SetActive(visible);
                if (visible)
                    tmp.SetText(text);
            }
        }
    }
}
