using Godot;
using LiteNetLib;
using System.Reflection;
using System.Runtime;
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

        public override void _Ready()
        {
            base._Ready();
            _net.Start(Port);
            _listener.ConnectionRequestEvent += ConnectionRequested;
            _listener.PeerConnectedEvent += PeerConnected;

            AddListener<ReadyToStartMessage>(OnReady);
            AddListener<CommandMessage>(OnCommand);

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
        }

        private void Broadcast<T>(T message) where T : IMessage
        {
            foreach (var peer in _net.ConnectedPeerList)
            {
                SendMessage(message, peer.Id); // TODO: cleanup the freeing logic, this is shit
            }
        }

        private void PeerConnected(NetPeer peer)
        {
            WriteSerializer writer = new WriteSerializer();
            writer.Initialize(1024 * 32, true);
            GameSetupMessage.Serialize(writer, _settings, _map.GetData(), null);
            _playerID.Serialize(writer);

            _playerToPeer.Add(_playerID, peer.Id);
            _peerToPlayer.Add(peer.Id, _playerID);

            _playerID = _playerID.Next();
            Buffer buffer = BufferPool.Get(writer.Position);
            System.Buffer.BlockCopy(writer.GetData(), 0, buffer.Data, 0, writer.Position);
            SendRawMessage(new GameSetupMessage { Data = buffer, Len = writer.Position }, peer.Id);
            BufferPool.Free(buffer);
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
            }
        }

        private void OnCommand(CommandMessage message)
        {
            foreach (var kvp in _playerToPeer)
            {
                if (kvp.Key == message.Player)
                    continue;
                SendMessage(message, kvp.Value);
            }
        }
    }
}
