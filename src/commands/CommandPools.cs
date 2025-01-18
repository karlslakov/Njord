using Unicorn;

namespace Njord
{
    public static class CommandPools
    {
        private interface ICommandPool
        {
            ICommand Get();
        }
        private struct CommandPool<T> : ICommandPool where T : ICommand, new()
        {
            public ICommand Get()
            {
                return Pool<T>.Get();
            }
        }

        private static Dictionary<string, ICommandPool> _pools;

        static CommandPools()
        {
            Type[] commandTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => typeof(ICommand).IsAssignableFrom(x))
                .Where(x => !x.IsInterface && !x.IsAbstract)
                .ToArray();
            _pools = new Dictionary<string, ICommandPool>();

            Type poolGeneric = typeof(CommandPool<>);
            foreach (Type type in commandTypes)
            {
                Type specificType = poolGeneric.MakeGenericType(type);
                _pools.Add(type.Name, (ICommandPool)Activator.CreateInstance(specificType));
            }
        }

        public static ICommand Deserialize(ISerializer serializer)
        {
            Debug.Assert(serializer.SerializationMode == SerializationMode.Read, "Called deserialize on write mode serializer");

            string name = null;
            serializer.Serialize(ref name);
            
            if (!_pools.TryGetValue(name, out var pool))
            {
                throw new Exception($"Could not find pool for command with type name {name}");
            }

            ICommand cmd = pool.Get();
            cmd.Serialize(serializer);
            return cmd;
        }

        public static T Get<T>() where T : ICommand, new()
        {
            return Pool<T>.Get();
        }

        public static void Free<T>(T obj) where T : ICommand, new()
        {
            Pool<T>.Free(obj);
        }
    }

    public static class CommandPool<T> where T : ICommand, new()
    {
        public static T Get<T1>(T1 val)
        {
            var asEasyInit = (IEasyInit<T, T1>)Get();
            return asEasyInit.Init(val);
        }
        public static T Get()
        {
            return CommandPools.Get<T>();
        }
    }

}
