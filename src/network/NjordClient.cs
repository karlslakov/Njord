using Godot;

namespace Njord
{
    public partial class NjordClient : NetBase
    {
        public override void _Ready()
        {
            if (GameStartSettings.IsSinglePlayer)
                return;
            base._Ready();

            AddListener<GameSetupMessage>(OnGameSetupMessage);

            _net.Start();
            _net.Connect(GameStartSettings.ServerIP, Port, "test");
        }

        private void OnGameSetupMessage(GameSetupMessage message)
        {
            GameStartSettings.GameSetupData = message.Buffer;
            PackedScene scene = GD.Load<PackedScene>("res://main.tscn");
            GetTree().Root.AddChild(scene.Instantiate());
        }
    }
}
