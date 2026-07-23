using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Süreli hasar kanalları. Bleed = Asena (Faz 6); Burn = Ak Ana / Ötüken Ana (Faz 7-8).
    /// Değerler anahtar hesabında kullanılır — sıra DEĞİŞTİRİLMEMELİ.
    /// </summary>
    public enum DotChannel
    {
        Bleed = 0,
        Burn = 1
    }

    /// <summary>Bir tick'te tek bir düşmana yazılacak toplam DoT hasarı.</summary>
    public struct DotHit
    {
        public int key;
        public float damage;
    }

    /// <summary>
    /// Süreli hasar defteri. Saf mantık — Unity bağımlılığı yok.
    ///
    /// Semantik SlowTable ile bilinçli olarak AYNI (§5):
    /// kanal başına dps = max(mevcut, yeni), bitiş = max(mevcut, now + süre).
    /// Yeni vuruş yığmaz, YENİLER.
    ///
    /// Kanallar bağımsız işler ama Tick çıktısında düşman başına TEK DotHit'te
    /// toplanır — böylece Unity tarafında tek TakeDamage çağrısı olur.
    ///
    /// Anahtar çağıranın alanıdır; Unity tarafında gpuIndex verilir. gpuIndex
    /// free-list'ten geri dönüştüğü için despawn'da RemoveEnemy ÇAĞRILMAK ZORUNDA.
    /// </summary>
    public class DotTable
    {
        private const int CHANNEL_COUNT = 2;

        private struct Entry
        {
            public float dps;
            public float endTime;
        }

        // Anahtar: key * CHANNEL_COUNT + (int)channel
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);
        private readonly Dictionary<int, float> _aggregateScratch = new Dictionary<int, float>();

        /// <summary>Aktif kayıt sayısı (kanal başına ayrı sayılır).</summary>
        public int Count => _entries.Count;

        private static int ComposeKey(int key, DotChannel channel)
            => key * CHANNEL_COUNT + (int)channel;

        private static int DecomposeKey(int composed)
            => composed / CHANNEL_COUNT;

        /// <summary>
        /// DoT uygula. Dönüş: etkin DPS arttıysa true (yalnız süre yenilendiyse false).
        /// </summary>
        public bool Apply(int key, DotChannel channel, float dps, float duration, float now)
        {
            if (dps <= 0f || duration <= 0f) return false;

            int composed = ComposeKey(key, channel);
            float end = now + duration;

            if (_entries.TryGetValue(composed, out Entry e))
            {
                float newDps = dps > e.dps ? dps : e.dps;
                float newEnd = end > e.endTime ? end : e.endTime;
                bool dpsChanged = newDps > e.dps;
                _entries[composed] = new Entry { dps = newDps, endTime = newEnd };
                return dpsChanged;
            }

            _entries[composed] = new Entry { dps = dps, endTime = end };
            return true;
        }

        /// <summary>
        /// Süresi dolanları atar, kalanları deltaTime kadar işletir ve düşman başına
        /// toplanmış hasarı hitsOut'a yazar. hitsOut TEMİZLENMEZ — çağıran Clear() eder.
        ///
        /// Süresi tick aralığı içinde dolan kaydın son kısmi tick'i kaybolur;
        /// sapma deltaTime × dps ile sınırlıdır ve kabul edilmiştir.
        /// </summary>
        public void Tick(float now, float deltaTime, List<DotHit> hitsOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }
            for (int i = 0; i < _expiredScratch.Count; i++)
                _entries.Remove(_expiredScratch[i]);

            if (_entries.Count == 0 || deltaTime <= 0f || hitsOut == null) return;

            _aggregateScratch.Clear();
            foreach (var kv in _entries)
            {
                int enemyKey = DecomposeKey(kv.Key);
                float dmg = kv.Value.dps * deltaTime;
                float acc;
                _aggregateScratch.TryGetValue(enemyKey, out acc);
                _aggregateScratch[enemyKey] = acc + dmg;
            }

            foreach (var kv in _aggregateScratch)
                hitsOut.Add(new DotHit { key = kv.Key, damage = kv.Value });
        }

        /// <summary>Bir düşmanın TÜM kanallarını sil (despawn / slot geri dönüşümü).</summary>
        public void RemoveEnemy(int key)
        {
            for (int c = 0; c < CHANNEL_COUNT; c++)
                _entries.Remove(key * CHANNEL_COUNT + c);
        }

        public void Clear()
        {
            _entries.Clear();
            _expiredScratch.Clear();
            _aggregateScratch.Clear();
        }
    }
}
