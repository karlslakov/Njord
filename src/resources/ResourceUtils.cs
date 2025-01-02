using Unicorn;

namespace Njord
{
    public static class ResourceUtils
    {
        public unsafe static EntityId CreateStore(NjordGame game, EntityId owner, ResourceDict resources)
        {
            EntityId resourceEntity = game.Registry.CreateEntity();
            
            EntityId tail = EntityId.None;
            EntityId curr = EntityId.None;
            foreach (var kvp in resources)
            {
                curr = game.Registry.CreateEntity();
                game.Registry.AddComponent(curr, new ResourceStoreChildComponent
                {
                    Amount = kvp.Value,
                    Owner = owner,
                    Resource = kvp.Key,
                    Next = tail
                });
                tail = curr;
            }

            game.Registry.AddComponent(resourceEntity, new ResourceStoreComponent { ResourcesListHead = curr });
            return resourceEntity;
        }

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
        public unsafe static void RemoveResources(NjordGame game, EntityId resourceEntity, ResourceDict resources)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                if (resources.TryGetValue(component->Resource, out Fix64 toAdd))
                {
                    component->Amount -= toAdd;
                }
                next = component->Next;
            }
        }

        // slow. is that ok?
        public unsafe static void RemoveResources(NjordGame game, EntityId from, EntityId amounts)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(amounts);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                RemoveResource(game, from, component->Resource, component->Amount);

                next = component->Next;
            }
        }

        public unsafe static void AddResource(NjordGame game, EntityId resourceEntity, StringID resource, Fix64 amount)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                if (component->Resource == resource)
                {
                    component->Amount += amount;
                    return;
                }
                next = component->Next;
            }
        }
        public unsafe static void RemoveResource(NjordGame game, EntityId resourceEntity, StringID resource, Fix64 amount)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                if (component->Resource == resource)
                {
                    component->Amount -= amount;
                    return;
                }
                next = component->Next;
            }
        }

        public static unsafe Fix64 GetResource(NjordGame game, EntityId resourceEntity, StringID resource)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent resourceStoreChildComponent = game.Registry.GetComponent<ResourceStoreChildComponent>(next);
                if (resourceStoreChildComponent.Resource == resource)
                {
                    return resourceStoreChildComponent.Amount;
                }
                next = resourceStoreChildComponent.Next;
            }

            return (Fix64)0;
        }

        public static unsafe bool HasResources(NjordGame game, EntityId resourceEntity, ResourceDict resources)
        {
            ResourceStoreComponent resourceStoreComponent = game.Registry.GetComponent<ResourceStoreComponent>(resourceEntity);

            EntityId next = resourceStoreComponent.ResourcesListHead;
            while (game.Registry.HasComponent<ResourceStoreChildComponent>(next))
            {
                ResourceStoreChildComponent* component = game.Registry.GetComponentPtr<ResourceStoreChildComponent>(next);
                if (resources.TryGetValue(component->Resource, out Fix64 amount) && component->Amount < amount)
                {
                    return false;
                }
                next = component->Next;
            }
            return true;
        }
    }
}
