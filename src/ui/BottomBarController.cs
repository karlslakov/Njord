using Godot;

namespace Njord
{
    public partial class BottomBarController : Node
    {
        private ScreenPanelController _screenPanel;
        public override void _Ready()
        {
            Variant meta = GetMeta("ScreenPanelPath");
            NodePath path = meta.AsNodePath();
            _screenPanel = GetNode<ScreenPanelController>(path);
        }
        public void OnTurnSummaryPressed()
        {
            _screenPanel.Visible = true;
            _screenPanel.SetActive(GameScreens.TurnSummaryScreen);
        }
        public void OnPlayersPressed()
        {
            _screenPanel.Visible = true;
            _screenPanel.SetActive(GameScreens.PlayersScreen);
        }
        public void OnRoundHistoryPressed()
        {
            _screenPanel.Visible = true;
            _screenPanel.SetActive(GameScreens.TurnHistoryScreen);
        }
        public void OnOtherActionsPressed()
        {

        }
    }
}
