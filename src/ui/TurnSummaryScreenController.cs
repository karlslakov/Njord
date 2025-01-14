using Godot;

namespace Njord
{
    public partial class TurnSummaryScreenController : DynamicContentContainer<int>
    {
        public override void _Ready()
        {
            base._Ready();

            VisibilityChanged += OnVisibilityChanged;
            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }

        private void OnVisibilityChanged()
        {
            
        }

        private void OnGameDirty(NjordGame game)
        {
            using (BeginUpdate())
            {
                var commands = ClientGameRunner.Instance.RoundsCommands;
                for (int i = 0; i < commands.Count; i++)
                {
                    if (Key(i, out var element, out var addFunc))
                    {
                        Label label = new Label();
                        element = Element.Create<string>(label, (commandName) => label.Text = commandName);
                        addFunc.Add(element);
                    }
                    element.Update(commands[i].GetType().Name);
                }
            }
        }
    }
}
