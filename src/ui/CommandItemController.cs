using Godot;

namespace Njord
{
    public partial class CommandItemController : Control
    {
        private Label _descriptionLabel;

        public int UndoIndex;

        public override void _Ready()
        {
            _descriptionLabel = GetNode<Label>("DescriptionLabel");
        }

        public void Update(ICommand command, int undoIndex)
        {
            UndoIndex = undoIndex;
            _descriptionLabel.Text = command.GetType().Name;
        }

        public void OnUndoPressed()
        {
            ClientGameRunner.Instance.Undo(UndoIndex);
        }
    }
}
