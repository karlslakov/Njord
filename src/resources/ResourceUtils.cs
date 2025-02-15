using System.ComponentModel;
using Unicorn;

namespace Njord
{
    public static class ResourceUtils
    {
        public unsafe static EntityId CreateStore(EntityRegistry registry, EntityId owner, ResourceDict resources)
        {           
            EntityId tail = EntityId.None;
            EntityId curr = EntityId.None;
            foreach (var kvp in resources)
            {
                curr = registry.CreateEntity();
                registry.AddComponent(curr, new ResourceStoreChildComponent
                {
                    Amount = kvp.Value,
                    Owner = owner,
                    Resource = kvp.Key,
                    Next = tail
                });
                tail = curr;
            }

            return curr;
        }

        public static void AccumulateResources<T>(NjordGame game, EntityId entity, ResourceDict resources) where T : unmanaged, IHaveResourcesComponent
        {
            if (!game.Registry.HasComponent<T>(entity))
                return;

            T component = game.Registry.GetComponent<T>(entity);
            AccumulateResources(game, component.ResourceEntity, resources);
        }
        public static void AccumulateResources(NjordGame game, EntityId resourceEntity,  ResourceDict resources)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);

            while (iter.NextC(out _, out ResourceStoreChildComponent storeComponent))
            {
                resources[storeComponent.Resource] = storeComponent.Amount;
            }
        }

        public unsafe static void AddResources(NjordGame game, EntityId resourceEntity, ResourceDict resources)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                if (resources.TryGetValue(component->Resource, out Fix64 toAdd))
                    component->Amount += toAdd;
            }
        }

        public unsafe static void AddResources(NjordGame game, EntityId to, EntityId amounts)
        {
            using (Pool<ResourceDict>.Use(out var amountsDict))
            {
                AccumulateResources(game, amounts, amountsDict);
                AddResources(game, to, amountsDict);
            }
        }

        public unsafe static void RemoveResources(NjordGame game, EntityId resourceEntity, ResourceDict resources)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                if (resources.TryGetValue(component->Resource, out Fix64 toAdd))
                {
                    component->Amount -= toAdd;
                }
            }
        }

        public unsafe static void RemoveResources(NjordGame game, EntityId from, EntityId amounts)
        {
            using (Pool<ResourceDict>.Use(out var amountsDict))
            {
                AccumulateResources(game, amounts, amountsDict);
                RemoveResources(game, from, amountsDict);
            }
        }

        public unsafe static void AddResource(NjordGame game, EntityId resourceEntity, AssetID resource, Fix64 amount)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                if (component->Resource == resource)
                {
                    component->Amount += amount;
                    return;
                }
            }
        }

        public unsafe static void RemoveResource(NjordGame game, EntityId resourceEntity, AssetID resource, Fix64 amount)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                if (component->Resource == resource)
                {
                    component->Amount -= amount;
                    return;
                }
            }
        }

        public static unsafe Fix64 GetResource(NjordGame game, EntityId resourceEntity, AssetID resource)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.NextC(out _, out var component))
            {
                if (component.Resource == resource)
                {
                    return component.Amount;
                }
            }

            return (Fix64)0;
        }

        public static unsafe bool HasResources(NjordGame game, EntityId resourceEntity, ResourceDict resources, bool ignoreImplicit = false)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out EntityId childEntity, out var component))
            {
                if (resources.TryGetValue(component->Resource, out Fix64 amount) && component->Amount < amount)
                {
                    if (ignoreImplicit)
                    {
                        if (game.Registry.HasComponent<TradesImplicitlyComponent>(childEntity))
                            continue;
                    }
                    return false;
                }
            }
            return true; // todo -- what if there are resources in the dict that arent' in the entity list?
        }

        public static unsafe bool HasResources(NjordGame game, EntityId store, EntityId cost, bool ignoreImplicit = false)
        {
            using (Pool<ResourceDict>.Use(out var costDict))
            {
                AccumulateResources(game, cost, costDict);
                return HasResources(game, store, costDict, ignoreImplicit);
            }
        }

        public static unsafe bool HasResource(NjordGame game, EntityId resourceEntity, AssetID resource, Fix64 amount)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                if (component->Resource == resource)
                {
                    return component->Amount >= amount;
                }
            }
            return false;
        }

        public static unsafe void PopulateDict(NjordGame game, EntityId resourceEntity, ResourceDict dict)
        {
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
            while (iter.Next(out _, out var component))
            {
                dict.Add(component->Resource, component->Amount);
            }
        }
    }
}
