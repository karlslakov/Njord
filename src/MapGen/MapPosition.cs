using Godot;
using System.Collections;
using System.Data.Common;
using System.Xml.Serialization;

namespace Njord
{
    public partial struct MapPosition
    {
        public const int NUM_NEIGHBOURS = 6;
        private static readonly MapPosition[] _neighbourOffsetsEven = new MapPosition[]
        {
            new MapPosition(-1, 0),
            new MapPosition(1, 0),
            new MapPosition(0, -1),
            new MapPosition(0, 1),
            new MapPosition(-1, -1),
            new MapPosition(-1, 1)
        };
        private static readonly MapPosition[] _neighbourOffsetsOdd = new MapPosition[]
        {
            new MapPosition(-1, 0),
            new MapPosition(1, 0),
            new MapPosition(0, -1),
            new MapPosition(0, 1),
            new MapPosition(1, -1),
            new MapPosition(1, 1)
        }; 


        public MapPosition(int x, int y)
        {
            X = x; Y = y;
        }

        public static MapPosition operator +(MapPosition left, MapPosition right)
        {
            return new MapPosition(left.X + right.X, left.Y + right.Y);
        }
        public static bool operator ==(MapPosition a, MapPosition b)
        {
            return a.X == b.X && a.Y == b.Y;
        }
        public static bool operator !=(MapPosition a, MapPosition b)
        {
            return a.X != b.X || a.Y != b.Y;
        }
        public static implicit operator Vector2I(MapPosition pos)
        {
            return new Vector2I(pos.X, pos.Y);
        }

        public MapPositionNeighboursIterator GetNeighbours()
        {
            return new MapPositionNeighboursIterator(this);
        }

        public static int HexDistance(MapPosition a, MapPosition b)
        {
            // from https://www.redblobgames.com/grids/hexagons/
            int aQ = a.X - (a.Y - (a.Y & 1)) / 2;
            int aR = a.Y;

            int bQ = b.X - (b.Y - (b.Y & 1)) / 2;
            int bR = b.Y;

            return (Math.Abs(aQ - bQ) + Math.Abs(aR - bR) + Math.Abs(aQ + aR - bQ - bR)) / 2;
        }


        public struct MapPositionNeighboursIterator
        {
            private MapPosition _origin;
            private int _index;

            public MapPositionNeighboursIterator(MapPosition origin)
            {
                _origin = origin;
                _index = 0;
            }

            public bool Next(out MapPosition neighbour)
            {
                if (_index >= NUM_NEIGHBOURS)
                {
                    neighbour = default;
                    return false;
                }
                neighbour = _origin + ((_origin.Y % 2) == 0 ? _neighbourOffsetsEven[_index] : _neighbourOffsetsOdd[_index]);
                _index++;
                return true;
            }

            // NOT FOR USE AT RUNTIME -- ALLOCATES
            public MapPosition[] ToArray()
            {
                MapPosition[] basePos = (_origin.Y % 2) == 0 ? _neighbourOffsetsEven : _neighbourOffsetsOdd;
                MapPosition origin = _origin;
                return basePos.Select(x => x + origin).ToArray();
            }
        }
    }
}
