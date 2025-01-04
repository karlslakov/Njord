using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public interface IPredicate
    {
        bool Passes(NjordGame game, MapPosition pos, PlayerID player);
        void Parse(JsonElement json, ILoadtimeDependencyHolder deps);
    }
    public partial class Predicate
    {
        private static readonly Dictionary<string, Func<IPredicate>> _factoryTable = new Dictionary<string, Func<IPredicate>>
        {
            { "basic", () => new BasicPredicate() },
            { "and", () => new AndPredicate() },
            { "and_footprint", () => new AndFootprintPredicate() }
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

        public bool Passes(NjordGame game, MapPosition pos, PlayerID player)
        {
            return _predicate.Passes(game, pos, player);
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

    public static class OwnershipExtentions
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

    public class BasicPredicate : IPredicate
    {
        private HashSet<AssetID> _excludeTiles;
        private HashSet<AssetID> _oneOfTiles;
        private TagSetID _requireTags;
        private TagSetID _excludeTags;
        private OwnershipFlags _ownershipFlags = OwnershipFlags.Any;

        public void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            if (json.TryGetProperty("exclude_tiles", out var excludeTiles))
                _excludeTiles = new HashSet<AssetID>(excludeTiles.GetAssets(deps));
            if (json.TryGetProperty("one_of_tiles", out var oneOfTiles))
                _oneOfTiles = new HashSet<AssetID>(oneOfTiles.GetAssets(deps));
            if (json.TryGetProperty("require_tags", out var requireTags))
                _requireTags = requireTags.GetTagSet(deps);
            if (json.TryGetProperty("exclude_tags", out var excludeTags))
                _excludeTags = excludeTags.GetTagSet(deps);
            if (json.TryGetProperty("ownership_flags", out var ownership))
                _ownershipFlags = Enum.Parse<OwnershipFlags>(ownership.GetString());
            
        }

        public bool Passes(NjordGame game, MapPosition pos, PlayerID player)
        {
            Tile tile = game.Map.GetTile(pos);
            if (_excludeTiles != null && _excludeTiles.Contains(tile.TileType))
                return false;
            if (_oneOfTiles != null && !_oneOfTiles.Contains(tile.TileType))
                return false;
            if (_requireTags.HasValue() && !game.TagRegistry.IsSubset(_requireTags, tile.Tags))
                return false;
            if (_excludeTags.HasValue() && game.TagRegistry.Intersects(_excludeTags, tile.Tags))
                return false;
            if (!_ownershipFlags.Accepts(player, PropertySystem.GetOwner(game, pos)))
                return false;
            return true;
        }
    }

    public class AndPredicate : IPredicate
    {
        public IPredicate A;
        public IPredicate B;

        public void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            A = Predicate.FromJson(json.GetProperty("a"), deps);
            B = Predicate.FromJson(json.GetProperty("b"), deps);
        }

        public bool Passes(NjordGame game, MapPosition pos, PlayerID player)
        {
            return A.Passes(game, pos, player) && B.Passes(game, pos, player);
        }
    }

    public class AndFootprintPredicate : IPredicate
    {
        public IPredicate Pred;
        public int Radius;

        public void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Pred = Predicate.FromJson(json.GetProperty("predicate"), deps);
            Radius = json.GetProperty("radius").GetInt32();
        }

        public bool Passes(NjordGame game, MapPosition pos, PlayerID player)
        {
            var positions = pos.GetWithinRadius(Radius);
            while (positions.Next(out var toCheck))
            {
                if (!Pred.Passes(game, toCheck, player))
                    return false;
            }
            return true;
        }
    }
}
