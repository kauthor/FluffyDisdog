using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FluffyDisdog;
using FluffyDisdog.CardOptionExecuter;
using FluffyDisdog.Data;
using FluffyDisdog.Data.RelicData;
using FluffyDisdog.Manager;
using FluffyDisdog.RelicCommandData;
using FluffyDisdog.UI;
using Sirenix.Utilities;
using UnityEngine;
using Random = System.Random;
using URandom = UnityEngine.Random;

namespace Script.FluffyDisdog.Managers
{
    public class CardInGame
    {
        private ToolType _toolType;
        public ToolType ToolType => _toolType;

        private int cardUsedCount = 0;
        public int CardUsedCount => cardUsedCount;
        
        private CardOptionExecuter[] executer;
        public CardOptionExecuter[] Executor => executer;
        private int deckId;
        public int DeckId => deckId;

        private ToolCardOpData[] rawOpData;
        private ToolExcelData excelData;
        public ToolExcelData ExcelData => excelData;

        public CardInGame(ToolType toolType, int deckId)
        {
            _toolType = toolType;
            var cardData = ExcelManager.I.GetToolCardOpData(this._toolType);
            excelData = ExcelManager.I.GetToolExcelData(this._toolType);
            if (cardData != null)
            {
                rawOpData = cardData;
                var list = new List<CardOptionExecuter>();
                for (int i = 0; i < cardData.Length; i++)
                {
                    if(cardData[i] != null)
                       list.Add( CardOptionExecuter.MakeCardAddOptionExecuter(cardData[i]));
                }
                executer = list.ToArray();
            }
            //executer.InitCommandData();
            this.deckId = deckId;
        }

        public void OnCardUsed()
        {
            //executer?.ExecuteCommand();
            
            cardUsedCount++;
            if (excelData != null)
            {
                // 태그는 비트 플래그이므로 비트별로 독립 판정한다. (예: 황금삽 = 도구 32 + 골드 64)
                var tag = excelData.ToolTag;
                bool removed = false;
                if (((int)tag & 128) != 0)
                {
                    PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolDestroyed);
                    DeckManager.I.RemoveCard(this);
                    removed = true;
                    Debug.Log("소모성 태그 카드 소진.");
                }

                if (!removed && ((int)tag & 32) != 0)
                {
                    var seed = SeedManager.I.GetMinor();
                    var rand = seed % 10000;

                    var tagdata = ExcelManager.I.GetTagData(6);
                    
                    var currentRatio = Mathf.Min(tagdata.values[1], cardUsedCount * tagdata.values[0]);

                    if (currentRatio >= rand)
                    {
                        PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolDestroyed);
                        DeckManager.I.RemoveCard(this);
                        Debug.Log($"카드 {cardUsedCount}회째 사용. 확률에 의해 파괴");
                    }
                    else
                        Debug.Log($"카드 {cardUsedCount}회째 사용.");
                }

