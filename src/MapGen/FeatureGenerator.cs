using Godot;
using Godot.NativeInterop;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml;
using Unicorn;

namespace Njord
{
    public partial class FeatureGenerator
    {
        private static readonly Dictionary<string, Func<IGenerateFeatures>> _factoryTable = new Dictionary<string, Func<IGenerateFeatures>>
        {
            { "simple_fill", () => new SimpleFill() },
            { "multi_fill", () => new MultiFill() },
            { "fill_inland_oceans", () => new FillInlandOceans() },
            { "lake_and_river_generator", () => new LakeAndRiverGenerator() },
            { "tiered_ring_generator", () => new TieredRingGenerator() },
            { "tagged_land_modifier", () => new TaggedLandModifier() }
        };

        private IGenerateFeatures _generator;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            string type = json.GetProperty("type").GetString();
            if (!_factoryTable.ContainsKey(type))
                throw new Exception("Missing feature generator type " + type);
            _generator = _factoryTable[type]();
            _generator.Parse(json, stringRegistry);
        }

        public void Apply(GeneratingMap map)
        {
            _generator.Apply(map);
        }
    }

    public interface IGenerateFeatures
    {
        void Apply(GeneratingMap map);
        void Parse(JsonElement json, StringRegistry stringRegistry);
    }

    public struct FillRule
    {
        public StringID[] NoiseMaps;
        public float? Min;
        public float? Max;
        public StringID[] ExcludeTiles;
        public StringID[] RequireTiles;

        public bool Passes(GeneratingMap map, int x, int y)
        {
            if (NoiseMaps != null)
            {
                float value = 0;
                foreach (StringID noiseMap in NoiseMaps)
                {
                    value += map.NoiseMaps[noiseMap][x, y];
                }
                if (Max.HasValue && value > Max.Value) return false;
                if (Min.HasValue && value < Min.Value) return false;
            }
            if (ExcludeTiles != null && ExcludeTiles.Contains(map.Data.Tiles[x, y].TileType)) return false;
            if (RequireTiles != null && !RequireTiles.Contains(map.Data.Tiles[x, y].TileType)) return false;
            return true;
        }

        public static FillRule FromJson(JsonElement json, StringRegistry stringRegistry)
        {
            FillRule rule = new FillRule();
            rule.NoiseMaps = json.GetProperty("noise_maps").GetIds(stringRegistry);
            if (json.TryGetProperty("min", out var minProp))
                rule.Min = minProp.GetSingle();
            if (json.TryGetProperty("max", out var maxProp))
                rule.Max = maxProp.GetSingle();
            rule.ExcludeTiles = json.TryGetProperty("exclude_tiles", out var excludeProp) ? excludeProp.GetIds(stringRegistry) : null;
            rule.RequireTiles = json.TryGetProperty("require_tiles", out var includeProp) ? includeProp.GetIds(stringRegistry) : null;
            return rule;
        }
    }

    public class SimpleFill : IGenerateFeatures
    {
        private StringID _fillTile;
        private FillRule[] _rules;

        public void Apply(GeneratingMap map)
        {
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    bool pass = true;
                    foreach (FillRule rule in _rules)
                    {
                        if (!(pass = rule.Passes(map, x, y))) break;
                    }
                    if (pass)
                        map.SetTile(x, y, _fillTile);
                }
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _fillTile = json.GetProperty("fill_tile").GetId(stringRegistry);
            _rules = json.GetProperty("rules").EnumerateArray().Select(x => FillRule.FromJson(x, stringRegistry)).ToArray();
        }
    }

    public class MultiFill : IGenerateFeatures
    {
        private KeyValuePair<StringID, FillRule[]>[] _orderedFillRules;

        public void Apply(GeneratingMap map)
        {
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    foreach (var pair in _orderedFillRules)
                    {
                        bool pass = true;
                        foreach (FillRule rule in pair.Value)
                        {
                            if (!(pass = rule.Passes(map, x, y))) break;
                        }
                        if (pass)
                        {
                            map.SetTile(x, y, pair.Key);
                            break;
                        }
                    }

                }
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _orderedFillRules = json.GetProperty("fills").EnumerateArray().Select(x =>
            {
                StringID tile = x.GetProperty("tile").GetId(stringRegistry);
                FillRule[] rules = x.GetProperty("rules").EnumerateArray().Select(x => FillRule.FromJson(x, stringRegistry)).ToArray();
                return new KeyValuePair<StringID, FillRule[]>(tile, rules);
            }).ToArray();
        }
    }

    public class FillInlandOceans : IGenerateFeatures
    {
        private StringID _fillWithTile;

        public void Apply(GeneratingMap map)
        {
            bool[,] visited = new bool[map.Settings.Width, map.Settings.Height];
            Queue<MapPosition> toVisit = new Queue<MapPosition>();
            MapPosition firstTile = new MapPosition(0, 0);
            visited[0, 0] = true;
            toVisit.Enqueue(firstTile);
            MapPosition currTile;
            while (toVisit.Count > 0)
            {
                currTile = toVisit.Dequeue();
                var neighbours = currTile.GetNeighbours();
                while (neighbours.Next(out var p))
                {
                    if (p.Q < 0 || p.R < 0 || p.Q >= map.Settings.Width || p.R >= map.Settings.Height) continue;
                    if (map.Data.IsWaterTile(p.Q, p.R) && !visited[p.Q, p.R])
                    {
                        visited[p.Q, p.R] = true;
                        toVisit.Enqueue(p);
                    }
                }
            }
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    if (map.Data.IsWaterTile(x, y) && !visited[x, y])
                    {
                        map.SetTile(x, y, _fillWithTile);
                    }
                }
            }
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    if (!map.Data.IsWaterTile(x, y))
                    {
                        bool coastal = false;
                        var neighbours = new MapPosition(x, y).GetNeighbours();
                        while (neighbours.Next(out MapPosition neighbour))
                        {
                            if (map.Data.IsWaterTile(neighbour))
                            {
                                coastal = true;
                                break;
                            }
                        }
                        if (coastal)
                            map.AddTag(x, y, MapTagConstants.CoastalTag);
                    }
                }
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _fillWithTile = json.GetProperty("fill_with_tile").GetId(stringRegistry);
        }
    }

    public class LakeAndRiverGenerator : IGenerateFeatures
    {
        private StringID _heightMap;
        private StringID _rainfallMap;
        private StringID _mountainMap;

        private StringSetID _excludeTiles;

        private float _heightMapWeight;
        private float _rainfallMapWeight;
        private float _mountainMapWeight;

        private float _startLocationProbsShiftUpHeight;

        private int _riversMin;
        private int _riversMax;

        private int _minLengthToExist;
        private int _minLengthToCountAsRiver;

        private StringID _lakeTile;

        private int _minLakesSmall;
        private int _maxLakesSmall;
        private int _minLakesBig;
        private int _maxLakesBig;
        private int _minLakeTilesInBigLakes;
        private int _maxLakeTilesInBigLakes;
        private float SumAllMaps(GeneratingMap map, int x, int y)
        {
            if (!map.Data.IsInBounds(x, y)) return float.MinValue;
            return map.NoiseMaps[_heightMap][x, y] * _heightMapWeight
                + map.NoiseMaps[_rainfallMap][x, y] * _rainfallMapWeight
                + map.NoiseMaps[_mountainMap][x, y] * _mountainMapWeight;
        }
        private float SumHeight(GeneratingMap map, int x, int y)
        {
            if (!map.Data.IsInBounds(x, y)) return float.MinValue;
            float radialFalloff = 2 * ((x - map.Settings.Width / 2) * (x - map.Settings.Width / 2) + (y - map.Settings.Height / 2) * (y - map.Settings.Height / 2));
            radialFalloff /= (map.Settings.Width + map.Settings.Height) * (map.Settings.Width + map.Settings.Height) / 16f;
            return map.NoiseMaps[_heightMap][x, y] * _heightMapWeight
                + map.NoiseMaps[_mountainMap][x, y] * _mountainMapWeight * 2
                - radialFalloff;
        }
        private float SumHeight2(GeneratingMap map, int x, int y)
        {
            if (!map.Data.IsInBounds(x, y)) return float.MinValue;
            float radialFalloff = 2 * ((x - map.Settings.Width / 2) * (x - map.Settings.Width / 2) + (y - map.Settings.Height / 2) * (y - map.Settings.Height / 2));
            radialFalloff /= (map.Settings.Width + map.Settings.Height) * (map.Settings.Width + map.Settings.Height) / 16f;
            return map.NoiseMaps[_heightMap][x, y] * _heightMapWeight
                + map.NoiseMaps[_mountainMap][x, y] * _mountainMapWeight
                - radialFalloff;
        }
        private float SumHeight(GeneratingMap map, MapPosition pos)
        {
            return SumHeight(map, pos.Q, pos.R);
        }

        private bool AlreadyIsRiver(GeneratingMap map, MapPosition pos)
        {
            foreach (var river in map.Rivers)
            {
                if (river.Contains(pos)) return true;
            }
            return false;
        }

        private float StartingLocationProbFunction(GeneratingMap map, MapPosition pos)
        {
            float noise = SumHeight2(map, pos.Q, pos.R) + _startLocationProbsShiftUpHeight;
            if (map.Data.GetTile(pos).TileType == _lakeTile)
                noise += 0.5f;

            return Mathf.Max(0.0f, noise * noise);
        }

        public void Apply(GeneratingMap map)
        {
            int rivers = map.Random.Next(_riversMin, _riversMax);

            while (rivers >= 0)
            {
                float totalAcrossMap = FeatureGeneratorUtils.TotalProbBuckets(map, StartingLocationProbFunction);
                MapPosition startLocation = FeatureGeneratorUtils.GetLocation(map, totalAcrossMap, StartingLocationProbFunction);

                // if it is in ocean try again
                if (map.Data.IsWaterTile(startLocation) && map.Data.GetTile(startLocation).TileType != _lakeTile)
                    continue;
                if (AlreadyIsRiver(map, startLocation))
                    continue;

                River river = new River();
                float curr = SumHeight(map, startLocation.Q, startLocation.R);
                MapPosition currLocation = startLocation;
                MapPosition delta = new MapPosition(0, 0);
                while (true)
                {
                    river.Add(currLocation);
                    if (currLocation != startLocation && map.Data.IsWaterTile(currLocation))
                        break;
                    if (AlreadyIsRiver(map, currLocation))
                        break;
                    int bestNeighbour = -1;
                    float best = float.MaxValue;
                    MapPosition[] neighbours = currLocation.GetNeighbours().ToArray();
                    for (int i = 0; i < neighbours.Length; i++)
                    {
                        if (river.Contains(neighbours[i])) continue;
                        if (map.StringRegistry.Contains(_excludeTiles, map.Data.GetTile(neighbours[i]).TileType)) continue;
                        
                        int dq = neighbours[i].Q - currLocation.Q;
                        int dr = neighbours[i].R - currLocation.R;
                        if (new MapPosition(dq, dr).Dot(delta) < 0)
                            continue;

                        //if (sq)

                        float height = SumHeight(map, neighbours[i]);// - (momentumX * dq) - (momentumY * dr);
                        if (height < best)
                        {
                            best = height;
                            bestNeighbour = i;
                        }
                    }
                    if (bestNeighbour == -1)
                    {
                        GD.Print(currLocation, " ", delta);
                        break;
                    }
                    delta += new MapPosition(neighbours[bestNeighbour].Q -currLocation.Q, neighbours[bestNeighbour].R -currLocation.R);
                    //currMomentum = Mathf.Max(currMomentum - 0.6f, 0f);
                    currLocation = neighbours[bestNeighbour];
                    curr = best;
                }
                if (river.Count < _minLengthToExist)
                    continue;
                if (!map.Data.IsWaterTile(currLocation))
                    continue;
                map.Rivers.Add(river);
                if (river.Count >= _minLengthToCountAsRiver)
                    rivers--;
            }
            CreateBigLakes(map);
            CreateSmallLakes(map);

            map.BakeRivers();
        }

        private float SmallLakeProbFunc(GeneratingMap map, MapPosition pos)
        {
            if (map.Data.IsWaterTile(pos)) return 0.0f;
            if (map.Data.HasTag(pos, MapTagConstants.CoastalTag)) return 0.0f;

            foreach (List<MapPosition> river in map.Rivers)
            {
                if (river[0].Equals(pos))
                    return 1.0f;
            }

            float height = SumHeight(map, pos);
            var neighbours = pos.GetNeighbours();
            while (neighbours.Next(out var neighbour))
            {
                if (map.Data.IsWaterTile(neighbour)) return 0;
                float neighbourHeight = SumHeight(map, neighbour);
                if (neighbourHeight < height) return 0.1f;
            }

            return 1.0f;
        }
        private void CreateSmallLakes(GeneratingMap map)
        {
            int lakes = map.Random.Next(_minLakesSmall, _maxLakesSmall);
            while (lakes >= 0)
            {
                float totalLakeProb = FeatureGeneratorUtils.TotalProbBuckets(map, SmallLakeProbFunc);
                MapPosition pos = FeatureGeneratorUtils.GetLocation(map, totalLakeProb, SmallLakeProbFunc);
                map.SetTile(pos, _lakeTile);
                lakes--;
            }
        }

        private void CreateBigLakes(GeneratingMap map)
        {
            int lakes = map.Random.Next(_minLakesBig, _maxLakesBig);
            while (lakes >= 0)
            {
                float totalLakeProb = FeatureGeneratorUtils.TotalProbBuckets(map, SmallLakeProbFunc);
                MapPosition pos = FeatureGeneratorUtils.GetLocation(map, totalLakeProb, SmallLakeProbFunc);
                int tiles = map.Random.Next(_minLakeTilesInBigLakes, _maxLakeTilesInBigLakes);
                SortedList<int, MapPosition> toExplore = new SortedList<int, MapPosition>();
                while (tiles >= 0)
                {
                    map.SetTile(pos, _lakeTile);
                    var neighbours = pos.GetNeighbours();
                    while (neighbours.Next(out var neighbour))
                    {
                        if (map.Data.IsWaterTile(neighbour))
                            continue;
                        if (map.Data.HasTag(neighbour, MapTagConstants.CoastalTag))
                            continue;
                        int newKey = map.Random.Next(1000);
                        while (toExplore.ContainsKey(newKey)) newKey = map.Random.Next(1000);
                        toExplore.Add(newKey, neighbour);
                    }
                    
                    if (toExplore.Count == 0) break;
                    int key = toExplore.First().Key;
                    pos = toExplore[key];
                    toExplore.Remove(key);
                    tiles--;
                }
                lakes--;
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _riversMin = json.GetProperty("min_rivers").GetInt32();
            _riversMax = json.GetProperty("max_rivers").GetInt32();
            _heightMap = json.GetProperty("height_map").GetId(stringRegistry);
            _rainfallMap = json.GetProperty("rainfall_map").GetId(stringRegistry);
            _mountainMap = json.GetProperty("mountain_map").GetId(stringRegistry);
            _heightMapWeight = json.GetProperty("height_map_weight").GetSingle();
            _rainfallMapWeight = json.GetProperty("rainfall_map_weight").GetSingle();
            _mountainMapWeight = json.GetProperty("mountain_map_weight").GetSingle();
            _minLengthToCountAsRiver = json.GetProperty("min_length_to_count_as_river").GetInt32();
            _minLengthToExist = json.GetProperty("min_length_to_exist").GetInt32();
            _startLocationProbsShiftUpHeight = json.GetProperty("start_location_prob_shift_up_height").GetSingle();
            _lakeTile = json.GetProperty("lake_tile").GetId(stringRegistry);
            _minLakesSmall = json.GetProperty("min_small_lakes").GetInt32();
            _maxLakesSmall = json.GetProperty("max_small_lakes").GetInt32();
            _minLakesBig = json.GetProperty("min_big_lakes").GetInt32();
            _maxLakesBig = json.GetProperty("max_big_lakes").GetInt32();
            _minLakeTilesInBigLakes = json.GetProperty("min_tiles_in_big_lakes").GetInt32();
            _maxLakeTilesInBigLakes = json.GetProperty("max_tiles_in_big_lakes").GetInt32();
            _excludeTiles = stringRegistry.GetId(json.GetProperty("exclude_tiles").GetIds(stringRegistry));
        }
    }

    public class TiersByMaxGenerator : IGenerateFeatures
    {
        private StringID _noiseMap;
        private StringID _baseTile;

        private StringID[] _tierTiles;
        private int[] _tierMins;
        private int[] _tierMaxes;


        public void Apply(GeneratingMap map)
        {
            List<MapPosition> positiveScores = new List<MapPosition>();
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    float score = map.NoiseMaps[_noiseMap][x, y];
                    if (map.Data.GetTile(x, y).TileType == _baseTile)
                    {
                        positiveScores.Add(new MapPosition(x, y));
                    }
                }
            }

            positiveScores.Sort((a, b) => map.NoiseMaps[_noiseMap][a.Q, a.R].CompareTo(map.NoiseMaps[_noiseMap][b.Q, b.R]));

            for (int i = 0; i < _tierMaxes.Length; i++)
            {
                int tiles = map.Random.Next(_tierMins[i], _tierMaxes[i]);
                for (; tiles >= 0; tiles--)
                {
                    if (positiveScores.Count == 0)
                        break;
                    MapPosition next = positiveScores[positiveScores.Count - 1];
                    map.SetTile(next, _tierTiles[i]);
                    positiveScores.RemoveAt(positiveScores.Count - 1);
                }
            }

            while (positiveScores.Count > 0)
            {
                MapPosition next = positiveScores[positiveScores.Count - 1];
                map.SetTile(next, _tierTiles[_tierTiles.Length - 1]);
                positiveScores.RemoveAt(positiveScores.Count - 1);
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _baseTile = json.GetProperty("base_tile").GetId(stringRegistry);
            _noiseMap = json.GetProperty("noise_map").GetId(stringRegistry);
            _tierMins = json.GetProperty("min_tiles_per_tier").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            _tierMaxes = json.GetProperty("max_tiles_per_tier").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            _tierTiles = json.GetProperty("tier_tiles").GetIds(stringRegistry);
        }
    }

    public class TieredRingGenerator : IGenerateFeatures
    {
        private StringID _baseTile;
        private int _sumNeighbourRounds;

        private StringID _highTierTile;
        private StringID _midTierTile;
        private StringID _lowTierTile;

        private int _minHighTierTiles;
        private int _maxHighTierTiles;
        private int _minMidTierTiles;
        private int _maxMidTierTiles;

        private bool _countWaterAsBase;

        public void Apply(GeneratingMap map)
        {
            int[,] scores = new int[map.Settings.Width, map.Settings.Height];

            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    if (_countWaterAsBase && map.Data.IsWaterTile(x, y))
                        scores[x, y] = 1;
                    else
                        scores[x, y] = (map.Data.GetTile(x, y).TileType == _baseTile) ? 1 : 0;
                }
            }

            for (int i = 0; i < _sumNeighbourRounds; i++)
            {
                scores = DoScoreIteration(map, scores);
            }

            List<MapPosition> positiveScores = new List<MapPosition>();
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    int score = scores[x, y];
                    if (score > 0 && map.Data.GetTile(x, y).TileType == _baseTile)
                    {
                        positiveScores.Add(new MapPosition(x, y));
                    }
                }
            }

            positiveScores.Sort((a, b) => scores[a.Q, a.R].CompareTo(scores[b.Q, b.R]));

            int highTierTiles = map.Random.Next(_minHighTierTiles, _maxHighTierTiles);
            for (int i = 0; i < highTierTiles; i++)
            {
                if (positiveScores.Count == 0) break;
                MapPosition next = positiveScores[positiveScores.Count - 1];
                map.SetTile(next, _highTierTile);
                positiveScores.RemoveAt(positiveScores.Count - 1);
            }

            int midTierTiles = map.Random.Next(_minMidTierTiles, _maxMidTierTiles);
            for (int i = 0; i < midTierTiles; i++)
            {
                if (positiveScores.Count == 0) break;
                MapPosition next = positiveScores[positiveScores.Count - 1];
                map.SetTile(next, _midTierTile);
                positiveScores.RemoveAt(positiveScores.Count - 1);
            }

            while (positiveScores.Count > 0)
            {
                MapPosition next = positiveScores[positiveScores.Count - 1];
                map.SetTile(next, _lowTierTile);
                positiveScores.RemoveAt(positiveScores.Count - 1);
            }
        }

        private int[,] DoScoreIteration(GeneratingMap map, int[,] scores)
        {
            int[,] newScores = new int[map.Settings.Width, map.Settings.Height];
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    if (map.Data.GetTile(x, y).TileType != _baseTile)
                        continue;
                    newScores[x, y] = scores[x, y];
                    var neighbours = new MapPosition(x, y).GetNeighbours();
                    while (neighbours.Next(out var neighbour))
                    {
                        if (!map.Data.IsInBounds(neighbour) || map.Data.GetTile(neighbour).TileType != _baseTile)
                            continue;
                        newScores[x, y] += scores[neighbour.Q, neighbour.R];
                    }
                }
            }
            return newScores;
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _baseTile = stringRegistry.GetId(json.GetProperty("base_tile").GetString());
            _highTierTile = stringRegistry.GetId(json.GetProperty("high_tier_tile").GetString());
            _midTierTile = stringRegistry.GetId(json.GetProperty("mid_tier_tile").GetString());
            _lowTierTile = stringRegistry.GetId(json.GetProperty("low_tier_tile").GetString());
            _countWaterAsBase = json.GetProperty("count_water_as_base").GetBoolean();
            _minHighTierTiles = json.GetProperty("min_high_tier_tiles").GetInt32();
            _maxHighTierTiles = json.GetProperty("max_high_tier_tiles").GetInt32();
            _minMidTierTiles = json.GetProperty("min_mid_tier_tiles").GetInt32();
            _maxMidTierTiles = json.GetProperty("max_mid_tier_tiles").GetInt32();
            _sumNeighbourRounds = json.GetProperty("sum_neighbour_rounds").GetInt32();
        }
    }

    public class TaggedLandModifier : IGenerateFeatures
    {
        private StringID _baseTile;
        private StringID _tag;
        public StringID _changeToTile;
        private bool _includeNeighbours;
        private float _neighbourProcChance = 1.0f;
        public void Apply(GeneratingMap map)
        {
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    if (map.Data.GetTile(x, y).TileType == _baseTile)
                    {
                        if (map.Data.HasTag(x, y, _tag))
                        {
                            map.SetTile(x, y, _changeToTile);
                            continue;
                        }
                        if (!_includeNeighbours || map.Random.NextDouble() > _neighbourProcChance)
                            continue;

                        var neighbours = new MapPosition(x, y).GetNeighbours();
                        while (neighbours.Next(out var neighbour))
                        {
                            if (map.Data.HasTag(neighbour, _tag))
                            {
                                map.SetTile(x, y, _changeToTile);
                                break;
                            }
                        }
                    }
                }
            }
        }

        public void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            _tag = json.GetProperty("tag").GetId(stringRegistry);
            _changeToTile = json.GetProperty("change_to_tile").GetId(stringRegistry);
            _baseTile = json.GetProperty("base_tile").GetId(stringRegistry);
            _includeNeighbours = json.GetProperty("include_neighbours").GetBoolean();
            if (json.TryGetProperty("neighbour_proc_chance", out var prop))
                _neighbourProcChance = prop.GetSingle();
        }
    }

    public static class FeatureGeneratorUtils
    {
        public static float TotalProbBuckets(GeneratingMap map, Func<GeneratingMap, MapPosition, float> probFunc)
        {
            float sum = 0;
            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    float pr = probFunc(map, new MapPosition(x, y));
                    if (pr > 0) sum += pr;
                }
            }
            return sum;
        }
        public static MapPosition GetLocation(GeneratingMap map, float total, Func<GeneratingMap, MapPosition, float> probFunc)
        {
            float r = (float)map.Random.NextDouble() * total;

            for (int x = 0; x < map.Settings.Width; x++)
            {
                for (int y = 0; y < map.Settings.Height; y++)
                {
                    float pr = probFunc(map, new MapPosition(x, y));
                    if (pr > 0)
                    {
                        r -= pr;
                        if (r <= 0)
                            return new MapPosition(x, y);
                    }
                }
            }
            throw new Exception();
        }
    }
}
