using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Script.FluffyDisdog.Managers;
using Script.FluffyDisdog.TileClass;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    /// <summary>
    /// 점수 정보표 (기획: 땅부수기2026 ch2 3~4p)
    /// 왼쪽 탭: 태그 점수 (파괴(기본) + 카드 태그별 기본 점수 x 배율)
    /// 오른쪽 탭: 타일 점수 (일반·균열·잔상·연소·감전·빙결)
    /// 별(즐겨찾기)을 누르면 맨 위로 올라가고, 최근에 누른 것이 가장 위에 온다.
    /// 줄은 rowPrefab으로 자동 생성한다.
    /// </summary>
    public class UIScoreBoardPopup:PopupMonoBehavior
    {
        public override PopupType type => PopupType.ScoreBoard;

        [Serializable]
        private struct TileIcon
        {
            public TileScoreType type;
            public Sprite icon;
        }

        [SerializeField] private GameObject tagArea;
        [SerializeField] private GameObject tileArea;

        [SerializeField] private Button btnTileOn;
        [SerializeField] private Button btnTagOn;

        [Header("줄 생성")]
        [SerializeField] private ScoreBoardRowPart rowPrefab;
        [Tooltip("태그 탭 줄이 들어갈 부모 (ScrollRect의 Content, VerticalLayoutGroup 권장)")]
        [SerializeField] private Transform tagContent;
        [Tooltip("타일 탭 줄이 들어갈 부모")]
        [SerializeField] private Transform tileContent;
        [SerializeField] private ScrollRect tagScroll;
        [SerializeField] private ScrollRect tileScroll;

        [Header("아이콘")]
        [Tooltip("태그 탭 '파괴(기본)' 줄 아이콘 (곡괭이). 나머지 태그 아이콘은 TagData 이미지로 불러온다")]
        [SerializeField] private Sprite destroyIcon;
        [SerializeField] private TileIcon[] tileIcons;

        private readonly List<int> tagKeys = new List<int>();
        private readonly Dictionary<int, ScoreBoardRowPart> tagRows = new Dictionary<int, ScoreBoardRowPart>();
        private readonly List<TileScoreType> tileKeys = new List<TileScoreType>();
        private readonly Dictionary<TileScoreType, ScoreBoardRowPart> tileRows = new Dictionary<TileScoreType, ScoreBoardRowPart>();

        public static void OpenPopup()
        {
            var pop = PopupManager.I.GetPopup(PopupType.ScoreBoard);
            if (pop is UIScoreBoardPopup score)
            {
                score.Init();
                score.gameObject.SetActive(true);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            btnTileOn.onClick.RemoveAllListeners();
            btnTagOn.onClick.RemoveAllListeners();
            btnTileOn.onClick.AddListener(() => ShowTab(false));
            btnTagOn.onClick.AddListener(() => ShowTab(true));
        }

        private void Init()
        {
            BuildRowsIfNeeded();
            RefreshValues();
            SortAll();
            ShowTab(true);
        }

        private void ShowTab(bool tag)
        {
            tagArea.SetActive(tag);
            tileArea.SetActive(!tag);
            var scroll = tag ? tagScroll : tileScroll;
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f; // 맨 위부터
        }

        #region 줄 생성

        private void BuildRowsIfNeeded()
        {
            if (rowPrefab == null)
            {
                Debug.LogWarning("[UIScoreBoardPopup] rowPrefab이 연결되지 않았습니다.");
                return;
            }

            if (tagRows.Count == 0 && tagContent != null)
            {
                tagKeys.Clear();
                tagKeys.Add(TileScoreEmulator.DestroyTag);
                foreach (var tag in ExcelManager.I.GetAllTagData())
                    tagKeys.Add(tag.id);

                foreach (var key in tagKeys)
                {
                    var row = Instantiate(rowPrefab, tagContent);
                    row.gameObject.SetActive(true);
                    tagRows.Add(key, row);
                    LoadTagIcon(key, row);
                }
            }

            if (tileRows.Count == 0 && tileContent != null)
            {
                tileKeys.Clear();
                tileKeys.AddRange(TileScoreEmulator.AllTileTypes);
                foreach (var key in tileKeys)
                {
                    var row = Instantiate(rowPrefab, tileContent);
                    row.gameObject.SetActive(true);
                    tileRows.Add(key, row);
                    row.SetIcon(GetTileIcon(key));
                }
            }

            // 프리팹 안에 템플릿으로 둔 줄이 있으면 숨긴다.
            if (rowPrefab.gameObject.scene.IsValid())
                rowPrefab.gameObject.SetActive(false);
        }

        private void LoadTagIcon(int key, ScoreBoardRowPart row)
        {
            if (key == TileScoreEmulator.DestroyTag)
            {
                row.SetIcon(destroyIcon);
                return;
            }

            row.SetIcon(null);
            var data = ExcelManager.I.GetTagData(key);
            if (data == null || string.IsNullOrEmpty(data.tagImage) || data.tagImage == "0")
                return;

            var spriteName = System.IO.Path.GetFileNameWithoutExtension(data.tagImage);
            ResourceLoadManager.I.LoadSpriteAtlasResource(ResourceAddress.CardTag, spriteName, sprite =>
            {
                if (row == null || sprite == null)
                    return;
                sprite.texture.filterMode = FilterMode.Point;
                row.SetIcon(sprite);
            }).Forget();
        }

        private Sprite GetTileIcon(TileScoreType type)
        {
            if (tileIcons == null)
                return null;
            foreach (var entry in tileIcons)
            {
                if (entry.type == type)
                    return entry.icon;
            }
            return null;
        }

        #endregion

        #region 값 / 즐겨찾기

        private void RefreshValues()
        {
            var book = TileGameManager.I.ScoreEmulator;
            if (book == null)
                return;

            foreach (var key in tagKeys)
            {
                int tag = key;
                tagRows[tag].Bind(book.GetTagRow(tag), PlayerManager.I.TagBookmark.Contains(tag), on =>
                {
                    PlayerManager.I.TagBookmarkInsert(on, tag);
                    SortAll();
                });
            }

            foreach (var key in tileKeys)
            {
                var tile = key;
                tileRows[tile].Bind(book.GetTileRow(tile), PlayerManager.I.TileBookmark.Contains(tile), on =>
                {
                    PlayerManager.I.TileBookmarkInsert(on, tile);
                    SortAll();
                });
            }
        }

        private void SortAll()
        {
            Sort(tagKeys, tagRows, PlayerManager.I.TagBookmark);
            Sort(tileKeys, tileRows, PlayerManager.I.TileBookmark);
        }

        /// <summary>
        /// 즐겨찾기(최근에 누른 것부터) → 나머지(기본 순서) 순으로 줄 순서를 다시 잡는다.
        /// </summary>
        private static void Sort<T>(List<T> defaultOrder, Dictionary<T, ScoreBoardRowPart> rows, List<T> bookmarks)
        {
            int index = 0;
            foreach (var key in bookmarks)
            {
                if (rows.TryGetValue(key, out var row) && row != null)
                    row.transform.SetSiblingIndex(index++);
            }
            foreach (var key in defaultOrder)
            {
                if (bookmarks.Contains(key))
                    continue;
                if (rows.TryGetValue(key, out var row) && row != null)
                    row.transform.SetSiblingIndex(index++);
            }
        }

        #endregion
    }
}
