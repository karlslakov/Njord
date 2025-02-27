using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class ConstructionTimeSettings
    {
        private int[] _penaltyByDistance;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            var penalties = json.GetProperty("distance_penalty");
            List<int> penaltyByDistance = new List<int>();
            int maxDist = 0;
            foreach (var prop in penalties.EnumerateObject())
            {
                string name = prop.Name;
                if (!int.TryParse(name, out int dist))
                    throw new Exception($"Cannot parse {name}. Distance penalty property names must be ints");
                int lastPenalty = penaltyByDistance.Count > 0 ? penaltyByDistance[penaltyByDistance.Count - 1] : 0;
                while (maxDist < dist)
                {
                    penaltyByDistance.Add(lastPenalty);
                    maxDist++;
                }
                penaltyByDistance.Add(prop.Value.GetInt32());
            }
            _penaltyByDistance = penaltyByDistance.ToArray();
        }

        public int GetDistancePenalty(int hexDist)
        {
            if (hexDist > _penaltyByDistance.Length)
                return _penaltyByDistance[_penaltyByDistance.Length - 1];
            return _penaltyByDistance[hexDist];
        }
    }
}
