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

            AddListener<TestMessage>(OnTestMessage);

            _net.Start();
            _net.Connect(GameStartSettings.ServerIP, Port, "test");
        }

        private void OnTestMessage(TestMessage message)
        {
            GD.Print(message.Text);
        }
    }
}
