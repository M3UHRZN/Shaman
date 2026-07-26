using System.Collections.Generic;
using System.Text;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Stack kimlik zincirini oyuncuya okunur metne çevirir (Unity'siz, testli).
    /// Reçete adı sızdırma yasağı (FUSION_DESIGN §10): uyanmamış yıldızda sonuç `?`.
    /// </summary>
    public static class FusionTooltip
    {
        public const string HIDDEN_RESULT = "?";

        /// <summary>
        /// "Kartal ▸ +Kurt +Umay → Tulpar" (sonuç açık),
        /// "Kartal ▸ +Kurt +Umay → ?" (uyanmamış yıldız),
        /// "Kartal ▸ +Kurt" (kup var, kimlik değişmedi → resultName null),
        /// "Kartal" (kup yok).
        /// </summary>
        public static string BuildStackLine(
            string baseName,
            IReadOnlyList<string> upperCubeNames,
            string resultName,
            bool resultHidden)
        {
            var sb = new StringBuilder(48);
            sb.Append(string.IsNullOrEmpty(baseName) ? "?" : baseName);

            if (upperCubeNames != null && upperCubeNames.Count > 0)
            {
                sb.Append(" ▸");
                for (int i = 0; i < upperCubeNames.Count; i++)
                {
                    string cube = upperCubeNames[i];
                    sb.Append(" +").Append(string.IsNullOrEmpty(cube) ? "?" : cube);
                }
            }

            if (resultHidden)
                sb.Append(" → ").Append(HIDDEN_RESULT);
            else if (!string.IsNullOrEmpty(resultName))
                sb.Append(" → ").Append(resultName);

            return sb.ToString();
        }

        /// <summary>
        /// Sıfır olmayan modifier alanlarından " (+hasar +yavaşlatma)" son eki; hepsi sıfırsa "".
        /// </summary>
        public static string ModifierSuffix(ResolvedModifiers m)
        {
            var parts = new List<string>(5);
            if (m.damageBonus > 0f) parts.Add("+hasar");
            if (m.rangeBonus > 0f) parts.Add("+menzil");
            if (m.attackSpeedBonus > 0f) parts.Add("+hız");
            if (m.slowBonus > 0f) parts.Add("+yavaşlatma");
            if (m.manaCostReduction > 0f) parts.Add("-mana");
            if (parts.Count == 0) return "";
            return " (" + string.Join(" ", parts) + ")";
        }
    }
}
