using Unicorn;

namespace Njord
{
    public interface ICommand : IFreeable, ISerializable
    {
        void Execute(NjordGame game, PlayerID asPlayer);

        bool Validate(NjordGame game, PlayerID asPlayer);
    }

    public interface IEasyInit<T, T1>
    {
        public T Init(T1 val);
    }
}
