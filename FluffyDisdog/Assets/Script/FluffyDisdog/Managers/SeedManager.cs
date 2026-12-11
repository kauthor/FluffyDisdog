using FluffyDisdog;
using UnityEngine;

namespace Script.FluffyDisdog.Managers
{
    public class StageSeedGroup
    {
        private System.Random minorSeed;
        private System.Random storeSeed;

        public StageSeedGroup(int bases)
        {
            minorSeed = new System.Random(bases);
            storeSeed = new System.Random(bases+1);
        }
        
        public int GetNextMinorSeed() => minorSeed.Next();
        public int GetNextStoreSeed() => storeSeed.Next();
        
        public int MinorRange(int minInclusive, int maxExclusive) => minorSeed.Next(minInclusive, maxExclusive);
        public int StoreRange(int minInclusive, int maxExclusive) => storeSeed.Next(minInclusive, maxExclusive);
    }
    public class SeedManager:CustomSingleton<SeedManager>
    {

        [SerializeField] private int testSeed = -1;


        private System.Random baseSeed;
        private int currentStage = 0;
        private int currentStageSeed;
        private StageSeedGroup stageGroup;

        void InitGame()
        {
            GenerateBaseLevelSeed();
        }

        void GenerateBaseLevelSeed()
        {
            var randSeed = testSeed >=0 ? new System.Random(testSeed): new System.Random();
            int seed = randSeed.Next();


            baseSeed = new System.Random(seed);
        }


        public int UpdateStage(int stage = 1)
        {
            if(baseSeed == null || stage <=1)
                InitGame();

            currentStage=stage;
            currentStageSeed = baseSeed.Next();
            stageGroup = new StageSeedGroup(currentStageSeed);
            return GetMinor();
        }


        public int GetMinor()
        {
            if (stageGroup == null)
                return 0;

            return stageGroup.GetNextMinorSeed();
        }

        public int GetStoreSeed()
        {
            if (stageGroup == null)
                return 0;

            return stageGroup.GetNextStoreSeed();
        }

        /// <summary>
        /// 게임플레이용 정수 난수 [min, max). 스테이지 시드(minor 스트림)를 사용해 같은 시드면 같은 결과가 나온다. (DEV-16)
        /// UnityEngine.Random.Range(int,int)와 같은 범위 규칙이며, max &lt;= min이면 min을 반환한다.
        /// </summary>
        public int MinorRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                return minInclusive;
            if (stageGroup == null)
                return Random.Range(minInclusive, maxExclusive);
            return stageGroup.MinorRange(minInclusive, maxExclusive);
        }

        /// <summary>
        /// 상점·보상 등 경제용 정수 난수 [min, max). store 스트림을 사용해 인게임 난수 소비와 분리된다. (DEV-16)
        /// </summary>
        public int StoreRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                return minInclusive;
            if (stageGroup == null)
                return Random.Range(minInclusive, maxExclusive);
            return stageGroup.StoreRange(minInclusive, maxExclusive);
        }

        /// <summary>
        /// 리스트를 minor 스트림으로 섞는다 (Fisher-Yates).
        /// </summary>
        public void ShuffleMinor<T>(System.Collections.Generic.IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = MinorRange(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}