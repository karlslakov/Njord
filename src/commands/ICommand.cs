using Unicorn;

namespace Njord
{
    public interface ICommand : ISerializable
    {
        void Execute(NjordGame game, PlayerID asPlayer);

        bool Validate(NjordGame game, PlayerID asPlayer);
    }
}
