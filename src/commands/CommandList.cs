namespace Njord
{
    public class CommandList
    {
        private interface IFreeToPool
        {
            void FreeToPool();
        }
        private class CommandWrapper<T> : IFreeable, IFreeToPool where T : ICommand
        {
            public T Value { get; set; }

            public void Free()
            {
                Value = default;
            }

            public void FreeToPool()
            {
                Pool<CommandWrapper<T>>.Free(this);
            }
        }
        private List<IFreeToPool> _internalList;

        public CommandList()
        {
            _internalList = new List<IFreeToPool>();
        }
        
        public void Add<T>(T item) where T : ICommand
        {
            var wrapper = Pool<CommandWrapper<T>>.Get();
            wrapper.Value = item;
            _internalList.Add(wrapper);
        }

        public void Clear()
        {
            foreach (var x in _internalList)
            {
                x.FreeToPool();
            }
            _internalList.Clear();
        }
    }
}
