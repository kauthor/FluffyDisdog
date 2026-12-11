using System;
using FluffyDisdog.RelicCommandData;
using Script.FluffyDisdog.Managers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FluffyDisdog.CardOptionExecuter
{
    public class RandomExecuter:CardOptionExecuter
    {
        protected override void OnPreEffect(CardExecuteParam param)
        {
            base.OnPreEffect(param);
            int amount = rawData.Values[0];
            if (amount > TileGameManager.I.TileSet.ValidNodeCount)
                amount = TileGameManager.I.TileSet.ValidNodeCount;

            //float addedRate = 0;
            var calParam = new TileEmulatorOptionParam()
            {
                toolType = ToolType.None,
                clicked = param.target,
                target = param.target,
                clickedCoord = param.target.Coord,
                targetCoord = param.target.Coord,
            };
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.ToolCalculateStart, calParam);
                    
            //addedRate+= calParam.addRate;
            for (int i = 0; i < amount; i++)
            {
                if (SeedManager.I.MinorRange(0, 10000) < rawData.Values[1])
                {
                    Debug.Log($"1번 옵션 성공. 성공률 {rawData.Values[1]}");
                    var tile = TileGameManager.I.TileSet.GetRandomNode(_=>_.ValidNode()&&!_.isObstacle);
                    if (tile == null) // 남은 타일이 없으면 효과 생략 (DEV-08)
                        break;
                    tile.TryDigBlockForce();
                    TileGameManager.I.TileSet.ShowAndGainScore(calParam, tile);
                }
                
            }
        }
    }
}