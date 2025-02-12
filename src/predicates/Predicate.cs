using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public interface IPredicate
    {
        bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target);
        void Parse(JsonElement json, ILoadtimeDependencyHolder deps);
    }
    public abstract class PredicateBase : IPredicate
    {
        public virtual void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            
        }

        public abstract bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target);        
    }
    public partial class Predicate
    {
        private static readonly Dictionary<string, Func<IPredicate>> _factoryTable = new Dictionary<string, Func<IPredicate>>
        {
            { "positional", () => new MapPredicate() },
            { "and", () => new AndPredicate() },
            { "and_radial", () => new AndWithinRadiusPredicate() },
            { "ref", () => new AssetRefPredicate() },
            { "false", () => new FalsePredicate() }
        };

        private IPredicate _predicate;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _predicate = FromJson(json, deps);
        }

        public static IPredicate FromJson(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            string type = json.GetProperty("type").GetString();
            if (!_factoryTable.ContainsKey(type))
                throw new Exception("Missing predicate type " + type);
            IPredicate predicate = _factoryTable[type]();
            predicate.Parse(json, deps);
            return predicate;
        }

        public bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            return _predicate.Passes(game, player, target);
        }
    }

    [Flags]
    public enum OwnershipFlags : byte
    {
        None = 0,
        Owned = 1,
        Unowned = 1 << 1,
        Enemy = 1 << 2,
        NotEnemy = Owned | Unowned,
        Any = 0xFF
    }

    [Flags]
    public enum OccupationFlags : byte
    {
        None = 0,
        Allied = 1,
        Enemy = 1 << 2,
        Empty = 1 << 3,
        Any = 0xFF
    }

    public static class OwnershipExtensions
    {
        public static bool Accepts(this OwnershipFlags flags, PlayerID player, PlayerID owner)
        {
            OwnershipFlags condition = OwnershipFlags.None;
            if (owner == PlayerID.None)
                condition |= OwnershipFlags.Unowned;
            else if (player == owner)
                condition |= OwnershipFlags.Owned;
            else
                condition |= OwnershipFlags.Enemy;
            return (condition & flags) != OwnershipFlags.None;
        }
    }

    public static class OccupationExtensions
    {
        public static bool Accepts(this OccupationFlags flags, PlayerID player, PlayerID buildingOwner)
        {
            OccupationFlags condition = OccupationFlags.None;
            if (buildingOwner == PlayerID.None)
                condition |= OccupationFlags.Empty;
            else if (player == buildingOwner)
                condition |= OccupationFlags.Allied;
            else
                condition |= OccupationFlags.Enemy;
            return (condition & flags) != OccupationFlags.None;
        }

        public static bool Accepts(this OccupationFlags flags, OccupationFlags other)
        {
            return (flags & other) != 0;
        }
    }

    public class MapPredicate : PredicateBase
    {
        private HashSet<AssetID> _excludeTiles;
        private HashSet<AssetID> _oneOfTiles;
        private TagSet _requireTags;
        private TagSet _excludeTags;
        private OwnershipFlags _ownershipFlags = OwnershipFlags.Any;
        private OccupationFlags _occupationFlags = OccupationFlags.Any;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            if (json.TryGetProperty("exclude_tiles", out var excludeTiles))
                _excludeTiles = new HashSet<AssetID>(excludeTiles.GetAssets(deps));
            if (json.TryGetProperty("one_of_tiles", out var oneOfTiles))
                _oneOfTiles = new HashSet<AssetID>(oneOfTiles.GetAssets(deps));
            if (json.TryGetProperty("require_tags", out var requireTags))
                _requireTags = requireTags.GetTagSet(deps);
            if (json.TryGetProperty("exclude_tags", out var excludeTags))
                _excludeTags = excludeTags.GetTagSet(deps);
            if (json.TryGetProperty("ownership", out var ownership))
                _ownershipFlags = Enum.Parse<OwnershipFlags>(ownership.GetString());
            if (json.TryGetProperty("occupation", out var occupation))
                _occupationFlags = Enum.Parse<OccupationFlags>(occupation.GetString());

        }

        public override bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            Debug.Assert(target.HasValue && target.Value.Type == TargetType.Position, "Map predicate must get position target");

            Tile tile = game.Map.GetTile(target.Value);
            if (_excludeTiles != null && _excludeTiles.Contains(tile.TileType))
                return false;
            if (_oneOfTiles != null && !_oneOfTiles.Contains(tile.TileType))
                return false;
            if (!_requireTags.Empty() && !_requireTags.SubsetOf(tile.Tags))
                return false;
            if (!_excludeTags.Empty() && _excludeTags.Intersects(tile.Tags))
                return false;
            if (_ownershipFlags != OwnershipFlags.Any && !_ownershipFlags.Accepts(player, PropertySystem.GetOwner(game, target.Value)))
                return false;
            if (_occupationFlags != OccupationFlags.Any && !_occupationFlags.Accepts(BuildingsSystem.GetOccupation(game, player, target.Value)))
                return false;
            return true;
        }
    }

    public class AndPredicate : PredicateBase
    {
        public IPredicate A;
        public IPredicate B;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            A = Predicate.FromJson(json.GetProperty("a"), deps);
            B = Predicate.FromJson(json.GetProperty("b"), deps);
        }

        public override bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            return A.Passes(game, player, target) && B.Passes(game, player, target);
        }
    }

    public class AndWithinRadiusPredicate : PredicateBase
    {
        public IPredicate Pred;
        public int Radius;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Pred = Predicate.FromJson(json.GetProperty("predicate"), deps);
            Radius = json.GetProperty("radius").GetInt32();
        }

        public override bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            Debug.Assert(target.HasValue && target.Value.Type == TargetType.Position, "And within radius predicate must get position target");

            MapPosition pos = target.Value;
            var positions = pos.GetWithinRadius(Radius);
            while (positions.Next(out var toCheck))
            {
                if (!Pred.Passes(game, player, (ActionTarget)toCheck))
                    return false;
            }
            return true;
        }
    }    

    public class AssetRefPredicate : PredicateBase
    {
        private AssetID _predicate;
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _predicate = json.GetProperty("predicate").GetAsset(deps);
        }
        public override bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            Predicate loadedPredicate = game.Assets.GetAsset<Predicate>(_predicate);
            return loadedPredicate.Passes(game, player, target);
        }
    }

    public class FalsePredicate : PredicateBase
    {
        public override bool Passes(NjordGame game, PlayerID player, Optional<ActionTarget> target)
        {
            return false;
        }
    }
}
