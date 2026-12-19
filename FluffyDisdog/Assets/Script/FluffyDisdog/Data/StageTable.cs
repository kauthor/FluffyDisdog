using System;
using System.Collections.Generic;
using UnityEngine;

namespace FluffyDisdog.Data
{
    /// <summary>
    /// 15.StageData: 스테이지별 요구 클리어 점수. Goal_Score는 실제 점수 그대로 (x100 하지 않음).
    /// </summary>
    [Serializable]
    public class StageData
    {
        public int id;
        public int stage;
        public int goalScore;
    }

    [CreateAssetMenu]
    public class StageTable : ScriptableObject
    {
        [SerializeField] private StageData[] data;

#if UNITY_EDITOR
        public void SetData(StageData[] d)
        {
            data = d;
        }
#endif

        public Dictionary<int, StageData> TryCache()
        {
            var ret = new Dictionary<int, StageData>();
            if (data == null)
                return ret;
            foreach (var d in data)
            {
                if (d != null && !ret.ContainsKey(d.stage))
                    ret.Add(d.stage, d);
            }
            return ret;
        }
    }
}
