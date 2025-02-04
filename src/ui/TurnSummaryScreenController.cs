using Godot;

namespace Njord
{
    public partial class TurnSummaryScreenController : DynamicContentContainer<int>
    {
        private PackedScene _commandItem;

        public override void _Ready()
        {
            base._Ready();

            _commandItem = GD.Load<PackedScene>("res://ui/command_item_panel.tscn");


            VisibilityChanged += OnVisibilityChanged;
            ClientGameRunner.Instance.RoundCommandsUpdated += RoundCommandsUpdated;
            RoundCommandsUpdated();
        }

        private void OnVisibilityChanged()
        {
            
        }

        private void RoundCommandsUpdated()
        {
            using (BeginUpdate())
            {
                var commands = ClientGameRunner.Instance.RoundCommands;
                for (int i = 0; i < commands.Count; i++)
                {
                    if (Key(i, out var element, out var addFunc))
                    {
                        element = CreateCommandElement();
                        addFunc.Add(element);
                    }
                    element.Update(commands[i], i);
                }
            }
        }

        private Element CreateCommandElement()
        {
            CommandItemController commandItem = _commandItem.Instantiate<CommandItemController>();

            return Element.Create(commandItem, (ICommandWrapper command, int index) =>
            {
                commandItem.Update(command, index);
            });
        }
    }
}
