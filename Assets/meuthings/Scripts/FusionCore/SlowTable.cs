using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Slow kaynakları. Her kanal KENDİ süresini tutar.
    /// Değerler anahtar hesabında kullanılır — sıra DEĞİŞTİRİLMEMELİ.
    /// </summary>
    public enum SlowChannel
    {
        Tower = 0,       // kule vuruşları (Umay tabanı / Umay küpü / Asena)
        PlayerAura = 1,  // oyuncunun sürekli Frost aurası
        AkAnaWall = 2    // Ak Ana duvarı ve eşsiz halka alanı
    }

    /// <summary>
    /// Slow defteri (FUSION_DESIGN §5). Saf mantık — Unity bağımlılığı yok.
    ///
    /// Kanal başına kural: yüzde = max(mevcut, yeni); bitiş = max(mevcut, now + süre).
    /// Yani aynı kaynaktan gelen en güçlü slow kazanır, yeni vuruş süreyi YENİLER.
    ///
    /// KANALLAR BAĞIMSIZDIR. Etkin yüzde = yaşayan kanalların maksimumu.
    /// Neden: sürekli yeniden uygulanan zayıf bir aura (PlayerAura), tek kayıtlı
    /// modelde güçlü bir kule slow'unun (Tower) süresini süresiz uzatıyordu —
    /// büyüklük ve ömür aynı kayıtta birleştiği için. Ayrı kanal bunu keser.
    ///
    /// gpuIndex free-list'ten geri dönüştüğü için despawn'da Remove ÇAĞRILMAK ZORUNDA.
    /// </summary>
    public class SlowTable
    {
        private const int CHANNEL_COUNT = 3;

        private struct Entry
        {
            public float percent;
            public float endTime;
        }

        // Anahtar: key * CHANNEL_COUNT + (int)channel
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);
        private readonly HashSet<int> _touchedScratch = new HashSet<int>();
        private readonly Dictionary<int, float> _beforeScratch = new Dictionary<int, float>();

        /// <summary>Aktif kayıt sayısı (kanal başına ayrı sayılır).</summary>
        public int Count => _entries.Count;

        private static int ComposeKey(int key, SlowChannel channel)
            => key * CHANNEL_COUNT + (int)channel;

        private static int DecomposeKey(int composed)
            => composed / CHANNEL_COUNT;

        /// <summary>Geriye dönük uyumlu aşırı yükleme — Tower kanalına yazar.</summary>
        public bool Apply(int key, float percent, float duration, float now)
            => Apply(key, SlowChannel.Tower, percent, duration, now);

        /// <summary>
        /// Slow uygula. Dönüş: anahtarın ETKİN yüzdesi arttıysa true
        /// (çağıran GPU'ya yazmalı). Yalnız süre yenilendiyse false.
        /// </summary>
        public bool Apply(int key, SlowChannel channel, float percent, float duration, float now)
        {
            if (percent <= 0f || duration <= 0f) return false;

            TryGetSlow(key, out float before);

            int composed = ComposeKey(key, channel);
            float end = now + duration;

            if (_entries.TryGetValue(composed, out Entry e))
            {
                _entries[composed] = new Entry
                {
                    percent = percent > e.percent ? percent : e.percent,
                    endTime = end > e.endTime ? end : e.endTime
                };
            }
            else
            {
                _entries[composed] = new Entry { percent = percent, endTime = end };
            }

            TryGetSlow(key, out float after);
            return after > before;
        }

        /// <summary>Anahtarın etkin (en güçlü) slow yüzdesi.</summary>
        public bool TryGetSlow(int key, out float percent)
        {
            percent = 0f;
            bool found = false;

            for (int c = 0; c < CHANNEL_COUNT; c++)
            {
                if (!_entries.TryGetValue(key * CHANNEL_COUNT + c, out Entry e)) continue;
                found = true;
                if (e.percent > percent) percent = e.percent;
            }

            return found;
        }

        /// <summary>Bir düşmanın TÜM kanallarını sil (despawn / slot geri dönüşümü).</summary>
        public void Remove(int key)
        {
            for (int c = 0; c < CHANNEL_COUNT; c++)
                _entries.Remove(key * CHANNEL_COUNT + c);
        }

        public void Clear()
        {
            _entries.Clear();
            _expiredScratch.Clear();
            _touchedScratch.Clear();
            _beforeScratch.Clear();
        }

        /// <summary>
        /// Süresi dolan KANALLARI siler ve etkin yüzdesi DEĞİŞEN anahtarları
        /// changedOut'a ekler. changedOut temizlenmez — çağıran doldurmadan önce Clear() eder.
        ///
        /// DİKKAT: "silindi" ile "değişti" aynı şey değildir. Tower kanalı dolup
        /// PlayerAura kanalı yaşamaya devam ederse anahtar bildirilir ama slow
        /// SIFIRLANMAZ — çağıran yeni etkin değeri TryGetSlow ile okumalıdır.
        /// </summary>
        public void Tick(float now, List<int> changedOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }
            // Sicak yol: hicbir kanal dolmadiysa tahsis yok, erken cik
            if (_expiredScratch.Count == 0) return;

            _touchedScratch.Clear();
            for (int i = 0; i < _expiredScratch.Count; i++)
                _touchedScratch.Add(DecomposeKey(_expiredScratch[i]));

            // Etkilenen anahtarlarin ONCEKI etkin degerini not et
            _beforeScratch.Clear();
            foreach (int key in _touchedScratch)
            {
                TryGetSlow(key, out float before);
                _beforeScratch[key] = before;
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
                _entries.Remove(_expiredScratch[i]);

            foreach (int key in _touchedScratch)
            {
                TryGetSlow(key, out float after);
                if (after != _beforeScratch[key]) changedOut?.Add(key);
            }
        }
    }
}
