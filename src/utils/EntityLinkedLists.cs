using Unicorn;

namespace Njord
{
    public interface IEntityLL : IComponent
    {
        EntityId Next { get; }
    }

    public partial struct ResourceStoreChildComponent : IEntityLL
    {
        EntityId IEntityLL.Next => Next;
    }

    public partial struct ResourceModifierComponent : IEntityLL
    {
        EntityId IEntityLL.Next => Next;
    }

    public static class LLUtils
    {
        public struct EntityLLIterator<T> where T : unmanaged, IEntityLL
        {
            private EntityId _next;
            private NjordGame _game;
            public EntityLLIterator(EntityId next, NjordGame game)
            {
                _next = next;
                _game = game;
            }

            public bool NextC(out EntityId entity, out T component)
            {
                if (!_game.Registry.HasComponent<T>(_next))
                {
                    entity = default(EntityId);
                    component = default(T);
                    return false;
                }

                component = _game.Registry.GetComponent<T>(_next);
                entity = _next;
                _next = component.Next;
                return true;
            }

            public unsafe bool Next(out EntityId entity, out T* component)
            {
                if (!_game.Registry.HasComponent<T>(_next))
                {
                    entity = default(EntityId);
                    component = null;
                    return false;
                }

                component = _game.Registry.GetComponentPtr<T>(_next);
                entity = _next;
                _next = component->Next;
                return true;
            }
        }

        public static EntityLLIterator<T> IterateEntityList<T>(this NjordGame game, EntityId head) where T : unmanaged, IEntityLL
        {
            return new EntityLLIterator<T>(head, game);
        }

    }
}
