using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using FluffyDisdog.CardOptionExecuter;
using FluffyDisdog.RelicCommandData;
using FluffyDisdog.UI;
using Script.FluffyDisdog.Managers;
using Sirenix.Utilities;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using Random = UnityEngine.Random;


namespace FluffyDisdog
{
    public class TileSet:MonoBehaviour
    {
        private Transform nodesParent => transform;

        

        [SerializeField] private Transform levelParent;
        [SerializeField] private TerrainNode tilePrefab;
        [SerializeField] private int initialRow=8;
        [SerializeField] private int initialColume=8;
        [SerializeField] private int testSeed=-1;
        [SerializeField] private Transform damageParent;
        [SerializeField] private Animation shakeAnim;
        
        [SerializeField] private GameObject treasurePrefab;
        
        [SerializeField] private Transform treasureParent;
        private Stack<GameObject> treasurePool = new Stack<GameObject>();
        private Stack<GameObject> currentTreasure = new Stack<GameObject>();
        private TerrainNode[] nodes => currentLevelSet.Nodes;
        private int row => currentLevelSet.Row;

        private int currentLevel = 0;
        private TileLevel currentLevelSet;
        public TileLevel CurrentLevelSet => currentLevelSet;
        private event Action OnNodeClickedCB;

        [Header("잔상")]
        [Tooltip("잔상을 타격 지점으로 쓰면 그 잔상도 바로 사라지는지. (기획 미정 - 꺼 두면 범위 효과만 내고 다음 턴에 원래대로 사라짐)")]
        [SerializeField] private bool afterImageConsumedOnStrike = false;

        [Header("암흑 (테스트용)")]
        [Tooltip("스테이지 시작 시 무작위 N칸에 암흑을 건다. 생성 규칙이 정해지기 전 확인용. 0이면 끔")]
        [SerializeField] private int testDarkTileCount = 0;

        // 잔상 목록. turn = 이 잔상이 생긴 턴. 그다음 턴이 끝날 때 사라진다.
        private readonly List<(TerrainNode node, int turn)> afterImages = new List<(TerrainNode node, int turn)>();
        private int turnIndex = 0;
        private bool resolvingClick = false;

        // 숨겨진 보물 크기. TreasureSystem.TryGenerateTreasure(x, y) 기준 가로 2, 세로 3.
        private const int HiddenTreasureWidth = 2;
        private const int HiddenTreasureHeight = 3;

        private int validNodeCount = 0;
        public int ValidNodeCount => validNodeCount;

        private TreasureSystem _treasureSystem;
        /// <summary>
        /// -1 : 꺼진 일반타일.
        /// 0 : 켜진 일반타일
        /// 1~5 : 장애물타일
        /// 6~10 : 보물타일
        /// </summary>
        private int[] nodeConditions;

        private int normalTotal;
        private int diggedNormalTile;

        private TurnEventSystem _eventSystem;
        public TurnEventSystem EventSystem=>_eventSystem;

        [SerializeField] private DamageFontPart fontPartPrefab;
        [SerializeField] private GameObject hitPrefab;
        [SerializeField] private GameObject hitfailPrefab; 
        private Stack<DamageFontPart> fontPool;

        public void BindTileClickedHandler(Action cb)
        {
            OnNodeClickedCB -= cb;
            OnNodeClickedCB += cb;
        }

        /// <summary>
        /// 이번 턴의 TurnEnd 효과가 모두 처리된 직후 호출된다. 스테이지 종료 판정용. (DEV-14)
        /// </summary>
        private event Action OnTurnEndResolvedCB;

        public void BindTurnEndResolvedHandler(Action cb)
        {
            OnTurnEndResolvedCB -= cb;
            OnTurnEndResolvedCB += cb;
        }
        
        private void Awake()
        {
            //nodes = nodesParent.GetComponentsInChildren<TerrainNode>();
            
            fontPool = new Stack<DamageFontPart>();
            _treasureSystem = new TreasureSystem();
        }

