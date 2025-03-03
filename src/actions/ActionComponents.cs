using System;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial struct AssetListComponent : IEntityLL
    {
        EntityId IEntityLL.Next => Next;
    }

    public partial struct ActionPredicateChildComponent : IEntityLL
    {
        EntityId IEntityLL.Next => Next;
    }

    public partial class ActionComponentBlueprint
    {
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _actionComponent.CostsAction = json.TryGetProperty("costs_action", out var cap) ? cap.GetBoolean(): false;
            _actionComponent.RequiresSource = json.TryGetProperty("requires_source", out var rsp) ? rsp.GetBoolean() : false;
            _actionComponent.Cooldown = json.TryGetProperty("cooldown", out var cdp) ? cdp.GetInt32() : 0;
            _actionComponent.CooldownInverted = json.TryGetProperty("cooldown_inverted", out var cdip) ? cdip.GetBoolean() : false;
        }
    }

    public partial class ActionPredicatesComponentBlueprint
    {
        private List<AssetID> _predicates = new List<AssetID>();
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            if (json.TryGetProperty("generic_predicate", out var prop))
                _actionPredicatesComponent.GenericPredicate = prop.GetAsset(deps);

            var preds = json.GetProperty("predicates").EnumerateArray();
            foreach (var pred in preds)
            {
                _predicates.Add(pred.GetAsset(deps));
            }
        }

        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            ActionPredicatesComponent comp = _actionPredicatesComponent;
            if (_predicates.Count > 0)
            {
                EntityId curr = default;
                foreach (var pred in _predicates)
                {
                    EntityId child = deps.Registry.CreateEntity();
                    deps.Registry.AddComponent(child, new ActionPredicateChildComponent
                    {
                        Next = curr,
                        Predicate = pred
                    });
                    curr = child;
                }
                comp.Head = curr;
            }
            deps.Registry.AddComponent(entity, comp);
        }
    }

    public partial class SpecialActionsComponentBlueprint
    {
        private List<AssetID> _actions = new List<AssetID>();
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            var actions = json.GetProperty("actions").EnumerateArray();
            foreach (var act in actions)
            {
                _actions.Add(act.GetAsset(deps));
            }
        }

        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            SpecialActionsComponent comp = _specialActionsComponent;
            if (_actions.Count > 0)
            {
                EntityId curr = default;
                foreach (var act in _actions)
                {
                    EntityId child = deps.Registry.CreateEntity();
                    deps.Registry.AddComponent(child, new AssetListComponent
                    {
                        Next = curr,
                        Asset = act
                    });
                    curr = child;
                }
                comp.SpecialActionsHead = curr;
            }
            deps.Registry.AddComponent(entity, comp);
        }
    }

    public partial class GainResourcesActionComponentBlueprint
    {
        private ResourceDict _resources;
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _resources = json.GetResourceDict(deps);
        }
        public override void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            EntityId resourceEntity = ResourceUtils.CreateStore(deps.Registry, entity, _resources);
            deps.Registry.AddComponent(entity, new GainResourcesActionComponent { ResourceHead = resourceEntity });
        }
    }
}
