using Godot;
using System.Data;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class NoiseMap
    {
        public float RadialFalloff = 0;
        public float Frequency { get; set; }
        public string FractalType = "None";
        public float Lacunarity = 2;
        public float Scale = 1;

        private FastNoiseLite _noise;
        private int _centerX;
        private int _centerY;
        private float _radius;

        public void Init(int seed, int width, int height)
        {
            _centerX = width / 2;
            _centerY = height / 2;
            _radius = (width + height) / 4f;

            _noise = new FastNoiseLite(seed);
            _noise.SetFrequency(Frequency);
            _noise.SetFractalType((FastNoiseLite.FractalType)Enum.Parse(typeof(FastNoiseLite.FractalType), FractalType));
            _noise.SetFractalLacunarity(Lacunarity);
        }

        public float GetNoise(int x, int y)
        {
            int distance = MapPosition.HexDistance(new MapPosition(x, y), new MapPosition(_centerY, _centerY));
            float radialFalloff = RadialFalloff * distance * distance; // ((x - _centerX) * (x - _centerX) + (y - _centerY) * (y - _centerY));
            radialFalloff /= _radius * _radius;
            return Scale * (_noise.GetNoise(x, y) - radialFalloff);
        }
        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Frequency = json.GetProperty("frequency").GetSingle();

            if (json.TryGetProperty("scale", out var scaleProp))
                Scale = scaleProp.GetSingle();
            if (json.TryGetProperty("fractal_type", out var fractalTypeProp))
                FractalType = fractalTypeProp.GetString();
            if (json.TryGetProperty("lacunarity", out var lacProp))
                Lacunarity = lacProp.GetSingle(); ;

            if (json.TryGetProperty("radial_falloff", out var radialProp))
                RadialFalloff = radialProp.GetSingle();
        }
    }
}