        public async UniTask InitGame(int level =1)
        {
            OnNodeClickedCB = null;
            OnTurnEndResolvedCB = null;
            afterImages.Clear();
            turnIndex = 0;
            resolvingClick = false;
            if (levelParent.childCount>0)
            {
                Destroy(levelParent.GetChild(0).gameObject);
            }
            currentLevel = level;

            int seed = SeedManager.I.UpdateStage(level);


            var rand = new System.Random(seed);
            
            int obstacleAmount = 5 + level/2;
            int treasureAmount = 3;

            var tileLevel = new GameObject();
            var levelSet = tileLevel.AddComponent<TileLevel>();
            tileLevel.transform.SetParent(levelParent);
            currentLevelSet = levelSet;
            currentLevelSet.transform.localScale = new Vector3(1,1,1);
            currentLevelSet.transform.localPosition = new Vector3(0, 0, 0);

            TerrainNode[] tileArray = new TerrainNode[initialColume*initialColume];

            for (int i = 0; i < initialColume; i++)
            {
                for (int j = 0; j < initialRow; j++)
                {
                    var newtile = GameObject.Instantiate(tilePrefab, currentLevelSet.transform);
                    newtile.transform.localPosition = new Vector3(-86.7f + j*25, 86.5f - i*25, 0);
                    tileArray[j + i * initialRow] = newtile;
                }
            }
            
            //todo : 보물을 생성한다. 일단은... 4개까지 나올 떄 최적화 된 방식으로다가....
            
            _treasureSystem.ClearAndInit();
            int hiddenSuccess = 0;
            bool[] quadInit=new bool[4] {false,false,false,false};

            if (currentTreasure.Count > 0)
            {
                for (; currentTreasure.Count > 0;)
                {
                    var current = currentTreasure.Pop();
                    treasurePool.Push(current);
                }
            }

            int trMax = 1;
            List<int> treasureCoord=new List<int>();
            while (hiddenSuccess < trMax)
            {
                int quadDiv = rand.Next(0, 4); // 시드 재현을 위해 스테이지 시드 사용 (DEV-16)
                if(quadInit[quadDiv]) continue;

                hiddenSuccess++;
                quadInit[quadDiv]=true;
                
                int xCoord = rand.Next(0, 10000) % ( (initialRow-3) /2) + (quadDiv%2==0? 0: (initialRow /2));
                int yCoord = rand.Next(0, 10000) % ( (initialColume-3) /2) + (quadDiv/2==0? 0: (initialColume /2));
                _treasureSystem.TryGenerateTreasure(HiddenTreasureWidth,HiddenTreasureHeight,1, xCoord,yCoord,this);
                // 숨겨진 보물(가로 2 x 세로 3) 영역은 장애물·보물 타일 배치에서 제외한다. (DEV-10)
                // 이 시점엔 currentLevelSet이 아직 초기화 전이라 row가 0이므로 initialRow를 사용한다.
                for (int j = 0; j < HiddenTreasureHeight; j++)
                {
                    for (int i = 0; i < HiddenTreasureWidth; i++)
                    {
                        treasureCoord.Add((j+yCoord)*initialRow + i + xCoord);
                    }
                }

                GameObject newTr;
                if (treasurePool.Count > 0)
                {
                    newTr = treasurePool.Pop();
                }
                else
                {
                    newTr = GameObject.Instantiate(treasurePrefab,treasureParent.transform);
                }
                currentTreasure.Push(newTr);
                newTr.transform.localPosition = new Vector3(-86.7f + (xCoord+0.5f)*25, 86.5f - (yCoord+1)*25, 0);
            }
            
            

            int[] obsTargets = new int[obstacleAmount];
            for (int i = 0; i < obsTargets.Length; i++)
            {
                obsTargets[i] = -1;
            }
            int[] treasureTargets = new int[treasureAmount];
            for (int i = 0; i < treasureTargets.Length; i++)
            {
                treasureTargets[i] = -1;
            }

            int obsSuccess = 0;
            while (obsSuccess < obstacleAmount)
            {
                int nextRand = rand.Next(0, 10000) % (initialRow * initialColume);
                if(obsTargets.Contains(nextRand) || treasureCoord.Contains(nextRand))
                    continue;

                obsTargets[obsSuccess++] = nextRand;
                tileArray[nextRand].RuntimePropertyInit(NodeType.Obstacle, (ObstacleType) (rand.Next(0,2)==0?2:4), TreasureType.None);
            }
            
            int treSuccess = 0;
            while (treSuccess < treasureAmount)
            {
                int nextRand = rand.Next(0, 10000) % (initialRow * initialColume);
                if(treasureTargets.Contains(nextRand) || obsTargets.Contains(nextRand) || treasureCoord.Contains(nextRand))
                    continue;

                treasureTargets[treSuccess++] = nextRand;
                tileArray[nextRand].RuntimePropertyInit(NodeType.Treasure, ObstacleType.None, (TreasureType)rand.Next(0,5));
            }
            
            currentLevelSet.InitFromRuntime(initialRow, initialColume, tileArray);
            
            /*AsyncOperationHandle initHandle =
                Addressables.LoadAssetAsync<GameObject>($"Level{currentLevel}");
            initHandle.Completed += op =>
            {
                var res = op.Result as GameObject;
                currentLevelSet = GameObject.Instantiate(res, levelParent).GetComponent<TileLevel>();
                currentLevelSet.transform.localPosition = new Vector3(4, 0, 0);
            };
            await initHandle;
            Addressables.Release(initHandle);*/
            
            normalTotal = 0;
            diggedNormalTile = 0;
            nodeConditions = new int[nodes.Length];
            mouseEffectedNode = new List<TerrainNode>();
            _eventSystem = new TurnEventSystem();
            _eventSystem.Init();
            
            for (int i = 0; i < nodes.Length; i++)
            {
                var cur = nodes[i];
                cur.InitNode(i%row,i/row, OnNodeClicked, this);
                cur.InitMouseOverHandler(OnNodeMouseOver, OnNodeMouseExit);
                int blockOp = 0;
                switch (cur.blockType)
                {
                    case NodeType.NONE:
                        blockOp = 0;
                        break;
                    case NodeType.Obstacle:
                        switch (cur.ObstacleType)
                        {
                            case ObstacleType.Type2:
                                blockOp = 2;
                                break;
                            case ObstacleType.Type3:
                                blockOp = 3;
                                break;
                            case ObstacleType.Type4:
                                blockOp = 4;
                                break;
                            case ObstacleType.Type5:
                                blockOp = 5;
                                break;
                            case ObstacleType.Type1:
                            default:
                                blockOp = 1;
                                break;
                        }
                        break;
                    case NodeType.Treasure:
                        switch (cur.TreasureType)
                        {
                            case TreasureType.Type2:
                                blockOp = 7;
                                break;
                            case TreasureType.Type3:
                                blockOp = 8;
                                break;
                            case TreasureType.Type4:
                                blockOp = 9;
                                break;
                            case TreasureType.Type5:
                                blockOp = 10;
                                break;
                            case TreasureType.Type1:
                            default:
                                blockOp = 6;
                                break;
                        }
                        break;
                }
                
                nodeConditions[i] = blockOp;
                if (cur.blockType == NodeType.NONE)
                    normalTotal++;
            }

            if (normalTotal <= 0)
                normalTotal = 1;
            
            SoundManager.I.PlayBgm(SoundDesc.InGame1Bgm);
            SoundManager.I.PlayEnv(SoundDesc.Env1);
            
            UpdateValidNodeCount();

            if (testDarkTileCount > 0)
                ApplyDarkToRandomTiles(testDarkTileCount);
        }

