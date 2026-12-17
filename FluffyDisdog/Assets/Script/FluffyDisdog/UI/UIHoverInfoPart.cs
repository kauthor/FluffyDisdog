using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 마우스오버 정보창 (이름 + 설명).
    /// 프리팹: Prefab/UI/Parts/RelicMouseOver.prefab
    /// 직접 쓰지 말고 UIHoverInfo.Show / Hide 를 통해 사용한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIHoverInfoPart : MonoBehaviour
    {
        [SerializeField] private Image imgBox;
        [SerializeField] private TextMeshProUGUI txtName;
        [SerializeField] private TextMeshProUGUI txtDesc;

        [Header("Layout (프리팹 기준 단위)")]
        [SerializeField] private float width = 88f;
        [SerializeField] private float padding = 4f;
        [SerializeField] private float nameDescGap = 2f;
        [Tooltip("대상과 정보창 사이 간격")]
        [SerializeField] private float targetOffset = 2f;

        [Tooltip("켜면 대상 UI의 크기 배율을 따라간다. (픽셀아트 UI가 4배 등으로 확대된 경우 같은 비율로 보이게)")]
        [SerializeField] private bool matchTargetScale = true;

        [Tooltip("켜면 대상 아이콘이 아니라 마우스 위치를 따라다닌다")]
        [SerializeField] private bool followMouse = true;
        [Tooltip("마우스 커서에서 떨어진 거리 (화면 픽셀). 기본은 커서 오른쪽 아래")]
        [SerializeField] private Vector2 mouseOffset = new Vector2(12f, -12f);

        private RectTransform rect;
        private object currentOwner;

        public object CurrentOwner => currentOwner;

        private void Awake()
        {
            rect = (RectTransform)transform;

            // 정보창이 포인터를 가로채면 대상에서 Exit가 발생해 깜빡이므로 레이캐스트를 끈다.
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            if (txtDesc != null)
                txtDesc.enableWordWrapping = true;
            if (txtName != null)
                txtName.enableWordWrapping = true;

            gameObject.SetActive(false);
        }

        public void Show(object owner, string title, string desc, RectTransform target)
        {
            if (rect == null)
                rect = (RectTransform)transform;

            currentOwner = owner;
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // 나중에 열린 팝업보다 위에 그린다.

            ApplyScale(target);
            Layout(title, desc);
            if (followMouse)
                PlaceAtMouse();
            else
                PlaceNear(target);
        }

        private void Update()
        {
            if (followMouse && currentOwner != null)
                PlaceAtMouse();
        }

        /// <summary>
        /// 마우스 커서 옆에 붙인다. 오른쪽·아래가 화면 밖이면 반대쪽으로 뒤집고, 그래도 넘치면 화면 안으로 밀어 넣는다.
        /// PopupManager 캔버스는 Screen Space - Overlay이므로 월드 좌표 = 화면 픽셀 좌표다.
        /// </summary>
        private void PlaceAtMouse()
        {
            Vector2 mouse = Input.mousePosition;
            float w = rect.rect.width * rect.lossyScale.x;
            float h = rect.rect.height * rect.lossyScale.y;

            bool flipX = mouse.x + mouseOffset.x + w > Screen.width;
            bool flipY = mouse.y + mouseOffset.y - h < 0f;

            rect.pivot = new Vector2(flipX ? 1f : 0f, flipY ? 0f : 1f);
            float x = flipX ? mouse.x - mouseOffset.x : mouse.x + mouseOffset.x;
            float y = flipY ? mouse.y - mouseOffset.y : mouse.y + mouseOffset.y;

            x = Mathf.Clamp(x, w * rect.pivot.x, Mathf.Max(w * rect.pivot.x, Screen.width - w * (1f - rect.pivot.x)));
            y = Mathf.Clamp(y, h * rect.pivot.y, Mathf.Max(h * rect.pivot.y, Screen.height - h * (1f - rect.pivot.y)));

            rect.position = new Vector3(x, y, rect.position.z);
        }

        public void Hide(object owner)
        {
            if (owner != null && !ReferenceEquals(owner, currentOwner))
                return; // 다른 대상이 이미 정보창을 가져간 경우

            currentOwner = null;
            gameObject.SetActive(false);
        }

        private void ApplyScale(RectTransform target)
        {
            if (!matchTargetScale || target == null || transform.parent == null)
            {
                rect.localScale = Vector3.one;
                return;
            }

            float parentScale = transform.parent.lossyScale.x;
            float targetScale = target.lossyScale.x;
            if (parentScale <= 0f || targetScale <= 0f)
            {
                rect.localScale = Vector3.one;
                return;
            }

            float s = targetScale / parentScale;
            rect.localScale = new Vector3(s, s, 1f);
        }

        private void Layout(string title, string desc)
        {
            float innerWidth = width - padding * 2f;
            bool hasName = !string.IsNullOrEmpty(title);
            bool hasDesc = !string.IsNullOrEmpty(desc);

            float nameHeight = 0f;
            float descHeight = 0f;

            if (txtName != null)
            {
                txtName.gameObject.SetActive(hasName);
                if (hasName)
                {
                    txtName.SetText(title);
                    nameHeight = Mathf.Ceil(txtName.GetPreferredValues(title, innerWidth, 0f).y);
                }
            }

            if (txtDesc != null)
            {
                txtDesc.gameObject.SetActive(hasDesc);
                if (hasDesc)
                {
                    txtDesc.SetText(desc);
                    descHeight = Mathf.Ceil(txtDesc.GetPreferredValues(desc, innerWidth, 0f).y);
                }
            }

            float gap = hasName && hasDesc ? nameDescGap : 0f;
            float height = padding * 2f + nameHeight + gap + descHeight;

            rect.sizeDelta = new Vector2(width, height);

            if (txtName != null && hasName)
                SetTopRow(txtName.rectTransform, padding, nameHeight);
            if (txtDesc != null && hasDesc)
                SetTopRow(txtDesc.rectTransform, padding + nameHeight + gap, descHeight);
        }

        /// <summary>
        /// 부모 상단에서 top만큼 내려온 위치에 좌우 padding을 둔 한 줄 영역을 잡는다.
        /// </summary>
        private void SetTopRow(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -top);
            rt.sizeDelta = new Vector2(-padding * 2f, height);
        }

        /// <summary>
        /// 대상 위쪽 중앙에 붙이고, 화면 밖으로 나가면 아래쪽으로 뒤집거나 좌우로 밀어 넣는다.
        /// PopupManager 캔버스는 Screen Space - Overlay이므로 월드 좌표 = 화면 픽셀 좌표다.
        /// </summary>
        private void PlaceNear(RectTransform target)
        {
            if (target == null)
                return;

            var corners = new Vector3[4];
            target.GetWorldCorners(corners); // 0:좌하 1:좌상 2:우상 3:우하
            float centerX = (corners[0].x + corners[3].x) * 0.5f;
            float targetTop = corners[1].y;
            float targetBottom = corners[0].y;

            float scale = rect.lossyScale.y;
            float worldHeight = rect.rect.height * scale;
            float worldWidth = rect.rect.width * rect.lossyScale.x;
            float offset = targetOffset * scale;

            // 기본: 대상 위쪽
            bool placeBelow = targetTop + offset + worldHeight > Screen.height;
            rect.pivot = placeBelow ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            float y = placeBelow ? targetBottom - offset : targetTop + offset;

            // 좌우 화면 밖으로 나가지 않게
            float half = worldWidth * 0.5f;
            float x = Mathf.Clamp(centerX, half, Mathf.Max(half, Screen.width - half));

            rect.position = new Vector3(x, y, rect.position.z);
        }
    }
}
