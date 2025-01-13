using Godot;
using LiteNetLib;

namespace Njord
{
    public partial class NjordServer : NetBase
    {
        public override void _Ready()
        {
            base._Ready();
            _net.Start(Port);
            _listener.ConnectionRequestEvent += ConnectionRequested;
            _listener.PeerConnectedEvent += PeerConnected;
        }

        private void PeerConnected(NetPeer peer)
        {
            SendMessage(new TestMessage { Text = "Hi" }, peer.Id);
        }

        private void ConnectionRequested(ConnectionRequest request)
        {
            request.AcceptIfKey("test");
        }
    }
}
