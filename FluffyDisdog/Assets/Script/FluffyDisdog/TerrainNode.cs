using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using FluffyDisdog.Data;
using FluffyDisdog.RelicCommandData;
using Script.FluffyDisdog.Managers;
using Script.FluffyDisdog.TileClass;
using Sirenix.OdinInspector;
using Sirenix.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;


namespace FluffyDisdog
{
    public enum NodeState
    {
        Raw=0,
        Digged=1,
        AfterImage=2
    }

    public enum NodeType
    {
        NONE=0,
        Obstacle=1,
        Treasure=2
    }

    public enum ObstacleType
    {
        None=-1,
        Type1=0,
        Type2=1,
        Type3=2,
        Type4=3,
        Type5=4
    }
    
    public enum TreasureType
    {
        None=-1,
        Type1=0,
        Type2=1,
        Type3=2,
        Type4=3,
        Type5=4
    }

    public abstract class NodeExecuter
    {
        public abstract void Execute();

        protected TileSet parentTileSet;
        protected TerrainNode node;
        private void SetData(TileSet set, TerrainNode n)
        {
            parentTileSet = set;
            node = n;
        }

        public static NodeExecuter MakeExecuter(TerrainNode node, TileSet tileSet)
        {
            NodeExecuter ret;
            switch (node.blockType)
            {
                case NodeType.Obstacle:
                    switch (node.ObstacleType)
                    {
                        case ObstacleType.Type2:
                            ret = new ObstacleType2();
                            break;
                        case ObstacleType.Type3:
                            ret = new ObstacleType3();
                            break;
                        case ObstacleType.Type4:
                            ret = new ObstacleType4();
                            break;
                        case ObstacleType.Type5:
                            ret = new ObstacleType5();
                            break;
                        case ObstacleType.Type1:
                        default:
                            ret = new ObstacleType1();
                            break;
                    }
                    break;
                case NodeType.Treasure:
                    switch (node.TreasureType)
                    {
                        case TreasureType.Type2:
                            ret = new TreasureType2();
                            break;
                        case TreasureType.Type3:
                            ret = new TreasureType3();
                            break;
                        case TreasureType.Type4:
                            ret = new TreasureType4();
                            break;
                        case TreasureType.Type5:
                            ret = new TreasureType5();
                            break;
                        case TreasureType.Type1:
                        default:
                            ret = new TreasureType1();
                            break;
                    }

                    break;
                case NodeType.NONE:
                default:
                    ret = new NormalTile();
                    break;
            }

            ret?.SetData(tileSet, node);
            return ret;
        }
    }

    [Flags]
    public enum NodeSubstate:uint
    {
        NONE=0,
        Infest=1<<0,
        Crack=1<<1,
        Dark=1<<2,
    }
    public class NodeSubstateSystem
    {
        private NodeSubstate currentState;
        private event Action<NodeSubstate> OnNodeStateChanged;

        private Dictionary<NodeSubstate, NodeSubstateCommand> _commands;
        private TerrainNode Owner;
        public bool Is(NodeSubstate ns)
        {
            return (currentState & ns) > 0;
        }

        public void Init(TerrainNode owner)
        {
            Owner = owner;
            currentState = NodeSubstate.NONE;
            OnNodeStateChanged = null;
            _commands = new Dictionary<NodeSubstate, NodeSubstateCommand>();
        }

        public void SetCB(Action<NodeSubstate> cb)
        {
            OnNodeStateChanged -= cb;
            OnNodeStateChanged += cb;
        }

        public void SetState(NodeSubstate ns)
        {
            // 균열·전염은 방해·보물 타일에 붙지 않는다. 암흑은 타일 정체를 가리는 상태라 모든 타일에 붙는다.
            if ((Owner.isObstacle || Owner.isTreasure) && ns != NodeSubstate.Dark)
                return;
            currentState |= ns;
            if (!_commands.ContainsKey(ns))
            {
                _commands.Add(ns, NodeSubstateCommand.MakeSubstateCommand(ns, Owner));
            }
            OnNodeStateChanged?.Invoke(ns);
        }

