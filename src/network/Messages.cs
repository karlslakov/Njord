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
}