        #region 잔상 / 암흑

        /// <summary>
        /// 잔상 등록. 카드 사용 중에 생긴 잔상은 다음 턴 동안 남고, 턴 사이(스테이지 시작 등)에 생긴 잔상은 바로 다음 턴 동안 남는다.
        /// </summary>
        public void RegisterAfterImage(TerrainNode node)
        {
            afterImages.Add((node, resolvingClick ? turnIndex : turnIndex - 1));
        }

        /// <summary>
        /// 이전 턴에 생긴 잔상을 지운다. 매 턴(카드 사용)이 끝날 때 호출.
        /// </summary>
        private void ExpireAfterImages()
        {
            for (int i = afterImages.Count - 1; i >= 0; i--)
            {
                var (node, turn) = afterImages[i];
                if (turn >= turnIndex)
                    continue;
                // 그 사이 다른 타일로 재생성된 경우는 건드리지 않는다.
                if (node != null && node.IsAfterImage)
                    node.ClearAfterImage();
                afterImages.RemoveAt(i);
            }
        }

        /// <summary>
        /// 살아 있는 타일 중 무작위 count칸에 암흑을 건다. (생성 규칙이 정해지면 그 규칙에서 호출)
        /// </summary>
        public void ApplyDarkToRandomTiles(int count)
        {
            var candidates = new List<TerrainNode>();
            foreach (var node in nodes)
            {
                if (node != null && node.ValidNode() && !node.IsDark)
                    candidates.Add(node);
            }
            SeedManager.I.ShuffleMinor(candidates);
            for (int i = 0; i < count && i < candidates.Count; i++)
                candidates[i].SubstateSystem.SetState(NodeSubstate.Dark);
        }

