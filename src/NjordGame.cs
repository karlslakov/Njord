using System.Reflection;
using Unicorn;

namespace Njord
{
    public struct NjordSettings
    {
        public int MaxEntities;
    }
    public class NjordGame
    {
        public static NjordGame Instance { get; private set; }

        private static bool _staticInitializersCalled = false;

        private EntityRegistry _registry;
        private DependencyInjector _dependencies;
        private SystemsContainer _systems;
        private StringRegistry _stringRegistry;
        private AssetDatabase _assetDatabase;
        private TimeService _timeService;

        public DependencyInjector Dependencies { get { return _dependencies; } }

        public NjordGame(NjordSettings settings)
        {
            if (!_staticInitializersCalled)
            {
                Type[] initializers = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => x.Name == "UnicornInitializer").ToArray();

                foreach (Type type in initializers)
                {
                    MethodInfo? init = type.GetMethod("Init", BindingFlags.Static | BindingFlags.Public);
                    init?.Invoke(null, null);
                }
                _staticInitializersCalled = true;
            }

            _registry = new EntityRegistry(settings.MaxEntities);
            _dependencies = new DependencyInjector();
            _systems = new SystemsContainer();
            _stringRegistry = new StringRegistry();
            _assetDatabase = new AssetDatabase();
            _timeService = new TimeService();

            _dependencies.RegisterDependency(_registry);
            _dependencies.RegisterDependency(_stringRegistry);
            _dependencies.RegisterDependency(_assetDatabase);
            _dependencies.RegisterDependency(_timeService);
            _dependencies.Connect();

            MapTagConstants.Init(_stringRegistry);

            Instance = this;
        }

        public void Initialize()
        {
            foreach (var singletonAsset in _assetDatabase.GetSingletons())
            {
                _dependencies.RegisterDependency(singletonAsset, singletonAsset.GetType());
            }

            _dependencies.Connect();

            _dependencies.Init();

            _systems.Setup();

            _dependencies.LateInit();
        }

        public void LoadData(string path)
        {
            DataParser.LoadAll(path, _assetDatabase, _stringRegistry);
        }

        public void GenerateMap()
        {
            Random random = new Random();
            MapGenSettings settings = _assetDatabase.GetSingleton<MapGenSettings>();
            GeneratingMap generatingMap = new GeneratingMap(settings, random, _stringRegistry, _assetDatabase);

            foreach (StringID featureGeneratorID in settings.OrderedFeatureGenerators)
            {
                FeatureGenerator generator = _assetDatabase.GetAsset<FeatureGenerator>(featureGeneratorID);
                generator.Apply(generatingMap);
            }

            _dependencies.RegisterDependency(generatingMap.Data);
        }

        public void RegisterDependency<T>(T dep)
        {
            _dependencies.RegisterDependency(dep);
        }

        public void RegisterSystem<T>(T system) where T : SystemBase
        {
            _systems.RegisterSystem(system);
            _dependencies.RegisterDependency(system);
        }

        public void Start()
        {
            _dependencies.Start();
            _systems.OnStart();
        }

        public void Tick(Fix64 deltatime)
        {
            _timeService.DeltaTime = deltatime;
            _systems.Tick();
        }

    }
}
