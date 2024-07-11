using Godot;

namespace Njord
{
    public static class PlayerColors
    {
        private static readonly Color[] _colors = new Color[] {

            Colors.Red,
            Colors.Blue,
            Colors.Green,
            Colors.Yellow
        };

        public static Color GetColor(PlayerID player)
        {
            return _colors[(int)player.Id - 1];
        }
    }
}
