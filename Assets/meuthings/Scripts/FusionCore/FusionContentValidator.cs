using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>Reçete asset'inin doğrulama için düzleştirilmiş hali (Unity'siz).</summary>
    public readonly struct RecipeInput
    {
        public readonly string recipeKey;
        public readonly string baseKey;
        public readonly string upperAKey;
        public readonly string upperBKey;   // null/boş = 2 kat reçete
        public readonly string resultKey;

        public RecipeInput(string recipeKey, string baseKey, string upperAKey,
            string upperBKey, string resultKey)
        {
            this.recipeKey = recipeKey;
            this.baseKey = baseKey;
            this.upperAKey = upperAKey;
            this.upperBKey = upperBKey;
            this.resultKey = resultKey;
        }
    }

    /// <summary>Skill tree node'unun doğrulama için düzleştirilmiş hali (Unity'siz).</summary>
    public readonly struct SkillNodeInput
    {
        public readonly string nodeId;
        public readonly string type;                       // mesaj için okunur tip adı
        public readonly bool hasTarget;                    // tipe özel hedef atanmış mı
        public readonly IReadOnlyList<string> prerequisiteIds;

        public SkillNodeInput(string nodeId, string type, bool hasTarget,
            IReadOnlyList<string> prerequisiteIds)
        {
            this.nodeId = nodeId;
            this.type = type;
            this.hasTarget = hasTarget;
            this.prerequisiteIds = prerequisiteIds;
        }
    }

    /// <summary>
    /// Fusion içerik asset'lerinin (reçete + skill tree) yapısal doğrulaması.
    /// Saf ve testli; Editor menü komutu asset'leri yükleyip bu metotları çağırır.
    /// Balans/tasarım değil YAPI kontrolü: boş zorunlu alan, dangling önkoşul, çakışma.
    /// </summary>
    public static class FusionContentValidator
    {
        private static bool Empty(string s) => string.IsNullOrEmpty(s);

        /// <summary>Reçeteleri doğrula; sorunları issuesOut'a ekler (temizlemez).</summary>
        public static void ValidateRecipes(IReadOnlyList<RecipeInput> recipes, List<string> issuesOut)
        {
            if (recipes == null || issuesOut == null) return;

            var signatureOwner = new Dictionary<string, string>();

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeInput r = recipes[i];
                string tag = "Reçete '" + (Empty(r.recipeKey) ? "#" + i : r.recipeKey) + "'";

                if (Empty(r.baseKey)) issuesOut.Add(tag + ": baseTotem boş.");
                if (Empty(r.upperAKey)) issuesOut.Add(tag + ": upperA boş.");
                if (Empty(r.resultKey)) issuesOut.Add(tag + ": resultTower boş.");
                if (!Empty(r.upperBKey) && Empty(r.upperAKey))
                    issuesOut.Add(tag + ": upperB dolu ama upperA boş (kat sırası bozuk).");

                // Aynı girdi imzası birden fazla reçetede → çakışma
                if (Empty(r.baseKey) || Empty(r.upperAKey)) continue;
                string signature = BuildSignature(r);
                if (signatureOwner.TryGetValue(signature, out string owner))
                    issuesOut.Add(tag + " ile Reçete '" + owner + "' aynı girdiye sahip (çakışma).");
                else
                    signatureOwner[signature] = Empty(r.recipeKey) ? "#" + i : r.recipeKey;
            }
        }

        private static string BuildSignature(RecipeInput r)
        {
            // Üst küpler sırasız kabul edilir (a+b = b+a)
            string a = r.upperAKey ?? "";
            string b = r.upperBKey ?? "";
            string lo = string.CompareOrdinal(a, b) <= 0 ? a : b;
            string hi = string.CompareOrdinal(a, b) <= 0 ? b : a;
            return r.baseKey + "|" + lo + "|" + hi;
        }

        /// <summary>Skill tree node'larını doğrula; sorunları issuesOut'a ekler (temizlemez).</summary>
        public static void ValidateSkillNodes(IReadOnlyList<SkillNodeInput> nodes, List<string> issuesOut)
        {
            if (nodes == null || issuesOut == null) return;

            // Önce tüm geçerli id'leri topla + boş/duplike tespit et
            var idOccurrences = new Dictionary<string, int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                string id = nodes[i].nodeId;
                if (Empty(id))
                {
                    issuesOut.Add("Node #" + i + ": nodeId boş.");
                    continue;
                }
                idOccurrences.TryGetValue(id, out int c);
                idOccurrences[id] = c + 1;
            }

            foreach (var kv in idOccurrences)
                if (kv.Value > 1)
                    issuesOut.Add("nodeId '" + kv.Key + "' " + kv.Value + " node'da tekrar ediyor.");

            // Hedef + önkoşul kontrolleri
            for (int i = 0; i < nodes.Count; i++)
            {
                SkillNodeInput n = nodes[i];
                string tag = "Node '" + (Empty(n.nodeId) ? "#" + i : n.nodeId) + "' (" + n.type + ")";

                if (!n.hasTarget)
                    issuesOut.Add(tag + ": hedef atanmamış.");

                if (n.prerequisiteIds == null) continue;
                for (int p = 0; p < n.prerequisiteIds.Count; p++)
                {
                    string pre = n.prerequisiteIds[p];
                    if (Empty(pre)) continue;
                    if (!Empty(n.nodeId) && pre == n.nodeId)
                        issuesOut.Add(tag + ": kendini önkoşul veriyor.");
                    else if (!idOccurrences.ContainsKey(pre))
                        issuesOut.Add(tag + ": geçersiz önkoşul '" + pre + "' (böyle bir node yok).");
                }
            }
        }
    }
}
