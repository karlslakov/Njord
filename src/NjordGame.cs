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
        public int NumPlayers;
    }
    public class NjordGame : ISerializable, IRuntimeDependencyHolder
    {
        public static NjordGame Verified { get; set; }
        public static NjordGame Pres { get; set; }

        private bool _dirty = false;

        private EntityRegistry _registry;
        private ServiceContainer _services;
        private TagRegistry _tagRegistry;
        private AssetDatabase _assetDatabase;
        private List<NjordSystem> _systems;
        private WorldMap _worldMap;

        public Fix64 DeltaTime { get; private set; }
        public EntityRegistry Registry { get { return _registry; } }
        public NjordSettings Settings { get; }
        public AssetDatabase Assets { get { return _assetDatabase; } }
        public TagRegistry TagRegistry { get {  return _tagRegistry; } }
        public PlayerID LocalPlayer { get { return new PlayerID(1); } }
        public WorldMap Map { get { return _worldMap; } }


        public event Action<NjordGame> Dirty;

        public NjordGame(NjordSettings settings, ILoadtimeDependencyHolder loadDeps, WorldMap map)
        {
            Settings = settings;

            DeltaTime = settings.DeltaTime;

            _registry = new EntityRegistry(settings.MaxEntities);
            _services = new ServiceContainer();
            _tagRegistry = loadDeps.TagRegistry;
            _assetDatabase = loadDeps.Assets;
            _worldMap = map;

           _systems = new List<NjordSystem>();
        }

        public EntityId CreateEntity(AssetID blueprintId)
        {
            EntityBlueprint blueprint = _assetDatabase.GetAsset<EntityBlueprint>(blueprintId);
            return blueprint.CreateEntity(this);
        }

        public void Initialize()
        {
            foreach (var singletonAsset in _assetDatabase.GetSingletons())
            {
                _services.RegisterService(singletonAsset, singletonAsset.GetType());
            }

            _services.Init();
        }

        // used only once, ie. doesn't run on load. used for creating entities/etc.
        public void SetupGame()
        {
            foreach (var system in _systems)
                system.SetupGame(this);
            Clean();
        }

        public void Start()
        {
            _services.Start();
            foreach (var system in _systems)
                system.Start(this);
            Clean();
        }

        public void RunCommand<T>(T command) where T : ICommand
        {
            RunCommand(command, LocalPlayer);
        }
        public void RunCommand<T>(T command, PlayerID player) where T : ICommand
        {
            command.Execute(this, player);
            Clean();
        }

        public void Clean()
        {
            if (!_dirty) return;

            while (_dirty)
            {
                _dirty = false;
                foreach (var system in _systems)
                    system.OnDirty(this);
            }
            Dirty?.Invoke(this);
        }

        public void RegisterDependency<T>(T dep)
        {
            _services.RegisterService(dep);
        }

        public void RegisterSystem<T>(T system) where T : NjordSystem
        {
            _systems.Add(system);
            _services.RegisterService(system);
        }

        public void SetDirty()
        {
            _dirty = true;
        }

        public void Tick()
        {
            foreach (var system in _systems)
                system.Tick(this);
            Clean();
        }

        public void RoundEnd()
        {
            foreach (var system in _systems)
                system.RoundEnd(this);
            Clean();
        }

        public void RoundStart()
        {
            foreach (var system in _systems)
                system.RoundStart(this);
            Clean();
        }

        public void Serialize(ISerializer serializer)
        {
            // Only serialize Registry
            Registry.Serialize(serializer);
        }

        public T GetService<T>()
        {
            return _services.Get<T>();
        }
    }
}
