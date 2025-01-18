using Godot;
using System.Reflection;
using Unicorn;

namespace Njord
{
    public partial class ClientGameRunner : Node
    {
        public static ClientGameRunner Instance { get; private set; }
        
        static readonly Fix64 WaitTimeMulti = (Fix64)0.1;
        private static bool _staticInitializersCalled = false;

        public List<ICommand> RoundCommands { get; } = new List<ICommand>();


        private static readonly NjordSettings _settings = new NjordSettings
        {
            MaxEntities = 2000,
            DeltaTime = (Fix64)(1f / (float)Engine.PhysicsTicksPerSecond),

            PreGamePauseDuration = (Fix64)30 * WaitTimeMulti,
            BiddingTimeMax = (Fix64)10 * WaitTimeMulti,
            BiddingTimeMin = (Fix64)2,
            BiddingTimeDeltaPerBid = (Fix64)1,
            RoundTime = (Fix64)180,
            FactionSelectTime = (Fix64)30,
            NumPlayers = 1
        };


        private class LoadtimeDependencies : ILoadtimeDependencyHolder
        {
            public TagRegistry TagRegistry { get; set; }

            public AssetDatabase Assets { get; set; }
        }

        public override void _Ready()
        {
            // 1. Run unicorn intializers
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
            // ---------------------------

            Instance = this;

            // 2. Load data
            LoadtimeDependencies loadDeps = new LoadtimeDependencies();
            loadDeps.Assets = new AssetDatabase();
            loadDeps.TagRegistry = new TagRegistry();

            DataParser.LoadAll("data/", loadDeps);

            // 3. Map tag constants and resource constants init
            MapTagConstants.Init(loadDeps);
            ResourceConstants.Init(loadDeps);

            // 4. Map gen
            WorldMap map = null;
            if (GameStartSettings.MapData.Tiles == null)
            {
                Random random = new Random();
                MapGenSettings mapGenSettings = loadDeps.Assets.GetSingleton<MapGenSettings>();
                GeneratingMap generatingMap = new GeneratingMap(mapGenSettings, random, loadDeps);

                foreach (AssetID featureGeneratorID in mapGenSettings.OrderedFeatureGenerators)
                {
                    FeatureGenerator generator = loadDeps.Assets.GetAsset<FeatureGenerator>(featureGeneratorID);
                    generator.Apply(generatingMap);
                }
                map = generatingMap.Data;
            }
            else
            {
                map = new WorldMap(GameStartSettings.MapData.Tiles, GameStartSettings.MapData.Width, GameStartSettings.MapData.Height, GameStartSettings.MapData.Rivers, loadDeps);
            }

            // 5. Create verified and pres NjordGames
            NjordGame verified = new NjordGame(_settings, loadDeps, map);
            NjordGame pres = new NjordGame(_settings, loadDeps, map);

            RegisterDependencies(verified);
            RegisterSystems(verified);
            RegisterDependencies(pres);
            RegisterSystems(pres);

            NjordGame.Verified = verified;
            NjordGame.Pres = pres;

            verified.Initialize();
            verified.SetupGame();
            verified.Start();

            pres.Initialize();
            pres.SetupGame();
            pres.Start();
        }

        public void RunCommand<T>(T command) where T : ICommand
        {
            if (command.Validate(NjordGame.Pres, NjordGame.Pres.LocalPlayer))
            {
                if (GameStateSystem.GetGameState(NjordGame.Pres) == GameState.ActiveRound)
                {
                    RoundCommands.Add(command);
                }
                NjordGame.Pres.RunCommand(command, NjordGame.Pres.LocalPlayer);
            }
        }

        public void Undo(int index)
        {
            ResetPres();
            for (int i = 0; i < index; i++)
            {
                NjordGame.Pres.RunCommand(RoundCommands[i], NjordGame.Pres.LocalPlayer);
            }
            RoundCommands.RemoveRange(index, RoundCommands.Count - index);
        }


        private void RegisterDependencies(NjordGame game)
        {
            
        }

        private void RegisterSystems(NjordGame game)
        {
            game.RegisterSystem(new BuildingsSystem());
            game.RegisterSystem(new ActionsSystem());
            game.RegisterSystem(new GameStateSystem());
            game.RegisterSystem(new AuctionSystem());
            game.RegisterSystem(new PlayerSystem());
            game.RegisterSystem(new MarketSystem());
            game.RegisterSystem(new PropertySystem());
        }

        public void ResetPres()
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            WriteSerializer writeSerializer = new WriteSerializer(writer);

            NjordGame.Verified.Serialize(writeSerializer);

            stream.Position = 0;

            BinaryReader reader = new BinaryReader(stream);
            ReadSerializer readSerializer = new ReadSerializer(reader);

            NjordGame.Pres.Serialize(readSerializer);
            NjordGame.Pres.SetDirty();
            NjordGame.Pres.Clean();
        }

        public override void _PhysicsProcess(double delta)
        {
            NjordGame.Verified.Tick();
            NjordGame.Pres.Tick();
        }
    }
}