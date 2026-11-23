using FluffyDisdog.Data;
using FluffyDisdog.Data.RelicData;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 이 컴포넌트가 붙은 UI에 마우스를 올리면 정보창을 띄운다.
    /// 프리팹에 직접 붙여도 되고, 코드에서 UIHoverInfoTarget.GetOrAdd(go)로 붙여도 된다.
    /// 이 오브젝트(또는 자식)에 raycastTarget이 켜진 Graphic이 있어야 포인터 이벤트를 받는다.
    /// </summary>
    public class UIHoverInfoTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private string title;
        private string desc;
        private bool hovered;

        public static UIHoverInfoTarget GetOrAdd(GameObject go)
        {
            var target = go.GetComponent<UIHoverInfoTarget>();
            if (target == null)
                target = go.AddComponent<UIHoverInfoTarget>();
            return target;
        }

        public void SetText(string newTitle, string newDesc)
        {
            title = newTitle;
            desc = newDesc;
            if (hovered)
                ShowInfo(); // 올려둔 상태에서 내용이 바뀌면 바로 갱신
        }

        public void SetRelic(RelicName relic)
        {
            UIHoverInfo.GetRelicText(relic, out var t, out var d);
            SetText(t, d);
        }

        public void SetTag(TagData tag)
        {
            UIHoverInfo.GetTagText(tag, out var t, out var d);
            SetText(t, d);
        }

        public void Clear() => SetText(null, null);

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            ShowInfo();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            UIHoverInfo.Hide(this);
        }

        private void OnDisable()
        {
            // 풀로 돌아가거나 팝업이 닫혀 사라질 때 정보창이 남지 않게 한다.
            if (hovered)
            {
                hovered = false;
                UIHoverInfo.Hide(this);
            }
        }

        private void ShowInfo()
        {
            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(desc))
            {
                UIHoverInfo.Hide(this);
                return;
            }
            UIHoverInfo.Show(this, title, desc, (RectTransform)transform);
        }
    }
}
