using Unicorn;

namespace Njord
{
    public interface ICommand : ISerializable
    {
        void Execute(NjordGame game, PlayerID asPlayer);

        ValidationResult Validate(NjordGame game, PlayerID asPlayer);
    }
}
