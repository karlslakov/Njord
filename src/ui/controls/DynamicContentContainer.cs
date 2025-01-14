using Godot;

namespace Njord
{
    public partial class DynamicContentContainer<TKey> : Control
    {
        public struct UpdateState : IDisposable
        {
            private DynamicContentContainer<TKey> _owner;
            public UpdateState(DynamicContentContainer<TKey> owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                _owner.EndUpdate();
            }
        }

        public struct AddFunc
        {
            private TKey _key;
            private Action<TKey, Element> _add;

            public AddFunc(TKey key, Action<TKey, Element> add)
            {
                _key = key;
                _add = add;
            }

            public void Add(Element element)
            {
                _add(_key, element);
            }
        }


        private Dictionary<TKey, Element> _content;
        private HashSet<TKey> _unused;

        private Control _contentContainer;
        private Action<TKey, Element> _add;
        private bool _isUpdating = false;

        public override void _Ready()
        {
            _contentContainer = FindChild("Content") as Control;
            if (_contentContainer == null)
                GD.PrintErr("Cannot find content control for container " + Name);

            _content = new Dictionary<TKey, Element>();
            _unused = new HashSet<TKey>();
            _add = Add;
        }

        private void Add(TKey key, Element content)
        {
            _content.Add(key, content);
            _contentContainer.AddChild(content.Control);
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
                _content[x].Control.Visible = false;
            }

            _isUpdating = false;
            _unused.Clear();
        }

        public bool Key(TKey key, out Element element, out AddFunc add)
        {
            Debug.Assert(_isUpdating, "ShouldCreate called during not in update!");

            if (_unused.Contains(key))
                _unused.Remove(key);

            if (_content.TryGetValue(key, out element))
            {
                element.Control.Visible = true;
                add = default;
                return false;
            }

            add = new AddFunc(key, _add);
            return true;
        }
    }
}
