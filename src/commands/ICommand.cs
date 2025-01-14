namespace Njord
{
    public interface ICommand : IFreeable
    {
        void Execute(NjordGame game, PlayerID asPlayer);

        bool Validate(NjordGame game, PlayerID asPlayer);
    }
}
