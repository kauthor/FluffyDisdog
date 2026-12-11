using Script.FluffyDisdog.Managers;
namespace FluffyDisdog.CardOptionExecuter
{
    public class DarkLitExecuter:CardOptionExecuter
    {
        protected override void OnExecuteTileEffect(CardExecuteParam param)
        {
            base.OnExecuteTileEffect(param);
            if (!param.target.SubstateSystem.Is(NodeSubstate.Dark))
                return;

            param.target.SubstateSystem.RemoveState(NodeSubstate.Dark);
            PlayerManager.I.TurnEventSystem.FireEvent(TurnEvent.TileLit, new TileEmulatorOptionParam()
            {
                toolType = TileGameManager.I.CurrentTool,
                clicked = param.target,
                target = param.target,
                clickedCoord = param.target.Coord,
                targetCoord = param.target.Coord,
            });
        }
    }
}