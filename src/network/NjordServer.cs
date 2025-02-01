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
        private int _playerId = 1;

        public override void _Ready()
        {
            base._Ready();
            _net.Start(Port);
            _listener.ConnectionRequestEvent += ConnectionRequested;
            _listener.PeerConnectedEvent += PeerConnected;

            AddListener<ReadyToStartMessage>(OnReady);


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
                SendMessage(message, peer.Id);
            }
        }

        private void PeerConnected(NetPeer peer)
        {
            WriteSerializer writer = new WriteSerializer();
            writer.Initialize(1024 * 32, true);
            GameSetupMessage.Serialize(writer, _settings, _map.GetData(), null);
            writer.Serialize(ref _playerId);
            _playerId++;
            Buffer buffer = BufferPool.Get(writer.Position);
            System.Buffer.BlockCopy(writer.GetData(), 0, buffer.Data, 0, writer.Position);
            SendMessage(new GameSetupMessage { Buffer = buffer }, peer.Id);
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
    }
}
