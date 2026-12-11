using FluffyDisdog.Data;
using FluffyDisdog.Data.RelicData;
using Script.FluffyDisdog.Managers;
using UnityEngine;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 마우스오버 정보창 진입점. 정보창 인스턴스는 PopupManager가 하나만 들고 있다.
    /// </summary>
    public static class UIHoverInfo
    {
        public static void Show(object owner, string title, string desc, RectTransform target)
        {
            var view = PopupManager.ExistInstance() ? PopupManager.I.HoverInfo : null;
            if (view == null)
                return;
            view.Show(owner, title, desc, target);
        }

        public static void Hide(object owner)
        {
            var view = PopupManager.ExistInstance() ? PopupManager.I.HoverInfo : null;
            if (view == null)
                return;
            view.Hide(owner);
        }

        public static void GetRelicText(RelicName relic, out string title, out string desc)
        {
            title = relic.ToString();
            desc = string.Empty;
            if (!ExcelManager.ExistInstance() || !ExcelManager.I.Initialized)
                return;

            if (!ExcelManager.I.TryGetRelicData(relic, out var data) || data == null)
                return;
            title = Localize(data.localKey, title);
            desc = Localize(data.localDesc, string.Empty);
        }

        public static void GetTagText(TagData tag, out string title, out string desc)
        {
            title = string.Empty;
            desc = string.Empty;
            if (tag == null)
                return;
            title = Localize(tag.nameKey, tag.nameKey);
            desc = Localize(tag.descKey, string.Empty);
        }

        private static string Localize(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key) || !ExcelManager.ExistInstance() || !ExcelManager.I.Initialized)
                return fallback;
            var data = ExcelManager.I.GetLocalizeData(key);
            return data != null && !string.IsNullOrEmpty(data.kor) ? data.kor : fallback;
        }
    }
}
