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
            float radialFalloff = RadialFalloff * ((x - _centerX) * (x - _centerX) + (y - _centerY) * (y - _centerY));
            radialFalloff /= _radius * _radius;
            return Scale * (_noise.GetNoise(x, y) - radialFalloff);
        }
        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            Frequency = json.GetProperty("frequency").GetSingle();

            if (json.GetProperty("scale").TryGetSingle(out var scale))
                Scale = scale;
            string fractalType = json.GetProperty("fractal_type").GetString();
            if (!string.IsNullOrEmpty(fractalType))
                FractalType = fractalType;
            if (json.GetProperty("lacunarity").TryGetSingle(out var lac))
                Lacunarity = lac;

            if (json.GetProperty("radial_falloff").TryGetSingle(out var radial))
                RadialFalloff = radial;
        }
    }
}
