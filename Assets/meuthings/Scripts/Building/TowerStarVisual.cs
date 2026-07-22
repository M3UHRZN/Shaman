using UnityEngine;

/// <summary>
/// Yıldız kimliğinin kalıcı taç işaretini ve tek seferlik uyanış feedback'ini yönetir.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerStarVisual : MonoBehaviour
{
    private const float CROWN_OFFSET = 0.25f;

    private Tower _tower;
    private GameObject _crownInstance;
    private GameObject _crownSource;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        if (_tower == null) _tower = GetComponent<Tower>();
        if (_tower == null) return;

        _tower.OnEffectiveIdentityChanged += HandleIdentityChanged;
        _tower.OnStackChanged += HandleStackChanged;
        RefreshCrown();
    }

    private void OnDisable()
    {
        if (_tower == null) return;
        _tower.OnEffectiveIdentityChanged -= HandleIdentityChanged;
        _tower.OnStackChanged -= HandleStackChanged;
    }

    private void HandleIdentityChanged(Tower tower, TowerData previous,
        TowerData current, bool playFeedback)
    {
        RefreshCrown();
        if (playFeedback && tower.IsStar)
            TowerAwakeningFeedback.Spawn(tower.EffectiveData, transform.position);
    }

    private void HandleStackChanged(Tower tower)
    {
        RefreshCrown();
    }

    private void RefreshCrown()
    {
        if (_tower == null || !_tower.IsStar || _tower.EffectiveData == null ||
            _tower.EffectiveData.starCrownPrefab == null)
        {
            DestroyCrown();
            return;
        }

        GameObject source = _tower.EffectiveData.starCrownPrefab;
        if (_crownInstance == null || _crownSource != source)
        {
            DestroyCrown();
            _crownSource = source;
            _crownInstance = Instantiate(source, transform);
            _crownInstance.name = source.name;
        }

        float towerHeight = _tower.Data != null ? _tower.Data.towerHeight : 2f;
        _crownInstance.transform.localPosition =
            Vector3.up * (towerHeight * _tower.StackHeight + CROWN_OFFSET);
        _crownInstance.transform.localRotation = Quaternion.identity;
    }

    private void DestroyCrown()
    {
        if (_crownInstance != null) Destroy(_crownInstance);
        _crownInstance = null;
        _crownSource = null;
    }
}
