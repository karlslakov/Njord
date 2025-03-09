using Unicorn;
using System;
using System.Text.Json;

namespace Njord
{
    public enum TargetType
    {
        None,
        Position,
        Asset,
        Player,
    }
    public static class TargetTypeSerializerExtensions
    {
        public static void Serialize(ref this TargetType val, ISerializer serializer)
        {
            int x = (int)val;
            serializer.Serialize(ref x);
            val = (TargetType)x;
        }
    }
    public enum TargetSubType
    {
        None,
        Building,
        OwnedProperty,
        Resource,
    }
    public static class TargetSubTypeSerializerExtensions
    {
        public static void Serialize(ref this TargetSubType val, ISerializer serializer)
        {
            int x = (int)val;
            serializer.Serialize(ref x);
            val = (TargetSubType)x;
        }
    }
    public unsafe partial struct TargetFilter
    {
        public TargetType Type;
        public TargetSubType SubType;
        public void Serialize(ISerializer serializer)
        {
            Type.Serialize(serializer);
            SubType.Serialize(serializer);
        }
        public static TargetFilter FromJson(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            TargetFilter value;
            value.Type = Enum.Parse<TargetType>(json.GetProperty("type").GetString());
            value.SubType = Enum.Parse<TargetSubType>(json.GetProperty("sub_type").GetString());
            return value;
}
    }
    public unsafe partial struct ActionComponent : IComponent
    {
        public bool CostsAction;
        public bool RequiresSource;
        public int Cooldown;
        public bool CooldownInverted;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref CostsAction);
            serializer.Serialize(ref RequiresSource);
            serializer.Serialize(ref Cooldown);
            serializer.Serialize(ref CooldownInverted);
        }
    }
    public partial class ActionComponentBlueprintBase : IBlueprintSchema
    {
        protected ActionComponent _actionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _actionComponent.CostsAction = json.GetProperty("costs_action").GetBoolean();
            _actionComponent.RequiresSource = json.GetProperty("requires_source").GetBoolean();
            _actionComponent.Cooldown = json.GetProperty("cooldown").GetInt32();
            _actionComponent.CooldownInverted = json.GetProperty("cooldown_inverted").GetBoolean();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _actionComponent);
        }
    }
    public partial class ActionComponentBlueprint : ActionComponentBlueprintBase { }
    public unsafe partial struct CoolingDownComponent : IComponent
    {
        public int CooldownRemaining;
        public bool IsInverted;
        public EntityId ActionToExecute;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref CooldownRemaining);
            serializer.Serialize(ref IsInverted);
            ActionToExecute.Serialize(serializer);
        }
    }
    public partial class CoolingDownComponentBlueprintBase : IBlueprintSchema
    {
        protected CoolingDownComponent _coolingDownComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _coolingDownComponent.CooldownRemaining = json.GetProperty("cooldown_remaining").GetInt32();
            _coolingDownComponent.IsInverted = json.GetProperty("is_inverted").GetBoolean();
            _coolingDownComponent.ActionToExecute = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _coolingDownComponent);
        }
    }
    public partial class CoolingDownComponentBlueprint : CoolingDownComponentBlueprintBase { }
    public unsafe partial struct BuildBuildingActionComponent : IComponent
    {
        public AssetID Building;
        public void Serialize(ISerializer serializer)
        {
            Building.Serialize(serializer);
        }
    }
    public partial class BuildBuildingActionComponentBlueprintBase : IBlueprintSchema
    {
        protected BuildBuildingActionComponent _buildBuildingActionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _buildBuildingActionComponent.Building = deps.Assets.GetId(json.GetProperty("building").GetString());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _buildBuildingActionComponent);
        }
    }
    public partial class BuildBuildingActionComponentBlueprint : BuildBuildingActionComponentBlueprintBase { }
    public unsafe partial struct PlaceDepositActionComponent : IComponent
    {
        public int Radius;
        public Fix64 CostPerTile;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Radius);
            serializer.Serialize(ref CostPerTile);
        }
    }
    public partial class PlaceDepositActionComponentBlueprintBase : IBlueprintSchema
    {
        protected PlaceDepositActionComponent _placeDepositActionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _placeDepositActionComponent.Radius = json.GetProperty("radius").GetInt32();
            _placeDepositActionComponent.CostPerTile = (Fix64)json.GetProperty("cost_per_tile").GetDecimal();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _placeDepositActionComponent);
        }
    }
    public partial class PlaceDepositActionComponentBlueprint : PlaceDepositActionComponentBlueprintBase { }
    public unsafe partial struct CostComponent : IComponent
    {
        public EntityId ResourceEntity;
        public void Serialize(ISerializer serializer)
        {
            ResourceEntity.Serialize(serializer);
        }
    }
    public partial class CostComponentBlueprintBase : IBlueprintSchema
    {
        protected CostComponent _costComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _costComponent.ResourceEntity = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _costComponent);
        }
    }
    public partial class CostComponentBlueprint : CostComponentBlueprintBase { }
    public unsafe partial struct ActionPredicatesComponent : IComponent
    {
        public AssetID GenericPredicate;
        public EntityId Head;
        public void Serialize(ISerializer serializer)
        {
            GenericPredicate.Serialize(serializer);
            Head.Serialize(serializer);
        }
    }
    public partial class ActionPredicatesComponentBlueprintBase : IBlueprintSchema
    {
        protected ActionPredicatesComponent _actionPredicatesComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _actionPredicatesComponent.GenericPredicate = deps.Assets.GetId(json.GetProperty("generic_predicate").GetString());
            _actionPredicatesComponent.Head = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _actionPredicatesComponent);
        }
    }
    public partial class ActionPredicatesComponentBlueprint : ActionPredicatesComponentBlueprintBase { }
    public unsafe partial struct ActionPredicateChildComponent : IComponent
    {
        public AssetID Predicate;
        public TargetFilter Filter;
        public EntityId Next;
        public void Serialize(ISerializer serializer)
        {
            Predicate.Serialize(serializer);
            Filter.Serialize(serializer);
            Next.Serialize(serializer);
        }
    }
    public partial class ActionPredicateChildComponentBlueprintBase : IBlueprintSchema
    {
        protected ActionPredicateChildComponent _actionPredicateChildComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _actionPredicateChildComponent.Predicate = deps.Assets.GetId(json.GetProperty("predicate").GetString());
            _actionPredicateChildComponent.Filter = TargetFilter.FromJson(json.GetProperty("filter"), deps);
            _actionPredicateChildComponent.Next = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _actionPredicateChildComponent);
        }
    }
    public partial class ActionPredicateChildComponentBlueprint : ActionPredicateChildComponentBlueprintBase { }
    public unsafe partial struct SpecialActionsComponent : IComponent
    {
        public EntityId SpecialActionsHead;
        public void Serialize(ISerializer serializer)
        {
            SpecialActionsHead.Serialize(serializer);
        }
    }
    public partial class SpecialActionsComponentBlueprintBase : IBlueprintSchema
    {
        protected SpecialActionsComponent _specialActionsComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _specialActionsComponent.SpecialActionsHead = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _specialActionsComponent);
        }
    }
    public partial class SpecialActionsComponentBlueprint : SpecialActionsComponentBlueprintBase { }
    public unsafe partial struct AssetListComponent : IComponent
    {
        public AssetID Asset;
        public EntityId Next;
        public void Serialize(ISerializer serializer)
        {
            Asset.Serialize(serializer);
            Next.Serialize(serializer);
        }
    }
    public partial class AssetListComponentBlueprintBase : IBlueprintSchema
    {
        protected AssetListComponent _assetListComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _assetListComponent.Asset = deps.Assets.GetId(json.GetProperty("asset").GetString());
            _assetListComponent.Next = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _assetListComponent);
        }
    }
    public partial class AssetListComponentBlueprint : AssetListComponentBlueprintBase { }
    public unsafe partial struct GainResourcesActionComponent : IComponent
    {
        public EntityId ResourceHead;
        public void Serialize(ISerializer serializer)
        {
            ResourceHead.Serialize(serializer);
        }
    }
    public partial class GainResourcesActionComponentBlueprintBase : IBlueprintSchema
    {
        protected GainResourcesActionComponent _gainResourcesActionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _gainResourcesActionComponent.ResourceHead = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _gainResourcesActionComponent);
        }
    }
    public partial class GainResourcesActionComponentBlueprint : GainResourcesActionComponentBlueprintBase { }
    public unsafe partial struct CreateEntityActionComponent : IComponent
    {
        public AssetID EntityBlueprint;
        public void Serialize(ISerializer serializer)
        {
            EntityBlueprint.Serialize(serializer);
        }
    }
    public partial class CreateEntityActionComponentBlueprintBase : IBlueprintSchema
    {
        protected CreateEntityActionComponent _createEntityActionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _createEntityActionComponent.EntityBlueprint = deps.Assets.GetId(json.GetProperty("entity_blueprint").GetString());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _createEntityActionComponent);
        }
    }
    public partial class CreateEntityActionComponentBlueprint : CreateEntityActionComponentBlueprintBase { }
    public unsafe partial struct CreateModifierActionComponent : IComponent
    {
        public AssetID ModifierEntity;
        public bool FilterByOwner;
        public void Serialize(ISerializer serializer)
        {
            ModifierEntity.Serialize(serializer);
            serializer.Serialize(ref FilterByOwner);
        }
    }
    public partial class CreateModifierActionComponentBlueprintBase : IBlueprintSchema
    {
        protected CreateModifierActionComponent _createModifierActionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _createModifierActionComponent.ModifierEntity = deps.Assets.GetId(json.GetProperty("modifier_entity").GetString());
            _createModifierActionComponent.FilterByOwner = json.GetProperty("filter_by_owner").GetBoolean();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _createModifierActionComponent);
        }
    }
    public partial class CreateModifierActionComponentBlueprint : CreateModifierActionComponentBlueprintBase { }
    public class AuctionSettingsAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class AuctionSettings : AuctionSettingsAssetBase
    {
    }
    public unsafe partial struct BidStateComponent : IComponent
    {
        public PlayerID CurrentLeader;
        public Fix64 CurrentBid;
        public Fix64 InitialTime;
        public Fix64 RemainingTime;
        public void Serialize(ISerializer serializer)
        {
            CurrentLeader.Serialize(serializer);
            serializer.Serialize(ref CurrentBid);
            serializer.Serialize(ref InitialTime);
            serializer.Serialize(ref RemainingTime);
        }
    }
    public partial class BidStateComponentBlueprintBase : IBlueprintSchema
    {
        protected BidStateComponent _bidStateComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _bidStateComponent.CurrentLeader = new PlayerID(json.GetProperty("current_leader").GetUInt32());
            _bidStateComponent.CurrentBid = (Fix64)json.GetProperty("current_bid").GetDecimal();
            _bidStateComponent.InitialTime = (Fix64)json.GetProperty("initial_time").GetDecimal();
            _bidStateComponent.RemainingTime = (Fix64)json.GetProperty("remaining_time").GetDecimal();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _bidStateComponent);
        }
    }
    public partial class BidStateComponentBlueprint : BidStateComponentBlueprintBase { }
    public class BuildingPresentationDataAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class BuildingPresentationData : BuildingPresentationDataAssetBase
    {
    }
    public class ConstructionTimeSettingsAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class ConstructionTimeSettings : ConstructionTimeSettingsAssetBase
    {
    }
    public unsafe partial struct BuildingComponent : IComponent
    {
        public AssetID PlacementPredicate;
        public int ConstructionTime;
        public void Serialize(ISerializer serializer)
        {
            PlacementPredicate.Serialize(serializer);
            serializer.Serialize(ref ConstructionTime);
        }
    }
    public partial class BuildingComponentBlueprintBase : IBlueprintSchema
    {
        protected BuildingComponent _buildingComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _buildingComponent.PlacementPredicate = deps.Assets.GetId(json.GetProperty("placement_predicate").GetString());
            _buildingComponent.ConstructionTime = json.GetProperty("construction_time").GetInt32();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _buildingComponent);
        }
    }
    public partial class BuildingComponentBlueprint : BuildingComponentBlueprintBase { }
    public unsafe partial struct UnlockableComponent : IComponent
    {
        public AssetID Predicate;
        public void Serialize(ISerializer serializer)
        {
            Predicate.Serialize(serializer);
        }
    }
    public partial class UnlockableComponentBlueprintBase : IBlueprintSchema
    {
        protected UnlockableComponent _unlockableComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _unlockableComponent.Predicate = deps.Assets.GetId(json.GetProperty("predicate").GetString());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _unlockableComponent);
        }
    }
    public partial class UnlockableComponentBlueprint : UnlockableComponentBlueprintBase { }
    public unsafe partial struct UnderConstructionComponent : IComponent
    {
        public int RoundsRemaining;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref RoundsRemaining);
        }
    }
    public partial class UnderConstructionComponentBlueprintBase : IBlueprintSchema
    {
        protected UnderConstructionComponent _underConstructionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _underConstructionComponent.RoundsRemaining = json.GetProperty("rounds_remaining").GetInt32();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _underConstructionComponent);
        }
    }
    public partial class UnderConstructionComponentBlueprint : UnderConstructionComponentBlueprintBase { }
    public unsafe partial struct IncomeComponent : IComponent
    {
        public EntityId ResourceEntity;
        public void Serialize(ISerializer serializer)
        {
            ResourceEntity.Serialize(serializer);
        }
    }
    public partial class IncomeComponentBlueprintBase : IBlueprintSchema
    {
        protected IncomeComponent _incomeComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _incomeComponent.ResourceEntity = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _incomeComponent);
        }
    }
    public partial class IncomeComponentBlueprint : IncomeComponentBlueprintBase { }
    public unsafe partial struct UpkeepComponent : IComponent
    {
        public EntityId ResourceEntity;
        public void Serialize(ISerializer serializer)
        {
            ResourceEntity.Serialize(serializer);
        }
    }
    public partial class UpkeepComponentBlueprintBase : IBlueprintSchema
    {
        protected UpkeepComponent _upkeepComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _upkeepComponent.ResourceEntity = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _upkeepComponent);
        }
    }
    public partial class UpkeepComponentBlueprint : UpkeepComponentBlueprintBase { }
    public unsafe partial struct EconomyOfScaleComponent : IComponent
    {
        public void Serialize(ISerializer serializer)
        {
        }
    }
    public partial class EconomyOfScaleComponentBlueprintBase : IBlueprintSchema
    {
        protected EconomyOfScaleComponent _economyOfScaleComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _economyOfScaleComponent);
        }
    }
    public partial class EconomyOfScaleComponentBlueprint : EconomyOfScaleComponentBlueprintBase { }
    public unsafe partial struct DummyEntityFlagComponent : IComponent
    {
        public void Serialize(ISerializer serializer)
        {
        }
    }
    public partial class DummyEntityFlagComponentBlueprintBase : IBlueprintSchema
    {
        protected DummyEntityFlagComponent _dummyEntityFlagComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _dummyEntityFlagComponent);
        }
    }
    public partial class DummyEntityFlagComponentBlueprint : DummyEntityFlagComponentBlueprintBase { }
    public unsafe partial struct BuildingDisabledComponent : IComponent
    {
        public bool IsDisabledByChoice;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref IsDisabledByChoice);
        }
    }
    public partial class BuildingDisabledComponentBlueprintBase : IBlueprintSchema
    {
        protected BuildingDisabledComponent _buildingDisabledComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _buildingDisabledComponent.IsDisabledByChoice = json.GetProperty("is_disabled_by_choice").GetBoolean();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _buildingDisabledComponent);
        }
    }
    public partial class BuildingDisabledComponentBlueprint : BuildingDisabledComponentBlueprintBase { }
    public class FactionAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class Faction : FactionAssetBase
    {
    }
    public enum GameState
    {
        Waiting,
        PreGamePause,
        OpenBidding,
        FactionSelect,
        ActiveRound,
        BetweenRounds,
    }
    public static class GameStateSerializerExtensions
    {
        public static void Serialize(ref this GameState val, ISerializer serializer)
        {
            int x = (int)val;
            serializer.Serialize(ref x);
            val = (GameState)x;
        }
    }
    public unsafe partial struct GameStateComponent : IComponent
    {
        public GameState State;
        public Fix64 TimeRemaining;
        public Fix64 InitialTime;
        public int Round;
        public void Serialize(ISerializer serializer)
        {
            State.Serialize(serializer);
            serializer.Serialize(ref TimeRemaining);
            serializer.Serialize(ref InitialTime);
            serializer.Serialize(ref Round);
        }
    }
    public partial class GameStateComponentBlueprintBase : IBlueprintSchema
    {
        protected GameStateComponent _gameStateComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _gameStateComponent.State = Enum.Parse<GameState>(json.GetProperty("state").GetString());
            _gameStateComponent.TimeRemaining = (Fix64)json.GetProperty("time_remaining").GetDecimal();
            _gameStateComponent.InitialTime = (Fix64)json.GetProperty("initial_time").GetDecimal();
            _gameStateComponent.Round = json.GetProperty("round").GetInt32();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _gameStateComponent);
        }
    }
    public partial class GameStateComponentBlueprint : GameStateComponentBlueprintBase { }
    public unsafe partial struct MapPosition
    {
        public int Q;
        public int R;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Q);
            serializer.Serialize(ref R);
        }
        public static MapPosition FromJson(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            MapPosition value;
            value.Q = json.GetProperty("q").GetInt32();
            value.R = json.GetProperty("r").GetInt32();
            return value;
}
    }
    public unsafe partial struct MapPositionComponent : IComponent
    {
        public MapPosition Position;
        public void Serialize(ISerializer serializer)
        {
            Position.Serialize(serializer);
        }
    }
    public partial class MapPositionComponentBlueprintBase : IBlueprintSchema
    {
        protected MapPositionComponent _mapPositionComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _mapPositionComponent.Position = MapPosition.FromJson(json.GetProperty("position"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _mapPositionComponent);
        }
    }
    public partial class MapPositionComponentBlueprint : MapPositionComponentBlueprintBase { }
    public class TileTypeAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class TileType : TileTypeAssetBase
    {
    }
    public unsafe partial struct Tile
    {
        public MapPosition Position;
        public AssetID TileType;
        public TagSet Tags;
        public TagSet AddedTags;
        public void Serialize(ISerializer serializer)
        {
            Position.Serialize(serializer);
            TileType.Serialize(serializer);
            Tags.Serialize(serializer);
            AddedTags.Serialize(serializer);
        }
        public static Tile FromJson(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Tile value;
            value.Position = MapPosition.FromJson(json.GetProperty("position"), deps);
            value.TileType = deps.Assets.GetId(json.GetProperty("tile_type").GetString());
            value.Tags = json.GetProperty("tags").GetTagSet(deps);
            value.AddedTags = json.GetProperty("added_tags").GetTagSet(deps);
            return value;
}
    }
    public class MapGenSettingsAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class MapGenSettings : MapGenSettingsAssetBase
    {
    }
    public class NoiseMapAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class NoiseMap : NoiseMapAssetBase
    {
    }
    public class FeatureGeneratorAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class FeatureGenerator : FeatureGeneratorAssetBase
    {
    }
    public unsafe partial struct Modifiers
    {
        public Fix64 AddMod;
        public Fix64 MulMod;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref AddMod);
            serializer.Serialize(ref MulMod);
        }
        public static Modifiers FromJson(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Modifiers value;
            value.AddMod = (Fix64)json.GetProperty("add_mod").GetDecimal();
            value.MulMod = (Fix64)json.GetProperty("mul_mod").GetDecimal();
            return value;
}
    }
    public unsafe partial struct FilterByPlayerComponent : IComponent
    {
        public PlayerID Player;
        public void Serialize(ISerializer serializer)
        {
            Player.Serialize(serializer);
        }
    }
    public partial class FilterByPlayerComponentBlueprintBase : IBlueprintSchema
    {
        protected FilterByPlayerComponent _filterByPlayerComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _filterByPlayerComponent.Player = new PlayerID(json.GetProperty("player").GetUInt32());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _filterByPlayerComponent);
        }
    }
    public partial class FilterByPlayerComponentBlueprint : FilterByPlayerComponentBlueprintBase { }
    public unsafe partial struct FilterByPredicateComponent : IComponent
    {
        public AssetID Predicate;
        public void Serialize(ISerializer serializer)
        {
            Predicate.Serialize(serializer);
        }
    }
    public partial class FilterByPredicateComponentBlueprintBase : IBlueprintSchema
    {
        protected FilterByPredicateComponent _filterByPredicateComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _filterByPredicateComponent.Predicate = deps.Assets.GetId(json.GetProperty("predicate").GetString());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _filterByPredicateComponent);
        }
    }
    public partial class FilterByPredicateComponentBlueprint : FilterByPredicateComponentBlueprintBase { }
    public unsafe partial struct FilterByTagsComponent : IComponent
    {
        public TagSet Include;
        public TagSet Exclude;
        public void Serialize(ISerializer serializer)
        {
            Include.Serialize(serializer);
            Exclude.Serialize(serializer);
        }
    }
    public partial class FilterByTagsComponentBlueprintBase : IBlueprintSchema
    {
        protected FilterByTagsComponent _filterByTagsComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _filterByTagsComponent.Include = json.GetProperty("include").GetTagSet(deps);
            _filterByTagsComponent.Exclude = json.GetProperty("exclude").GetTagSet(deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _filterByTagsComponent);
        }
    }
    public partial class FilterByTagsComponentBlueprint : FilterByTagsComponentBlueprintBase { }
    public unsafe partial struct IncomeModifierComponent : IComponent
    {
        public Modifiers Mods;
        public void Serialize(ISerializer serializer)
        {
            Mods.Serialize(serializer);
        }
    }
    public partial class IncomeModifierComponentBlueprintBase : IBlueprintSchema
    {
        protected IncomeModifierComponent _incomeModifierComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _incomeModifierComponent.Mods = Modifiers.FromJson(json.GetProperty("mods"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _incomeModifierComponent);
        }
    }
    public partial class IncomeModifierComponentBlueprint : IncomeModifierComponentBlueprintBase { }
    public unsafe partial struct IncomeModifierByResourceComponent : IComponent
    {
        public EntityId ResourceEntity;
        public void Serialize(ISerializer serializer)
        {
            ResourceEntity.Serialize(serializer);
        }
    }
    public partial class IncomeModifierByResourceComponentBlueprintBase : IBlueprintSchema
    {
        protected IncomeModifierByResourceComponent _incomeModifierByResourceComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _incomeModifierByResourceComponent.ResourceEntity = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _incomeModifierByResourceComponent);
        }
    }
    public partial class IncomeModifierByResourceComponentBlueprint : IncomeModifierByResourceComponentBlueprintBase { }
    public unsafe partial struct ResourceModifierComponent : IComponent
    {
        public AssetID Resource;
        public Modifiers Mods;
        public EntityId Next;
        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            Mods.Serialize(serializer);
            Next.Serialize(serializer);
        }
    }
    public partial class ResourceModifierComponentBlueprintBase : IBlueprintSchema
    {
        protected ResourceModifierComponent _resourceModifierComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _resourceModifierComponent.Resource = deps.Assets.GetId(json.GetProperty("resource").GetString());
            _resourceModifierComponent.Mods = Modifiers.FromJson(json.GetProperty("mods"), deps);
            _resourceModifierComponent.Next = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _resourceModifierComponent);
        }
    }
    public partial class ResourceModifierComponentBlueprint : ResourceModifierComponentBlueprintBase { }
    public unsafe partial struct UpkeepModfierComponent : IComponent
    {
        public Modifiers Mods;
        public void Serialize(ISerializer serializer)
        {
            Mods.Serialize(serializer);
        }
    }
    public partial class UpkeepModfierComponentBlueprintBase : IBlueprintSchema
    {
        protected UpkeepModfierComponent _upkeepModfierComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _upkeepModfierComponent.Mods = Modifiers.FromJson(json.GetProperty("mods"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _upkeepModfierComponent);
        }
    }
    public partial class UpkeepModfierComponentBlueprint : UpkeepModfierComponentBlueprintBase { }
    public unsafe partial struct UpkeepModifierByResourceComponent : IComponent
    {
        public EntityId ResourceEntity;
        public void Serialize(ISerializer serializer)
        {
            ResourceEntity.Serialize(serializer);
        }
    }
    public partial class UpkeepModifierByResourceComponentBlueprintBase : IBlueprintSchema
    {
        protected UpkeepModifierByResourceComponent _upkeepModifierByResourceComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _upkeepModifierByResourceComponent.ResourceEntity = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _upkeepModifierByResourceComponent);
        }
    }
    public partial class UpkeepModifierByResourceComponentBlueprint : UpkeepModifierByResourceComponentBlueprintBase { }
    public unsafe partial struct ConstructionTimeDistPenaltyModComponent : IComponent
    {
        public Modifiers Mods;
        public void Serialize(ISerializer serializer)
        {
            Mods.Serialize(serializer);
        }
    }
    public partial class ConstructionTimeDistPenaltyModComponentBlueprintBase : IBlueprintSchema
    {
        protected ConstructionTimeDistPenaltyModComponent _constructionTimeDistPenaltyModComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _constructionTimeDistPenaltyModComponent.Mods = Modifiers.FromJson(json.GetProperty("mods"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _constructionTimeDistPenaltyModComponent);
        }
    }
    public partial class ConstructionTimeDistPenaltyModComponentBlueprint : ConstructionTimeDistPenaltyModComponentBlueprintBase { }
    public unsafe partial struct ConstructionTimeModComponent : IComponent
    {
        public Modifiers Mods;
        public void Serialize(ISerializer serializer)
        {
            Mods.Serialize(serializer);
        }
    }
    public partial class ConstructionTimeModComponentBlueprintBase : IBlueprintSchema
    {
        protected ConstructionTimeModComponent _constructionTimeModComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _constructionTimeModComponent.Mods = Modifiers.FromJson(json.GetProperty("mods"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _constructionTimeModComponent);
        }
    }
    public partial class ConstructionTimeModComponentBlueprint : ConstructionTimeModComponentBlueprintBase { }
    public partial struct PlayerID : IEquatable<PlayerID>, ISerializable
    {
        public static readonly PlayerID None = default;
        public uint Id;
        public PlayerID(uint id)
        {
            Id = id;
        }
        public PlayerID Next()
        {
            return new PlayerID(Id + 1);
        }
        public bool HasValue()
        {
            return Id != 0;
        }
        public bool Equals(PlayerID other)
        {
            return Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            if (obj is not PlayerID other) return false;
            return Equals(other);
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }

        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Id);
        }

        public static bool operator ==(PlayerID left, PlayerID right)
        {
            return left.Id == right.Id;
        }

        public static bool operator !=(PlayerID left, PlayerID right)
        {
            return left.Id != right.Id;
        }
    }
    public unsafe partial struct PlayerComponent : IComponent
    {
        public PlayerID ID;
        public EntityId ResourceEntity;
        public AssetID Faction;
        public MapPosition HQPosition;
        public void Serialize(ISerializer serializer)
        {
            ID.Serialize(serializer);
            ResourceEntity.Serialize(serializer);
            Faction.Serialize(serializer);
            HQPosition.Serialize(serializer);
        }
    }
    public partial class PlayerComponentBlueprintBase : IBlueprintSchema
    {
        protected PlayerComponent _playerComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _playerComponent.ID = new PlayerID(json.GetProperty("i_d").GetUInt32());
            _playerComponent.ResourceEntity = EntityId.None;
            _playerComponent.Faction = deps.Assets.GetId(json.GetProperty("faction").GetString());
            _playerComponent.HQPosition = MapPosition.FromJson(json.GetProperty("h_q_position"), deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _playerComponent);
        }
    }
    public partial class PlayerComponentBlueprint : PlayerComponentBlueprintBase { }
    public unsafe partial struct OwnedByPlayerComponent : IComponent
    {
        public PlayerID Owner;
        public void Serialize(ISerializer serializer)
        {
            Owner.Serialize(serializer);
        }
    }
    public partial class OwnedByPlayerComponentBlueprintBase : IBlueprintSchema
    {
        protected OwnedByPlayerComponent _ownedByPlayerComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _ownedByPlayerComponent.Owner = new PlayerID(json.GetProperty("owner").GetUInt32());
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _ownedByPlayerComponent);
        }
    }
    public partial class OwnedByPlayerComponentBlueprint : OwnedByPlayerComponentBlueprintBase { }
    public class PredicateAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class Predicate : PredicateAssetBase
    {
    }
    public class ResourceTexturesAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class ResourceTextures : ResourceTexturesAssetBase
    {
    }
    public class PresentationStringsAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class PresentationStrings : PresentationStringsAssetBase
    {
    }
    public class BuildingIconsAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class BuildingIcons : BuildingIconsAssetBase
    {
    }
    public unsafe partial struct OwnedPropertyComponent : IComponent
    {
        public void Serialize(ISerializer serializer)
        {
        }
    }
    public partial class OwnedPropertyComponentBlueprintBase : IBlueprintSchema
    {
        protected OwnedPropertyComponent _ownedPropertyComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _ownedPropertyComponent);
        }
    }
    public partial class OwnedPropertyComponentBlueprint : OwnedPropertyComponentBlueprintBase { }
    public unsafe partial struct DepositComponent : IComponent
    {
        public Fix64 RefundValue;
        public Fix64 MortageAmount;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref RefundValue);
            serializer.Serialize(ref MortageAmount);
        }
    }
    public partial class DepositComponentBlueprintBase : IBlueprintSchema
    {
        protected DepositComponent _depositComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _depositComponent.RefundValue = (Fix64)json.GetProperty("refund_value").GetDecimal();
            _depositComponent.MortageAmount = (Fix64)json.GetProperty("mortage_amount").GetDecimal();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _depositComponent);
        }
    }
    public partial class DepositComponentBlueprint : DepositComponentBlueprintBase { }
    public class NjordResourceAssetBase : IAsset
    {
        public AssetID AssetID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
    }
    public unsafe partial class NjordResource : NjordResourceAssetBase
    {
    }
    public unsafe partial struct ResourceStoreChildComponent : IComponent
    {
        public EntityId Owner;
        public EntityId Next;
        public AssetID Resource;
        public Fix64 Amount;
        public void Serialize(ISerializer serializer)
        {
            Owner.Serialize(serializer);
            Next.Serialize(serializer);
            Resource.Serialize(serializer);
            serializer.Serialize(ref Amount);
        }
    }
    public partial class ResourceStoreChildComponentBlueprintBase : IBlueprintSchema
    {
        protected ResourceStoreChildComponent _resourceStoreChildComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _resourceStoreChildComponent.Owner = EntityId.None;
            _resourceStoreChildComponent.Next = EntityId.None;
            _resourceStoreChildComponent.Resource = deps.Assets.GetId(json.GetProperty("resource").GetString());
            _resourceStoreChildComponent.Amount = (Fix64)json.GetProperty("amount").GetDecimal();
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _resourceStoreChildComponent);
        }
    }
    public partial class ResourceStoreChildComponentBlueprint : ResourceStoreChildComponentBlueprintBase { }
    public unsafe partial struct ResourceMarketComponent : IComponent
    {
        public AssetID Resource;
        public Fix64 Price;
        public Fix64 Volatility;
        public Fix64 RoundDelta;
        public Fix64 PctChange;
        public EntityId PriceHistory;
        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            serializer.Serialize(ref Price);
            serializer.Serialize(ref Volatility);
            serializer.Serialize(ref RoundDelta);
            serializer.Serialize(ref PctChange);
            PriceHistory.Serialize(serializer);
        }
    }
    public partial class ResourceMarketComponentBlueprintBase : IBlueprintSchema
    {
        protected ResourceMarketComponent _resourceMarketComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _resourceMarketComponent.Resource = deps.Assets.GetId(json.GetProperty("resource").GetString());
            _resourceMarketComponent.Price = (Fix64)json.GetProperty("price").GetDecimal();
            _resourceMarketComponent.Volatility = (Fix64)json.GetProperty("volatility").GetDecimal();
            _resourceMarketComponent.RoundDelta = (Fix64)json.GetProperty("round_delta").GetDecimal();
            _resourceMarketComponent.PctChange = (Fix64)json.GetProperty("pct_change").GetDecimal();
            _resourceMarketComponent.PriceHistory = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _resourceMarketComponent);
        }
    }
    public partial class ResourceMarketComponentBlueprint : ResourceMarketComponentBlueprintBase { }
    public unsafe partial struct ResourcePriceHistoryComponent : IComponent
    {
        public int Round;
        public Fix64 Price;
        public EntityId Next;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Round);
            serializer.Serialize(ref Price);
            Next.Serialize(serializer);
        }
    }
    public partial class ResourcePriceHistoryComponentBlueprintBase : IBlueprintSchema
    {
        protected ResourcePriceHistoryComponent _resourcePriceHistoryComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _resourcePriceHistoryComponent.Round = json.GetProperty("round").GetInt32();
            _resourcePriceHistoryComponent.Price = (Fix64)json.GetProperty("price").GetDecimal();
            _resourcePriceHistoryComponent.Next = EntityId.None;
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _resourcePriceHistoryComponent);
        }
    }
    public partial class ResourcePriceHistoryComponentBlueprint : ResourcePriceHistoryComponentBlueprintBase { }
    public unsafe partial struct ResetOnRoundEndComponent : IComponent
    {
        public void Serialize(ISerializer serializer)
        {
        }
    }
    public partial class ResetOnRoundEndComponentBlueprintBase : IBlueprintSchema
    {
        protected ResetOnRoundEndComponent _resetOnRoundEndComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _resetOnRoundEndComponent);
        }
    }
    public partial class ResetOnRoundEndComponentBlueprint : ResetOnRoundEndComponentBlueprintBase { }
    public unsafe partial struct TradesImplicitlyComponent : IComponent
    {
        public void Serialize(ISerializer serializer)
        {
        }
    }
    public partial class TradesImplicitlyComponentBlueprintBase : IBlueprintSchema
    {
        protected TradesImplicitlyComponent _tradesImplicitlyComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _tradesImplicitlyComponent);
        }
    }
    public partial class TradesImplicitlyComponentBlueprint : TradesImplicitlyComponentBlueprintBase { }
    public unsafe partial struct TagsComponent : IComponent
    {
        public TagSet Tags;
        public void Serialize(ISerializer serializer)
        {
            Tags.Serialize(serializer);
        }
    }
    public partial class TagsComponentBlueprintBase : IBlueprintSchema
    {
        protected TagsComponent _tagsComponent;
    
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _tagsComponent.Tags = json.GetProperty("tags").GetTagSet(deps);
        }
        public virtual void ApplyToEntity(EntityId entity, IRuntimeDependencyHolder deps)
        {
            deps.Registry.AddComponent(entity, _tagsComponent);
        }
    }
    public partial class TagsComponentBlueprint : TagsComponentBlueprintBase { }
    public static class UnicornInitializer
    {
        public static void Init()
        {
            int index = ComponentId.NumComponents;
            ComponentId<ActionComponent>.Initialize(index++);
            ComponentId<CoolingDownComponent>.Initialize(index++);
            ComponentId<BuildBuildingActionComponent>.Initialize(index++);
            ComponentId<PlaceDepositActionComponent>.Initialize(index++);
            ComponentId<CostComponent>.Initialize(index++);
            ComponentId<ActionPredicatesComponent>.Initialize(index++);
            ComponentId<ActionPredicateChildComponent>.Initialize(index++);
            ComponentId<SpecialActionsComponent>.Initialize(index++);
            ComponentId<AssetListComponent>.Initialize(index++);
            ComponentId<GainResourcesActionComponent>.Initialize(index++);
            ComponentId<CreateEntityActionComponent>.Initialize(index++);
            ComponentId<CreateModifierActionComponent>.Initialize(index++);
            ComponentId<BidStateComponent>.Initialize(index++);
            ComponentId<BuildingComponent>.Initialize(index++);
            ComponentId<UnlockableComponent>.Initialize(index++);
            ComponentId<UnderConstructionComponent>.Initialize(index++);
            ComponentId<IncomeComponent>.Initialize(index++);
            ComponentId<UpkeepComponent>.Initialize(index++);
            ComponentId<EconomyOfScaleComponent>.Initialize(index++);
            ComponentId<DummyEntityFlagComponent>.Initialize(index++);
            ComponentId<BuildingDisabledComponent>.Initialize(index++);
            ComponentId<GameStateComponent>.Initialize(index++);
            ComponentId<MapPositionComponent>.Initialize(index++);
            ComponentId<FilterByPlayerComponent>.Initialize(index++);
            ComponentId<FilterByPredicateComponent>.Initialize(index++);
            ComponentId<FilterByTagsComponent>.Initialize(index++);
            ComponentId<IncomeModifierComponent>.Initialize(index++);
            ComponentId<IncomeModifierByResourceComponent>.Initialize(index++);
            ComponentId<ResourceModifierComponent>.Initialize(index++);
            ComponentId<UpkeepModfierComponent>.Initialize(index++);
            ComponentId<UpkeepModifierByResourceComponent>.Initialize(index++);
            ComponentId<ConstructionTimeDistPenaltyModComponent>.Initialize(index++);
            ComponentId<ConstructionTimeModComponent>.Initialize(index++);
            ComponentId<PlayerComponent>.Initialize(index++);
            ComponentId<OwnedByPlayerComponent>.Initialize(index++);
            ComponentId<OwnedPropertyComponent>.Initialize(index++);
            ComponentId<DepositComponent>.Initialize(index++);
            ComponentId<ResourceStoreChildComponent>.Initialize(index++);
            ComponentId<ResourceMarketComponent>.Initialize(index++);
            ComponentId<ResourcePriceHistoryComponent>.Initialize(index++);
            ComponentId<ResetOnRoundEndComponent>.Initialize(index++);
            ComponentId<TradesImplicitlyComponent>.Initialize(index++);
            ComponentId<TagsComponent>.Initialize(index++);
            RegisterFactories();
        }

        private static void RegisterFactories()
        {
            BlueprintSchemaFactories.AddFactory("action", () => new ActionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("cooling_down", () => new CoolingDownComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("build_building_action", () => new BuildBuildingActionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("place_deposit_action", () => new PlaceDepositActionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("cost", () => new CostComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("action_predicates", () => new ActionPredicatesComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("action_predicate_child", () => new ActionPredicateChildComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("special_actions", () => new SpecialActionsComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("asset_list", () => new AssetListComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("gain_resources_action", () => new GainResourcesActionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("create_entity_action", () => new CreateEntityActionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("create_modifier_action", () => new CreateModifierActionComponentBlueprint());
            AssetFactories.AddFactory("auction_settings", () => new AuctionSettings());
            BlueprintSchemaFactories.AddFactory("bid_state", () => new BidStateComponentBlueprint());
            AssetFactories.AddFactory("building_presentation_data", () => new BuildingPresentationData());
            AssetFactories.AddFactory("construction_time_settings", () => new ConstructionTimeSettings());
            BlueprintSchemaFactories.AddFactory("building", () => new BuildingComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("unlockable", () => new UnlockableComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("under_construction", () => new UnderConstructionComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("income", () => new IncomeComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("upkeep", () => new UpkeepComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("economy_of_scale", () => new EconomyOfScaleComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("dummy_entity_flag", () => new DummyEntityFlagComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("building_disabled", () => new BuildingDisabledComponentBlueprint());
            AssetFactories.AddFactory("faction", () => new Faction());
            BlueprintSchemaFactories.AddFactory("game_state", () => new GameStateComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("map_position", () => new MapPositionComponentBlueprint());
            AssetFactories.AddFactory("tile_type", () => new TileType());
            AssetFactories.AddFactory("map_gen_settings", () => new MapGenSettings());
            AssetFactories.AddFactory("noise_map", () => new NoiseMap());
            AssetFactories.AddFactory("feature_generator", () => new FeatureGenerator());
            BlueprintSchemaFactories.AddFactory("filter_by_player", () => new FilterByPlayerComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("filter_by_predicate", () => new FilterByPredicateComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("filter_by_tags", () => new FilterByTagsComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("income_modifier", () => new IncomeModifierComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("income_modifier_by_resource", () => new IncomeModifierByResourceComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("resource_modifier", () => new ResourceModifierComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("upkeep_modfier", () => new UpkeepModfierComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("upkeep_modifier_by_resource", () => new UpkeepModifierByResourceComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("construction_time_dist_penalty_mod", () => new ConstructionTimeDistPenaltyModComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("construction_time_mod", () => new ConstructionTimeModComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("player", () => new PlayerComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("owned_by_player", () => new OwnedByPlayerComponentBlueprint());
            AssetFactories.AddFactory("predicate", () => new Predicate());
            AssetFactories.AddFactory("resource_textures", () => new ResourceTextures());
            AssetFactories.AddFactory("presentation_strings", () => new PresentationStrings());
            AssetFactories.AddFactory("building_icons", () => new BuildingIcons());
            BlueprintSchemaFactories.AddFactory("owned_property", () => new OwnedPropertyComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("deposit", () => new DepositComponentBlueprint());
            AssetFactories.AddFactory("njord_resource", () => new NjordResource());
            BlueprintSchemaFactories.AddFactory("resource_store_child", () => new ResourceStoreChildComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("resource_market", () => new ResourceMarketComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("resource_price_history", () => new ResourcePriceHistoryComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("reset_on_round_end", () => new ResetOnRoundEndComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("trades_implicitly", () => new TradesImplicitlyComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("tags", () => new TagsComponentBlueprint());
        }
    }
}
