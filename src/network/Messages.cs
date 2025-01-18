using Unicorn;

namespace Njord
{
    public interface IMessage : IFreeable, ISerializable
    {

    }

    public class TestMessage : IMessage
    {
        public string Text;
        public void Free()
        {
            Text = string.Empty;
        }

        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Text);
        }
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

    public class WorldMapStateMessage : IMessage
    {
        public WorldMap.MapDataSerializable Data;

        public void Free()
        {
            Data = default;
        }

        public void Serialize(ISerializer serializer)
        {
            Data.Serialize(serializer);
        }
    }
}
