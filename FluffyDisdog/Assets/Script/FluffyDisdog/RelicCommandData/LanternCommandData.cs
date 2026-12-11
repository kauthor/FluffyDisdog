using Script.FluffyDisdog.TileClass;
using FluffyDisdog.Data.RelicData;
using Script.FluffyDisdog.Managers;

namespace FluffyDisdog.RelicCommandData
{
    public class LanternCommandData:RelicCommandData
    {
        // 손전등: 암흑 타일을 파괴하거나 밝힐 때 2.25배수의 점수 (Values[0] = 2.25)
        public override RelicName relicType => RelicName.Lantern;

        public override void InitCommandData(RelicData data)
        {
            base.InitCommandData(data);
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.TileDigged, ExecuteCommand, this);
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.TileLit, OnTileLit, this);
        }

        /// <summary>
        /// 밝혔을 때: 파괴 기본 점수 x 2.25 를 그 타일 위에 얻는다.
        /// </summary>
        private void OnTileLit(TurnEventOptionParam param)
        {
            if (param is TileEmulatorOptionParam t && t.target != null)
            {
                int score = (int)(TileScoreEmulator.DestroyBaseScore * rawData.Values[0]);
                TileGameManager.I.TileSet.ShowAndGainFlatScore(score, t.target);
            }
        }

        protected override void OnExecuteCommand(TurnEventOptionParam param)
        {
            base.OnExecuteCommand(param);
            if (param is TileEmulatorOptionParam t)
            {
                // 파괴했을 때: 그 타일 점수에 +2.25 배율. (기존 코드는 2.25를 점수로 더해 2점만 들어갔다)
                // TileDigged의 파라미터는 점수 계산에 그대로 쓰이므로 배율을 더하면 된다.
                if (t.target != null && t.target.SubstateSystem.Is(NodeSubstate.Dark))
                {
                    t.addedScoreMulti += rawData.Values[0];
                }
            }
        }
    }
}
