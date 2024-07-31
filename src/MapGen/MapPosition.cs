using Godot;
using System.Collections;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Xml.Serialization;

namespace Njord
{
    // using math from https://www.redblobgames.com/grids/hexagons/
    public partial struct MapPosition : IEquatable<MapPosition>
    {
        public const int NUM_NEIGHBOURS = 6;
        public static readonly MapPosition[] DIRECTIONS = new MapPosition[] {
            new MapPosition(1, 0),
            new MapPosition(-1, 0),
            new MapPosition(0, 1),
            new MapPosition(0, -1),
            new MapPosition(1, -1),
            new MapPosition(-1, 1),
         };

        public MapPosition(int q, int r)
        {
            Q = q;
            R = r;
        }

        // have to use cube coords for dot to make sense
        public int Dot(MapPosition other)
        {
            int s = -Q - R;
            int otherS = -other.Q - other.R;
            return Q * other.Q  + R * other.R + s * otherS;
        }

        public static MapPosition FromOffset(int x, int y)
        {
            return new MapPosition(
                x - (y - (y & 1)) / 2,
                y
                );
        }
        public static Vector2I ToOffset(MapPosition pos)
        {
            return new Vector2I(pos.Q + (pos.R - (pos.R & 1)) / 2, pos.R);
        }

        public static MapPosition operator +(MapPosition left, MapPosition right)
        {
            return new MapPosition(left.Q + right.Q, left.R + right.R);
        }
        public static MapPosition operator -(MapPosition left, MapPosition right)
        {
            return new MapPosition(left.Q - right.Q, left.R - right.R);
        }
        public static bool operator ==(MapPosition a, MapPosition b)
        {
            return a.Q == b.R && a.Q == b.R;
        }
        public static bool operator !=(MapPosition a, MapPosition b)
        {
            return a.Q != b.R || a.Q != b.R;
        }

        public static implicit operator Vector2I(MapPosition pos)
        {
            return ToOffset(pos);
        }

        public MapPositionNeighboursIterator GetNeighbours()
        {
            return new MapPositionNeighboursIterator(this);
        }

        public MapPositionRadialIterator GetWithinRadius(int radius)
        {
            return new MapPositionRadialIterator(this, radius);
        }

        public static int HexDistance(MapPosition a, MapPosition b)
        {
            return (Math.Abs(a.Q - b.Q) + Math.Abs(a.R - b.R) + Math.Abs(a.Q + a.R - b.Q - b.R)) / 2;
        }

        public override string ToString()
        {
            return $"({Q}, {R})";
        }

        public bool Equals(MapPosition other)
        {
            return Q == other.Q && R == other.R;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Q, R);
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
                neighbour = _origin + DIRECTIONS[_index];
                _index++;
                return true;
            }

            // NOT FOR USE AT RUNTIME -- ALLOCATES
            public MapPosition[] ToArray()
            {
                MapPosition origin = _origin;
                return DIRECTIONS.Select(x => x + origin).ToArray();
            }
        }

        public struct MapPositionRadialIterator
        {
            private MapPosition _origin;
            private int _q;
            private int _r;
            private int _radius;

            // (q, r, s) in delta
            // distance is max(abs(q), abs(r), abs(s))         s = -q-r
            // max(abs(q), abs(r), abs(s)) <= radius
            // therefor
            // abs(q) <= radius
            // abs(r) <= radius
            // abs(-q-r) <= radius
            //   -> -q-r <= radius    -r <= radius + q       r >= -radius-q
            //   ->  q+r <= radius    r <= radius - q
            //   r goes from -radius-q to radius-q
            //   but abs(r) also <= radius, hence min/max


            public MapPositionRadialIterator(MapPosition origin, int radius)
            {
                _origin = origin;
                _radius = radius;
                _q = -radius;
                _r = 0; // -radius - q == 0
            }

            public bool Next(out MapPosition pos)
            {
                if (_q > _radius)
                {
                    pos = default;
                    return false;
                }
                pos = _origin + new MapPosition(_q, _r);
                _r++;
                if (_r >= Math.Min(_radius, _radius - _q))
                {
                    _q++;
                    _r = Math.Max(-_radius, -_radius - _q);
                }
                return true;
            }
        }
    }
}
