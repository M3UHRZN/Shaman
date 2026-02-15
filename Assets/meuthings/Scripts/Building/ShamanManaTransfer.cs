using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Shaman'dan kulelere mana transferi.
/// PlayerStats'tan mana okur, kulelere transfer eder.
/// Shaman yakındayken otomatik transfer, E tuşu ile doldurma.
/// </summary>
public class ShamanManaTransfer : MonoBehaviour
{
    [Header("Transfer Ayarları")]
    [Tooltip("Mana transfer menzili")]
    [SerializeField] private float transferRange = 3f;
    
    [Tooltip("Saniyede transfer edilen mana miktarı")]
    [SerializeField] private float manaPerSecond = 10f;
    
    [Tooltip("Etkileşim tuşuyla doldurulan mana")]
    [SerializeField] private float interactFillAmount = 50f;
    
    // PlayerStats referansı (otomatik bulunur)
    private PlayerStats _playerStats;
    
    // Eski API uyumu için property'ler (PlayerStats'a yönlendirir)
    public float CurrentMana => _playerStats != null ? _playerStats.CurrentMana : 0f;
    public float MaxMana => _playerStats != null ? _playerStats.MaxMana : 200f;
    public float ManaPercent => _playerStats != null ? _playerStats.ManaPercent : 0f;
    
    private List<Tower> _towersInRange = new List<Tower>();
    
    private void Start()
    {
        // PlayerStats'ı bul (aynı objede veya singleton)
        _playerStats = GetComponent<PlayerStats>();
        if (_playerStats == null)
        {
            _playerStats = PlayerStats.Instance;
        }
        
        if (_playerStats == null)
        {
            Debug.LogWarning("ShamanManaTransfer: PlayerStats bulunamadı!");
        }
    }
    
    private void Update()
    {
        if (_playerStats == null) return;
        
        // Yakındaki kulelere transfer
        UpdateTowersInRange();
        TransferManaToTowers();
        
        // Etkileşim tuşu
        HandleInteraction();
    }
    
    private void UpdateTowersInRange()
    {
        _towersInRange.Clear();
        
        if (GridSystem.Instance == null) return;
        
        List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
        
        foreach (Tower tower in allTowers)
        {
            if (tower == null) continue;
            
            float distance = Vector3.Distance(transform.position, tower.transform.position);
            if (distance <= transferRange)
            {
                _towersInRange.Add(tower);
            }
        }
    }
    
    private void TransferManaToTowers()
    {
        if (_towersInRange.Count == 0) return;
        if (_playerStats.CurrentMana <= 0) return;
        
        float manaPerTower = manaPerSecond * Time.deltaTime / _towersInRange.Count;
        
        foreach (Tower tower in _towersInRange)
        {
            if (tower == null) continue;
            if (tower.ManaPercent >= 1f) continue; // Zaten dolu
            
            float manaToTransfer = Mathf.Min(manaPerTower, _playerStats.CurrentMana);
            if (manaToTransfer <= 0) break;
            
            tower.AddMana(manaToTransfer);
            _playerStats.ModifyMana(-manaToTransfer);
        }
    }
    
    private void HandleInteraction()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        
        // E tuşu ile mana doldur
        if (keyboard.eKey.wasPressedThisFrame)
        {
            FillNearestTower();
        }
    }
    
    private void FillNearestTower()
    {
        if (_towersInRange.Count == 0) return;
        
        // En yakın pasif kuleyi bul
        Tower nearestPassive = null;
        float nearestDistance = float.MaxValue;
        
        foreach (Tower tower in _towersInRange)
        {
            if (tower == null) continue;
            if (!tower.IsPassive && tower.ManaPercent >= 1f) continue;
            
            float distance = Vector3.Distance(transform.position, tower.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestPassive = tower;
            }
        }
        
        if (nearestPassive != null)
        {
            float manaToFill = Mathf.Min(interactFillAmount, _playerStats.CurrentMana);
            nearestPassive.AddMana(manaToFill);
            _playerStats.ModifyMana(-manaToFill);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, transferRange);
    }
}
