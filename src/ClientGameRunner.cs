using Godot;
using System.Reflection;
using Unicorn;

namespace Njord
{
    public partial class ClientGameRunner : Node
    {
        public static ClientGameRunner Instance { get; private set; }
        
        public static readonly Fix64 WaitTimeMulti = (Fix64)0.1;
        private static bool _staticInitializersCalled = false;

        public CommandList RoundCommands { get; } = new CommandList();
        private bool _isStarted = false;

        public event Action RoundCommandsUpdated;

        public static readonly NjordSettings DefaultSettings = new NjordSettings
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
            NjordSettings settings = DefaultSettings;
            int localPlayer = 1;
            if (GameStartSettings.GameSetupData == null)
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
                ReadSerializer reader = new ReadSerializer();
                reader.Read(GameStartSettings.GameSetupData.Data);
                GameSetupMessage.Deserialize(reader, out settings, out var mapData, out var registry); // TODO: use registry
                reader.Serialize(ref localPlayer);
                map = new WorldMap(mapData.Tiles, mapData.Width, mapData.Height, mapData.Rivers, loadDeps);
            }

            // 5. Create verified and pres NjordGames
            NjordGame verified = new NjordGame(settings, loadDeps, map, localPlayer);
            NjordGame pres = new NjordGame(settings, loadDeps, map, localPlayer);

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

            if (GameStartSettings.IsSinglePlayer)
            {
                _isStarted = true;
            }
            else
            {
                NjordClient.Instance.AddListener<GameStartMessage>(x =>
                {
                    _isStarted = true;
                });
                NjordClient.Instance.SendMessage(new ReadyToStartMessage());
            }
        }

        public void RunCommand<T>(T command) where T : ICommand
        {
            if (command.Validate(NjordGame.Pres, NjordGame.Pres.LocalPlayer) == ValidationResult.Success)
            {
                if (GameStateSystem.GetGameState(NjordGame.Pres) == GameState.ActiveRound)
                {
                    RoundCommands.Add(command);
                    NjordGame.Pres.RunCommand(command, NjordGame.Pres.LocalPlayer);
                    RoundCommandsUpdated?.Invoke();
                    return;
                }
                NjordGame.Pres.RunCommand(command, NjordGame.Pres.LocalPlayer);

                if (GameStartSettings.IsSinglePlayer)
                    NjordGame.Verified.RunCommand(command, NjordGame.Verified.LocalPlayer);
                else
                    NjordClient.Instance.SendMessage(new CommandMessage { Command = ICommandWrapper.Wrap(command), Player = NjordGame.Pres.LocalPlayer });
            }
        }

        public void RunCommand(EndTurnCommand command)
        {
            if (GameStateSystem.GetGameState(NjordGame.Pres) == GameState.ActiveRound)
            {
                if (GameStartSettings.IsSinglePlayer)
                {
                    for (int i = 0; i < RoundCommands.Count; i++)
                    {
                        NjordGame.Verified.RunCommand(RoundCommands[i], NjordGame.Verified.LocalPlayer);
                    }
                    NjordGame.Verified.RunCommand(command, NjordGame.Verified.LocalPlayer);
                    NjordGame.Verified.RoundEnd();
                    NjordGame.Verified.RoundStart();

                    RoundCommands.Clear();
                    RoundCommandsUpdated?.Invoke();

                    ResetPres();
                    
                    return;
                }

                NjordClient.Instance.SendMessage(new CommandListMessage { Commands = Pool<CommandList>.Get().AddRange(RoundCommands), Player = NjordGame.Pres.LocalPlayer });
                RoundCommands.Clear();
                RoundCommandsUpdated?.Invoke();
            }
        }

        public void RecievedServerCommand(ICommandWrapper command, PlayerID player)
        {
            if (command.Validate(NjordGame.Verified, player) != ValidationResult.Success)
                throw new Exception("oh fuck");


            NjordGame.Verified.RunCommand(command, player);
            ResetPres();
            RoundCommandsUpdated?.Invoke();
        }

        public static string GetPlayerName(PlayerID player)
        {
            return $"Player {player.Id}";
        }

        public void Undo(int index)
        {
            RoundCommands.DeleteAfter(index);
            ResetPres();
            for (int i = 0; i < index; i++)
            {
                NjordGame.Pres.RunCommand(RoundCommands[i], NjordGame.Pres.LocalPlayer);
            }
            RoundCommandsUpdated?.Invoke();
        }


        private void RegisterDependencies(NjordGame game)
        {
            
        }

        public static void RegisterSystems(NjordGame game)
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
            WriteSerializer writeSerializer = new WriteSerializer();
            writeSerializer.Initialize(1000, true);
            NjordGame.Verified.Serialize(writeSerializer);


            ReadSerializer readSerializer = new ReadSerializer();
            readSerializer.Read(writeSerializer.GetData()); 

            NjordGame.Pres.Serialize(readSerializer);
            NjordGame.Pres.SetDirty();
            NjordGame.Pres.Clean();
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!_isStarted)
                return;
            NjordGame.Verified.Tick();
            NjordGame.Pres.Tick();
        }
    }
}