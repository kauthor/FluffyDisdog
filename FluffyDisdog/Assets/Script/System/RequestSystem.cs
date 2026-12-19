using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluffyDisdog.Data;
using FluffyDisdog.Data.RelicData;
using FluffyDisdog.UI;
using Script.FluffyDisdog.Managers;
using UnityEngine;

namespace FluffyDisdog
{
    public enum RequestRewardType
    {
        NONE=0,
        Gold=1,
        Card,
        Relic,
        Pack,
        Weight,
        Gacha,
        RemoveOrUpgrade
    }
    public class RequestReward
    {
        public RequestRewardType Type;
        public int value;
        public int count;
    }
    public class RequestSystem
    {
        private int reqStartLevel;
        private int reqEndLevel;
        private bool isReqRunning;
        private int reqRewardLevelAdd;
        private int reqDegree;

        public int ReqStartLevel => reqStartLevel;
        public int ReqEndLevel => reqEndLevel;
        public bool IsReqRunning => isReqRunning;
        public int ReqRewardLevelAdd => reqRewardLevelAdd;
        public int ReqDegree => reqDegree;
        
        public int DayFlow => TileGameManager.I.currentLevel - reqStartLevel;

        private int defaultSuccessRate=40;
        public int DefaultSuccessRate => defaultSuccessRate;
        
        public void Init()
        {
            reqStartLevel = 0;
            reqEndLevel = 0;
            isReqRunning = false;
            reqDegree = 0;
            reqRewardLevelAdd = 0;
        }

        public void StartRequest(int level, int degree)
        {
            reqStartLevel = level;
            isReqRunning = true;
            reqDegree = Mathf.Max(degree,1);
            reqRewardLevelAdd = 0;
        }
        

        public bool IsRequestReceivable()
        {
            return isReqRunning;
        }
        
        /// <summary>
        /// 이번 의뢰의 최대 투자 횟수 (11.RequestData Max_Invest). 데이터가 없으면 3. (E-2)
        /// </summary>
        public int MaxInvest => ExcelManager.I.GetRequestData(reqDegree)?.maxInvest ?? 3;

        public bool CanInvest => reqRewardLevelAdd < MaxInvest;

        public void RewardLevelAdd()
        {
            if (CanInvest)
                reqRewardLevelAdd++;
        }

        public bool RequestEnd(out int reward)
        {
            isReqRunning = false;
            int add = 0;
            reward = 0;
            if (PlayerManager.I.TurnEventSystem.HasRelicCommand(RelicName.TradersCompanion))
            {
                var data = PlayerManager.I.TurnEventSystem.GetRelicCommand(RelicName.TradersCompanion).RawData;
                add = (int)data.Values[0];
            }

            var reqData = ExcelManager.I.GetRequestData(reqDegree);
            var box = ExcelManager.I.GetRequestData(reqDegree).successBoxId;
            var failBox = ExcelManager.I.GetRequestData(reqDegree).failBoxId;
            if (failBox == 0)
                failBox = box;  //데이터 없을 때를 위한 예외처리
            var superBox = ExcelManager.I.GetRequestData(reqDegree).jackpotBoxId; //잭팟이... 없다?
            
            
            var successRate = reqData.successRate + reqData.successRateInvest * reqRewardLevelAdd + 
                              reqData.successRatePerVisit * DayFlow;
            
            var jackpotRate = reqData.jackpotRate +
                              reqData.jackpotRateInvest * DayFlow;


            int gacha = SeedManager.I.StoreRange(0, 10000);
            bool success = gacha < successRate+jackpotRate;
            bool jackPot = gacha < jackpotRate;

            var boxItemData = success == false
                ? ExcelManager.I.GetBoxItemData(failBox)
                : (jackPot ? ExcelManager.I.GetBoxItemData(superBox) : ExcelManager.I.GetBoxItemData(box));
            
            var boxData = success == false
                ? ExcelManager.I.GetBoxData(failBox)
                : (jackPot ? ExcelManager.I.GetBoxData(superBox) : ExcelManager.I.GetBoxData(box));

            bool opengacha = false;
            
            /*foreach (var item in boxItemData)
            {
                switch (item.rewardType)
                {
                    case 1:
                        reward += item.rewardValue;
                        break;
                    case 6:
                        if (!opengacha)
                        {
                            opengacha = true;
                            
                            
                            UICardPackResultPopup.OpenPopup(item.rewardValue,0);
                        }

                        break;
                }
            }*/

            int boxPickValue = boxData.pickCount;
            
            ExecuteReward(boxItemData, boxPickValue);

            reqRewardLevelAdd = 0;
            reqDegree = 0;
            reqStartLevel = 0;
            
            return false;
        }


