using Unicorn;

namespace Njord
{
    public interface ICommandWrapper : IFreeable, ICommand
    {
        void FreeToPool();

        ICommandWrapper ReWrap();

        Type CommandType { get; }

        public static ICommandWrapper Wrap<T>(T command) where T : ICommand
        {
            var wrapper = Pool<CommandWrapper<T>>.Get();
            wrapper.Value = command;
            return wrapper;
        }

    }
    public class CommandWrapper<T> : ICommandWrapper where T : ICommand
    {
        public T Value;
        public Type CommandType => typeof(T);

        public void Execute(NjordGame game, PlayerID asPlayer)
        {
            Value.Execute(game, asPlayer);
        }

        public void Free()
        {
            Value = default;
        }

        public void FreeToPool()
        {
            Pool<CommandWrapper<T>>.Free(this);
        }

        public ICommandWrapper ReWrap()
        {
            return ICommandWrapper.Wrap(Value);
        }

        public void Serialize(ISerializer serializer)
        {
            Value.Serialize(serializer);
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            return Value.Validate(game, asPlayer);
        }
    }
    public class CommandList
    {
        private List<ICommandWrapper> _internalList;

        public CommandList()
        {
            _internalList = new List<ICommandWrapper>();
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