        #endregion

        public void RegenRandomNormalTileAsObstacle()
        {
            // 후보를 먼저 모은 뒤 고른다. 후보가 없으면 효과를 생략한다. (DEV-08: 기존 while 루프는 후보가 없으면 무한루프)
            var candidates = new List<int>();
            for (int i = 0; i < nodeConditions.Length; i++)
            {
                if (nodeConditions[i] < 1)
                    candidates.Add(i);
            }
            if (candidates.Count == 0)
                return;

            var target = candidates[SeedManager.I.MinorRange(0, candidates.Count)];
            nodeConditions[target] = 1;
            nodes[target].RegenerateAsObstacle();
        }

        public void SwapNormalTiles()
        {
            var len = nodeConditions.Length;
            for (int i = 0; i < len; i++)
            {
                var current = nodeConditions[i];
                if(nodeConditions[i] >= 1)
                    continue;
                var target = SeedManager.I.MinorRange(0, len);
                var targetCondition = nodeConditions[target];
                if(targetCondition >=1 || targetCondition == current)
                    continue;

                nodeConditions[i] = targetCondition;
                nodeConditions[target] = current;
            }

            for (int i = 0; i < len; i++)
            {
                var current = nodeConditions[i];
                if (current < 1)
                {
                    nodes[i].EnableNode(current==0);
                }
            }
        }

        /// <summary>
        /// -1 : 꺼진 일반타일.
        /// 0 : 켜진 일반타일
        /// 1~5 : 장애물타일
        /// 6~10 : 보물타일
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <returns></returns>
        public int GetNodeCondition(int x, int y)
        {
            return nodeConditions[row*y +x];
        }

        public void SwapAllTiles()
        {
            var len = nodeConditions.Length;
            for (int i = 0; i < len; i++)
            {
                var current = nodeConditions[i];
                var target = SeedManager.I.MinorRange(0, len);
                var targetCondition = nodeConditions[target];
                if(targetCondition == current)
                    continue;

                nodeConditions[i] = targetCondition;
                nodeConditions[target] = current;
            }

            for (int i = 0; i < len; i++)
            {
                var current = nodeConditions[i];
                nodes[i].SwapNodeByData(current);
            }
        }

        public void TryAddExecutedNode(TerrainNode node)
        {
            var coord = node.Coord;
            var num =coord.Item1 + row * coord.Item2;
            nodeConditions[num] = -1;
            
            var hit = GameObject.Instantiate(hitPrefab, damageParent);
            hit.transform.position = node.transform.position;
            
            TileGameManager.I.GameLog.DestroyTile();
        }
        

