using Godot;

namespace Njord
{
    public partial class MultiPanel<T> : Panel where T : struct, Enum
    {
        private T _activeChild;
        private Dictionary<T, Control> _panels;
       
        public override void _Ready()
        {
            _panels = new Dictionary<T, Control>();
            foreach (var name in Enum.GetNames<T>())
            {
                T enumVal = Enum.Parse<T>(name);
                Control panel = (Control)FindChild(name);
                panel.Visible = false;
                _panels.Add(enumVal, panel);
            }
        }

        protected T Current => _activeChild;

        public TControl GetPanel<TControl>(T value) where TControl : Control
        {
            return _panels[value] as TControl;
        }

        public virtual void SetActive(T value)
        {
            _panels[_activeChild].Visible = false;
            _panels[value].Visible = true;
            _activeChild = value;
        }
    }
}
