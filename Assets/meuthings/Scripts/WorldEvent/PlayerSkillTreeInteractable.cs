using UnityEngine;

/// <summary>
/// Oyuncu yetenek ağacını açan etkileşimli nesne (SafeZone içinde altar/NPC).
/// SkillTreeInteractable'ın player versiyonu.
/// </summary>
public class PlayerSkillTreeInteractable : MonoBehaviour, IInteractable
{
    [Header("Etkileşim")]
    [SerializeField] private float _interactionRange = 3f;

    public float InteractRange => _interactionRange;
    public string PromptText => "[E] Karakter Yetenek Ağacı";

    private PlayerSkillTreeUI _playerSkillTreeUI;

    public bool CanInteract() => _playerSkillTreeUI != null;

    public void Interact()
    {
        _playerSkillTreeUI.OpenSkillTree();
    }

    private void Awake()
    {
        PlayerInteractor.Register(this);
    }

    private void Start()
    {
        _playerSkillTreeUI = FindFirstObjectByType<PlayerSkillTreeUI>(FindObjectsInactive.Include);

        #if UNITY_EDITOR
        if (_playerSkillTreeUI == null)
            Debug.LogWarning("PlayerSkillTreeInteractable: PlayerSkillTreeUI bulunamadı!");
        #endif
    }

    private void OnDestroy()
    {
        PlayerInteractor.Unregister(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0.7f, 0.5f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, _interactionRange);
    }
}
