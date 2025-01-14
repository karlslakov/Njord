using Godot;

namespace Njord
{
    public class Element
    {
        private interface IGenericAction { }
        private class GenericAction<T1> : IGenericAction
        {
            public Action<T1> Action { get; set; }
        }

        private Guid _guid;
        private IGenericAction _onUpdate;
        public Control Control;

        private Element()
        {
            _guid = Guid.NewGuid();
        }
        public static Element Create(Control control)
        {
            return new Element { Control = control };
        }
        public static Element Create<T1>(Control control, Action<T1> update)
        {
            return new Element { Control = control, _onUpdate = new GenericAction<T1> { Action = update } };
        }

        private DBKey GetKey(int index)
        {
            return new DBKey(_guid, index);
        }

        public void Update<T1>(T1 value) where T1 : IEquatable<T1>
        {
            var res = UICacheDB.Update(GetKey(0), value);
            if (res == UICacheDB.UpdateResult.Updated || res == UICacheDB.UpdateResult.Created)
            {
                if (_onUpdate is GenericAction<T1> update)
                    update.Action(value);
            }
        }
    }
}
