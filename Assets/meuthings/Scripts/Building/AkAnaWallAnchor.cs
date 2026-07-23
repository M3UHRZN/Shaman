using UnityEngine;

public sealed class AkAnaWallAnchor : MonoBehaviour
{
    private Tower _tower;
    private TowerData _data;

    public Tower Tower => _tower;
    public TowerData Data => _data;
    public bool IsPaired { get; private set; }

    public void Configure(Tower tower, TowerData data)
    {
        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Unregister(this);

        _tower = tower;
        _data = data;

        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Register(this);
    }

    public void SetPaired(bool paired) => IsPaired = paired;

    private void OnEnable()
    {
        Tower.OnTowerDestroyed += HandleTowerDestroyed;
        if (_tower != null && _data != null)
            AkAnaWallRegistry.Register(this);
    }

    private void OnDisable()
    {
        Tower.OnTowerDestroyed -= HandleTowerDestroyed;
        AkAnaWallRegistry.Unregister(this);
        IsPaired = false;
    }

    private void HandleTowerDestroyed(Tower destroyedTower)
    {
        if (destroyedTower != _tower) return;
        AkAnaWallRegistry.Unregister(this);
        IsPaired = false;
    }
}
