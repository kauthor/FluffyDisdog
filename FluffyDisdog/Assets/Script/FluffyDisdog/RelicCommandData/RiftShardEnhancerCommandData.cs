using FluffyDisdog.Data.RelicData;
using Script.FluffyDisdog.Managers;
using Script.FluffyDisdog.TileClass;

namespace FluffyDisdog.RelicCommandData
{
    public class RiftShardEnhancerCommandData:RelicCommandData
    {
        public override RelicName relicType => RelicName.RiftShardEnhancer;

        protected override void OnExecuteCommand(TurnEventOptionParam param)
        {
            base.OnExecuteCommand(param);
            if (param is TileEmulatorOptionParam tile)
            {
                if (tile.target.SubstateSystem.Is(NodeSubstate.Crack))
                {
                    tile.addedScoreAbs += (int)rawData.Values[0];
                }
            }
        }

        public override void InitCommandData(RelicData data)
        {
            base.InitCommandData(data);
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.TileDigged, ExecuteCommand, this);
            // 점수 정보표 균열 행에 표시
            TileGameManager.I.ScoreEmulator?.AddTileFlatBonus(TileScoreType.Crack, (int)rawData.Values[0]);
        }
    }
}
