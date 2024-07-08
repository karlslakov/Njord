namespace Njord
{
    public interface ICommand
    {
        void Execute(NjordGame game, PlayerID asPlayer);
    }
}
