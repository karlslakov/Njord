using Godot;

namespace Njord
{
    public partial class MetagameController : Node
    {
        public void OnPlayAlonePressed()
        {
            GameStartSettings.IsSinglePlayer = true;
            GameStartSettings.PlayerName = ((TextEdit)FindChild("PlayerName")).Text;
            GetTree().ChangeSceneToFile("res://main.tscn");
        }

        public void OnConnectToServerPressed()
        {
            GameStartSettings.IsSinglePlayer = false;
            GameStartSettings.ServerIP = ((TextEdit)FindChild("IPAddress")).Text;
            GameStartSettings.PlayerName = ((TextEdit)FindChild("PlayerName")).Text;
            GetTree().ChangeSceneToFile("res://main.tscn");
        }

        public void OnStartServerPressed()
        {
            GetTree().Root.AddChild(new NjordServer());
            QueueFree();
        }
    }
}
