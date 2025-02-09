using Unicorn;

namespace Njord
{
    public class PlayerSystem : NjordSystem
    {
        private Dictionary<PlayerID, EntityId> _players = new Dictionary<PlayerID, EntityId>();

        // TODO: just do this onestart?
        public override void OnDirty(NjordGame game)
        {
            _players.Clear();
            var view = game.Registry.View<PlayerComponent>();
            while (view .NextC(out EntityId entity, out PlayerComponent component))
            {
                _players[component.ID] = entity;
            }
        }

        public override void SetupGame(NjordGame game)
        {
            for (int i = 0; i < game.Settings.NumPlayers; i++)
            {
                EntityId entity = game.Registry.CreateEntity();
                

                EntityId tail = EntityId.None;
                EntityId curr = EntityId.None;
                foreach (var resource in game.Assets.FindAssetsOfType<NjordResource>())
                {
                    curr = game.Registry.CreateEntity();
                    game.Registry.AddComponent(curr, new ResourceStoreChildComponent
                    {
                        Amount = Fix64.Zero,
                        Owner = entity,
                        Resource = resource.AssetID,
                        Next = tail
                    });
                    if ((resource.Flags & ResourceFlags.ResetsOnRoundEnd) != 0)
                        game.Registry.AddComponent<ResetOnRoundEndComponent>(curr);
                    if ((resource.Flags & ResourceFlags.TradesImplicitly) != 0)
                        game.Registry.AddComponent<TradesImplicitlyComponent>(curr);

                    tail = curr;
                }

                game.Registry.AddComponent(entity, new PlayerComponent
                {
                    Faction = AssetID.None,
                    HQPosition = new MapPosition(-1, -1),
                    ID = new PlayerID((uint)(i + 1)),
                    ResourceEntity = curr,
                });
            }
            game.SetDirty();
        }

        public static EntityId GetPlayerEntity(NjordGame game, PlayerID player)
        {
            return game.GetService<PlayerSystem>()._players[player];
        }
        public static PlayerComponent GetPlayerComponent(NjordGame game, PlayerID player)
        {
            EntityId entity = GetPlayerEntity(game, player);
            return game.Registry.GetComponent<PlayerComponent>(entity);
        }
        public static unsafe PlayerComponent* GetPlayerComponentPtr(NjordGame game, PlayerID player)
        {
            EntityId entity = GetPlayerEntity(game, player);
            return game.Registry.GetComponentPtr<PlayerComponent>(entity);
        }

        public static EntityId GetLocalPlayerEntity(NjordGame game)
        {
            return GetPlayerEntity(game, game.LocalPlayer);
        }
        public static PlayerComponent GetLocalPlayerComponent(NjordGame game)
        {
            EntityId entity = GetLocalPlayerEntity(game);
            return game.Registry.GetComponent<PlayerComponent>(entity);
        }
        public static unsafe PlayerComponent* GetLocalPlayerComponentPtr(NjordGame game)
        {
            EntityId entity = GetLocalPlayerEntity(game);
            return game.Registry.GetComponentPtr<PlayerComponent>(entity);
        }
    }
}
