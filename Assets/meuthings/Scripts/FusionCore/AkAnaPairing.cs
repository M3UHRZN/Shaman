using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    public readonly struct AkAnaNode
    {
        public readonly int key;
        public readonly float x;
        public readonly float z;
        public readonly float linkRange;
        public readonly long placementOrder;

        public AkAnaNode(int key, float x, float z, float linkRange, long placementOrder)
        {
            this.key = key;
            this.x = x;
            this.z = z;
            this.linkRange = linkRange;
            this.placementOrder = placementOrder;
        }
    }

    public readonly struct AkAnaPair : IEquatable<AkAnaPair>
    {
        public readonly int firstKey;
        public readonly int secondKey;

        public AkAnaPair(int a, int b)
        {
            firstKey = Math.Min(a, b);
            secondKey = Math.Max(a, b);
        }

        public bool Equals(AkAnaPair other)
            => firstKey == other.firstKey && secondKey == other.secondKey;

        public override bool Equals(object obj) => obj is AkAnaPair other && Equals(other);

        public override int GetHashCode() => (firstKey * 397) ^ secondKey;
    }

    public static class MutualNearestPairing
    {
        private const float DISTANCE_EPSILON = 0.0001f;

        public static void Compute(IReadOnlyList<AkAnaNode> nodes, List<AkAnaPair> pairsOut)
        {
            if (pairsOut == null) throw new ArgumentNullException(nameof(pairsOut));
            pairsOut.Clear();
            if (nodes == null || nodes.Count < 2) return;

            int[] nearest = new int[nodes.Count];
            for (int i = 0; i < nearest.Length; i++) nearest[i] = -1;

            for (int i = 0; i < nodes.Count; i++)
            {
                AkAnaNode source = nodes[i];
                float rangeSq = source.linkRange * source.linkRange;
                float bestDistanceSq = float.MaxValue;

                for (int j = 0; j < nodes.Count; j++)
                {
                    if (i == j) continue;
                    AkAnaNode candidate = nodes[j];
                    float dx = candidate.x - source.x;
                    float dz = candidate.z - source.z;
                    float distanceSq = dx * dx + dz * dz;
                    if (distanceSq > rangeSq) continue;

                    int current = nearest[i];
                    bool closer = distanceSq < bestDistanceSq - DISTANCE_EPSILON;
                    bool tied = Math.Abs(distanceSq - bestDistanceSq) <= DISTANCE_EPSILON;
                    bool earlier = current < 0 ||
                        candidate.placementOrder < nodes[current].placementOrder ||
                        (candidate.placementOrder == nodes[current].placementOrder &&
                         candidate.key < nodes[current].key);

                    if (!closer && !(tied && earlier)) continue;
                    nearest[i] = j;
                    bestDistanceSq = distanceSq;
                }
            }

            for (int i = 0; i < nearest.Length; i++)
            {
                int j = nearest[i];
                if (j < 0 || nearest[j] != i) continue;
                if (nodes[i].key < nodes[j].key)
                    pairsOut.Add(new AkAnaPair(nodes[i].key, nodes[j].key));
            }

            pairsOut.Sort((a, b) =>
            {
                int first = a.firstKey.CompareTo(b.firstKey);
                return first != 0 ? first : a.secondKey.CompareTo(b.secondKey);
            });
        }
    }

    public static class AkAnaPairDelta
    {
        public static void Compute(
            IEnumerable<AkAnaPair> current,
            IEnumerable<AkAnaPair> desired,
            List<AkAnaPair> removedOut,
            List<AkAnaPair> addedOut)
        {
            if (removedOut == null) throw new ArgumentNullException(nameof(removedOut));
            if (addedOut == null) throw new ArgumentNullException(nameof(addedOut));

            removedOut.Clear();
            addedOut.Clear();

            var currentSet = current != null
                ? new HashSet<AkAnaPair>(current)
                : new HashSet<AkAnaPair>();
            var desiredSet = desired != null
                ? new HashSet<AkAnaPair>(desired)
                : new HashSet<AkAnaPair>();

            foreach (AkAnaPair pair in currentSet)
            {
                if (!desiredSet.Contains(pair)) removedOut.Add(pair);
            }

            foreach (AkAnaPair pair in desiredSet)
            {
                if (!currentSet.Contains(pair)) addedOut.Add(pair);
            }

            removedOut.Sort(ComparePairs);
            addedOut.Sort(ComparePairs);
        }

        private static int ComparePairs(AkAnaPair a, AkAnaPair b)
        {
            int first = a.firstKey.CompareTo(b.firstKey);
            return first != 0 ? first : a.secondKey.CompareTo(b.secondKey);
        }
    }

    public static class AkAnaActivity
    {
        public static bool IsOperational(bool isDead, bool isPassive)
            => !isDead && !isPassive;
    }
}
