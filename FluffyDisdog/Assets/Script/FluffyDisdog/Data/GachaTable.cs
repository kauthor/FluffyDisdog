using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FluffyDisdog.Data
{
    [Serializable]
    public class GachaData
    {
        public int id;
        public int gachaType;
        public int gachaId;
        public int rate;
        public int rewardType;
        public string rewardValue;
        public int rewardCount;
    }

    public class GacheInGameData
    {
        public int gachaType;
        public int gachaId;
        public int rateSum;
        public int[] rateArray;
        public int[] key;
    }
    
    [CreateAssetMenu]
    public class GachaTable:ScriptableObject
    {
        [SerializeField] private GachaData[] datas;
        
#if UNITY_EDITOR
        public void SetData(GachaData[] d)
        {
            datas = d;
        }
#endif

        public Dictionary<int, GachaData> TryCacheData()
        {
            var ret = new Dictionary<int, GachaData>();
            foreach (var d in datas)
            {
                ret.Add(d.id, d);
            }

            return ret;
        }

        public Dictionary<int, GacheInGameData> TryCacheGachaGroup()
        {
            var ret = new Dictionary<int, GacheInGameData>();

            // 같은 gachaId 행이 CSV에서 떨어져 있어도 정확히 모이도록 gachaId로 그룹을 만든다. (DEV-15)
            // 기존 코드는 첫 행부터 count개를 연속으로 읽어서, 행이 떨어져 있으면 다른 그룹 행이 섞였다.
            foreach (var group in datas.GroupBy(_ => _.gachaId))
            {
                var rows = group.ToArray();
                int sum = 0;
                int[] valueArr = new int[rows.Length];
                int[] keyArr = new int[rows.Length];
                for (int j = 0; j < rows.Length; j++)
                {
                    sum += rows[j].rate;
                    valueArr[j] = sum;
                    keyArr[j] = rows[j].id;
                }

                ret.Add(group.Key, new GacheInGameData()
                {
                    gachaId = group.Key,
                    gachaType = rows[0].gachaType,
                    rateSum = sum,
                    rateArray = valueArr,
                    key = keyArr,
                });
            }
            
            return ret;
        }
    }
}