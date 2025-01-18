using Godot;
using Godot.NativeInterop;
using LiteNetLib;
using LiteNetLib.Utils;
using System.Net.Sockets;
using Unicorn;

namespace Njord
{
    public abstract partial class NetBase : Node
    {
        public const int Port = 54387;

        #region Helper Classes
        public class SerializeHelper
        {
            private byte[] _buffer;
            private MemoryStream _stream;
            private BinaryReader _reader;
            private BinaryWriter _writer;
            private WriteSerializer _writeSerializer;
            private ReadSerializer _readSerializer;

            public SerializeHelper(int capacity)
            {
                Init(capacity);
            }

            private void Init(int capacity)
            {
                _buffer = new byte[capacity];
                _stream = new MemoryStream(_buffer);
                _reader = new BinaryReader(_stream);
                _writer = new BinaryWriter(_stream);
                _writeSerializer = new WriteSerializer(_writer);
                _readSerializer = new ReadSerializer(_reader);
            }

            private void Destruct()
            {
                _buffer = null;
                _stream.Dispose();
                _stream = null;
                _reader.Dispose();
                _reader = null;
                _writer.Dispose();
                _writer = null;
                _readSerializer = null;
                _writeSerializer = null;
            }

            public void Read<T>(NetPacketReader reader, ref T obj) where T : ISerializable
            {
                if (reader.UserDataSize > _buffer.Length)
                {
                    Destruct();
                    Init(_buffer.Length);
                }

                reader.GetBytes(_buffer, reader.UserDataSize);
                _stream.Position = 0;
                obj.Serialize(_readSerializer);
            }
            public void Write<T>(NetDataWriter writer, ref T obj) where T : ISerializable
            {
                _stream.Position = 0;
                obj.Serialize(_writeSerializer);
                writer.Put(_buffer, 0, (ushort)_stream.Position);
            }
        }
        private interface IMessageFactory
        {
            IMessage GetMessage();
        }
        private class MessageFactory<T> : IMessageFactory where T : IMessage, new()
        {
            public IMessage GetMessage()
            {
                return Pool<T>.Get();
            }
        }
        private struct MessageWrapper : ISerializable
        {
            public Dictionary<string, IMessageFactory> Factories;
            public IMessage Message;

            public MessageWrapper(Dictionary<string, IMessageFactory> factories)
            {
                Factories = factories;
                Message = null;
            }

            public void Serialize(ISerializer serializer)
            {
                if (serializer.SerializationMode == SerializationMode.Write)
                {
                    string name = Message.GetType().Name;
                    serializer.Serialize(ref name);
                }
                else
                {
                    string name = null;
                    serializer.Serialize(ref name);
                    if (!Factories.TryGetValue(name, out var factory))
                        throw new Exception("Missing message factory for " + name);
                    Message = factory.GetMessage();
                }
                Message.Serialize(serializer);
            }
        }

        private interface IMessageListener
        {
            void OnMessage(IMessage message);
        }
        private class MessageListenerContainer<T> : IMessageListener where T : IMessage
        {
            public MessageListener<T> Listener;
            public void OnMessage(IMessage message)
            {
                Listener((T)message);
            }
        }
        #endregion

        public delegate void MessageListener<T>(T message) where T : IMessage;
        
        protected SerializeHelper _serializer;
        protected NetManager _net;
        protected EventBasedNetListener _listener;
        private NetDataWriter _netWriter;

        private Dictionary<string, IMessageFactory> _messageFactories;
        private Dictionary<Type, List<IMessageListener>> _messageListeners;

        public override void _Ready()
        {
            Type[] messageTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => typeof(IMessage).IsAssignableFrom(x))
                .Where(x => !x.IsInterface && !x.IsAbstract)
                .ToArray();
            _messageFactories = new Dictionary<string, IMessageFactory>();

            Type messageFactoryGeneric = typeof(MessageFactory<>);
            foreach (Type type in messageTypes)
            {
                Type specificType = messageFactoryGeneric.MakeGenericType(type);
                _messageFactories.Add(type.Name, (IMessageFactory)Activator.CreateInstance(specificType));
            }

            _messageListeners = new Dictionary<Type, List<IMessageListener>>();
            _serializer = new SerializeHelper(1024 * 32);

            _listener = new EventBasedNetListener();
            _net = new NetManager(_listener);
            _listener.NetworkReceiveEvent += NetEventRecieved;
            _netWriter = new NetDataWriter();
        }

        private void NetEventRecieved(NetPeer peer, NetPacketReader reader, byte channel, DeliveryMethod deliveryMethod)
        {
            MessageWrapper wrapper = new MessageWrapper(_messageFactories);
            _serializer.Read(reader, ref wrapper);

            if (_messageListeners.TryGetValue(wrapper.Message.GetType(), out var listeners))
            {
                foreach (var listener in listeners)
                    listener.OnMessage(wrapper.Message);
            }
            reader.Recycle();
        }

        public void AddListener<T>(MessageListener<T> listener) where T : IMessage
        {
            if (!_messageListeners.TryGetValue(typeof(T), out var listeners))
            {
                listeners = new List<IMessageListener>();
                _messageListeners.Add(typeof(T), listeners);
            }
            listeners.Add(new MessageListenerContainer<T> { Listener = listener });
        }

        public void SendMessage<T>(T message) where T : IMessage
        {
            SendMessage(message, _net.FirstPeer.Id);
        }

        public void SendMessage<T>(T message, int peer) where T : IMessage
        {
            MessageWrapper wrapper = new MessageWrapper(_messageFactories);
            wrapper.Message = message;
            _netWriter.Reset();
            _serializer.Write(_netWriter, ref wrapper);

            _net.GetPeerById(peer).Send(_netWriter, DeliveryMethod.ReliableOrdered);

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
