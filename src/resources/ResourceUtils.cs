
using System.ComponentModel;
using Unicorn;

namespace Njord
{
    public static class ResourceUtils
    {
        public unsafe static void AddResources(NjordGame game, EntityId resourceEntity, ResourceDict resources)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                if (resources.TryGetValue(component->Resource, out Fix64 toAdd))
                {
                    component->Amount += toAdd;
                }
                next = component->Next;
            }
        }
    }
}
