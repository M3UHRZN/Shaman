using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Basit düşman sistemi.
/// HP, hareket, ölüm ve ödül yönetimi.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    public static event Action<Enemy> OnEnemyDeath;
#pragma warning disable 67
    public static event Action<Enemy> OnEnemyReachedEnd;
#pragma warning restore 67
    
    [Header("Düşman Verisi")]
    [SerializeField] private EnemyData _data;
    
    [Header("Runtime İstatistikler")]
    [SerializeField] private float _currentHP;
    [SerializeField] private bool _isDead;
    
    [Header("Hareket")]
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _moveDirection;
    [SerializeField] private float _currentSpeed;
    
    [Header("Pathfinding")]
    [Tooltip("Waypoint sistemi kullan (yoksa direkt EndPoint'e gider)")]
    [SerializeField] private bool useWaypoints = false;
    [Tooltip("Waypoint'ler (boşsa direkt EndPoint'e gider)")]
    [SerializeField] private Transform[] waypoints;
#pragma warning disable 0414
    [SerializeField] private int currentWaypointIndex = 0;
#pragma warning restore 0414
    
    [Header("Hedef")]
    [SerializeField] private Tower _targetTower;
    [SerializeField] private Transform _targetPlayer;
    [SerializeField] private bool _isAttackingTower = false;
    [SerializeField] private float _lastAttackTime = 0f;
    
    private CharacterController _controller;
    private Vector3 _velocity;
    
    // Properties
    public EnemyData Data => _data;
    public float CurrentHP => _currentHP;
    public float HPPercent => _data != null ? _currentHP / _data.maxHP : 0f;
    public bool IsDead => _isDead;
    public Transform Target => _target;
    
    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }
    
    private void Start()
    {
        // Eğer Initialize() zaten çağrılmadıysa ve _data null değilse Initialize() çağır
        // (Prefab'dan spawn edildiğinde EnemySpawner Initialize() çağıracak)
        if (_data != null && _currentHP <= 0)
        {
            Initialize();
        }
        else if (_data == null)
        {
            // EnemyData atanmamış, hata ver ama Initialize() çağırma (spawner çağıracak)
            Debug.LogWarning($"Enemy {gameObject.name}: EnemyData atanmamış! EnemySpawner'dan Initialize() çağrılmalı.");
        }
    }
    
    /// <summary>
    /// Düşmanı başlat.
    /// </summary>
    public void Initialize(EnemyData data = null)
    {
        if (data != null)
        {
            _data = data;
        }
        
        if (_data == null)
        {
            Debug.LogError("EnemyData null!");
            return;
        }
        
        _currentHP = _data.maxHP;
        _currentSpeed = _data.moveSpeed;
        _isDead = false;
        _velocity = Vector3.zero;
        currentWaypointIndex = 0;
        
        // Global path manager varsa waypoint'leri al
        if (useWaypoints && EnemyPathManager.Instance != null)
        {
            waypoints = EnemyPathManager.Instance.GetWaypoints();
            if (waypoints != null && waypoints.Length > 0)
            {
                Debug.Log($"Enemy {gameObject.name}: {waypoints.Length} waypoint bulundu");
            }
        }
        
        // Hedef bul (basit: oyunun son noktası veya belirli bir transform)
        FindTarget();
    }
    
    private void Update()
    {
        if (_isDead) return;
        if (_data == null) return;
        
        // Hedef kontrolü - hedef yok edildiyse yeni hedef bul
        if (_target == null || (_targetTower != null && _targetTower.IsDead) || 
            (_targetPlayer != null && PlayerStats.Instance != null && PlayerStats.Instance.IsDead))
        {
            FindTarget();
        }
        
        // Smart düşmanlar için hedef güncelleme (kule spawn olursa)
        if (_data.behaviorType == EnemyBehaviorType.Smart)
        {
            UpdateSmartTarget();
        }
        
        HandleMovement();
        HandleAttack();
        ApplyGravity();
    }
    
    /// <summary>
    /// Hareket yönetimi.
    /// </summary>
    private void HandleMovement()
    {
        if (_target == null)
        {
            FindTarget();
            return;
        }
        
        // Hedefe doğru hareket et
        Vector3 direction = (_target.position - transform.position);
        direction.y = 0f; // Y ekseninde hareket yok
        float distance = direction.magnitude;
        
        // Ranged saldırı için menzil kontrolü
        if (_data != null && (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both))
        {
            if (_isAttackingTower && distance <= _data.attackRange)
            {
                // Menzilde, hareket etme
                _moveDirection = Vector3.zero;
                return;
            }
            else if (!_isAttackingTower && _targetPlayer != null && distance <= _data.attackRange)
            {
                // Oyuncu menzilde, hareket etme
                _moveDirection = Vector3.zero;
                return;
            }
        }
        
        // Melee saldırı veya menzil dışındaysa hareket et
        _moveDirection = direction.normalized;
        _controller.Move(_moveDirection * _currentSpeed * Time.deltaTime);
        
        // Hedefe doğru dön
        if (_moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(_moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);
        }
    }
    
    /// <summary>
    /// Saldırı yönetimi.
    /// </summary>
    private void HandleAttack()
    {
        if (_target == null) return;
        if (_data == null) return;
        
        float distance = Vector3.Distance(transform.position, _target.position);
        
        // Melee saldırı: Temas gerekli
        if (_data.attackType == EnemyAttackType.Melee || _data.attackType == EnemyAttackType.Both)
        {
            if (distance < 1.5f) // Temas mesafesi
            {
                PerformMeleeAttack();
            }
        }
        
        // Ranged saldırı: Menzil içinde
        if (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both)
        {
            if (distance <= _data.attackRange)
            {
                PerformRangedAttack();
            }
        }
    }
    
    /// <summary>
    /// Melee saldırı (temas).
    /// </summary>
    private void PerformMeleeAttack()
    {
        if (_data == null) return;
        if (Time.time - _lastAttackTime < 1f / _data.attackSpeed) return;
        
        _lastAttackTime = Time.time;
        
        if (_isAttackingTower && _targetTower != null && !_targetTower.IsDead)
        {
            _targetTower.TakeDamage(_data.towerDamage);
        }
        else if (_targetPlayer != null && PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            PlayerStats.Instance.TakeDamage(_data.playerDamage);
        }
    }
    
    /// <summary>
    /// Ranged saldırı (uzaktan).
    /// </summary>
    private void PerformRangedAttack()
    {
        if (_data == null) return;
        if (Time.time - _lastAttackTime < 1f / _data.attackSpeed) return;
        
        _lastAttackTime = Time.time;
        
        if (_isAttackingTower && _targetTower != null && !_targetTower.IsDead)
        {
            _targetTower.TakeDamage(_data.towerDamage);
        }
        else if (_targetPlayer != null && PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            PlayerStats.Instance.TakeDamage(_data.playerDamage);
        }
    }
    
    /// <summary>
    /// Yerçekimi uygula.
    /// </summary>
    private void ApplyGravity()
    {
        if (_controller.isGrounded)
        {
            _velocity.y = -2f;
        }
        else
        {
            _velocity.y += Physics.gravity.y * Time.deltaTime;
        }
        
        _controller.Move(_velocity * Time.deltaTime);
    }
    
    /// <summary>
    /// Hedef bul - BehaviorType'a göre.
    /// </summary>
    private void FindTarget()
    {
        _targetTower = null;
        _targetPlayer = null;
        _isAttackingTower = false;
        
        if (_data == null) return;
        
        // PlayerOnly: Sadece oyuncuya git
        if (_data.behaviorType == EnemyBehaviorType.PlayerOnly)
        {
            FindPlayerTarget();
            return;
        }
        
        // Smart: Akıllı hedef seçimi
        if (_data.behaviorType == EnemyBehaviorType.Smart)
        {
            FindSmartTarget();
            return;
        }
        
        // Fallback: Oyuncuya git
        FindPlayerTarget();
    }
    
    /// <summary>
    /// Oyuncu hedefini bul.
    /// </summary>
    private void FindPlayerTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _target = player.transform;
            _targetPlayer = player.transform;
            _isAttackingTower = false;
        }
        else
        {
            Debug.LogWarning($"Enemy {gameObject.name}: Player bulunamadı!");
            _target = null;
        }
    }
    
    /// <summary>
    /// Akıllı hedef bulma: Kule varsa kule, yoksa oyuncu (pasif kuleleri görmezden gel).
    /// </summary>
    private void FindSmartTarget()
    {
        // Önce aktif kuleleri kontrol et
        Tower nearestActiveTower = FindNearestActiveTower();
        
        if (nearestActiveTower != null)
        {
            _target = nearestActiveTower.transform;
            _targetTower = nearestActiveTower;
            _isAttackingTower = true;
            return;
        }
        
        // Aktif kule yoksa oyuncuya git
        FindPlayerTarget();
    }
    
    /// <summary>
    /// En yakın aktif kuleyi bul (pasif kuleleri görmezden gel).
    /// </summary>
    private Tower FindNearestActiveTower()
    {
        if (GridSystem.Instance == null) return null;
        if (_data == null) return null;
        
        List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
        Tower nearestTower = null;
        float nearestDistance = _data.towerDetectionRange;
        
        foreach (Tower tower in allTowers)
        {
            if (tower == null) continue;
            if (tower.IsPassive) continue; // Pasif kuleleri görmezden gel
            
            float distance = Vector3.Distance(transform.position, tower.transform.position);
            
            if (distance <= _data.towerDetectionRange && distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestTower = tower;
            }
        }
        
        return nearestTower;
    }
    
    /// <summary>
    /// Smart düşmanlar için hedef güncelleme (kule spawn olursa hedef değiştir).
    /// </summary>
    private void UpdateSmartTarget()
    {
        // Şu an oyuncuya gidiyorsa, yakında aktif kule var mı kontrol et
        if (!_isAttackingTower && _targetPlayer != null)
        {
            Tower nearbyTower = FindNearestActiveTower();
            if (nearbyTower != null)
            {
                // Yeni kule bulundu, hedef değiştir
                _target = nearbyTower.transform;
                _targetTower = nearbyTower;
                _isAttackingTower = true;
            }
        }
        // Şu an kuleye saldırıyorsa, kule pasif oldu mu kontrol et
        else if (_isAttackingTower && _targetTower != null)
        {
            if (_targetTower.IsPassive || _targetTower.IsDead)
            {
                // Kule pasif oldu, oyuncuya dön
                FindPlayerTarget();
            }
        }
    }
    
    /// <summary>
    /// Hasar al.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (_isDead) return;
        
        _currentHP -= damage;
        
        if (_currentHP <= 0)
        {
            _currentHP = 0;
            Die();
        }
    }
    
    /// <summary>
    /// Düşman öldü.
    /// </summary>
    private void Die()
    {
        if (_isDead) return;
        
        _isDead = true;
        
        // Ödül ver
        if (_data != null && PlayerStats.Instance != null)
        {
            if (_data.goldReward > 0)
            {
                PlayerStats.Instance.AddGold(_data.goldReward);
            }
            
            if (_data.soulReward > 0)
            {
                PlayerStats.Instance.AddSoul(_data.soulReward);
            }
            
            if (_data.xpReward > 0)
            {
                PlayerStats.Instance.AddXP(_data.xpReward);
            }
        }
        
        OnEnemyDeath?.Invoke(this);
        
        // Kısa bir delay sonra yok et (animasyon için)
        Destroy(gameObject, 0.1f);
    }
    
    
    /// <summary>
    /// Menzilde mi kontrol et.
    /// </summary>
    public bool IsInRange(Vector3 position, float range)
    {
        return Vector3.Distance(transform.position, position) <= range;
    }
    
    private void OnDrawGizmos()
    {
        if (_data == null) return;
        
        // Düşman görselleştirme (küçük kırmızı küre)
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Kule tespit menzili (sarı daire)
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _data.towerDetectionRange);
    }
    
    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;
        
        // Düşman görselleştirme (daha belirgin)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Kule tespit menzili (sarı)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _data.towerDetectionRange);
        
        // Saldırı menzili (ranged için - magenta)
        if (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, _data.attackRange);
        }
        
        // Hedef çizgisi
        if (_target != null)
        {
            if (_isAttackingTower)
            {
                Gizmos.color = Color.cyan; // Kuleye saldırıyor
            }
            else
            {
                Gizmos.color = Color.green; // Oyuncuya gidiyor
            }
            Gizmos.DrawLine(transform.position, _target.position);
            Gizmos.DrawWireSphere(_target.position, 0.3f);
        }
        
        // Waypoint'leri çiz
        if (useWaypoints && waypoints != null)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null)
                {
                    Gizmos.DrawWireSphere(waypoints[i].position, 0.5f);
                    if (i < waypoints.Length - 1 && waypoints[i + 1] != null)
                    {
                        Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                    }
                }
            }
        }
    }
}
