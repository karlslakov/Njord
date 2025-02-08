using System.Collections;

namespace Njord
{
    public class ListDict<K, V> : IEnumerable<KeyValuePair<K, List<V>>>
    {
        private Dictionary<K, List<V>> _dict;

        public ListDict()
        {
            _dict = new Dictionary<K, List<V>>();
        }

        public void Add(K key, V value)
        {
            if (!_dict.TryGetValue(key, out var list))
            {
                list = Pool<List<V>>.Get();
                _dict.Add(key, list);
            }
            list.Add(value);
        }

        public bool ContainsKey(K key) => _dict.ContainsKey(key);

        public List<V> Get(K key)
        {
            return _dict[key];
        }

        public void Clear()
        {
            foreach (var list in _dict.Values)
                Pool<List<V>>.Free(list);
            _dict.Clear();
        }

        public IEnumerator<KeyValuePair<K, List<V>>> GetEnumerator() => _dict.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _dict.GetEnumerator();
    }
}
