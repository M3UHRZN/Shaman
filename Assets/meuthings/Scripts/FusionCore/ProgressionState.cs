using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Progression kilit durumu: acik taban totemler, kat izinleri, acik yildiz receteleri.
    /// Saf mantik — UnityEngine bagimliligi YOK, EditMode'da test edilir.
    /// Tum kimlikler string anahtar (asset adi); cevirme isi FusionUnlockManager'da.
    /// </summary>
    public class ProgressionState
    {
        private readonly HashSet<string> _totems = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _recipes = new HashSet<string>(StringComparer.Ordinal);
        private readonly string _startingTotemKey;
        private bool _height2;
        private bool _height3;

        public ProgressionState(string startingTotemKey)
        {
            _startingTotemKey = string.IsNullOrEmpty(startingTotemKey) ? null : startingTotemKey;
            Reset();
        }

        public IReadOnlyCollection<string> UnlockedTotems => _totems;
        public IReadOnlyCollection<string> UnlockedRecipes => _recipes;
        public bool IsHeight2Unlocked => _height2;
        public bool IsHeight3Unlocked => _height3;

        /// <summary>Baslangic totemi disindaki her sey kilitli hale doner.</summary>
        public void Reset()
        {
            _totems.Clear();
            _recipes.Clear();
            _height2 = false;
            _height3 = false;
            if (_startingTotemKey != null) _totems.Add(_startingTotemKey);
        }

        public bool IsTotemUnlocked(string totemKey)
            => !string.IsNullOrEmpty(totemKey) && _totems.Contains(totemKey);

        /// <summary>Yeni acildiysa true; zaten acikken false — cift odeme korumasi.</summary>
        public bool UnlockTotem(string totemKey)
            => !string.IsNullOrEmpty(totemKey) && _totems.Add(totemKey);

        public bool IsRecipeUnlocked(string recipeKey)
            => !string.IsNullOrEmpty(recipeKey) && _recipes.Contains(recipeKey);

        /// <summary>Yeni acildiysa true; zaten acikken false — cift odeme korumasi.</summary>
        public bool UnlockRecipe(string recipeKey)
            => !string.IsNullOrEmpty(recipeKey) && _recipes.Add(recipeKey);

        /// <summary>1. kat her zaman acik; 2 ve 3 izne bagli; 3'un ustu yok (§2 stack limiti).</summary>
        public bool IsStackHeightUnlocked(int height)
        {
            if (height <= 1) return true;
            if (height == 2) return _height2;
            if (height == 3) return _height3;
            return false;
        }

        /// <summary>Yalniz 2 ve 3 acilabilir. Yeni acildiysa true.</summary>
        public bool UnlockStackHeight(int height)
        {
            if (height == 2)
            {
                if (_height2) return false;
                _height2 = true;
                return true;
            }

            if (height == 3)
            {
                if (_height3) return false;
                _height3 = true;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Kayittan yukle. Once Reset cagirilir — baslangic totemi her zaman acik kalir,
        /// eski kayitta o totem listelenmemis olsa bile.
        /// </summary>
        public void LoadFrom(IEnumerable<string> totemKeys, IEnumerable<string> recipeKeys,
            bool height2Unlocked, bool height3Unlocked)
        {
            Reset();

            if (totemKeys != null)
                foreach (string key in totemKeys) UnlockTotem(key);

            if (recipeKeys != null)
                foreach (string key in recipeKeys) UnlockRecipe(key);

            _height2 = height2Unlocked;
            _height3 = height3Unlocked;
        }
    }
}
