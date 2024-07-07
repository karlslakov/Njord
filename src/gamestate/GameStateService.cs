using Unicorn;

namespace Njord
{
    public class GameStateService
    {
        [DependencyFlag]
        private EntityRegistry _registry;
        
        private unsafe GameStateComponent* _getGameStateComponent()
        {
            GameStateComponent* component;
            var filter = _registry.View<GameStateComponent>();
            filter.Next(out _, out component);

            if (component == null)
            {
                EntityId entity = _registry.CreateEntity();
                _registry.AddComponent<GameStateComponent>(entity);
                component = _registry.GetComponentPtr<GameStateComponent>(entity);
            }

            return component;
        }

        public unsafe GameState GetGameState()
        {
            return _getGameStateComponent()->State;
        }        
    }
}
