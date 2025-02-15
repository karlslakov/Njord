using Godot;
using System.Runtime.InteropServices;
using Unicorn;

namespace Njord
{
    public struct ActionTargets : ISerializable
    {
        private int _count;
        private ActionTarget _0;
        private ActionTarget _1;
        private ActionTarget _2;

        public int Count => _count;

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

        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref _count);
            if (_count > 0)
                _0.Serialize(serializer);
            if (_count > 1)
                _1.Serialize(serializer);
            if (_count > 2)
                _2.Serialize(serializer);
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct ActionTarget : ISerializable
    {
        [FieldOffset(0)]
        private TargetType _type;
        [FieldOffset(4)]
        private MapPosition _positionTarget;
        [FieldOffset(4)]
        private AssetID _assetTarget;
        [FieldOffset(4)]
        private PlayerID _playerTarget;

        public TargetType Type
        {
            get { return _type; }
        }

        public MapPosition Position => (MapPosition)this;
        public AssetID Asset => (AssetID)this;
        public PlayerID Player => (PlayerID)this;

        public void Serialize(ISerializer serializer)
        {
            if (serializer.SerializationMode == SerializationMode.Write)
            {
                int asInt = (int)_type;
                serializer.Serialize(ref asInt);
            }
            else
            {
                int asInt = 0;
                serializer.Serialize(ref asInt);
                _type = (TargetType)asInt;
            }

            switch (_type)
            {
                case TargetType.Asset:
                    _assetTarget.Serialize(serializer); break;
                case TargetType.Player:
                    _playerTarget.Serialize(serializer); break;
                case TargetType.Position:
                    _positionTarget.Serialize(serializer); break;
            }
        }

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

        public static implicit operator AssetID(ActionTarget target)
        {
            if (target._type != TargetType.Asset)
                throw new Exception($"Tried to convert target of type {target._type} to stringId");
            return target._assetTarget;
        }
        public static implicit operator ActionTarget(AssetID asset)
        {
            ActionTarget target = default;
            target._type = TargetType.Asset;
            target._assetTarget = asset;
            return target;
        }

        public static implicit operator PlayerID(ActionTarget target)
        {
            if (target._type != TargetType.Player)
                throw new Exception($"Tried to convert target of type {target._type} to playerId");
            return target._playerTarget;
        }
        public static implicit operator ActionTarget(PlayerID playerId)
        {
            ActionTarget target = default;
            target._type = TargetType.Player;
            target._playerTarget = playerId;
            return target;
        }
    }
}
