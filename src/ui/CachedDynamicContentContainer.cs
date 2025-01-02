using Godot;

namespace Njord
{
    public partial class CachedDynamicContentContainer : Control
    {
        public struct UpdateState : IDisposable
        {
            private CachedDynamicContentContainer _owner;
            public UpdateState(CachedDynamicContentContainer owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                _owner.EndUpdate();
            }
        }


        private Dictionary<string, Control> _content;
        private HashSet<string> _unused;

        private Control _contentContainer;
        private Action<Control> _add;
        private bool _isUpdating = false;

        public override void _Ready()
        {
            _contentContainer = FindChild("Content") as Control;
            if (_contentContainer == null)
                GD.PrintErr("Cannot find content control for container " + Name);

            _content = new Dictionary<string, Control>();
            _unused = new HashSet<string>();
            _add = Add;
        }

        private void Add(Control content)
        {
            _content.Add(content.Name, content);
            _contentContainer.AddChild(content);
        }

        public UpdateState BeginUpdate()
        {
            Debug.Assert(!_isUpdating, "BeginUpdate called during update!");

            _isUpdating = true;
            foreach (var key in _content.Keys)
            {
                _unused.Add(key);
            }

            return new UpdateState(this);
        }

        private void EndUpdate()
        {
            foreach (var x in _unused)
            {
                _content[x].Visible = false;
            }

            _isUpdating = false;
            _unused.Clear();
        }

        public bool ShouldCreate(string key, out Action<Control> add)
        {
            Debug.Assert(_isUpdating, "ShouldCreate called during not in update!");

            if (_unused.Contains(key))
                _unused.Remove(key);

            if (_content.TryGetValue(key, out Control control))
            {
                control.Visible = true;
                add = null;
                return false;
            }

            add = _add;
            return true;
        }
    }
}
