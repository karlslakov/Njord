using Godot;

namespace Njord
{
    public partial class CommandItemController : Control
    {
        private Label _descriptionLabel;

        public int UndoIndex;


        /*
        private static Dictionary<Type, Func<ICommandWrapper, string>> _handlers;
        static CommandItemController()
        {
            _handlers = new Dictionary<Type, Func<ICommandWrapper, string>>();
            _handlers.Add(typeof(BuyResourcesCommand), )
        }

        private static string Describe(BuyResourcesCommand command)
        {
            
        }
        */

        public override void _Ready()
        {
            _descriptionLabel = (Label)FindChild("DescriptionLabel");
        }

        public void Update(ICommandWrapper command, int undoIndex)
        {
            UndoIndex = undoIndex;
            _descriptionLabel.Text = command.Describe(NjordGame.Pres);
        }

        public void OnUndoPressed()
        {
            ClientGameRunner.Instance.Undo(UndoIndex);
        }
    }

    public interface ICommandDescriber<T> where T : ICommand
    {
        string Describe(NjordGame game, T cmd);
    }
    public class CommandDescriber<T> : ICommandDescriber<T> where T : ICommand
    {
        public static ICommandDescriber<T> Instance => CommandDescriber.Instance as ICommandDescriber<T> ?? new CommandDescriber<T>();
        public string Describe(NjordGame game, T cmd)
        {
            throw new Exception("No describer for command of type " + cmd.GetType().Name);
        }
    }
    public class CommandDescriber
        : ICommandDescriber<BuyResourcesCommand>
        , ICommandDescriber<SellResourcesCommand>
        , ICommandDescriber<EndTurnCommand>
        , ICommandDescriber<TakeActionCommand>
    {
        public static CommandDescriber Instance = new CommandDescriber();

        public static string Describe<T>(NjordGame game, T cmd) where T : ICommand
        {
            return CommandDescriber<T>.Instance.Describe(game, cmd);
        }

        public string Describe(NjordGame game, BuyResourcesCommand cmd)
        {
            return $"Bought {cmd.Amount} {game.Assets.GetAsset<NjordResource>(cmd.Resource).DisplayName}";
        }

        public string Describe(NjordGame game, SellResourcesCommand cmd)
        {
            return $"Sold {cmd.Amount} {game.Assets.GetAsset<NjordResource>(cmd.Resource).DisplayName}";
        }

        public string Describe(NjordGame game, EndTurnCommand cmd)
        {
            return $"Ended turn";
        }

        public string Describe(NjordGame game, TakeActionCommand cmd)
        {
            return "Took an action! That'll be a spicy";
        }
    }
}
