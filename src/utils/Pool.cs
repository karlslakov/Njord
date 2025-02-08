namespace Njord
{
    public class List<T> : System.Collections.Generic.List<T>, IFreeable
    {
        public List() : base() { }
        public List(int capacity) : base(capacity) { }

        public void Free()
        {
            Clear();
        }
    }


    public interface IFreeable
    {
        void Free();
    }

    public static class Pool<T> where T : IFreeable, new()
    {
        private static Lazy<Stack<T>> _stack = new Lazy<Stack<T>>();

        public struct PoolLifetime : IDisposable
        {
            T _instance;
            public PoolLifetime(T instance)
            {
                _instance = instance;
            }

            public void Dispose()
            {
                Free(_instance);
            }
        }

        public static T Get()
        {
            if (_stack.Value.Count == 0)
                return new T();
            return _stack.Value.Pop();
        }

        public static PoolLifetime Use(out T value)
        {
            value = Get();
            return new PoolLifetime(value);
        }

        public static void Free(T obj)
        {
            obj.Free();
            _stack.Value.Push(obj);
        }
    }
}
