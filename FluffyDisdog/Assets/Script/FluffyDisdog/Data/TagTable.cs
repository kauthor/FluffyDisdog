using System;
using System.Collections.Generic;
using UnityEngine;

namespace FluffyDisdog.Data
{
    [Serializable]
    public class TagData
    {
        [SerializeField] public int id;
        [SerializeField] public int bit;
        [SerializeField] public string nameKey;
        [SerializeField] public string descKey;
        [SerializeField] public string tagImage;
        [SerializeField] public int[] values;

        // 점수 정보표(태그 점수)용: 이 태그가 붙은 카드로 타일을 파괴할 때 더해지는 (기본 점수 x 배율)
        [SerializeField] public int scoreBase;
        [SerializeField] public float scoreMulti;

#if UNITY_EDITOR
        public TagData(int id, int bit, string nameKey, string descKey, string tagImage, int[] values,
            int scoreBase = 0, float scoreMulti = 0f)
        {
            this.id = id;
            this.bit = bit;
            this.nameKey = nameKey;
            this.descKey = descKey;
            this.tagImage = tagImage;
            this.values = values;
            this.scoreBase = scoreBase;
            this.scoreMulti = scoreMulti;
        }
#endif
    }
    public class TagTable:ScriptableObject
    {
        [SerializeField] private TagData[] tagData;
        
        public TagData GetTagData(int id) => tagData[id];

        public Dictionary<int, TagData> TryCache()
        {
            Dictionary<int, TagData> ret = new Dictionary<int, TagData>();
            foreach (var tag in tagData)
            {
                ret.Add(tag.id, tag);
            }

            return ret;
        }
        
#if UNITY_EDITOR
        public void SetTagData(TagData[] tagData) => this.tagData = tagData;
#endif
    }
}