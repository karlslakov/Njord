using Godot;

namespace Njord
{
    public struct DBKey : IEquatable<DBKey>
    {
        public readonly Guid Guid;
        public readonly int ParameterIndex;

        public DBKey(Guid guid, int index)
        {
            Guid = guid;
            ParameterIndex = index;
        }

        public bool Equals(DBKey other)
        {
            return Guid == other.Guid && ParameterIndex == other.ParameterIndex;
        }

        public override int GetHashCode()
        {
            return Guid.GetHashCode() ^ ParameterIndex.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            if (obj is not DBKey key) return false;
            return Equals(key);
        }
    }

    public static class UICacheDB
    {
        public enum UpdateResult
        {
            Created,
            Updated,
            Ignored
        }

        private interface IDB
        {

        }

        private class DB<TData> : Dictionary<DBKey, TData>, IDB
        {

        }

        private static Dictionary<Type, IDB> _dbs;

        static UICacheDB()
        {
            _dbs = new Dictionary<Type, IDB>();
        }

        private static DB<TData> GetDB<TData>()
        {
            if (!_dbs.TryGetValue(typeof(TData), out var db))
            {
                db = new DB<TData>();
                _dbs[typeof(TData)] = db;
            }
            return db as DB<TData>;
        }

        public static UpdateResult Update<TData>(DBKey key, TData curr)
        {
            var db = GetDB<TData>();
            
            if (!db.TryGetValue(key, out var old))
            {
                db.Add(key, curr);
                return UpdateResult.Created;
            }

            if (old is IEquatable<TData> equatable)
            {
                if (equatable.Equals(curr))
                    return UpdateResult.Ignored;
            }
            else if (old.Equals(curr))
            {
                return UpdateResult.Ignored;
            }

            db[key] = curr;
            return UpdateResult.Updated;
        }
    }
}
