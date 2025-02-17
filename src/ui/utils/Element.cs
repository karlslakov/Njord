using Godot;

namespace Njord
{
    public class Element
    {
        private Guid _guid;
        private object _onUpdate;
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
            return new Element { Control = control, _onUpdate = update };
        }
        public static Element Create<T1, T2> (Control control, Action<T1, T2> update)
        {
            return new Element { Control = control, _onUpdate = update };
        }

        private DBKey GetKey(int index)
        {
            return new DBKey(_guid, index);
        }

        public void Update<T1>(T1 value)
        {
            var res = UICacheDB.Update(GetKey(0), value);
            if (res != UICacheDB.UpdateResult.Ignored)
            {
                if (_onUpdate is Action<T1> update)
                    update(value);
                else
                    throw new Exception("Invalid update called for element.");
            }
        }
        public void Update<T1, T2>(T1 value1, T2 value2)
        {
            var res1 = UICacheDB.Update(GetKey(0), value1);
            var res2 = UICacheDB.Update(GetKey(1), value2);
            if (res1 != UICacheDB.UpdateResult.Ignored || res2 != UICacheDB.UpdateResult.Ignored)
            {
                if (_onUpdate is Action<T1, T2> update)
                    update(value1, value2);
                else
                    throw new Exception("Invalid update called for element.");
            }
        }
    }
}
