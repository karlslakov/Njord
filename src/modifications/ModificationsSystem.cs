using Unicorn;

namespace Njord
{
    public static class ModificationsExt
    {
        public static ModificationsSystem.ModificationsQuery QueryMods(this NjordGame game)
        {
            return new ModificationsSystem.ModificationsQuery(game);
        }
    }

    // is this system needed?
    // sort of a stub in, need to start using it to know if this is how it should be used
    public class ModificationsSystem : NjordSystem
    {
        public struct ModificationsQuery
        {
            private Optional<MapPosition> _position;
            private Optional<PlayerID> _player;

            private NjordGame _game;

            public ModificationsQuery(NjordGame game)
            {
                _position = default;
                _player = default;
                _game = game;
            }

            public ModificationsQuery ByPlayer(PlayerID player)
            {
                _player = new Optional<PlayerID>(player);
                return this;
            }

            public ModificationsQuery ByPosition(MapPosition position)
            {
                _position = new Optional<MapPosition>();
                return this;
            }

            private bool PassesFilter(EntityId entity)
            {
                if (_game.Registry.HasComponent<FilterByPlayerComponent>(entity))
                {
                    if (!_player.HasValue)
                        return false;
                    if (_player.Value != _game.Registry.GetComponent<FilterByPlayerComponent>(entity).Player)
                        return false;
                }

                if (_game.Registry.HasComponent<FilterByPredicateComponent>(entity))
                {
                    if (!_position.HasValue)
                        return false;
                    Predicate predicate = _game.Assets.GetAsset<Predicate>(_game.Registry.GetComponent<FilterByPredicateComponent>(entity).Predicate);
                    if (!predicate.Passes(_game, _player.Value, _position.ToActionTarget())) // using invalid player if player not specified .. is that ok?
                        return false;
                }

                return true;
            }

            public Modifiers Aggregate<T>() where T : unmanaged, IModificationComponent
            {
                var view = _game.Registry.View<T>();
                Modifiers mods = Modifiers.New();

                while (view.NextC(out EntityId entity, out T modComponent))
                {
                    if (!PassesFilter(entity))
                        continue;

                    mods += modComponent.Mods;
                }

                return mods;
            }

            public void AggregateByResource<T>(PerResourceMods perResourceMods) where T:  unmanaged, IPerResourceModificationComponent
            {
                var view = _game.Registry.View<T>();

                while (view.NextC(out EntityId entity, out T modComponent))
                {
                    if (!PassesFilter(entity))
                        continue;

                    EntityId next = modComponent.ResourceEntity;
                    
                    while (_game.Registry.HasComponent<ResourceModifierComponent>(next))
                    {
                        ResourceModifierComponent component = _game.Registry.GetComponent<ResourceModifierComponent>(next);

                        if (!perResourceMods.ContainsKey(component.Resource))
                            perResourceMods.Add(component.Resource, Modifiers.New());

                        perResourceMods[component.Resource] = perResourceMods[component.Resource] + component.Mods;

                        next = component.Next;
                    }
                }
            }
        }




        public override void OnDirty(NjordGame game)
        {

        }
    }
}
