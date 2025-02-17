using Unicorn;

namespace Njord
{
    public interface ICommandWrapper : IFreeable, ISerializable
    {
        void FreeToPool();

        ICommandWrapper ReWrap();

        Type CommandType { get; }

        string Describe(NjordGame game);

        void Execute(NjordGame game, PlayerID asPlayer);

        ValidationResult Validate(NjordGame game, PlayerID asPlayer);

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

        public CommandWrapper()
        {
            if (typeof(T) == typeof(ICommandWrapper))
                throw new Exception();
        }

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

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            return Value.Validate(game, asPlayer);
        }

        public string Describe(NjordGame game)
        {
            return CommandDescriber.Describe(game, Value);
        }
    }
    public class CommandList : ISerializable, IFreeable
    {
        private List<ICommandWrapper> _internalList;

        public ICommandWrapper this[int index]
        {
            get { return _internalList[index]; }
        }

        public int Count => _internalList.Count;

        public CommandList()
        {
            _internalList = new List<ICommandWrapper>();
        }

        public CommandList(CommandList other)
        {
            _internalList = new List<ICommandWrapper>(other.Count);
            AddRange(other);
        }

        public CommandList AddRange(CommandList other)
        {            
            foreach (var wrapper in other._internalList)
            {
                _internalList.Add(wrapper.ReWrap());
            }
            return this;
        }

        public void Add<T>(T item) where T : ICommand
        {
            var wrapper = Pool<CommandWrapper<T>>.Get();
            wrapper.Value = item;
            _internalList.Add(wrapper);
        }
        public void Add(ICommandWrapper item)
        {
            _internalList.Add(item.ReWrap());
        }

        public void Clear()
        {
            foreach (var x in _internalList)
            {
                x.FreeToPool();
            }
            _internalList.Clear();
        }

        public void DeleteAfter(int index)
        {
            _internalList.RemoveRange(index, _internalList.Count - index);
        }

        public void Serialize(ISerializer serializer)
        {
            if (serializer.SerializationMode == SerializationMode.Write)
            {
                int len = _internalList.Count;
                serializer.Serialize(ref len);
                for (int i = 0; i < len; i++)
                {
                    var x = _internalList[i];
                    CommandFactories.Serialize(ref x, serializer);
                }
            }
            else
            {
                int len = 0;
                serializer.Serialize(ref len);
                _internalList.Clear();
                for (int i = 0; i < len; i++)
                {
                    ICommandWrapper wrapper = default;
                    CommandFactories.Serialize(ref wrapper, serializer);
                    _internalList.Add(wrapper);
                }
            }
        }

        public void Free()
        {
            Clear();
        }
    }
}
