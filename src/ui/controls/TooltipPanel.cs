using Godot;

namespace Njord
{
    public partial class TooltipPanel : Control
    {
        public RichTextLabel Label { get; private set; }

        public override void _Ready()
        {
            Label = GetNode<RichTextLabel>("Panel/Label");
        }
    }
}
