using Godot;

namespace Njord
{
    public partial class MetagameController : Node
    {
        public void OnPlayAlonePressed()
        {
            GameStartSettings.IsSinglePlayer = true;
            GameStartSettings.PlayerName = ((LineEdit)FindChild("PlayerName")).Text;
            GetTree().ChangeSceneToFile("res://main.tscn");
        }

        public void OnConnectToServerPressed()
        {
            GameStartSettings.IsSinglePlayer = false;
            GameStartSettings.ServerIP = ((LineEdit)FindChild("IPAddress")).Text;
            GameStartSettings.PlayerName = ((LineEdit)FindChild("PlayerName")).Text;
            GetTree().Root.AddChild(new NjordClient());
            QueueFree();
        }

        public void OnStartServerPressed()
        {
            NjordSettings settings = ClientGameRunner.DefaultSettings;
            settings.NumPlayers = (int)((Godot.Range)FindChild("NumPlayers")).Value;
            settings.BiddingTimeMax = settings.BiddingTimeMax / ClientGameRunner.WaitTimeMulti;
            GetTree().Root.AddChild(new NjordServer(settings));
            QueueFree();
        }
    }
}
