using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    public enum ResolveKind { Derived, SubPairStar, FullStar }

    public struct RecipeDef
    {
        public string recipeKey;
        public string baseKey;
        public string[] upperKeys;
        public string resultKey;
    }

    public struct ResolveResult
    {
        public string effectiveKey;
        public string matchedRecipeKey;
        public List<string> leftoverUpperKeys;
        public ResolveKind kind;
    }

    public static class StackResolver
    {
        public static ResolveResult Resolve(string baseKey,
            IReadOnlyList<string> upperKeys,
            IReadOnlyList<RecipeDef> recipes,
            ISet<string> unlockedRecipeKeys)
        {
            List<string> uppers = CopyValidKeys(upperKeys);
            ResolveResult derived = new ResolveResult
            {
                effectiveKey = baseKey,
                matchedRecipeKey = null,
                leftoverUpperKeys = new List<string>(uppers),
                kind = ResolveKind.Derived
            };

            if (string.IsNullOrEmpty(baseKey) || recipes == null ||
                unlockedRecipeKeys == null || unlockedRecipeKeys.Count == 0)
                return derived;

            RecipeDef? full = null;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (!IsUnlocked(recipe, unlockedRecipeKeys)) continue;
                if (!string.Equals(recipe.baseKey, baseKey, StringComparison.Ordinal)) continue;
                if (!MultisetEquals(recipe.upperKeys, uppers)) continue;
                if (!full.HasValue || CompareKey(recipe, full.Value) < 0) full = recipe;
            }

            if (full.HasValue)
            {
                RecipeDef recipe = full.Value;
                return StarResult(recipe, new List<string>(), ResolveKind.FullStar);
            }

            if (uppers.Count != 2) return derived;

            RecipeDef? best = null;
            bool bestIsSameTotem = false;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (!IsUnlocked(recipe, unlockedRecipeKeys)) continue;
                if (!string.Equals(recipe.baseKey, baseKey, StringComparison.Ordinal)) continue;
                if (recipe.upperKeys == null || recipe.upperKeys.Length != 1) continue;
                if (!uppers.Contains(recipe.upperKeys[0])) continue;

                bool isSameTotem = string.Equals(recipe.upperKeys[0], baseKey, StringComparison.Ordinal);
                if (!best.HasValue || (isSameTotem && !bestIsSameTotem) ||
                    (isSameTotem == bestIsSameTotem && CompareKey(recipe, best.Value) < 0))
                {
                    best = recipe;
                    bestIsSameTotem = isSameTotem;
                }
            }

            if (!best.HasValue) return derived;

            RecipeDef selected = best.Value;
            List<string> leftovers = new List<string>(uppers);
            leftovers.Remove(selected.upperKeys[0]);
            return StarResult(selected, leftovers, ResolveKind.SubPairStar);
        }

        private static ResolveResult StarResult(RecipeDef recipe, List<string> leftovers, ResolveKind kind)
            => new ResolveResult
            {
                effectiveKey = recipe.resultKey,
                matchedRecipeKey = recipe.recipeKey,
                leftoverUpperKeys = leftovers,
                kind = kind
            };

        private static bool IsUnlocked(RecipeDef recipe, ISet<string> unlocked)
            => !string.IsNullOrEmpty(recipe.recipeKey) && unlocked.Contains(recipe.recipeKey);

        private static int CompareKey(RecipeDef a, RecipeDef b)
            => string.Compare(a.recipeKey, b.recipeKey, StringComparison.Ordinal);

        private static List<string> CopyValidKeys(IReadOnlyList<string> source)
        {
            var result = new List<string>();
            if (source == null) return result;
            for (int i = 0; i < source.Count; i++)
                if (!string.IsNullOrEmpty(source[i])) result.Add(source[i]);
            return result;
        }

        private static bool MultisetEquals(string[] expected, List<string> actual)
        {
            if (expected == null || expected.Length != actual.Count) return false;
            var remaining = new List<string>(actual);
            for (int i = 0; i < expected.Length; i++)
                if (string.IsNullOrEmpty(expected[i]) || !remaining.Remove(expected[i])) return false;
            return remaining.Count == 0;
        }
    }
}
