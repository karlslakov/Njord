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

            public (Fix64, Fix64) Aggregate<T>() where T : unmanaged, IModificationComponent, IComponent
            {
                var view = _game.Registry.View<T>();
                Fix64 addMod = Fix64.Zero;
                Fix64 mulMod = Fix64.One;
                while (view.NextC(out EntityId entity, out T modComponent))
                {
                    if (_game.Registry.HasComponent<FilterByPlayerComponent>(entity))
                    {
                        if (!_player.HasValue)
                            continue;
                        if (_player.Value != _game.Registry.GetComponent<FilterByPlayerComponent>(entity).Player)
                            continue;
                    }

                    if (_game.Registry.HasComponent<FilterByPredicateComponent>(entity))
                    {
                        if (!_position.HasValue)
                            continue;
                        Predicate predicate = _game.Assets.GetAsset<Predicate>(_game.Registry.GetComponent<FilterByPredicateComponent>(entity).Predicate);
                        if (!predicate.Passes(_game, _position.Value, _player.Value)) // using invalid player if player not specified .. is that ok?
                            continue;
                    }

                    addMod += modComponent.MulMod;
                    mulMod += modComponent.MulMod;
                }

                return (addMod, mulMod);
            }
        }




        public override void OnDirty(NjordGame game)
        {

        }
    }
}
