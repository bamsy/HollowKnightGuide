using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>A queue that always hands out the entry with the smallest key.</summary>
    class MinHeap
    {
        readonly List<KeyValuePair<float, int>> _items = new List<KeyValuePair<float, int>>(1024);

        public int Count
        {
            get { return _items.Count; }
        }

        public void Push(float key, int value)
        {
            _items.Add(new KeyValuePair<float, int>(key, value));
            int i = _items.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_items[parent].Key <= _items[i].Key)
                    break;
                Swap(i, parent);
                i = parent;
            }
        }

        public KeyValuePair<float, int> Pop()
        {
            var smallest = _items[0];
            _items[0] = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            int i = 0;
            while (true)
            {
                int left = 2 * i + 1,
                    right = left + 1,
                    least = i;
                if (left < _items.Count && _items[left].Key < _items[least].Key)
                    least = left;
                if (right < _items.Count && _items[right].Key < _items[least].Key)
                    least = right;
                if (least == i)
                    return smallest;
                Swap(i, least);
                i = least;
            }
        }

        void Swap(int a, int b)
        {
            var item = _items[a];
            _items[a] = _items[b];
            _items[b] = item;
        }
    }
}
