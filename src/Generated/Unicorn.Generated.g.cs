using Unicorn;
using System;
using System.Text.Json;

namespace Njord
{
    public class AuctionSettingsAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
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
    public partial class BidStateComponentBlueprint : IBlueprintSchema
    {
        private BidStateComponent _bidStateComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _bidStateComponent.CurrentLeader = new PlayerID(json.GetProperty("current_leader").GetUInt32());
            _bidStateComponent.CurrentBid = (Fix64)json.GetProperty("current_bid").GetDecimal();
            _bidStateComponent.InitialTime = (Fix64)json.GetProperty("initial_time").GetDecimal();
            _bidStateComponent.RemainingTime = (Fix64)json.GetProperty("remaining_time").GetDecimal();
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_bidStateComponent);
        }
    }
    public unsafe partial struct BuildingComponent : IComponent
    {
        public MapPosition Position;
        public PlayerID Owner;
        public void Serialize(ISerializer serializer)
        {
            Position.Serialize(serializer);
            Owner.Serialize(serializer);
        }
    }
    public partial class BuildingComponentBlueprint : IBlueprintSchema
    {
        private BuildingComponent _buildingComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _buildingComponent.Position = MapPosition.FromJson(json.GetProperty("position"), stringRegistry);
            _buildingComponent.Owner = new PlayerID(json.GetProperty("owner").GetUInt32());
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_buildingComponent);
        }
    }
    public unsafe partial struct BuildingAttributes : IComponent
    {
        public StringID BuildingData;
        public void Serialize(ISerializer serializer)
        {
            BuildingData.Serialize(serializer);
        }
    }
    public partial class BuildingAttributesBlueprint : IBlueprintSchema
    {
        private BuildingAttributes _buildingAttributes;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _buildingAttributes.BuildingData = stringRegistry.GetId(json.GetProperty("building_data").GetString());
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_buildingAttributes);
        }
    }
    public class BuildingDataAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class BuildingData : BuildingDataAssetBase
    {
    }
    public class FactionAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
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
        public void Serialize(ISerializer serializer)
        {
            State.Serialize(serializer);
            serializer.Serialize(ref TimeRemaining);
            serializer.Serialize(ref InitialTime);
        }
    }
    public partial class GameStateComponentBlueprint : IBlueprintSchema
    {
        private GameStateComponent _gameStateComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _gameStateComponent.State = Enum.Parse<GameState>(json.GetProperty("state").GetString());
            _gameStateComponent.TimeRemaining = (Fix64)json.GetProperty("time_remaining").GetDecimal();
            _gameStateComponent.InitialTime = (Fix64)json.GetProperty("initial_time").GetDecimal();
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_gameStateComponent);
        }
    }
    public unsafe partial struct MapPosition
    {
        public int Q;
        public int R;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref Q);
            serializer.Serialize(ref R);
        }
        public static MapPosition FromJson(JsonElement json, StringRegistry stringRegistry)
        {
            MapPosition value;
            value.Q = json.GetProperty("q").GetInt32();
            value.R = json.GetProperty("r").GetInt32();
            return value;
}
    }
    public class TileTypeAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class TileType : TileTypeAssetBase
    {
    }
    public unsafe partial struct Tile
    {
        public MapPosition Position;
        public StringID TileType;
        public StringSetID Tags;
        public StringSetID AddedTags;
        public void Serialize(ISerializer serializer)
        {
            Position.Serialize(serializer);
            TileType.Serialize(serializer);
            Tags.Serialize(serializer);
            AddedTags.Serialize(serializer);
        }
        public static Tile FromJson(JsonElement json, StringRegistry stringRegistry)
        {
            Tile value;
            value.Position = MapPosition.FromJson(json.GetProperty("position"), stringRegistry);
            value.TileType = stringRegistry.GetId(json.GetProperty("tile_type").GetString());
            value.Tags = stringRegistry.LoadId(json.GetProperty("tags"));
            value.AddedTags = stringRegistry.LoadId(json.GetProperty("added_tags"));
            return value;
}
    }
    public class MapGenSettingsAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class MapGenSettings : MapGenSettingsAssetBase
    {
    }
    public class NoiseMapAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class NoiseMap : NoiseMapAssetBase
    {
    }
    public class FeatureGeneratorAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class FeatureGenerator : FeatureGeneratorAssetBase
    {
    }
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
        public StringID Name;
        public PlayerID ID;
        public EntityId ResourceEntity;
        public StringID Faction;
        public MapPosition HQPosition;
        public void Serialize(ISerializer serializer)
        {
            Name.Serialize(serializer);
            ID.Serialize(serializer);
            ResourceEntity.Serialize(serializer);
            Faction.Serialize(serializer);
            HQPosition.Serialize(serializer);
        }
    }
    public partial class PlayerComponentBlueprint : IBlueprintSchema
    {
        private PlayerComponent _playerComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _playerComponent.Name = stringRegistry.GetId(json.GetProperty("name").GetString());
            _playerComponent.ID = new PlayerID(json.GetProperty("i_d").GetUInt32());
            _playerComponent.ResourceEntity = EntityId.None;
            _playerComponent.Faction = stringRegistry.GetId(json.GetProperty("faction").GetString());
            _playerComponent.HQPosition = MapPosition.FromJson(json.GetProperty("h_q_position"), stringRegistry);
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_playerComponent);
        }
    }
    public class PredicateAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class Predicate : PredicateAssetBase
    {
    }
    public unsafe partial struct OwnedPropertyComponent : IComponent
    {
        public PlayerID Owner;
        public MapPosition Position;
        public void Serialize(ISerializer serializer)
        {
            Owner.Serialize(serializer);
            Position.Serialize(serializer);
        }
    }
    public partial class OwnedPropertyComponentBlueprint : IBlueprintSchema
    {
        private OwnedPropertyComponent _ownedPropertyComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _ownedPropertyComponent.Owner = new PlayerID(json.GetProperty("owner").GetUInt32());
            _ownedPropertyComponent.Position = MapPosition.FromJson(json.GetProperty("position"), stringRegistry);
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_ownedPropertyComponent);
        }
    }
    public class NjordResourceAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class NjordResource : NjordResourceAssetBase
    {
    }
    public unsafe partial struct ResourceStoreComponent : IComponent
    {
        public EntityId ResourcesListHead;
        public void Serialize(ISerializer serializer)
        {
            ResourcesListHead.Serialize(serializer);
        }
    }
    public partial class ResourceStoreComponentBlueprint : IBlueprintSchema
    {
        private ResourceStoreComponent _resourceStoreComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _resourceStoreComponent.ResourcesListHead = EntityId.None;
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_resourceStoreComponent);
        }
    }
    public unsafe partial struct ResourceStoreChildComponent : IComponent
    {
        public EntityId Owner;
        public EntityId Next;
        public StringID Resource;
        public Fix64 Amount;
        public void Serialize(ISerializer serializer)
        {
            Owner.Serialize(serializer);
            Next.Serialize(serializer);
            Resource.Serialize(serializer);
            serializer.Serialize(ref Amount);
        }
    }
    public partial class ResourceStoreChildComponentBlueprint : IBlueprintSchema
    {
        private ResourceStoreChildComponent _resourceStoreChildComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _resourceStoreChildComponent.Owner = EntityId.None;
            _resourceStoreChildComponent.Next = EntityId.None;
            _resourceStoreChildComponent.Resource = stringRegistry.GetId(json.GetProperty("resource").GetString());
            _resourceStoreChildComponent.Amount = (Fix64)json.GetProperty("amount").GetDecimal();
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_resourceStoreChildComponent);
        }
    }
    public unsafe partial struct ResourceMarketComponent : IComponent
    {
        public StringID Resource;
        public Fix64 Price;
        public void Serialize(ISerializer serializer)
        {
            Resource.Serialize(serializer);
            serializer.Serialize(ref Price);
        }
    }
    public partial class ResourceMarketComponentBlueprint : IBlueprintSchema
    {
        private ResourceMarketComponent _resourceMarketComponent;
    
        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _resourceMarketComponent.Resource = stringRegistry.GetId(json.GetProperty("resource").GetString());
            _resourceMarketComponent.Price = (Fix64)json.GetProperty("price").GetDecimal();
        }
        public void ApplyToEntity(Entity entity)
        {
            entity.Add(_resourceMarketComponent);
        }
    }
    public static class UnicornInitializer
    {
        public static void Init()
        {
            int index = ComponentId.NumComponents;
            ComponentId<BidStateComponent>.Initialize(index++);
            ComponentId<BuildingComponent>.Initialize(index++);
            ComponentId<BuildingAttributes>.Initialize(index++);
            ComponentId<GameStateComponent>.Initialize(index++);
            ComponentId<PlayerComponent>.Initialize(index++);
            ComponentId<OwnedPropertyComponent>.Initialize(index++);
            ComponentId<ResourceStoreComponent>.Initialize(index++);
            ComponentId<ResourceStoreChildComponent>.Initialize(index++);
            ComponentId<ResourceMarketComponent>.Initialize(index++);
            RegisterFactories();
        }

        private static void RegisterFactories()
        {
            AssetFactories.AddFactory("auction_settings", () => new AuctionSettings());
            BlueprintSchemaFactories.AddFactory("bid_state", () => new BidStateComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("building", () => new BuildingComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("building_attributes", () => new BuildingAttributesBlueprint());
            AssetFactories.AddFactory("building_data", () => new BuildingData());
            AssetFactories.AddFactory("faction", () => new Faction());
            BlueprintSchemaFactories.AddFactory("game_state", () => new GameStateComponentBlueprint());
            AssetFactories.AddFactory("tile_type", () => new TileType());
            AssetFactories.AddFactory("map_gen_settings", () => new MapGenSettings());
            AssetFactories.AddFactory("noise_map", () => new NoiseMap());
            AssetFactories.AddFactory("feature_generator", () => new FeatureGenerator());
            BlueprintSchemaFactories.AddFactory("player", () => new PlayerComponentBlueprint());
            AssetFactories.AddFactory("predicate", () => new Predicate());
            BlueprintSchemaFactories.AddFactory("owned_property", () => new OwnedPropertyComponentBlueprint());
            AssetFactories.AddFactory("njord_resource", () => new NjordResource());
            BlueprintSchemaFactories.AddFactory("resource_store", () => new ResourceStoreComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("resource_store_child", () => new ResourceStoreChildComponentBlueprint());
            BlueprintSchemaFactories.AddFactory("resource_market", () => new ResourceMarketComponentBlueprint());
        }
    }
}