                // 기획 결정(PLAN-04): 같은 사용에서 도구가 파괴되어도 골드는 지급한다.
                if (((int)tag & 64) != 0)
                {
                    var tagdata = ExcelManager.I.GetTagData(7);
                    // 스테이지 중 골드는 기록만 하고 클리어 정산 때 지급한다.
                    TileGameManager.I.GainStageGold(StageGoldSource.Card, (int)ToolType, tagdata.values[0]);
                    
                    Debug.Log("골드 획득 태그 발동.");
                }
            }
            //todo : 여기서 카드 사용 판정내자
        }
    }
    public class DeckManager:SceneRegardableSingleton<DeckManager>
    {
        private ToolType currentType;

        private List<CardInGame> hand;
        // 드로우로 핸드가 늘어날 수 있으므로 고정 배열이 아닌 리스트로 관리한다. (DEV-02)
        private List<bool> cardUseState;
        public List<CardInGame> Hand => hand;
        
        private List<CardInGame> graveyard;
        public List<CardInGame> Graveyard => graveyard;

        private List<CardInGame> trueDeck;
        private List<CardInGame> deckExceptHand;

        [SerializeField] private ToolType[] startDeck = new ToolType[]
        {
            (ToolType)12,(ToolType)12,(ToolType)13,(ToolType)1,(ToolType)2,(ToolType)1,(ToolType)1,(ToolType)1,
            (ToolType)13,(ToolType)13,(ToolType)2,(ToolType)12,(ToolType)0,(ToolType)0,(ToolType)0,(ToolType)0,
        };
#if UNITY_EDITOR
        [SerializeField] private bool debugMod = false;
        [SerializeField] private ToolType[] startHand = new[]
        {
            (ToolType)12,(ToolType)12,(ToolType)13,(ToolType)1,(ToolType)2,(ToolType)1,(ToolType)1,(ToolType)1
        };
#endif

        private Dictionary<ToolType, int> DeckList;

        private event Action<int> onCardUse;

        private event Action<int>onCardDraw;

        public void BindOnCardDraw(Action<int> cardCb)
        {
            onCardDraw -= cardCb;
            onCardDraw += cardCb;
        }

        private int handMax;

        private int usedId = 0;

        private CardInGame currentCard;
        public CardInGame CurrentCard => currentCard; 
        
        public void Init(int maxHandCard)
        {
            currentType = ToolType.None;
            hand = new List<CardInGame>();
            usedId = 0;
            if (trueDeck == null || trueDeck.Count <=0)
            {
                trueDeck = new List<CardInGame>();
                foreach (var item in startDeck)
                {
                    trueDeck.Add(new CardInGame(item,usedId++));
                }
#if UNITY_EDITOR
                if (debugMod)
                {
                    foreach (var item in startHand)
                    {
                        trueDeck.Insert(0, new CardInGame(item,usedId++));
                    }
                }
#endif
                
            }

            if (DeckList == null)
            {
                DeckList = new Dictionary<ToolType, int>();
                trueDeck.ForEach(_ =>
                {
                    if(DeckList.ContainsKey(_.ToolType))
                    {
                        DeckList[_.ToolType] = DeckList[_.ToolType] + 1;
                    }
                    else
                    {
                        DeckList.Add(_.ToolType,1);
                    }
                });
            }

            // 같은 시드면 같은 덱 순서가 나오도록 스테이지 시드로 섞는다. (DEV-16)
#if UNITY_EDITOR
            if (!debugMod)
#endif
            SeedManager.I.ShuffleMinor(trueDeck);

            //일단은 타일을 클릭하면 드로우 하게 하자
            TileGameManager.I.BindTileClickedHandler(OnDigged);
            stageEndPending = false;
            TileGameManager.I.BindTurnEndResolvedHandler(OnTurnEndResolved);
            onCardUse = null;
            handMax = maxHandCard + (TileGameManager.I.RelicSystem.RelicList.Contains(RelicName.ExpandedBackpack) ? 1:0);
            SetHand();
            graveyard = new List<CardInGame>();
        }

        /*public void PreEffect(CardExecuteParam param)
        {
            if(currentCard!=null)
                currentCard.Executor.PreEffect(param);
        }

        public void OnEffect(CardExecuteParam param)
        {
            if(currentCard!=null)
                currentCard.Executor.ExecuteTileEffect(param);
        }
        
        public void PostEffect(CardExecuteParam param)
        {
            if(currentCard!=null)
                currentCard.Executor.PostEffect(param);
        }*/

        /// <summary>
        /// 런 재시작용. 다음 Init에서 시작 덱으로 다시 구성된다.
        /// </summary>
        public void ResetRunDeck()
        {
            trueDeck = null;
            DeckList = null;
        }

        public void TryAddDeck(ToolType tool)
        {
            if (trueDeck != null)
            {
                var newCard = new CardInGame(tool, usedId++);
                trueDeck.Add(newCard);
                if (DeckList.ContainsKey(tool))
                {
                    DeckList[tool] = DeckList[tool] + 1;
                }
                else
                {
                    DeckList.Add(tool,1);
                }
            }
        }

        //public void StartGameAfterInit() => Draw();

        public void BindHandler(Action<int> cb)
        {
            onCardUse -= cb;
            onCardUse += cb;
        }
        
        private void SetHand()
        {
            hand = new List<CardInGame>();

            currentDigged = 0;
            currentSelected = 0;
            var l = Mathf.Min( handMax, trueDeck.Count); 
            deckExceptHand=new List<CardInGame>();
            //변경필요
#if UNITY_EDITOR
            if (debugMod)
            {
                for (int i = 0; i < startHand.Length; i++)
                {
                    PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.Draw, new DrawParam()
                    {
                        toolType = startHand[startHand.Length - 1 -i],
                    });
                    hand.Add(trueDeck[i]);
                }
                cardUseState = Enumerable.Repeat(false, hand.Count).ToList();
                foreach (var item in trueDeck)
                    deckExceptHand.Add(item);
            }
            else
            {
#endif
                for (int i = 0; i < trueDeck.Count; i++)
                {
                    if (i < l)
                    {
                        PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.Draw, new DrawParam()
                        {
                            toolType = trueDeck[i].ToolType
                        });
                        hand.Add(trueDeck[i]);
                    }
                    else
                    {
                        deckExceptHand.Add(trueDeck[i]);
                    }
                }

                cardUseState = Enumerable.Repeat(false, hand.Count).ToList();
#if UNITY_EDITOR
                
            }
