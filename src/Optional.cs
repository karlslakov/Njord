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
    }
}
