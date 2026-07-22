using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Slow defteri (FUSION_DESIGN §5). Saf mantık — Unity bağımlılığı yok.
    /// Kural: yüzde = max(mevcut, yeni); bitiş = max(mevcut bitiş, now + süre).
    /// Yani en güçlü slow kazanır, yeni vuruş süreyi YENİLER (yığmaz).
    /// Bu semantik CPU tarafındaki Enemy.ApplySlow ile birebir aynıdır.
    /// </summary>
    public class SlowTable
    {
        private struct Entry
        {
            public float percent;
            public float endTime;
        }

        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);

        public int Count => _entries.Count;

        /// <summary>
        /// Slow uygula. Dönüş: etkin YÜZDE değiştiyse true (çağıran GPU'ya yazmalı).
        /// Yalnız süre yenilendiyse false döner — GPU'ya gereksiz yazım olmaz.
        /// </summary>
        public bool Apply(int key, float percent, float duration, float now)
        {
            if (percent <= 0f || duration <= 0f) return false;

            float end = now + duration;

            if (_entries.TryGetValue(key, out Entry e))
            {
                float newPercent = percent > e.percent ? percent : e.percent;
                float newEnd = end > e.endTime ? end : e.endTime;
                bool percentChanged = newPercent > e.percent;
                _entries[key] = new Entry { percent = newPercent, endTime = newEnd };
                return percentChanged;
            }

            _entries[key] = new Entry { percent = percent, endTime = end };
            return true;
        }

        public bool TryGetSlow(int key, out float percent)
        {
            if (_entries.TryGetValue(key, out Entry e))
            {
                percent = e.percent;
                return true;
            }
            percent = 0f;
            return false;
        }

        public void Remove(int key) => _entries.Remove(key);

        public void Clear() => _entries.Clear();

        /// <summary>
        /// Süresi dolanları tablodan çıkarır ve key'lerini expiredOut'a ekler.
        /// expiredOut temizlenmez — çağıran doldurmadan önce Clear() eder.
        /// </summary>
        public void Tick(float now, List<int> expiredOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
            {
                _entries.Remove(_expiredScratch[i]);
                expiredOut?.Add(_expiredScratch[i]);
            }
        }
    }
}
