using FluffyDisdog.Data.RelicData;
using Script.FluffyDisdog.Managers;

namespace FluffyDisdog.RelicCommandData
{
    public class AfterimageEngravingCommandData:RelicCommandData
    {
        public override RelicName relicType => RelicName.AfterimageEngraving;

        public override void InitCommandData(RelicData data)
        {
            base.InitCommandData(data);
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.GameStart, ExecuteCommand, this);
        }

        protected override void OnExecuteCommand(TurnEventOptionParam param)
        {
            base.OnExecuteCommand(param);
            for (int i = 0; i < rawData.Values[0]; i++)
            {
                var rand = TileGameManager.I.TileSet.GetRandomNode(_ =>
                    _.CurrentState == NodeState.Raw && !_.isObstacle && !_.isTreasure);
                if (rand == null) // 후보가 없으면 효과 생략 (DEV-08)
                    break;
                // 일반 타일을 잔상으로 바꾼다 (기획: 스테이지 시작 시 일반 타일 7개를 잔상 타일로 변경)
                rand.BecomeAfterImage();
            }
        }
    }
}
