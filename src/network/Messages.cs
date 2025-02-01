using Godot;
using Unicorn;

namespace Njord
{
    public interface IMessage : IFreeable, ISerializable
    {

    }

    public class Buffer : IFreeable
    {
        public byte[] Data { get; }

        public Buffer(int size)
        {
            Data = new byte[size];
        }

        public void Free()
        {
            
        }
    }

    public static class BufferPool
    {
        private static SortedList<int, Buffer> _pool = new SortedList<int, Buffer>();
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

    public abstract class RawMessage : IMessage
    {
        public Buffer Buffer;

        public void Free()
        {
            // Don't free Buffer -- could be saved and used elsewhere
        }

        public void Serialize(ISerializer serializer)
        {
            if (serializer.SerializationMode == SerializationMode.Write)
            {
                int len = Buffer.Data.Length;
                serializer.Serialize(ref len);
                for (int i = 0; i < len; i++)
                    serializer.Serialize(ref Buffer.Data[i]);
            }
            else
            {
                int len = 0;
                serializer.Serialize(ref len);
                Buffer = BufferPool.Get(len);
                for (int i = 0; i < len; ++i)
                    serializer.Serialize(ref Buffer.Data[i]);
            }
        }
    }

    public class ReadyToStartMessage : IMessage
    {
        public void Free() { }
        public void Serialize(ISerializer serializer) { }
    }

    public class GameStartMessage : IMessage
    {
        public void Free() { }
        public void Serialize(ISerializer serializer) { }
    }

    public class CommandMessage : IMessage
    {
        public ICommand Command;

        public void Free()
        {
            Command = null; // Should free it or let that be freed seperately? no
        }

        public void Serialize(ISerializer serializer)
        {
            Command.Serialize(serializer);
        }
    }

    public class CommandListMessage : IMessage
    {
        public List<ICommand> Commands;
        public CommandListMessage()
        {
            Commands = new List<ICommand>();
        }

        public void Free()
        {
            Commands.Clear(); // should free them? no
        }

        public void Serialize(ISerializer serializer)
        {
            int count = Commands.Count;
            serializer.Serialize(ref count);

            if (serializer.SerializationMode == SerializationMode.Write)
            {
                foreach (var cmd in Commands)
                {
                    string name = cmd.GetType().Name;
                    serializer.Serialize(ref name);
                    cmd.Serialize(serializer);
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    ICommand cmd = CommandPools.Deserialize(serializer);
                    Commands.Add(cmd);
                }
            }
        }
    }

    public class GameSetupMessage : RawMessage
    {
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
