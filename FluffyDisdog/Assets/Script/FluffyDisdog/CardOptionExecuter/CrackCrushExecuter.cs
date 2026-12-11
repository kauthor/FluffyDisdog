using Script.FluffyDisdog.Managers;
using UnityEngine;

namespace FluffyDisdog.CardOptionExecuter
{
    public class CrackCrushExecuter:CardOptionExecuter
    {
        protected override void OnSuccess(CardExecuteParam param)
        {
            base.OnSuccess(param);
            var rate = SeedManager.I.MinorRange(0, 10000);
            if (rate >= rawData.Values[1])
                return;
            if (param.target.SubstateSystem.Is(NodeSubstate.Crack) )
            {
                Debug.Log($"6번 옵션 성공. 성공률 {rawData.Values[1]}");
                TileGameManager.I.GainStageGoldByCurrentCard(rawData.Values[0]);
            }
        }
    }
}