namespace Njord
{
    public readonly struct Optional<T> where T : struct
    {
        public bool HasValue { get; }

        public T Value { get; }

        public Optional(T val)
        {
            this.HasValue = true;
            this.Value = val;
        }

        public static implicit operator Optional<T>(T val) { return new Optional<T>(val); }
    }

    public static class OptionalExtensions
    {
        public static Optional<ActionTarget> ToActionTarget(this Optional<MapPosition> x) 
        {
            if (x.HasValue)
                return new Optional<ActionTarget>(x.Value);
            return default;
        }
    }
}
