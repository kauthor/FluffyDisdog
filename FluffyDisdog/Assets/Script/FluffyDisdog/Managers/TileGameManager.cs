
using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using FluffyDisdog.Data.RelicData;
using FluffyDisdog.Manager;
using FluffyDisdog.UI;
using Script.FluffyDisdog.Managers;
using Script.FluffyDisdog.TileClass;
using Sirenix.OdinInspector;
using UnityEngine;

namespace FluffyDisdog
{
    

    public class LevelData
    {
        private int goal;
        public int Goal => goal;
        private int maxHandCard;
        public int MaxHandCard => maxHandCard;

        public LevelData(int g, int m)
        {
            goal = g;
            maxHandCard = m;
        }
    }

    public class GameLog
    {
        private int attackedTile=0;
        private int destroyedTile=0;
        
        public int AttackedTile => attackedTile;
        public int DestroyedTile => destroyedTile;
        
        public void AttackTile() => attackedTile++;
        public void DestroyTile() => destroyedTile++;
    }

    public class TileGameManager:SceneRegardableSingleton<TileGameManager>
    {
        [SerializeField] private TileSet _tileSet;
#if UNITY_EDITOR
        [SerializeField] private bool _debug=false;
        [SerializeField] private RelicName[] startRelicNames;
#endif
        public TileSet TileSet => _tileSet;
        private RequestSystem _requestSystem;
        public RequestSystem RequestSystem => _requestSystem;

        private ToolType currentTool = ToolType.None;
        private int currentId = 0;

        private LevelData _levelData;
        public LevelData LevelData => _levelData;
        private IntReactiveFluffyProperty currentScore;
        public IntReactiveFluffyProperty CurrentScore => currentScore;

        private int additionalGold = 0;
        public int AdditionalGold => additionalGold;

        private bool isGameRunning
        {
            get;
            set;
        }

        public bool IsGameRunning => isGameRunning;
        
        private RelicSystem relicSystem;
        public RelicSystem RelicSystem => relicSystem;

        public int currentLevel = 1;
        
        private TileScoreEmulator scoreEmulator;
        public TileScoreEmulator ScoreEmulator => scoreEmulator;
        
        private GameLog gameLog;
        public GameLog GameLog => gameLog;

        public event Action<bool> OnGameEnd;

        [Button]
        private async void GameStart(int level=1)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            await UniTask.WaitUntil(() => ExcelManager.I.Initialized);
            await UniTask.WaitUntil(() => GameManager.I.Initialized);
            PlayerManager.I.Init();
            relicSystem.InitStageRelic();
            scoreEmulator=new TileScoreEmulator();
            OnGameEnd = null;
            
            var load = UILoadingPopup.NormalLoadStart();
            currentLevel = level;
            
            //임의로 최대레벨 설정
            await _tileSet.InitGame(currentLevel);
            load?.SetProgress(0.8f);

            InitLevel(_levelData, level);
            if (load != null)
            {
                await load.CompleteAsync();
                load.Close();
            }
        }

        protected override void Start()
        {
            base.Start();
            gameLog=new GameLog();
            GameStartRoute();
        }

        public void GameStartRoute()
        {
            _requestSystem = new RequestSystem();
            _requestSystem.Init();
            AccountManager.I.ResetGoldOnGameStart();

            relicSystem = new RelicSystem(PlayerManager.I);
#if UNITY_EDITOR
            if (_debug)
            {
                if(startRelicNames!=null)
                    foreach (var relicName in startRelicNames)
                    {
                        relicSystem.GainRelic(relicName);
                    }
            }
#endif
            GameStart();
        }

        public void GoNextLevel()
            => GameStart(currentLevel + 1);

        /// <summary>
        /// 런을 처음부터 다시 시작한다. 목표 점수·덱·유물·골드·의뢰·로그를 모두 초기화한다. (DEV-17 d)
        /// </summary>
        public void ResetLevel()
        {
            _levelData = null;
            gameLog = new GameLog();
            DeckManager.I.ResetRunDeck();
            GameStartRoute();
        }

        /// <summary>
        /// 스테이지 목표 점수 증가량. (DEV-04)
        /// 기존 식 ((newLevel-1)^2/8 + (newLevel/3)^3)*100 은 C#에서 ^가 거듭제곱이 아닌 XOR이고,
        /// +가 ^보다 먼저 계산되어 (newLevel-1) XOR (보정값) 으로 동작하고 있었다.
        /// 기획 결정(PLAN-03) 전까지 지금 게임에 적용된 곡선을 그대로 유지하도록, 실제 동작을 명시적으로 옮겨 적었다.
        /// Lv1~10 목표: 800 / 900 / 1100 / 1200 / 1600 / 2100 / 2800 / 3500 / 4300 / 5200
        /// </summary>
        private static int GetGoalIncrease(int newLevel)
        {
            int bonus = newLevel % 3 == 1 ? ((newLevel / 3) ^ 3) : 0;
            return ((newLevel - 1) ^ bonus) * 100;
        }

        private void InitLevel(LevelData before, int newLevel)
        {
            //일단 임시 데이터로 만든다.
            additionalGold = 0;
            if(before == null)
                _levelData = new LevelData(800 , 8);
            else _levelData = new LevelData(before.Goal + GetGoalIncrease(newLevel), 8);
            currentScore = new IntReactiveFluffyProperty();
            
            DeckManager.I.Init(_levelData.MaxHandCard);
            UIManager.I.ChangeView(UIType.InGame);
            isGameRunning = true;
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.GameStart);
            //DeckManager.I.StartGameAfterInit();
        }

        public void AddScore(int val)
        {
            currentScore.ChangeValueByDelta(val);
        }

        public bool EndStage()
        {
            isGameRunning = false;
            //일단 승패만 출력한다
            return currentScore.Value >= _levelData.Goal;
        }

        public void SubscribeCurrentScore(Action<int> cb)
            => currentScore?.Subscribe(cb);
        
        
        public void MultiplyScore(float value)
        => currentScore.ChangeValue( (int)(currentScore.Value * value));


        public void EndScore()
        {
            //AccountManager.I.AddGold(currentScore.Value*100);
        }

        public ToolType CurrentTool => currentTool;

        public void BindTileClickedHandler(Action cb)
        {
            _tileSet.BindTileClickedHandler(cb);
        }

        public void BindTurnEndResolvedHandler(Action cb)
        {
            _tileSet.BindTurnEndResolvedHandler(cb);
        }
        
        //도구의 타입은 나중에 클래스가 될 가능성이 높다.
        public void PrepareTool(ToolType type, int id)
        {
            currentTool = type;
            currentId = id;
            //todo : 여기서 마우스 아이콘을 바꾸자.
        }


        public void GameOverProcess(bool clear = false)
        {
            OnGameEnd?.Invoke(clear);
            if(!clear)
                UIGameOverResultPopup.OpenPopup();
            else
            {
                EndScore();
                UIStageClearPopup.OpenPopup(currentScore.Value/100 + additionalGold);
            }
        }
        
        public void GainAdditionalGold(int add) => additionalGold += add;
    }
}

