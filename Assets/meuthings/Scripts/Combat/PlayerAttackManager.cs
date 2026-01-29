using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class PlayerAttackManager : MonoBehaviour
{
    public static PlayerAttackManager Instance { get; private set; }

    [Header("Starting Attacks")]
    [SerializeField] private List<AttackData> initialAttacks;
    
    [Header("Runtime")]
    [SerializeField] private List<AttackBehaviour> activeAttacks = new List<AttackBehaviour>();

    // Aktif saldırıları dışarıdan okumak için
    public List<AttackBehaviour> ActiveAttacks => activeAttacks;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Başlangıç saldırılarını ekle
        if (initialAttacks != null)
        {
            foreach (var data in initialAttacks)
            {
                AddAttack(data); // Zaten unique kontrolü AddAttack içinde
            }
        }
    }

    private void Update()
    {
        // Tüm aktif saldırıları güncelle
        for (int i = activeAttacks.Count - 1; i >= 0; i--)
        {
            if (activeAttacks[i] != null)
            {
                activeAttacks[i].Tick();
            }
        }
    }

    /// <summary>
    /// Yeni bir saldırı yeteneği ekler veya varsa upgrade eder (basit mantık).
    /// </summary>
    public void AddAttack(AttackData data)
    {
        if (data == null) return;

        // Zaten bu saldırı var mı?
        var existing = activeAttacks.FirstOrDefault(a => a.BaseData.attackName == data.attackName);
        if (existing != null)
        {
            // Upgrade Logic buraya eklenebilir
            #if UNITY_EDITOR
            Debug.Log($"Attack zaten var: {data.attackName}. Upgrade sistemi henüz aktif değil.");
            #endif
            return;
        }

        AttackBehaviour newBehaviour = null;

        if (data is ProjectileAttackData projData)
        {
            var comp = gameObject.AddComponent<ProjectileAttackBehaviour>();
            comp.SetData(projData);
            newBehaviour = comp;
        }
        else if (data is OrbitingAttackData orbitData)
        {
            var comp = gameObject.AddComponent<OrbitingAttackBehaviour>();
            comp.SetData(orbitData);
            newBehaviour = comp;
        }

        if (newBehaviour != null)
        {
            activeAttacks.Add(newBehaviour);

            #if UNITY_EDITOR
            Debug.Log($"Saldırı Eklendi: {data.attackName}");
            #endif
        }
    }

    /// <summary>
    /// Spesifik bir saldırıyı upgrade et.
    /// </summary>
    public void UpgradeAttack(string attackName)
    {
        // Şimdilik placeholder. İleride AttackBehaviour içine level/multiplier ekleyip burada artıracağız.
        #if UNITY_EDITOR
        Debug.Log($"Upgrade istendi: {attackName}");
        #endif
    }
}