        public void RemoveState(NodeSubstate ns)
        {
            // XOR(^=)은 없는 상태를 오히려 켜므로, 해당 비트만 끈다. (DEV-13)
            if (!Is(ns))
                return;
            currentState &= ~ns;
            if (_commands.ContainsKey(ns))
            {
                _commands[ns].Finish();
                _commands.Remove(ns);
            }
            // 콜백은 SetState와 같이 '표시할 단일 상태'를 받는다. 남은 상태 중 가장 상위 비트(없으면 NONE)를 전달한다.
            OnNodeStateChanged?.Invoke(GetDisplayState());
        }

        private NodeSubstate GetDisplayState()
        {
            for (int bit = 31; bit >= 0; bit--)
            {
                var flag = (NodeSubstate)(1u << bit);
                if ((currentState & flag) != 0)
                    return flag;
            }
            return NodeSubstate.NONE;
        }

        public void RemoveAllState()
        {
            currentState = NodeSubstate.NONE;
        }
    }

    public struct DefaultNodeSetting
    {
        public TreasureType trType;
        public ObstacleType obType;
        public NodeType ndType;
    }

    public class TerrainNode:MonoBehaviour,IEventAffectable,IPointerEnterHandler,IPointerExitHandler
    {
        private DefaultNodeSetting _defaultNodeSetting;
        public bool isObstacle => blockType == NodeType.Obstacle;
        private Tuple<int, int> coord;
        public Tuple<int, int> Coord => coord;
        private Action<Tuple<int, int>> onClicked;
        private Action<Tuple<int, int>> OnMouseEnterCb;
        private Action<Tuple<int, int>> OnMouseExitCb;
        [SerializeField]private Image _renderer;

        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite[] treasurePool;
        [SerializeField] private Sprite[] obstaclePool;
        [SerializeField] private Sprite afterImageSprite;
        [Tooltip("타일 뒤에 까는 가리개 (상하좌우 1px 크게). 타일 틈새로 숨겨진 보물이 보이지 않게 한다. 잔상일 때는 끈다")]
        [SerializeField] private GameObject gapCover;
        [Tooltip("잔상 색. afterImageSprite가 없으면 일반 타일 그림에 이 색을 입힌다 (파란 홀로그램 느낌)")]
        [SerializeField] private Color afterImageColor = new Color(0.55f, 0.8f, 1f, 0.55f);
        [Tooltip("암흑 전용 그림(substatesKey에 Dark)이 없을 때 타일에 입히는 색")]
        [SerializeField] private Color darkFallbackColor = new Color(0.18f, 0.18f, 0.22f, 1f);
        [SerializeField] private Transform mouseOverEffect;
        [SerializeField] private TextMeshProUGUI txtRate;
        [SerializeField] private TextMeshProUGUI[] txtRateOutlines;

        [SerializeField] private NodeSubstate[] substatesKey;
        [SerializeField] private Sprite[] substatesValueSprite;
        [SerializeField] private GameObject runeArea;

        [SerializeField] private Sprite[] sprRune;
        [SerializeField] private Sprite[] sprTile;

        [SerializeField] private Image spriteRune;

        [SerializeField] private Button mouseOverArea;
        
        private Dictionary<NodeSubstate, Sprite> substates;

        private NodeState currentState;
        
        public NodeState CurrentState => currentState;
        

        [FoldoutGroup("Block Property")] [SerializeField]
        public NodeType blockType;

        [FoldoutGroup("Block Property")]
        [ShowIf(nameof(isTreasure))]
        [SerializeField] private TreasureType treasureType= TreasureType.None;

        public TreasureType TreasureType => treasureType;
        
        [FoldoutGroup("Block Property")]
        [ShowIf(nameof(isObstacle))]
        [SerializeField] private ObstacleType obstacleType=ObstacleType.None;