#endif
        }

        private int currentSelected = 0;
        private int currentDigged = 0;
        public int CurrentRemainCard => hand.Count - currentDigged;
        public void SelectTool(int id)
        {
            currentSelected = id;
            currentType = hand[id].ToolType;
            currentCard = hand[id];
            TileGameManager.I.PrepareTool(hand[id].ToolType, hand[id].DeckId);
        }

        private void OnDigged()
        {
            var param = new ToolConsumeDesire()
            {
                 consumed = true
            };
            //currentCard.
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolConsumeDesire,param);
            if (param.consumed)
            {
                onCardUse?.Invoke(currentSelected);
                currentDigged++;
                PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolConsumed, new TurnEventOptionParam());
                cardUseState[currentSelected] = true;
                graveyard.Add(hand[currentSelected]);
                hand[currentSelected].OnCardUsed();
                TileGameManager.I.PrepareTool(ToolType.None,-1);
                currentType = ToolType.None;
            }
            
            if (currentDigged >= hand.Count)
            {
                currentType = ToolType.None;
                // 스테이지 종료 판정은 이번 턴의 TurnEnd 효과가 반영된 뒤 OnTurnEndResolved에서 한다. (DEV-14 / PLAN-08)
                stageEndPending = true;
                return;
            }
        }

        private bool stageEndPending = false;

        private void OnTurnEndResolved()
        {
            if (!stageEndPending)
                return;
            stageEndPending = false;

            var gameEnd = TileGameManager.I.EndStage();
            TileGameManager.I.GameOverProcess(gameEnd);
        }

        /*public ToolType GetRandomCardFromDeck()
        {
            var rand = new Random();
            return trueDeck[rand.Next() % trueDeck.Count];
        }*/

        public void RemoveCard(ToolType tool)
        {
            var target = trueDeck.First(_=>_.ToolType == tool);
            if(target != null)
               trueDeck.Remove(target);
            if (DeckList[tool] <= 1)
            {
                DeckList.Remove(tool);
            }
            else
               DeckList[tool] = DeckList[tool] - 1;
            Debug.Log(trueDeck.Count);
        }

        public void RemoveCard(CardInGame card)
        {
            if(trueDeck.Contains(card))
                trueDeck.Remove(card);
        }

        public CardInGame Draw(bool needCondition=false, Func<CardInGame, bool> drawCondition=null)
        {
            if (deckExceptHand.Count <= 0)
                return null;
            
            if (needCondition)
            {
                var newCard = deckExceptHand.FirstOrDefault(_=> drawCondition?.Invoke(_) == true);
                if (newCard != null && newCard.ToolType > ToolType.None)
                {
                    hand.Add(newCard);
                    cardUseState.Add(false);
                    deckExceptHand.Remove(newCard);
                    onCardDraw?.Invoke(hand.Count);
                    
                    return newCard;
                }

                return null;
            }
            else
            {
                var newCard = deckExceptHand[0];
                hand.Add(newCard);
                cardUseState.Add(false);
                deckExceptHand.Remove(newCard);
                onCardDraw?.Invoke(hand.Count);
                return newCard;
            }
        }

        public List<CardInGame> GetDeckList() => trueDeck;
        public List<CardInGame> GetDeckExceptHand() => deckExceptHand;
    }
}