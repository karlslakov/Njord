namespace Njord
{
    public enum GameScreens
    {
        PlayersScreen,
        TurnSummaryScreen,
        OtherActionsScreen,
        TurnHistoryScreen
    }
    public partial class ScreenPanelController : MultiPanel<GameScreens>
    {
        public void OnExitPressed()
        {
            Visible = false;
        }
    }
}