        public ObstacleType ObstacleType => obstacleType;

        public bool isTreasure => blockType == NodeType.Treasure;

        private TileSet parent;
        private NodeExecuter Executer;
        private NodeSubstateSystem _substateSystem;
        public NodeSubstateSystem SubstateSystem => _substateSystem;

        private void Awake()
        {
            _defaultNodeSetting = new DefaultNodeSetting()
            {
                ndType = blockType,
                trType = treasureType,
                obType = obstacleType
            };
            
            substates = new Dictionary<NodeSubstate, Sprite>();
            for (int i = 0; i < substatesKey.Length; i++)
            {
                substates.Add(substatesKey[i], substatesValueSprite[i]);
            }
            
            spriteRune.sprite = sprRune[Random.Range(0, sprRune.Length)];
            normalSprite = sprTile[Random.Range(0, sprTile.Length)];
            mouseOverArea.onClick.RemoveAllListeners();
            mouseOverArea.onClick.AddListener(OnClick);
        }

        public void InitNode(int row, int col, Action<Tuple<int, int>> cb, TileSet par)
        {
            /*blockType = _defaultNodeSetting.ndType;
            treasureType = _defaultNodeSetting.trType;
            obstacleType = _defaultNodeSetting.obType;*/
            mouseOverEffect.gameObject.SetActive(false);
            
            
            coord = new Tuple<int, int>(row, col);
            parent = par;
            onClicked = cb;
            currentState = NodeState.Raw;
            UpdateSprite();
            
            Executer = NodeExecuter.MakeExecuter(this, parent);
            _substateSystem = new NodeSubstateSystem();
            _substateSystem.Init(this);
            _substateSystem.SetCB(SetTileColorByState);
        }

        public void InitMouseOverHandler(Action<Tuple<int, int>> mouseOver, Action<Tuple<int, int>> mouseExit)
        {
            OnMouseEnterCb = mouseOver;
            OnMouseExitCb = mouseExit;
        }

        [Button]
        private void UpdateSprite()
        {
            _renderer.color = Color.white;
            if (gapCover != null)
                gapCover.SetActive(true);
            switch (blockType)
            {
                case NodeType.NONE:
                    _renderer.sprite = normalSprite;
                    runeArea.gameObject.SetActive(true);
                    break;
                case NodeType.Treasure:
                    _renderer.sprite = treasurePool[(int) treasureType];
                    runeArea.gameObject.SetActive(false);
                    break;
                case NodeType.Obstacle:
                    _renderer.sprite = obstaclePool[(int) obstacleType];
                    runeArea.gameObject.SetActive(false);
                    break;
            }
        }

