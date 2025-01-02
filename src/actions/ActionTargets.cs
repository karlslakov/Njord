using System.Runtime.InteropServices;
using Unicorn;

namespace Njord
{
    public struct ActionTargets
    {
        private int _count;
        private ActionTarget _0;
        private ActionTarget _1;
        private ActionTarget _2;

        public ActionTarget this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return _0;
                    case 1: return _1;
                    case 2: return _2;
                    default: throw new ArgumentOutOfRangeException();
                }
            }

            set
            {
                switch (index) {
                    case 0: _0 = value; break;
                    case 1: _1 = value; break;
                    case 2: _2 = value; break;
                    default: throw new ArgumentOutOfRangeException();
                }
            }
        }

        public ActionTargets()
        {
            _0 = _1 = _2 = default;
            _count = 0;
        }

        public ActionTargets(ActionTarget target)
        {
            _0 = target;
            _1 = _2 = default;
            _count = 1;
        }

        public ActionTargets(ActionTarget target1, ActionTarget target2)
        {
            _0 = target1;
            _1 = target2;
            _2 = default;
            _count = 2;
        }
        public ActionTargets(ActionTarget target1, ActionTarget target2, ActionTarget target3)
        {
            _0 = target1;
            _1 = target2;
            _2 = target3;
            _count = 3;
        }
    }

    public enum TargetType
    {
        None,
        Position,
        StringID,
        PlayerID
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct ActionTarget
    {
        [FieldOffset(0)]
        private TargetType _type;
        [FieldOffset(4)]
        private MapPosition _positionTarget;
        [FieldOffset(4)]
        private StringID _stringId;
        [FieldOffset(4)]
        private PlayerID _playerTarget;


        public static implicit operator MapPosition(ActionTarget target)
        {
            if (target._type != TargetType.Position)
                throw new Exception($"Tried to convert target of type {target._type} to position");
            return target._positionTarget;
        }

        public static implicit operator ActionTarget(MapPosition position)
        {
            ActionTarget target = default;
            target._type = TargetType.Position;
            target._positionTarget = position;
            return target;
        }

        public static implicit operator StringID(ActionTarget target)
        {
            if (target._type != TargetType.StringID)
                throw new Exception($"Tried to convert target of type {target._type} to stringId");
            return target._stringId;
        }
        public static implicit operator ActionTarget(StringID stringId)
        {
            ActionTarget target = default;
            target._type = TargetType.StringID;
            target._stringId = stringId;
            return target;
        }

        public static implicit operator PlayerID(ActionTarget target)
        {
            if (target._type != TargetType.PlayerID)
                throw new Exception($"Tried to convert target of type {target._type} to playerId");
            return target._playerTarget;
        }
        public static implicit operator ActionTarget(PlayerID playerId)
        {
            ActionTarget target = default;
            target._type = TargetType.PlayerID;
            target._playerTarget = playerId;
            return target;
        }
    }
}
