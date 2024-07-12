using Unicorn;

namespace Njord
{
    public class PlayerSystem : NjordSystem
    {
        private Dictionary<PlayerID, EntityId> _players = new Dictionary<PlayerID, EntityId>();

        public override void OnDirty(NjordGame game)
        {
            _players.Clear();
            var view = game.Registry.View<PlayerComponent>();
            while (view .NextC(out EntityId entity, out PlayerComponent component))
            {
                _players[component.ID] = entity;
            }
        }

        public override void Start(NjordGame game)
        {
            for (int i = 0; i < game.Settings.NumPlayers; i++)
            {
                EntityId entity = game.Registry.CreateEntity();
                EntityId resourceEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(entity, new PlayerComponent
                {
                    Faction = StringID.None,
                    HQPosition = new MapPosition(-1, -1),
                    ID = new PlayerID((uint)(i + 1)),
                    Name = game.StringRegistry.GetId("player " + (i + 1)),
                    ResourceEntity = resourceEntity,
                });

                EntityId tail = EntityId.None;
                EntityId curr = EntityId.None;
                foreach (var resource in game.Assets.FindAssetsOfType<NjordResource>())
                {
                    curr = game.Registry.CreateEntity();
                    game.Registry.AddComponent(curr, new ResourceStoreChildComponent
                    {
                        Amount = Fix64.Zero,
                        Owner = entity,
                        Resource = resource.AssetNameID,
                        Next = tail
                    });
                    tail = curr;
                }

                game.Registry.AddComponent(resourceEntity, new ResourceStoreComponent { ResourcesListHead = curr });
            }
            game.SetDirty();
        }

        public EntityId GetPlayer(PlayerID id)
        {
            return _players[id];
        }
    }
}
