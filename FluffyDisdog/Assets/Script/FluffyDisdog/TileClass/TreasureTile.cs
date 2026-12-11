using FluffyDisdog;
using FluffyDisdog.RelicCommandData;
using Script.FluffyDisdog.Managers;

namespace Script.FluffyDisdog.TileClass
{
    public class TreasureType1:NodeExecuter
    {
        public override void Execute()
        {
            parentTileSet.TryAddExecutedNode(node);
            TileGameManager.I.MultiplyScore(1.5f);
            node.EnableNode(false);
        }
    }
    public class TreasureType2:NodeExecuter, IEventAffectable
    {
        public override void Execute()
        {
            parentTileSet.TryAddExecutedNode(node);
            // 보물을 깬 카드가 아니라 '다음 카드'를 보호하도록, 다음 턴 시작 시점에 소모 판정 이벤트를 건다. (DEV-03)
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.TurnStart, ArmToolSafe, this);
            node.EnableNode(false);
        }

        private void ArmToolSafe(TurnEventOptionParam param)
        {
            PlayerManager.I.TurnEventSystem.RemoveEvent(TurnEvent.TurnStart, ArmToolSafe, this);
            // ToolConsumed는 빈 파라미터로 발동되므로, 소모 여부를 바꿀 수 있는 ToolConsumeDesire를 구독한다.
            PlayerManager.I.TurnEventSystem.AddEvent(TurnEvent.ToolConsumeDesire, ToolSafe, this);
        }

        private void ToolSafe(TurnEventOptionParam param)
        {
            if (param is ToolConsumeDesire des)
            {
                des.consumed = false;
            }
            PlayerManager.I.TurnEventSystem.RemoveEvent(this);
        }
    }
    public class TreasureType3:NodeExecuter
    {
        public override void Execute()
        {
            parentTileSet.TryAddExecutedNode(node);
            node.EnableNode(false);
            //추가 UI만 있다면 1분컷 같은데...내일 저녁에 요구해야지
        }
    }
    public class TreasureType4:NodeExecuter
    {
        public override void Execute()
        {
            parentTileSet.TryAddExecutedNode(node);
            node.EnableNode(false);
            DeckManager.I.Draw();
        }
    }
    public class TreasureType5:NodeExecuter
    {
        public override void Execute()
        {
            parentTileSet.TryAddExecutedNode(node);
            node.EnableNode(false);
            
        }
    }
}