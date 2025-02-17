using LiteNetLib;
using System.Reflection;
using Unicorn;

namespace Njord
{
    public partial class NjordServer : NetBase
    {
        private NjordSettings _settings;
        public NjordServer(NjordSettings settings)
        {
            _settings = settings;
        }

        private static bool _staticInitializersCalled = false;

        private class LoadtimeDependencies : ILoadtimeDependencyHolder
        {
            public TagRegistry TagRegistry { get; set; }

            public AssetDatabase Assets { get; set; }
        }

        private WorldMap _map;

        private int _readiedCount = 0;
        private PlayerID _playerID = new PlayerID(1);

        private Dictionary<PlayerID, int> _playerToPeer = new Dictionary<PlayerID, int>();
        private Dictionary<int, PlayerID> _peerToPlayer = new Dictionary<int, PlayerID>();

        private NjordGame _game;
        private WriteSerializer _writerSerializer;
        private ReadSerializer _readerSerializer;

        private bool _started = false;


        private Dictionary<PlayerID, CommandList> _roundCommands = new Dictionary<PlayerID, CommandList>();

        public override void _Ready()
        {
            base._Ready();
            _net.Start(Port);
            _listener.ConnectionRequestEvent += ConnectionRequested;
            _listener.PeerConnectedEvent += PeerConnected;

            _writerSerializer = new WriteSerializer();
            _writerSerializer.Initialize(1024 * 32, true);
            _readerSerializer = new ReadSerializer();

            AddListener<ReadyToStartMessage>(OnReady);
            AddListener<CommandMessage>(OnCommand);
            AddListener<CommandListMessage>(OnCommands);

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

            // 2. Load data
            LoadtimeDependencies loadDeps = new LoadtimeDependencies();
            loadDeps.Assets = new AssetDatabase();
            loadDeps.TagRegistry = new TagRegistry();

            DataParser.LoadAll("data/", loadDeps);

            // 3. Map tag constants and resource constants init
            MapTagConstants.Init(loadDeps);
            ResourceConstants.Init(loadDeps);

            // 4. Map gen
            Random random = new Random();
            MapGenSettings mapGenSettings = loadDeps.Assets.GetSingleton<MapGenSettings>();
            GeneratingMap generatingMap = new GeneratingMap(mapGenSettings, random, loadDeps);

            foreach (AssetID featureGeneratorID in mapGenSettings.OrderedFeatureGenerators)
            {
                FeatureGenerator generator = loadDeps.Assets.GetAsset<FeatureGenerator>(featureGeneratorID);
                generator.Apply(generatingMap);
            }

            _map = generatingMap.Data;

            _game = new NjordGame(_settings, loadDeps, _map, -1);
            ClientGameRunner.RegisterSystems(_game);

            _game.Initialize();
            _game.SetupGame();
            _game.Start();
        }

        private void PeerConnected(NetPeer peer)
        {
            _writerSerializer.Reset();
            GameSetupMessage.Serialize(_writerSerializer, _settings, _map.GetData(), null);
            _playerID.Serialize(_writerSerializer);

            _playerToPeer.Add(_playerID, peer.Id);
            _peerToPlayer.Add(peer.Id, _playerID);

            _playerID = _playerID.Next();
            Buffer buffer = BufferPool.Get(_writerSerializer.Position);
            System.Buffer.BlockCopy(_writerSerializer.GetData(), 0, buffer.Data, 0, _writerSerializer.Position);
            SendRawMessage(new GameSetupMessage { Data = buffer, Len = _writerSerializer.Position }, peer.Id);
        }

        private void ConnectionRequested(ConnectionRequest request)
        {
            request.AcceptIfKey("test");
        }

        private void OnReady(ReadyToStartMessage message)
        {
            _readiedCount++;
            if (_readiedCount >= _settings.NumPlayers)
            {
                Broadcast(new GameStartMessage());
                _started = true;
            }
        }

        private void OnCommand(CommandMessage message) 
        {
            if (message.Command.Validate(_game, message.Player) == ValidationResult.Success)
            {
                message.Command.Execute(_game, message.Player);
                CommandMessage copy = new CommandMessage { Command = message.Command.ReWrap(), Player = message.Player };
                Broadcast(copy);
            }
        }

        private void OnCommands(CommandListMessage message)
        {
            _roundCommands.Add(message.Player, Pool<CommandList>.Get().AddRange(message.Commands));

            if (_roundCommands.Count == _settings.NumPlayers)
            {
                foreach (var kvp in _roundCommands)
                {
                    for (int i = 0; i < kvp.Value.Count; i++)
                    {
                        kvp.Value[i].Execute(_game, kvp.Key);
                    }
                    Broadcast(new CommandListMessage { Commands = kvp.Value, Player = kvp.Key });
                }
                _game.RoundEnd();
                _game.RoundStart();

                Broadcast(new RoundEndMessage());
                _roundCommands.Clear();
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_started)
            {
                _game.Tick();
            }
        }

    }
}
