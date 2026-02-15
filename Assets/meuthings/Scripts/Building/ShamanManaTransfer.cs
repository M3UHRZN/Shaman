using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Reflection;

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

    [Header("Etkileşim Router")]
    [Tooltip("RitualWorldEventController referansı. NPC etkileşimi önceliği için kullanılır.")]
    [SerializeField] private MonoBehaviour ritualWorldEventController;
    
    // PlayerStats referansı (otomatik bulunur)
    private PlayerStats _playerStats;
    private PlayerInput _playerInput;
    private InputAction _interactAction;
    private MethodInfo _tryStartRitualMethod;
    private MethodInfo _isPlayerInRangeMethod;
    private PropertyInfo _isPlayerInRangeProperty;
    private bool _isNpcInteractRange;
    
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

        _playerInput = FindFirstObjectByType<PlayerInput>();
        if (_playerInput != null)
        {
            var playerMap = _playerInput.actions.FindActionMap("Player");
            if (playerMap != null)
            {
                _interactAction = playerMap.FindAction("Interact");
                if (_interactAction != null)
                {
                    _interactAction.performed += OnInteractPressed;
                    playerMap.Enable();
                }
                else
                {
                    Debug.LogWarning("ShamanManaTransfer: Player/Interact action bulunamadı!");
                }
            }
            else
            {
                Debug.LogWarning("ShamanManaTransfer: Player action map bulunamadı!");
            }
        }
        else
        {
            Debug.LogWarning("ShamanManaTransfer: PlayerInput bulunamadı!");
        }

        if (ritualWorldEventController != null)
        {
            var controllerType = ritualWorldEventController.GetType();
            _tryStartRitualMethod = controllerType.GetMethod("TryStartRitual", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _isPlayerInRangeMethod = controllerType.GetMethod("IsPlayerInInteractRange", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _isPlayerInRangeProperty = controllerType.GetProperty("IsPlayerInInteractRange", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_tryStartRitualMethod == null)
            {
                Debug.LogWarning("ShamanManaTransfer: RitualWorldEventController üzerinde TryStartRitual() bulunamadı!");
            }
        }
    }

    private void OnDestroy()
    {
        if (_interactAction != null)
        {
            _interactAction.performed -= OnInteractPressed;
        }
    }
    
    private void Update()
    {
        if (_playerStats == null) return;
        
        // Yakındaki kulelere transfer
        UpdateTowersInRange();
        TransferManaToTowers();
        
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
    
    private void OnInteractPressed(InputAction.CallbackContext context)
    {
        UpdateNpcInteractRangeFromController();

        // Önce NPC etkileşimi (context router)
        if (_isNpcInteractRange && TryStartRitual())
        {
            return;
        }

        // NPC etkileşimi yoksa kule mana doldurma
        FillNearestTower();
    }

    public void SetNpcInteractRange(bool isInRange)
    {
        _isNpcInteractRange = isInRange;
    }

    private void UpdateNpcInteractRangeFromController()
    {
        if (ritualWorldEventController == null) return;

        if (_isPlayerInRangeMethod != null)
        {
            object methodResult = _isPlayerInRangeMethod.Invoke(ritualWorldEventController, null);
            if (methodResult is bool inRangeFromMethod)
            {
                _isNpcInteractRange = inRangeFromMethod;
                return;
            }
        }

        if (_isPlayerInRangeProperty != null)
        {
            object propertyResult = _isPlayerInRangeProperty.GetValue(ritualWorldEventController);
            if (propertyResult is bool inRangeFromProperty)
            {
                _isNpcInteractRange = inRangeFromProperty;
            }
        }
    }

    private bool TryStartRitual()
    {
        if (ritualWorldEventController == null || _tryStartRitualMethod == null) return false;

        object result = _tryStartRitualMethod.Invoke(ritualWorldEventController, null);
        if (result is bool started)
        {
            return started;
        }

        // Method bool dönmüyorsa çağrı yapıldı kabul et
        return true;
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
