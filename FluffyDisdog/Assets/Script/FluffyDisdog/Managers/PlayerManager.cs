using System;
using System.Collections.Generic;
using FluffyDisdog;
using Script.FluffyDisdog.TileClass;
using UnityEngine;

namespace Script.FluffyDisdog.Managers
{
    public class RuntimeStat
    {
        private float scoreMultiplier;
        private float tileSuccessRateAdd;
        private int scoreAdd;
        
        public float ScoreMultiplier => scoreMultiplier;
        public int ScoreAdd => scoreAdd;
        public float TileSuccessRateAdd => tileSuccessRateAdd;

        public RuntimeStat(float scoreMultiplier, float tileSuccessRateAdd)
        {
            this.scoreMultiplier = 1+scoreMultiplier;
            this.tileSuccessRateAdd = tileSuccessRateAdd;
            scoreAdd = 0;
        }
        
        public void AddScoreMulti(float value)=> scoreMultiplier+=value;
        public void AddTileSuccessRate(float value)=> tileSuccessRateAdd+=value;
        
        public void AddScoreAdd(int value)=> scoreAdd+=value;
    }
    
    
    public class PlayerManager:SceneRegardableSingleton<PlayerManager>
    {
        [SerializeField] private DeckManager deckManager;
        [SerializeField] private TileGameManager tileGameManager;

        private List<int> tagBookmark;
        private List<TileScoreType> tileBookmark;
        
        public List<int> TagBookmark => tagBookmark;
        /// <summary>점수 정보표 타일 탭 즐겨찾기. 앞쪽일수록 최근에 누른 것.</summary>
        public List<TileScoreType> TileBookmark => tileBookmark;
        
        private TurnEventSystem turnEventSystem;
        
        public TurnEventSystem TurnEventSystem => turnEventSystem;
        
        
        private RuntimeStat runtimeStat;
        public RuntimeStat RuntimeStat => runtimeStat;

        protected override void Start()
        {
            base.Start();
            //Init();
            this.tagBookmark = new List<int>();
            this.tileBookmark = new List<TileScoreType>();
        }

        public void TagBookmarkInsert(bool regist = true, int tag = 1)
        {
            if(regist && !tagBookmark.Contains(tag))
                this.tagBookmark.Insert(0,tag);
            else if(!regist && tagBookmark.Contains(tag))
                this.tagBookmark.Remove(tag);
        }

        public void TileBookmarkInsert(bool regist, TileScoreType tile)
        {
            if(regist && !tileBookmark.Contains(tile))
                this.tileBookmark.Insert(0,tile);
            else if(!regist && tileBookmark.Contains(tile))
                this.tileBookmark.Remove(tile);
        }

        public void Init()
        {
            turnEventSystem = new TurnEventSystem();
            turnEventSystem.Init();

            runtimeStat = new RuntimeStat(0, 0);
        }
    }
}