        private void ExecuteReward(BoxItemData[] data, int count)
        {
            var dataList = new List<RequestReward>();
            if (count == 0)
            {
                // pickCount 0 = 박스 아이템 전부 지급
                foreach (var item in data)
                {
                    if (TryMakeReward(item, out var reward))
                        dataList.Add(reward);
                }
            }
            else
            {
                // pickCount개를 무작위로 골라 지급 (시드 재현을 위해 store 스트림으로 섞는다. DEV-16)
                var shuffled = data.ToList();
                for (int i = shuffled.Count - 1; i > 0; i--)
                {
                    int j = SeedManager.I.StoreRange(0, i + 1);
                    (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
                }

                int temp = 0;
                foreach (var item in shuffled)
                {
                    if (TryMakeReward(item, out var reward))
                        dataList.Add(reward);
                    temp++;
                    if(temp >= count)
                        break;
                }
            }
            
            //todo::DataList 로 신규  UI구성
            UiRequestResultPopup.OpenPopup(dataList);
        }

        private const int GachaRewardTypeRelic = 3;

        /// <summary>
        /// 확률표 보상이 유물 확률표면, 여기서 유물을 하나 뽑아 유물 보상으로 바꾼다.
        /// 카드팩 화면은 카드만 다루므로 유물 확률표를 그쪽으로 넘기면 예외가 난다. (A-2: VVIP 유물 보상)
        /// </summary>
        private static void ResolveRelicGacha(RequestReward reward)
        {
            if (reward.Type != RequestRewardType.Gacha)
                return;
            if (ExcelManager.I.PeekGachaRewardType(reward.value) != GachaRewardTypeRelic)
                return;

            var row = ExcelManager.I.ExecuteGacha(reward.value);
            if (row == null)
                return;
            var relic = row.rewardValue.StringToRelicName();
            reward.Type = RequestRewardType.Relic;
            reward.value = (int)relic;
        }

        /// <summary>
        /// 박스 아이템 1개를 보상 1개로 변환한다. 두 분기(count == 0 / count > 0)의 중복 코드를 합쳤다. (DEV-06)
        /// </summary>
        private bool TryMakeReward(BoxItemData item, out RequestReward reward)
        {
            reward = new RequestReward();
            if (item.rewardType != 5)
            {
                reward.Type = (RequestRewardType)item.rewardType;
                reward.value = item.rewardValue;
                reward.count = item.rewardCount;
                ResolveRelicGacha(reward);
                return true;
            }

            // Reward_Type 5: 의뢰 가중치 그룹. 덱에 든 카드 기준 가중치로 가챠 1개를 고른다.
            var pool = ExcelManager.I.GetRequestWeightData(item.rewardValue);
            var gachaIds = new List<int>();
            var gachaRates = new Dictionary<int, int>();
            int max = 0;
            foreach (var card in DeckManager.I.GetDeckList())
            {
                if (pool.TryGetValue(card.ToolType.ToString(), out var value))
                {
                    if (gachaRates.ContainsKey(value.gachaId))
                        gachaRates[value.gachaId] += value.rate;
                    else
                    {
                        gachaIds.Add(value.gachaId);
                        gachaRates.Add(value.gachaId, value.rate);
                    }
                    max += value.rate;
                }
            }

            if (max <= 0)
            {
                Debug.LogWarning($"[RequestSystem] 가중치 그룹 {item.rewardValue}: 덱에 해당 카드가 없어 보상을 지급하지 않습니다.");
                return false;
            }

            var rand = SeedManager.I.StoreRange(0, max);
            foreach (var gachaId in gachaIds)
            {
                rand -= gachaRates[gachaId];
                if (rand < 0)
                {
                    // 기존에는 당첨 후 break가 없어 이후 항목이 모두 추가되고, 같은 객체를 여러 번 Add했다.
                    reward.Type = RequestRewardType.Gacha;
                    reward.value = gachaId;
                    ResolveRelicGacha(reward);
                    return true;
                }
            }
            return false;
        }
    }
}