        //private void OnMouseDown()
        private void OnClick()
        {
            if (!TileGameManager.I.IsGameRunning)
                return;
            
            onClicked?.Invoke(coord);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!TileGameManager.I.IsGameRunning)
                return;
            OnMouseEnterCb?.Invoke(coord);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!TileGameManager.I.IsGameRunning)
                return;
            OnMouseExitCb?.Invoke(coord);
        }

        public bool TryDigThisBlock(ToolData data ,int rate = 100)
        {
            if ((int)currentState >= (int)NodeState.Digged)
                return false;
            TileGameManager.I.GameLog.AttackTile();
            if (rate >= 100 || ( _substateSystem.Is(NodeSubstate.Crack)))
                return ExecuteAndCheckDestroyed();

            // Range(0,100)은 0~99이므로 '<'여야 표시 확률과 실제 확률이 같다. (DEV-12)
            int rand = SeedManager.I.MinorRange(0, 100);
            
            if (rand < rate && rate > 0)
                return ExecuteAndCheckDestroyed();

            return false;
        }

        /// <summary>
        /// 타일 효과를 실행하고, 실제로 파괴되었는지를 반환한다.
        /// 장애물처럼 타격해도 파괴되지 않는 타일은 false를 반환해 '타일 파괴 시' 이벤트가 발동하지 않는다. (DEV-07 / PLAN-07)
        /// </summary>
        private bool ExecuteAndCheckDestroyed()
        {
            Executer?.Execute();
            bool destroyed = !IsDiggable();
            LeaveAfterImageIfDestroyed();
            return destroyed;
        }

        /// <summary>
        /// 타일이 부서진 자리에 잔상을 남긴다. (기획: 02_타일 - 잔상)
        /// </summary>
        private void LeaveAfterImageIfDestroyed()
        {
            if (currentState == NodeState.Digged)
                BecomeAfterImage();
        }

        public bool TryDigBlockForce()
        {
            if ((int)currentState >= (int)NodeState.Digged)
                return false;
            
            //if (_substateSystem.Is(NodeSubstate.Crack))
            {
                // 실제로 파괴된 경우에만 '타일 파괴 시' 이벤트를 발동한다. (DEV-07 / PLAN-07)
                if (!ExecuteAndCheckDestroyed())
                    return false;
                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TileDigged, new TileEmulatorOptionParam()
                {
                    toolType = ToolType.None,
                    clicked = this,
                    target = this,
                    clickedCoord = this.Coord,
                    targetCoord = this.Coord,
                });
                
                return true;
            }


            /*int rand = Random.Range(0, 100);
            if (rand <= rate && rate > 0)
            {
                Executer?.Execute();
                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TileDigged, null);
            }
            else
            {
                switch (data.option)
                {
                    case ToolAdditionalOption.ChangeCrackWhenFail:
                        _substateSystem.SetState(NodeSubstate.Crack);
                        break;
                    case ToolAdditionalOption.ChangeFlagueWhenFail:
                        _substateSystem.SetState(NodeSubstate.Infest);
                        break;
                }
            }*/
        }

        public void ExecuteNodeForce()
        {
            if ((int)currentState >= (int)NodeState.Digged)
                return;
            Executer?.Execute();
            LeaveAfterImageIfDestroyed();
        }

        #region 잔상

        public bool IsAfterImage => currentState == NodeState.AfterImage;

        /// <summary>
        /// 잔상으로 바꾼다. 타격 지점으로 고를 수 있고, 점수는 0이며, 다음 턴에 사라진다(TileSet이 관리).
        /// </summary>
        public void BecomeAfterImage()
        {
            if (currentState == NodeState.AfterImage)
                return;
            currentState = NodeState.AfterImage;
            gameObject.SetActive(true);
            // 잔상은 반투명이라 가리개가 보물을 가리지 않도록 끈다.
            if (gapCover != null)
                gapCover.SetActive(false);
            runeArea.gameObject.SetActive(false);
            _renderer.sprite = afterImageSprite != null ? afterImageSprite : normalSprite;
            _renderer.color = afterImageColor;
            mouseOverArea.interactable = true;
            parent?.RegisterAfterImage(this);
        }

        /// <summary>
        /// 잔상을 지운다 (빈 칸이 된다). 잔상이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void ClearAfterImage()
        {
            if (currentState != NodeState.AfterImage)
                return;
            EnableNode(false);
        }

        #endregion
        

        public void EnableNode(bool alive)
        {
            if (alive)
            {
                currentState = NodeState.Raw;
                runeArea.gameObject.SetActive(true);
                this.gameObject.SetActive(true);
                UpdateSprite();
                mouseOverArea.interactable = true;
            }
            else
            {
                currentState = NodeState.Digged;
                runeArea.gameObject.SetActive(false);
                _renderer.color = Color.white;
                this.gameObject.SetActive(false);
                mouseOverArea.interactable = false;
            }
        }

        public bool IsDiggable()
        {
            return (int)currentState < (int)NodeState.Digged;
        }

        public void SwapNodeByData(int newType)
        {
            switch (newType)
            {
                case -1:
                    RegenerateAsNormalTile();
                    break;
                case 0:
                    RegenerateAsNormalTile(true);
                    break;
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                    RegenerateAsObstacle((ObstacleType)(newType-1));
                    break;
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                    RegenerateAsTreasure((TreasureType)(newType-6));
                    break;
            }
        }

        public void RegenerateAsNormalTile(bool enable=false)
        {
            blockType = NodeType.NONE;
            EnableNode(enable);
            Executer = NodeExecuter.MakeExecuter(this, parent);
        }
        public void RegenerateAsObstacle(ObstacleType type = ObstacleType.Type1)
        {
            blockType = NodeType.Obstacle;
            obstacleType = type;
            EnableNode(true);
            Executer = NodeExecuter.MakeExecuter(this, parent);
        }
        public void RegenerateAsTreasure(TreasureType type = TreasureType.Type1)
        {
            blockType = NodeType.Treasure;
            treasureType = type;
            EnableNode(true);
            Executer = NodeExecuter.MakeExecuter(this, parent);
        }

        public void RuntimePropertyInit(NodeType type, ObstacleType obsType, TreasureType trType)
        {
            blockType = type;
            treasureType = trType;
            obstacleType = obsType;
            //EnableNode(true);
        }

        public void SetTileColorByState(NodeSubstate state)
        {
            RefreshSubstateVisual();
        }

        /// <summary>
        /// 붙어 있는 상태들로 타일 모습을 다시 그린다. 우선순위: 암흑 > 균열 > 전염.
        /// 상태가 하나도 없으면 원래 모습으로 돌아간다.
        /// </summary>
        private void RefreshSubstateVisual()
        {
            if (currentState != NodeState.Raw || _substateSystem == null)
                return;

            UpdateSprite();

            if (_substateSystem.Is(NodeSubstate.Dark))
            {
                // 암흑: 타일 종류·룬을 볼 수 없다.
                runeArea.gameObject.SetActive(false);
                if (substates.TryGetValue(NodeSubstate.Dark, out var darkSprite) && darkSprite != null)
                    _renderer.sprite = darkSprite;
                else
                    _renderer.color = darkFallbackColor;
                return;
            }

            if (_substateSystem.Is(NodeSubstate.Crack))
            {
                if (substates.TryGetValue(NodeSubstate.Crack, out var crackSprite))
                    _renderer.sprite = crackSprite;
                runeArea.gameObject.SetActive(false);
                return;
            }

            if (_substateSystem.Is(NodeSubstate.Infest) && substates.TryGetValue(NodeSubstate.Infest, out var infestSprite))
                _renderer.sprite = infestSprite;
        }

        public bool IsDark => _substateSystem != null && _substateSystem.Is(NodeSubstate.Dark);

        /// <summary>
        /// 아직 부서지지 않은 타일인지. 잔상은 이미 부서진 자리라 false.
        /// </summary>
        public bool ValidNode() => currentState == NodeState.Raw;

        /// <summary>
        /// 타격 지점으로 고를 수 있는지. 살아 있는 타일과 잔상.
        /// </summary>
        public bool CanBeStrikePoint() => currentState == NodeState.Raw || currentState == NodeState.AfterImage;
        

        
        
        public void MouseOverOnOff(bool on, int rate=0)
        {
            if(mouseOverEffect!=null)
                mouseOverEffect.gameObject.SetActive(on);

            // 암흑 타일은 파괴 확률을 볼 수 없다.
            string txt = IsDark ? "?" : rate + "%";
            if (rate > 0)
            {
                txtRate.SetText(txt);
                txtRate.gameObject.SetActive(true);
                txtRateOutlines.ForEach(_ =>
                {
                    _.gameObject.SetActive(true);
                    _.SetText(txt);
                });
            }
            else if(on)
            {
                txtRate.gameObject.SetActive(false);
                txtRateOutlines.ForEach(_ => _.gameObject.SetActive(false));
            }
        }

        
    }
}