using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

public static class AkAnaWallRegistry
{
    private static readonly List<AkAnaWallAnchor> _anchors = new();
    private static readonly List<AkAnaWall> _walls = new();
    private static readonly List<AkAnaNode> _nodes = new();
    private static readonly List<AkAnaPair> _pairs = new();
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
    {
        if (!_anchors.Remove(anchor)) return;
        Recompute();
    }

    public static void Recompute()
    {
        for (int i = 0; i < _walls.Count; i++)
        {
            if (_walls[i] != null)
                _walls[i].Deactivate();
        }

        _walls.Clear();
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
        for (int i = 0; i < _pairs.Count; i++)
        {
            if (!_byKey.TryGetValue(_pairs[i].firstKey, out AkAnaWallAnchor first) ||
                !_byKey.TryGetValue(_pairs[i].secondKey, out AkAnaWallAnchor second))
                continue;

            first.SetPaired(true);
            second.SetPaired(true);
            _pairedKeys.Add(_pairs[i].firstKey);
            _pairedKeys.Add(_pairs[i].secondKey);

            GameObject prefab = first.Data.akAnaWallPrefab;
            if (prefab == null)
            {
                Debug.LogError("Ak Ana wall prefabı atanmamış.", first);
                continue;
            }

            GameObject wallObject = Object.Instantiate(prefab);
            AkAnaWall wall = wallObject.GetComponent<AkAnaWall>();
            if (wall == null)
            {
                Debug.LogError("Ak Ana wall prefabında AkAnaWall component'i yok.", wallObject);
                wallObject.SetActive(false);
                Object.Destroy(wallObject);
                continue;
            }

            wall.Configure(first, second);
            _walls.Add(wall);
        }
    }
}
