using System.Reflection;
using Unicorn;

namespace Njord
{
    public struct NjordSettings
    {
        public int MaxEntities;
        public Fix64 DeltaTime;
        public Fix64 PreGamePauseDuration;
        public Fix64 BiddingTimeMax;
        public Fix64 BiddingTimeMin;
        public Fix64 BiddingTimeDeltaPerBid;
        public Fix64 FactionSelectTime;
        public Fix64 RoundTime;
    }
    public class NjordGame
    {
        public static NjordGame Instance { get; private set; }

        private static bool _staticInitializersCalled = false;

        private bool _dirty = false;

        private EntityRegistry _registry;
        private DependencyInjector _dependencies;
        private StringRegistry _stringRegistry;
        private AssetDatabase _assetDatabase;
        private List<NjordSystem> _systems;

        public DependencyInjector Dependencies { get { return _dependencies; } }
        public Fix64 DeltaTime { get; private set; }
        public EntityRegistry Registry { get { return _registry; } }
        public NjordSettings Settings { get; }
        public AssetDatabase Assets { get { return _assetDatabase; } }
        public StringRegistry StringRegistry { get {  return _stringRegistry; } }

        public event Action<NjordGame> Dirty;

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

            Settings = settings;

            DeltaTime = settings.DeltaTime;

            _registry = new EntityRegistry(settings.MaxEntities);
            _dependencies = new DependencyInjector();
            _stringRegistry = new StringRegistry();
            _assetDatabase = new AssetDatabase();

            _dependencies.RegisterDependency(_registry);
            _dependencies.RegisterDependency(_stringRegistry);
            _dependencies.RegisterDependency(_assetDatabase);
            _dependencies.Connect();

            _systems = new List<NjordSystem>();

            MapTagConstants.Init(_stringRegistry);

            Instance = this;
        }

        public EntityId CreateEntity(StringID blueprintId)
        {
            EntityBlueprint blueprint = _assetDatabase.GetAsset<EntityBlueprint>(blueprintId);
            Entity entity = blueprint.CreateEntity(_registry);
            return entity.Id;
        }

        public void Initialize()
        {
            foreach (var singletonAsset in _assetDatabase.GetSingletons())
            {
                _dependencies.RegisterDependency(singletonAsset, singletonAsset.GetType());
            }

            _dependencies.Connect();

            _dependencies.Init();

            for (int i = 0; i < 4; i++)
            {
                EntityId entity = _registry.CreateEntity();
                _registry.AddComponent(entity, new PlayerComponent
                {
                    Faction = StringID.None,
                    HQPosition = new MapPosition(-1, -1),
                    ID = new PlayerID((uint)(i + 1)),
                    Name = _stringRegistry.GetId("player " + i),
                    ResourceEntity = EntityId.None,
                });
            }

            //_systems.Setup();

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

        public void RunCommand<T>(T command, PlayerID player) where T:  ICommand
        {
            _dirty = false;
            command.Execute(this, player);
            if (_dirty)
                Dirty?.Invoke(this);
        }

        public void RegisterDependency<T>(T dep)
        {
            _dependencies.RegisterDependency(dep);
        }

        public void RegisterSystem<T>(T system) where T : NjordSystem
        {
            _systems.Add(system);
            _dependencies.RegisterDependency(system);
        }

        public void Start()
        {
            _dependencies.Start();
            foreach (var system in _systems)
                system.Start(this);
        }

        public void SetDirty()
        {
            _dirty = true;
        }

        public void Tick()
        {
            _dirty = false;
            foreach (var system in _systems)
                system.Tick(this);

            if (_dirty)
                Dirty?.Invoke(this);
        }

    }
}