        public void ShowAndGainScore(TileEmulatorOptionParam param, TerrainNode target)
        {
            // 점수 표(파괴 기본 + 카드 태그별 점수)로 계산한다. 태그 점수가 0이면 기존 식과 같은 값.
            var score = TileGameManager.I.ScoreEmulator.CalculateDestroyScore(param, TileGameManager.I.CurrentTool);
            DamageFontPart parameter=null;

            if (fontPool.Count > 0)
            {
                parameter = fontPool.Pop();
                if(parameter==null)
                    parameter = GameObject.Instantiate(fontPartPrefab, damageParent);
            }
            else
            {
                parameter = GameObject.Instantiate(fontPartPrefab, damageParent);
            }
            
            parameter.gameObject.SetActive(true);
            parameter.Show(score, target.transform, _ =>
            {
                _.gameObject.SetActive(false);
                fontPool.Push(_);
            }).Forget();
            
            TileGameManager.I.AddScore(score);
        }

        /// <summary>
        /// 고정 점수를 타일 위 데미지 폰트와 함께 얻는다. (예: 손전등으로 암흑을 밝혔을 때)
        /// </summary>
        public void ShowAndGainFlatScore(int score, TerrainNode target)
        {
            DamageFontPart parameter = fontPool.Count > 0 ? fontPool.Pop() : null;
            if (parameter == null)
                parameter = GameObject.Instantiate(fontPartPrefab, damageParent);

            parameter.gameObject.SetActive(true);
            parameter.Show(score, target.transform, _ =>
            {
                _.gameObject.SetActive(false);
                fontPool.Push(_);
            }).Forget();

            TileGameManager.I.AddScore(score);
        }

        private List<TerrainNode> mouseEffectedNode;

        private void OnNodeMouseOver(Tuple<int, int> coord)
        {
            if (mouseEffectedNode.Count != 0)
                mouseEffectedNode.ForEach(_ => _.MouseOverOnOff(false));
            
            mouseEffectedNode.Clear();
            var currentType = TileGameManager.I.CurrentTool;
            if (currentType == ToolType.None)
                return;

            var clicked = nodes[coord.Item1 + row * coord.Item2];
            if (!clicked.CanBeStrikePoint())
                return;

            // 잔상은 범위 계산에서 빠지므로, 타격 지점임을 보이도록 테두리만 켠다.
            if (clicked.IsAfterImage)
            {
                clicked.MouseOverOnOff(true, 0);
                mouseEffectedNode.Add(clicked);
            }

            //이것도 추후 타일처럼 디자인패턴화 시키자...

            var data = ExcelManager.I.GetToolData(currentType);
            int startCoordCol = coord.Item2 - data.CenterColumn;
            int startCoordRow = coord.Item1 - data.CenterRow;

            for (int i = 0; i < data.cellHeight; i++)
            {
                int currentH = i + startCoordCol;
                if(currentH<0 || currentH >= currentLevelSet.Column)
                    continue;
                for (int j = 0; j < data.cellWidth; j++)
                {
                    int currentW = j + startCoordRow;
                    if(currentW < 0 || currentW >= currentLevelSet.Row)
                        continue;
                    if(!data.interact[j+i*data.cellWidth])
                        continue;
                    var currentNode = nodes[currentW + row * currentH];
                    //여기서 활성화여부 체크
                    if(currentNode.ValidNode())
                    {
                        currentNode.MouseOverOnOff(true, data.ratio[j+i*data.cellWidth]);
                        mouseEffectedNode.Add(currentNode);
                    }
                }
            }
        }

        private void OnNodeMouseExit(Tuple<int, int> coord)
        {
            if (mouseEffectedNode.Count != 0)
                mouseEffectedNode.ForEach(_ => _.MouseOverOnOff(false));
            
            mouseEffectedNode.Clear();
        }

        public List<TerrainNode> GetTilesByRange(Tuple<int, int> coord, int range)
        {
            var center = nodes[coord.Item1 + row * coord.Item2];
            var ret = new List<TerrainNode>();
            int startCoordCol = coord.Item2 - range;
            int startCoordRow = coord.Item1 - range;
            for (int i = 0; i < range*2+1; i++)
            {
                int currentH = i + startCoordCol;
                if(currentH<0 || currentH >= currentLevelSet.Column)
                    continue;
                for (int j = 0; j < range*2+1; j++)
                {
                    int currentW = j + startCoordRow;
                    if(currentW < 0 || currentW >= currentLevelSet.Row)
                        continue;
                    
                    var currentNode = nodes[currentW + row * currentH];
                    //여기서 활성화여부 체크
                    ret.Add(currentNode);
                }
            }

            return ret;
        }

