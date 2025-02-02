using Godot;
using LiteNetLib;
using LiteNetLib.Utils;
using Unicorn;

namespace Njord
{
    public abstract partial class NetBase : Node
    {
        public const int Port = 54387;

        #region Helper Classes
        private interface IMessageHandler
        {
            void OnMessage(ISerializer serializer);
            void AddListener(object listener);
        }
        private class MessageHandler<T> : IMessageHandler where T : IMessage
        {
            private List<MessageListener<T>> _listeners = new List<MessageListener<T>>();
            public void OnMessage(ISerializer serializer)
            {
                if (_listeners.Count == 0)
                    return;
                T message = default;
                message.Serialize(serializer);
                foreach (var listener in _listeners)
                {
                    listener(message);
                }
                message.Free();
            }
            public void AddListener(MessageListener<T> listener)
            {
                _listeners.Add(listener);
            }

            public void AddListener(object listener)
            {
                AddListener(listener as MessageListener<T>);
            }
        }
        private class RawMessageHandler<T> : IMessageHandler where T : IRawMessage
        {
            private List<MessageListener<T>> _listeners = new List<MessageListener<T>>();
            public void OnMessage(ISerializer serializer)
            {
                if (_listeners.Count == 0)
                    return;
                T message = default;
                IRawMessage.Serialize(ref message, serializer);
                foreach (var listener in _listeners)
                {
                    listener(message);
                }
                message.Free();
            }

            public void AddListener(MessageListener<T> listener)
            {
                _listeners.Add(listener);
            }
            public void AddListener(object listener)
            {
                AddListener(listener as MessageListener<T>);
            }
        }
        #endregion

        public delegate void MessageListener<T>(T message) where T : IMessageBase;
        
        protected NetManager _net;
        protected EventBasedNetListener _listener;
        private NetDataWriter _netWriter;

        private IMessageHandler[] _messageHandlers;
        private Dictionary<Type, int> _messageTypeIds;

        private byte[] _buffer;
        private WriteSerializer _writeSerializer;
        private ReadSerializer _readSerializer;

        public override void _Ready()
        {
            Type[] messageTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => typeof(IMessageBase).IsAssignableFrom(x))
                .Where(x => !x.IsInterface && !x.IsAbstract)
                .ToArray();
            _messageHandlers = new IMessageHandler[messageTypes.Length];
            _messageTypeIds = new Dictionary<Type, int>();

            Type messageHandlerGeneric = typeof(MessageHandler<>);
            Type rawMessageHandlerGeneric = typeof(RawMessageHandler<>);

            int id = 0;
            foreach (Type type in messageTypes)
            {
                _messageTypeIds.Add(type, id);
                if (typeof(IMessage).IsAssignableFrom(type))
                    _messageHandlers[id] = (IMessageHandler)Activator.CreateInstance(messageHandlerGeneric.MakeGenericType(type));
                else
                    _messageHandlers[id] = (IMessageHandler)Activator.CreateInstance(rawMessageHandlerGeneric.MakeGenericType(type));
                id++;
            }

            _buffer = new byte[1024];
            _writeSerializer = new WriteSerializer();
            _writeSerializer.Initialize(1024, true);
            _readSerializer = new ReadSerializer();

            _listener = new EventBasedNetListener();
            _net = new NetManager(_listener);
            _listener.NetworkReceiveEvent += NetEventRecieved;
            _netWriter = new NetDataWriter();
        }

        private void NetEventRecieved(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
        {
            int messageId = reader.GetInt();

            ResizeBuffer(reader.AvailableBytes);
            reader.GetBytes(_buffer, reader.AvailableBytes);

            _readSerializer.Read(_buffer);

            _messageHandlers[messageId].OnMessage(_readSerializer);            
            
            reader.Recycle();
        }

        private void ResizeBuffer(int size)
        {
            if (size > _buffer.Length)
            {
                Array.Resize(ref _buffer, size);
            }
        }

        public void AddListener<T>(MessageListener<T> listener) where T : IMessageBase
        {
            if (!_messageTypeIds.TryGetValue(typeof(T), out int id))
            {
                throw new Exception("Missing id for message type " + typeof(T).Name);
            }

            _messageHandlers[id].AddListener(listener);
        }

        private void PrepareWriter<T>(T message) where T : IMessage
        {
            _netWriter.Reset();
            _netWriter.Put(_messageTypeIds[(typeof(T))]);

            _writeSerializer.Reset();
            message.Serialize(_writeSerializer);
            _netWriter.Put(_writeSerializer.GetData(), 0, (ushort)_writeSerializer.Position);
        }

        private void PrepareWriterRaw<T>(T message) where T : IRawMessage
        {
            _netWriter.Reset();
            _netWriter.Put(_messageTypeIds[(typeof(T))]);

            _writeSerializer.Reset();
            IRawMessage.Serialize(ref message, _writeSerializer);
            _netWriter.Put(_writeSerializer.GetData(), 0, (ushort)_writeSerializer.Position);
        }

        public void SendMessage<T>(T message) where T : IMessage
        {
            SendMessage(message, _net.FirstPeer.Id);
        }

        public void SendMessage<T>(T message, int peer) where T : IMessage
        {
            PrepareWriter(message);
            _net.GetPeerById(peer).Send(_netWriter, DeliveryMethod.ReliableOrdered);
            message.Free();
        }

        public void SendRawMessage<T>(T message) where T : IRawMessage
        {
            SendRawMessage(message, _net.FirstPeer.Id);
        }

        public void SendRawMessage<T>(T message, int peer) where T : IRawMessage
        {
            PrepareWriterRaw(message);
            _net.GetPeerById(peer).Send(_netWriter, DeliveryMethod.ReliableOrdered);
            message.Free();
        }

        public void Broadcast<T>(T message) where T :IMessage
        {
            PrepareWriter(message);
            foreach (var peer in _net.ConnectedPeerList)
            {
                peer.Send(_netWriter, DeliveryMethod.ReliableOrdered);
            }
            message.Free();
        }
        public void BroadcastRaw<T>(T message) where T : IRawMessage
        {
            PrepareWriterRaw(message);
            foreach (var peer in _net.ConnectedPeerList)
            {
                peer.Send(_netWriter, DeliveryMethod.ReliableOrdered);
            }
            message.Free();
        }

        public override void _Process(double delta)
        {
            if (_net == null)
                return;
            _net.PollEvents();
        }

        protected override void Dispose(bool disposing)
        {
            if (_net != null)
                _net.Stop();
            base.Dispose(disposing);
        }
    }
    
}
