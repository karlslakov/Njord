using Unicorn;

namespace Njord
{
    public static class CommandFactories
    {
        private interface IWrapperFactory
        {
            ICommandWrapper Get();
        }
        private class WrapperFactory<T> : IWrapperFactory where T : ICommand
        {
            public ICommandWrapper Get()
            {
                return Pool<CommandWrapper<T>>.Get();
            }
        }

        private static IWrapperFactory[] _factories;
        private static Dictionary<Type, int> _commandIds;

        static CommandFactories ()
        {
            Type[] commandTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => typeof(ICommand).IsAssignableFrom(x))
                .Where(x => !x.IsInterface && !x.IsAbstract && !x.IsGenericType)
                .ToArray();


            _factories = new IWrapperFactory[commandTypes.Length];
            _commandIds = new Dictionary<Type, int>();
            Type factoryTypeGeneric = typeof(WrapperFactory<>);

            int id = 0;
            foreach (Type type in commandTypes)
            {
                Type specificType = factoryTypeGeneric.MakeGenericType(type);
                _commandIds.Add(type, id);
                _factories[id] = (IWrapperFactory)Activator.CreateInstance(specificType);
                id++;
            }
        }

        public static void Serialize(ref ICommandWrapper wrapper, ISerializer serializer)
        {
            if (serializer.SerializationMode == SerializationMode.Write)
            {
                int id = _commandIds[wrapper.CommandType];
                serializer.Serialize(ref id);
                wrapper.Serialize(serializer);
            }
            else
            {
                int id = 0;
                serializer.Serialize(ref id);
                wrapper = _factories[id].Get();
                wrapper.Serialize(serializer);
            }
        }
    }
}