        public List<TerrainNode> GetNearTiles(Tuple<int, int> coord)
        {
            //0북 1서 2남 3동
            var ret = new List<TerrainNode>();
            for (int i = 0; i < 2; i++)
            {
                int currentH = coord.Item2 + (i == 0 ? -1 : 1);
                if(currentH<0 || currentH >= currentLevelSet.Column)
                    continue;
                var currentNode = nodes[coord.Item1 + row * currentH];
                ret.Add(currentNode);
            }
            for (int i = 0; i < 2; i++)
            {
                int currentW = coord.Item1 + (i == 0 ? -1 : 1);
                if(currentW<0 || currentW >= currentLevelSet.Row)
                    continue;
                var currentNode = nodes[currentW + row * coord.Item2];
                ret.Add(currentNode);
            }

            return ret;
        }
        
        
        private void OnNodeClicked(Tuple<int, int> coord)
        {
            //내가 다 헷갈릴 수 있으니... 일단 주석을 단다.
            var currentType = TileGameManager.I.CurrentTool;
            if (currentType == ToolType.None)
                return;

            //우선 여기서 연출을 실행시킨다. 이건... 서순이 바뀌어도 무방하다.
            shakeAnim?.Play();
            var clicked = nodes[coord.Item1 + row * coord.Item2];
            // 살아 있는 타일이나 잔상을 타격 지점으로 고를 수 있다. 잔상 칸 자체는 범위 계산에서 빠진다(ValidNode false).
            if (!clicked.CanBeStrikePoint())
                return;
            resolvingClick = true;
            bool struckAfterImage = clicked.IsAfterImage;

            var param = new CardExecuteParam(clicked, 0);
            var ex = DeckManager.I.CurrentCard.Executor;
            
            if(ex != null)
               ex.ForEach(_=>_.PreEffect(param));
            
            //이것도 추후 타일처럼 디자인패턴화 시키자...
            var beforeScore = TileGameManager.I.CurrentScore.Value;
            var tileClickPreEmulate = new TileClickedParam()
            {
                targetNode = clicked
            };
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TileClicked, tileClickPreEmulate);

            var data = ExcelManager.I.GetToolData(currentType);
            int startCoordCol = coord.Item2 - data.CenterColumn;
            int startCoordRow = coord.Item1 - data.CenterRow;

            float preEndParamOut = param.output;
            bool crackSubOn = false;
            int nodeSubstateCracked = 0;
            int nodeCracked = 0;
            List<TerrainNode> emulateFailed = new List<TerrainNode>();
            Dictionary<TerrainNode, TileEmulatorOptionParam> emulateCache =
                new Dictionary<TerrainNode, TileEmulatorOptionParam>();
            if (tileClickPreEmulate.executedNodes != null && tileClickPreEmulate.executedNodes.Count > 0)
            {
                nodeCracked += tileClickPreEmulate.executedNodes.Count;
            }
            
            for (int i = 0; i < data.cellHeight; i++)
            {
                int currentH = i + startCoordCol;
                if(currentH<0 || currentH >= currentLevelSet.Column)
                    continue;
                for (int j = 0; j < data.cellWidth; j++)
                {
                    int currentW = j + startCoordRow;
                    if(currentW < 0 || currentW >= currentLevelSet.Row)
                        continue;
                    
                    //float addedRate = PlayerManager.I.RuntimeStat.TileSuccessRateAdd;
                    
                    var currentNode = nodes[currentW + row * currentH];
                    

                    var calParam = new TileEmulatorOptionParam()
                    {
                        toolType = currentType,
                        clicked = clicked,
                        target = currentNode,
                        clickedCoord = clicked.Coord,
                        targetCoord = currentNode.Coord,
                    };
                        
                    PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolCalculateStart, calParam);
                    
                    //addedRate+= calParam.addRate;
                    
                    PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.DistanceDesire, calParam);
                    
