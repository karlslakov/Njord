using Godot;

namespace Njord
{
    public partial class NjordClient : NetBase
    {
        public static NjordClient Instance { get; private set; }

        public override void _Ready()
        {
            if (GameStartSettings.IsSinglePlayer)
                return;
            base._Ready();

            AddListener<GameSetupMessage>(OnGameSetupMessage);
            AddListener<CommandMessage>(OnCommand);
            AddListener<CommandListMessage>(OnCommandList);
            AddListener<RoundEndMessage>(OnRoundEnd);

            _net.Start();
            _net.Connect(GameStartSettings.ServerIP, Port, "test");

            Instance = this;
        }

        private void OnGameSetupMessage(GameSetupMessage message)
        {
            GameStartSettings.GameSetupData = BufferPool.Get(message.Len);
            System.Buffer.BlockCopy(message.Data.Data, 0, GameStartSettings.GameSetupData.Data, 0, message.Len);
            PackedScene scene = GD.Load<PackedScene>("res://main.tscn");
            GetTree().Root.AddChild(scene.Instantiate());
        }

        private void OnCommand(CommandMessage message)
        {
            ClientGameRunner.Instance.RecievedServerCommand(message.Command, message.Player);
        }

        private void OnCommandList(CommandListMessage message)
        {
            for (int i = 0; i < message.Commands.Count; i++)
            {
                NjordGame.Verified.RunCommand(message.Commands[i], message.Player);
            }
        }

        private void OnRoundEnd(RoundEndMessage message)
        {
            NjordGame.Verified.RoundEnd();
            NjordGame.Verified.RoundStart();
            ClientGameRunner.Instance.ResetPres();
        }
    }
}
