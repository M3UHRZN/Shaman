using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

public static class AkAnaWallRegistry
{
    private static readonly List<AkAnaWallAnchor> _anchors = new();
    private static readonly Dictionary<AkAnaPair, AkAnaWall> _walls = new();
    private static readonly List<AkAnaNode> _nodes = new();
    private static readonly List<AkAnaPair> _pairs = new();
    private static readonly List<AkAnaPair> _desiredPairs = new();
    private static readonly List<AkAnaPair> _removedPairs = new();
    private static readonly List<AkAnaPair> _addedPairs = new();
    private static readonly Dictionary<int, AkAnaWallAnchor> _byKey = new();
    private static readonly HashSet<int> _pairedKeys = new();

    public static int ActiveAnchorCount => _anchors.Count;
    public static int ActiveWallCount => _walls.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _anchors.Clear();
        _walls.Clear();
        _nodes.Clear();
        _pairs.Clear();
        _desiredPairs.Clear();
        _removedPairs.Clear();
        _addedPairs.Clear();
        _byKey.Clear();
        _pairedKeys.Clear();
    }

    public static void Register(AkAnaWallAnchor anchor)
    {
        if (anchor == null || _anchors.Contains(anchor)) return;
        _anchors.Add(anchor);
        Recompute();
    }

    public static void Unregister(AkAnaWallAnchor anchor)
        => Unregister(anchor, true);

    public static void Unregister(AkAnaWallAnchor anchor, bool recompute)
    {
        if (!_anchors.Remove(anchor)) return;
        if (recompute)
        {
            Recompute();
            return;
        }

        RemoveWallsConnectedTo(anchor.GetInstanceID());
    }

    public static void Recompute()
    {
        _anchors.RemoveAll(anchor => anchor == null || !anchor.isActiveAndEnabled ||
            anchor.Tower == null || anchor.Data == null);

        _nodes.Clear();
        _byKey.Clear();
        _pairedKeys.Clear();
        for (int i = 0; i < _anchors.Count; i++)
        {
            AkAnaWallAnchor anchor = _anchors[i];
            int key = anchor.GetInstanceID();
            Vector3 position = anchor.transform.position;
            _byKey[key] = anchor;
            _nodes.Add(new AkAnaNode(key, position.x, position.z,
                anchor.Data.akAnaLinkRange, anchor.Tower.PlacementOrder));
            anchor.SetPaired(false);
        }

        MutualNearestPairing.Compute(_nodes, _pairs);
        _desiredPairs.Clear();
        for (int i = 0; i < _pairs.Count; i++)
        {
            if (!_byKey.TryGetValue(_pairs[i].firstKey, out AkAnaWallAnchor first) ||
                !_byKey.TryGetValue(_pairs[i].secondKey, out AkAnaWallAnchor second))
                continue;

            if (first.Data != second.Data)
            {
                Debug.LogError("Farklı Ak Ana verileri aynı duvarda birleştirilemez.", first);
                continue;
            }

            GameObject prefab = first.Data.akAnaWallPrefab;
            if (prefab == null)
            {
                Debug.LogError("Ak Ana wall prefabı atanmamış.", first);
                continue;
            }

            if (prefab.GetComponent<AkAnaWall>() == null)
            {
                Debug.LogError("Ak Ana wall prefabında AkAnaWall component'i yok.", prefab);
                continue;
            }

            first.SetPaired(true);
            second.SetPaired(true);
            _pairedKeys.Add(_pairs[i].firstKey);
            _pairedKeys.Add(_pairs[i].secondKey);
            _desiredPairs.Add(_pairs[i]);
        }

        RemoveDestroyedWallEntries();
        AkAnaPairDelta.Compute(_walls.Keys, _desiredPairs, _removedPairs, _addedPairs);

        for (int i = 0; i < _removedPairs.Count; i++)
        {
            AkAnaPair pair = _removedPairs[i];
            if (_walls.TryGetValue(pair, out AkAnaWall wall) && wall != null)
                wall.Deactivate();
            _walls.Remove(pair);
        }

        for (int i = 0; i < _addedPairs.Count; i++)
        {
            AkAnaPair pair = _addedPairs[i];
            if (!_byKey.TryGetValue(pair.firstKey, out AkAnaWallAnchor first) ||
                !_byKey.TryGetValue(pair.secondKey, out AkAnaWallAnchor second))
                continue;

            GameObject prefab = first.Data.akAnaWallPrefab;
            GameObject wallObject = Object.Instantiate(prefab);
            AkAnaWall wall = wallObject.GetComponent<AkAnaWall>();
            wall.Configure(first, second);
            _walls.Add(pair, wall);
        }
    }

    private static void RemoveDestroyedWallEntries()
    {
        _removedPairs.Clear();
        foreach (KeyValuePair<AkAnaPair, AkAnaWall> entry in _walls)
        {
            if (entry.Value == null) _removedPairs.Add(entry.Key);
        }

        for (int i = 0; i < _removedPairs.Count; i++)
            _walls.Remove(_removedPairs[i]);
    }

    private static void RemoveWallsConnectedTo(int anchorKey)
    {
        _removedPairs.Clear();
        foreach (KeyValuePair<AkAnaPair, AkAnaWall> entry in _walls)
        {
            AkAnaPair pair = entry.Key;
            if (pair.firstKey == anchorKey || pair.secondKey == anchorKey)
                _removedPairs.Add(pair);
        }

        for (int i = 0; i < _removedPairs.Count; i++)
        {
            AkAnaPair pair = _removedPairs[i];
            if (_walls.TryGetValue(pair, out AkAnaWall wall) && wall != null)
                wall.Deactivate();
            _walls.Remove(pair);

            int otherKey = pair.firstKey == anchorKey ? pair.secondKey : pair.firstKey;
            if (_byKey.TryGetValue(otherKey, out AkAnaWallAnchor other) && other != null)
                other.SetPaired(false);
        }

        _byKey.Remove(anchorKey);
        _pairedKeys.Remove(anchorKey);
    }
}