                    //여기서 활성화여부 체크
                    if (currentNode.ValidNode())
                    {
                        if (data.GetInteractable(j, i))
                        {
                            if(ex != null)
                                ex.ForEach(_=>_.ExecuteWhenTileTryInteract(new CardExecuteParam(currentNode,0)));
                            if (currentNode.TryDigThisBlock(data, data.GetRatioValue(j, i) + (int)calParam.addToolRate /*+ (int)(addedRate*100.0f)*/))
                            {
                                if(!currentNode.ValidNode())
                                    nodeCracked++;
                                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TileDigged, calParam);
                                if(ex != null)
                                    ex.ForEach(_=>_.ExecuteWhenTileSuccess(new CardExecuteParam(currentNode,0)));
                                //ShowAndGainScore(calParam, currentNode);
                                emulateCache.Add(currentNode,calParam);
                                //0528 이거... 점수 계산 및 데미지폰트 표시 시점을 뒤로 미룬다.
                            }
                            else
                            {
                                emulateFailed.Add(currentNode);
                                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.DigFail, calParam);
                                var hitfail = GameObject.Instantiate(hitfailPrefab, damageParent);
                                hitfail.transform.position = currentNode.transform.position;
                            }
                            
                            var tileParam = new CardExecuteParam(currentNode, preEndParamOut);
                            bool current = currentNode.SubstateSystem.Is(NodeSubstate.Crack);
                            if(ex != null) ex.ForEach(_=>_.ExecuteTileEffect(tileParam));
                            preEndParamOut = param.output;
                            bool after = currentNode.SubstateSystem.Is(NodeSubstate.Crack);
                            if (!current && after)
                            {
                                nodeCracked++;
                                crackSubOn = true;
                            }
                        }
                    }

                    
                }
            }
            
            var afterScore = TileGameManager.I.CurrentScore.Value;
            var endParam = new AfterEmulateParam(clicked, emulateFailed,nodeCracked);
            
            if(ex != null) ex.ForEach(_=>_.PostEffect(endParam));
            
            float ret = param.output;
            
            if(nodeCracked > 0)
            {
                var endCrackParam = new OnEndCrackParam()
                {
                    digged = nodeCracked,
                };
                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.EndCrack, endCrackParam);

                foreach (var pair in emulateCache)
                {
                    pair.Value.addedScoreMulti += endCrackParam.addedScoreRate;
                    if(!pair.Key.ValidNode())
                       ShowAndGainScore(pair.Value, pair.Key);
                }
                SoundManager.I.PlaySfxRandom(new SoundDesc[2]
                {
                    SoundDesc.TileDestroy1Sfx, SoundDesc.TileDestroy2Sfx
                });
            }
            else if(crackSubOn)
                SoundManager.I.PlaySFX(SoundDesc.TileCrackSfx);
            else
            {
                SoundManager.I.PlaySFX(SoundDesc.TileFailSfx);
            }
            
            
            
            if (mouseEffectedNode.Count != 0)
                mouseEffectedNode.ForEach(_ => _.MouseOverOnOff(false));
            
            mouseEffectedNode.Clear();

            OnNodeClickedCB?.Invoke();

            // 잔상: 지난 턴에 생긴 것은 이번 턴이 끝나며 사라진다.
            if (struckAfterImage && afterImageConsumedOnStrike)
                clicked.ClearAfterImage();
            ExpireAfterImages();
            turnIndex++;
            resolvingClick = false;

            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TurnEnd);
            OnTurnEndResolvedCB?.Invoke();
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TurnStart);
            _eventSystem?.FireEvent(TurnEvent.TurnEnd);
            _eventSystem?.FireEvent(TurnEvent.TurnStart);
            
            UpdateValidNodeCount();
        }


        /// <summary>
        /// 조건을 만족하는 타일 중 하나를 무작위로 고른다. 후보가 없으면 null을 반환한다. (DEV-08)
        /// </summary>
        public TerrainNode GetRandomNode(Func<TerrainNode, bool> predicate = null)
        {
            if (predicate == null)
                return null;
            var candidates = new List<TerrainNode>();
            foreach (var node in nodes)
            {
                if (predicate(node))
                    candidates.Add(node);
            }
            if (candidates.Count == 0)
                return null;

            return candidates[SeedManager.I.MinorRange(0, candidates.Count)];
        }

        /// <summary>
        /// 아직 부술 수 있는 타일(일반·보물)이 남아 있는지. 퍼펙트 클리어 판정용.
        /// 장애물은 일반 타격으로 부술 수 없으므로 판정에서 제외한다.
        /// </summary>
        public bool HasRemainingBreakableTile()
        {
            if (currentLevelSet == null || nodes == null)
                return true;
            foreach (var node in nodes)
            {
                if (node != null && node.IsDiggable() && !node.isObstacle)
                    return true;
            }
            return false;
        }

        public void UpdateValidNodeCount()
        {
            int valid = 0;
            foreach (var node in nodes)
            {
                if (node.ValidNode())
                    valid++;
            }
            validNodeCount = valid;
        }

        public void HitFail(TerrainNode node)
        {
           var eff=  GameObject.Instantiate(hitfailPrefab, damageParent);
           eff.transform.position = node.transform.position;
        }


        /// <summary>
        /// 방향별 라인 타일 목록. 1: 가로, 2: 세로, 3: 가로+세로, 4: 우상-좌하 대각선, 5: 좌상-우하 대각선,
        /// 6: 양 대각선, 7: 양 대각선+가로+세로. 대상 타일을 포함하며 중복 없이 반환한다.
        /// (DEV-11) 기존 1차원 인덱스 계산은 열 경계를 검사하지 않아 대각선이 보드 끝에서 반대편 행으로 넘어갔다.
        /// </summary>
        public List<TerrainNode> GetAllNodesByDirection(int direction, TerrainNode target)
        {
            var ret = new List<TerrainNode>();
            var added = new HashSet<TerrainNode>();
            int x = target.Coord.Item1;
            int y = target.Coord.Item2;

            void AddRow()
            {
                for (int i = 0; i < initialRow; i++)
                    AddNode(ret, added, i, y);
            }

            void AddColumn()
            {
                for (int i = 0; i < initialColume; i++)
                    AddNode(ret, added, x, i);
            }

            void AddAntiDiagonal()  // 우상 ↔ 좌하
            {
                AddRay(ret, added, x, y, 1, -1);
                AddRay(ret, added, x, y, -1, 1);
            }

            void AddMainDiagonal()  // 좌상 ↔ 우하
            {
                AddRay(ret, added, x, y, -1, -1);
                AddRay(ret, added, x, y, 1, 1);
            }

            switch (direction)
            {
                case 1:
                    AddRow();
                    break;
                case 2:
                    AddColumn();
                    break;
                case 3:
                    AddRow();
                    AddColumn();
                    break;
                case 4:
                    AddAntiDiagonal();
                    break;
                case 5:
                    AddMainDiagonal();
                    break;
                case 6:
                    AddAntiDiagonal();
                    AddMainDiagonal();
                    break;
                case 7:
                    AddAntiDiagonal();
                    AddMainDiagonal();
                    AddRow();
                    AddColumn();
                    break;
            }
            return ret;
        }

        private bool IsInBoard(int x, int y) => x >= 0 && x < initialRow && y >= 0 && y < initialColume;

        private void AddNode(List<TerrainNode> ret, HashSet<TerrainNode> added, int x, int y)
        {
            if (!IsInBoard(x, y))
                return;
            var node = nodes[y * initialRow + x];
            if (added.Add(node))
                ret.Add(node);
        }

        /// <summary>
        /// (x, y)에서 시작해 (dx, dy)로 한 칸씩 이동하며 보드 경계까지 추가한다. 시작 칸 포함.
        /// </summary>
        private void AddRay(List<TerrainNode> ret, HashSet<TerrainNode> added, int x, int y, int dx, int dy)
        {
            while (IsInBoard(x, y))
            {
                AddNode(ret, added, x, y);
                x += dx;
                y += dy;
            }
        }
    }
}