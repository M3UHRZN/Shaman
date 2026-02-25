using UnityEngine;

/// <summary>
/// Yetenek ağacını açan etkileşimli nesne.
/// IInteractable implement eder — PlayerInteractor üzerinden E tuşuyla açılır.
/// SafeZone içinde bulunmalı (SkillTreeUI zaten kontrol ediyor).
/// </summary>
public class SkillTreeInteractable : MonoBehaviour, IInteractable
{
    [Header("Etkileşim")]
    [SerializeField] private float _interactionRange = 3f;

    // IInteractable
    public float InteractRange => _interactionRange;
    public string PromptText => "[E] Yetenek Ağacı";

    private SkillTreeUI _skillTreeUI;

    public bool CanInteract() => _skillTreeUI != null;

    public void Interact()
    {
        _skillTreeUI.OpenSkillTree();
    }

    private void Awake()
    {
        PlayerInteractor.Register(this);
    }

    private void Start()
    {
        _skillTreeUI = FindFirstObjectByType<SkillTreeUI>(FindObjectsInactive.Include);

        #if UNITY_EDITOR
        if (_skillTreeUI == null)
            Debug.LogWarning("SkillTreeInteractable: SkillTreeUI bulunamadı!");
        #endif
    }

    private void OnDestroy()
    {
        PlayerInteractor.Unregister(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, _interactionRange);
    }
}
