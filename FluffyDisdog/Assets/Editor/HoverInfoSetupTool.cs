using FluffyDisdog.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Editor
{
    /// <summary>
    /// 마우스오버 정보창 프리팹 세팅 도구.
    /// 1) RelicMouseOver 프리팹에 UIHoverInfoPart를 붙이고 Box / TxtName / TxtDesc를 연결한다.
    ///    (기존에 복사돼 있던 ScoreBoardTilePart 컴포넌트는 제거)
    /// 2) PopupManager 프리팹의 hoverInfoPrefab 필드에 연결한다.
    /// 여러 번 실행해도 결과는 같다.
    /// </summary>
    public static class HoverInfoSetupTool
    {
        private const string TooltipPrefabPath = "Assets/Prefab/UI/Parts/RelicMouseOver.prefab";
        private const string PopupManagerPrefabPath = "Assets/Prefab/Singleton/PopupManager.prefab";

        [MenuItem("FluffyDisdog/Setup/Hover Info Tooltip")]
        public static void Setup()
        {
            if (!SetupTooltipPrefab())
                return;
            if (!LinkToPopupManager())
                return;

            AssetDatabase.SaveAssets();
            Debug.Log("[HoverInfoSetup] 완료: RelicMouseOver 프리팹 세팅 + PopupManager 연결");
            EditorUtility.DisplayDialog("Hover Info Tooltip",
                "세팅 완료\n\n- RelicMouseOver 프리팹에 UIHoverInfoPart 연결\n- PopupManager.hoverInfoPrefab 연결\n\n" +
                "폰트·색·여백은 프리팹과 UIHoverInfoPart 인스펙터에서 조정하세요.", "확인");
        }

        private static bool SetupTooltipPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(TooltipPrefabPath);
            if (root == null)
            {
                Debug.LogError($"[HoverInfoSetup] 프리팹을 찾을 수 없습니다: {TooltipPrefabPath}");
                return false;
            }

            try
            {
                var box = FindChild(root.transform, "Box")?.GetComponent<Image>();
                var txtName = FindChild(root.transform, "TxtName")?.GetComponent<TextMeshProUGUI>();
                var txtDesc = FindChild(root.transform, "TxtDesc")?.GetComponent<TextMeshProUGUI>();

                if (txtName == null || txtDesc == null)
                {
                    Debug.LogError("[HoverInfoSetup] RelicMouseOver 프리팹에서 TxtName / TxtDesc(TextMeshProUGUI)를 찾지 못했습니다. 자식 이름을 확인하세요.");
                    return false;
                }

                // 복사돼 온 다른 스크립트(ScoreBoardTilePart 등)와 깨진 스크립트 제거
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
                foreach (var mb in root.GetComponents<MonoBehaviour>())
                {
                    if (!(mb is UIHoverInfoPart))
                        Object.DestroyImmediate(mb, true);
                }

                var part = root.GetComponent<UIHoverInfoPart>();
                if (part == null)
                    part = root.AddComponent<UIHoverInfoPart>();

                // 레이아웃 기준: 루트는 아래 가운데 피벗, Box는 루트 전체를 채움.
                // 텍스트 위치·높이는 런타임에 내용에 맞춰 UIHoverInfoPart가 계산한다.
                var rootRect = (RectTransform)root.transform;
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0f);

                if (box != null)
                {
                    var boxRect = box.rectTransform;
                    boxRect.anchorMin = Vector2.zero;
                    boxRect.anchorMax = Vector2.one;
                    boxRect.pivot = new Vector2(0.5f, 0.5f);
                    boxRect.offsetMin = Vector2.zero;
                    boxRect.offsetMax = Vector2.zero;
                    box.raycastTarget = false;
                    // Box를 맨 뒤(첫 자식)로 보내 텍스트 아래에 그린다.
                    boxRect.SetAsFirstSibling();
                }
                else
                {
                    Debug.LogWarning("[HoverInfoSetup] Box(Image)를 찾지 못했습니다. 배경 없이 동작합니다.");
                }

                foreach (var txt in new[] { txtName, txtDesc })
                {
                    txt.raycastTarget = false;
                    txt.enableAutoSizing = false;   // 내용 길이에 맞춰 높이를 늘리는 방식이므로 자동 크기 조절은 끈다.
                    txt.enableWordWrapping = true;
                    txt.overflowMode = TextOverflowModes.Overflow;
                }

                var so = new SerializedObject(part);
                so.FindProperty("imgBox").objectReferenceValue = box;
                so.FindProperty("txtName").objectReferenceValue = txtName;
                so.FindProperty("txtDesc").objectReferenceValue = txtDesc;
                // 프리팹에 잡혀 있던 가로 크기를 기본 폭으로 사용
                var widthProp = so.FindProperty("width");
                if (widthProp != null && rootRect.sizeDelta.x > 0f)
                    widthProp.floatValue = rootRect.sizeDelta.x;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, TooltipPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool LinkToPopupManager()
        {
            var tooltipAsset = AssetDatabase.LoadAssetAtPath<UIHoverInfoPart>(TooltipPrefabPath);
            if (tooltipAsset == null)
            {
                Debug.LogError("[HoverInfoSetup] 세팅된 RelicMouseOver 프리팹에서 UIHoverInfoPart를 불러오지 못했습니다.");
                return false;
            }

            var root = PrefabUtility.LoadPrefabContents(PopupManagerPrefabPath);
            if (root == null)
            {
                Debug.LogError($"[HoverInfoSetup] 프리팹을 찾을 수 없습니다: {PopupManagerPrefabPath}");
                return false;
            }

            try
            {
                var manager = root.GetComponentInChildren<PopupManager>(true);
                if (manager == null)
                {
                    Debug.LogError("[HoverInfoSetup] PopupManager 프리팹 루트에 PopupManager 컴포넌트가 없습니다.");
                    return false;
                }

                var so = new SerializedObject(manager);
                so.FindProperty("hoverInfoPrefab").objectReferenceValue = tooltipAsset;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PopupManagerPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform FindChild(Transform parent, string name)
        {
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                    return t;
            }
            return null;
        }
    }
}
