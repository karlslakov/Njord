using Unicorn;

namespace Njord
{
    public interface IMessageBase : IFreeable { }
    public interface IMessage : IMessageBase, ISerializable
    {

    }
 
    public interface IRawMessage : IMessageBase
    {
        public Buffer Data { get; set; }
        public int Len { get; set; }

        public static void Serialize<T>(ref T msg, ISerializer serializer) where T : IRawMessage
        {
            if (serializer.SerializationMode == SerializationMode.Write)
            {
                int len = msg.Data.Data.Length;
                serializer.Serialize(ref len);
                for (int i = 0; i < len; i++)
                    serializer.Serialize(ref msg.Data.Data[i]);
            }
            else
            {
                int len = 0;
                serializer.Serialize(ref len);
                msg.Len = len;
                msg.Data = BufferPool.Get(len);
                for (int i = 0; i < len; ++i)
                    serializer.Serialize(ref msg.Data.Data[i]);
            }
        }
    }

    public class Buffer
    {
        public byte[] Data { get; }

        public Buffer(int size)
        {
            Data = new byte[size];
        }
    }

    public static class BufferPool
    {
        private class Comparer : IComparer<int>
        {
            public int Compare(int x, int y)
            {
                if (x >= y)
                    return 1;
                return -1;
            }
        }
        private static SortedList<int, Buffer> _pool = new SortedList<int, Buffer>(new Comparer());

        public struct PoolLifetime : IDisposable
        {
            Buffer _instance;
            public PoolLifetime(Buffer instance)
            {
                _instance = instance;
            }

            public void Dispose()
            {
                Free(_instance);
            }
        }

        public static Buffer Get(int size)
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool.Keys[i] > size)
                {
                    Buffer ret = new Buffer(size);
                    _pool.RemoveAt(i);
                    return ret;
                }
            }
            return new Buffer(size);
        }

        public static void Free(Buffer buffer)
        {
            _pool.Add(buffer.Data.Length, buffer);
        }

        public static PoolLifetime Use(int size, out Buffer buffer)
        {
            buffer = Get(size);
            return new PoolLifetime(buffer);
        }
    }

    public struct ReadyToStartMessage : IMessage
    {
        public void Serialize(ISerializer serializer) { }
        public void Free() { }
    }

    public struct GameStartMessage : IMessage
    {
        public void Serialize(ISerializer serializer) { }
        public void Free() { }
    }

    public struct CommandMessage : IMessage
    {
        public ICommandWrapper Command;
        public PlayerID Player;

        public void Serialize(ISerializer serializer)
        {
            CommandFactories.Serialize(ref Command, serializer);
            Player.Serialize(serializer);
        }

        public void Free()
        {
            Command.FreeToPool();
        }
    }

    public struct CommandListMessage : IMessage
    {
        public CommandList Commands;
        public PlayerID Player;
        public void Free()
        {
            Commands.Clear();
        }

        public void Serialize(ISerializer serializer)
        {
            if (Commands == null) {
                Commands = Pool<CommandList>.Get();
            }

            Player.Serialize(serializer);
            Commands.Serialize(serializer);
        }
    }

    public struct RoundEndMessage : IMessage
    {
        public void Free() { }
        public void Serialize(ISerializer serializer) { }
    }

    public struct ServerUpdateGamestateMessage : IRawMessage
    {
        public Buffer Data { get; set; }
        public int Len { get; set; }
        public void Free()
        {
            BufferPool.Free(Data);
        }
    }

    public struct GameSetupMessage : IRawMessage
    {
        public Buffer Data { get; set; }
        public int Len { get; set; }
        public void Free()
        {
            BufferPool.Free(Data);
        }

        // Can only be called when EntityRegistry is ready to be created
        public static void Deserialize(ISerializer serializer, out NjordSettings settings, out WorldMap.MapDataSerializable mapData, out EntityRegistry registry)
        {
            settings = default;
            settings.Serialize(serializer);

            mapData = default;
            mapData.Serialize(serializer);

            bool hasRegistry = false;
            serializer.Serialize(ref hasRegistry);

            if (hasRegistry)
            {
                registry = new EntityRegistry(settings.MaxEntities);
                registry.Serialize(serializer);
            }
            else
                registry = null;
        }

        public static void Serialize(ISerializer serializer, NjordSettings settings, WorldMap.MapDataSerializable mapData, EntityRegistry registry)
        {
            settings.Serialize(serializer);
            mapData.Serialize(serializer);

            bool hasRegistry = registry != null;
            serializer.Serialize(ref hasRegistry);
            if (hasRegistry)
            {
                registry.Serialize(serializer);
            }
        }
    }
}
