using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Basit düşman sistemi.
/// HP, hareket, ölüm ve ödül yönetimi.
/// </summary>
public class Enemy : MonoBehaviour
{
    /// <summary>
    /// Düşman öldüğünde tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// Örnek: Enemy.OnEnemyDeath -= HandleEnemyDeath;
    /// </summary>
    public static event Action<Enemy> OnEnemyDeath;
    
    [Header("Düşman Verisi")]
    [SerializeField] private EnemyData _data;
    
    [Header("Runtime İstatistikler")]
    [SerializeField] private float _currentHP;
    [SerializeField] private bool _isDead;
    
    [Header("Hareket")]
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _moveDirection;
    [SerializeField] private float _currentSpeed;
    [SerializeField] private LayerMask _obstacleLayer; // Default, Building vb. layerları seçin
    [SerializeField] private float _groundYLevel = 0f; // Sabit zemin yüksekliği
    
    [Header("Hedef")]
    [SerializeField] private Tower _targetTower;
    [SerializeField] private Transform _targetPlayer;
    [SerializeField] private bool _isAttackingTower = false;
    [SerializeField] private float _lastAttackTime = 0f;
    private RitualNPC _targetNPC;
    private bool _isAttackingNPC = false;
    
    private SpriteAnimationEntity _animEntity;

    // Performans: Camera.main cache (tüm Enemy'ler paylaşır)
    private static Transform _cachedCameraTransform;

    // Separation Buffers
    private List<Enemy> _separationNeighbors = new List<Enemy>(10);
    
    // Spatial Grid için son pozisyon takibi
    private Vector3 _lastGridPosition;
    private bool _isInGrid = false;
    private float _nextTargetSearchTime;
    
    // Properties
    public EnemyData Data => _data;
    public float CurrentHP => _currentHP;
    public float HPPercent => _data != null ? _currentHP / _data.maxHP : 0f;
    public bool IsDead => _isDead;
    public Transform Target => _target;
    
    /// <summary>
    /// Düşmanın anlık hız vektörü (Predictive Targeting için).
    /// </summary>
    public Vector3 Velocity => _moveDirection * _currentSpeed;
    
    private void Awake()
    {
        // Collider YOK - Tüm düşman algılama SpatialGrid üzerinden yapılıyor (FPS Optimized)
        // Eğer layer seçilmediyse Default layer ata
        if (_obstacleLayer == 0)
        {
            _obstacleLayer = 1 << 0; // Default layer
        }
    }
    
    private void Start()
    {
        // Eğer Initialize() zaten çağrılmadıysa ve _data null değilse Initialize() çağır
        // (Prefab'dan spawn edildiğinde EnemySpawner Initialize() çağıracak)
        if (_data != null && _currentHP <= 0)
        {
            Initialize(_data);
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

        
    private void OnEnable()
    {
        // Havuzdan çıktığında veya ilk oluştuğunda çalışır
        // EnemyManager'a kayıt ol (Merkezi tick — Update overhead yok)
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        // EnemyManager'dan çıkar
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.Unregister(this);
        
        // Havuza döndüğünde çalışır
        if (SpatialGrid.Instance != null && _isInGrid)
        {
            SpatialGrid.Instance.Remove(this);
            _isInGrid = false;
        }
        
        _target = null;
        _targetTower = null;
        _targetNPC = null;
        _isAttackingTower = false;
        _isAttackingNPC = false;
        _separationNeighbors.Clear();
    }

    public void Initialize(EnemyData data)
    {
        if (data == null)
        {
            Debug.LogError("EnemyData null in Initialize!");
            return;
        }

        _data = data;
        _currentHP = _data.maxHP;
        _currentSpeed = _data.moveSpeed;
        _isDead = false;
        _isDead = false;

        // Animasyon bileşenini bağla
        if (_animEntity == null)
            _animEntity = GetComponentInChildren<SpriteAnimationEntity>();
        if (_animEntity != null && data.animationData != null)
        {
            _animEntity.Initialize(data.animationData);
            _animEntity.PlayAnimation("Idle");
        }

        // Hedef bul
        FindTarget();

        // Grid'e kayıt ol (Her doğuşta tekrar yapılmalı)
        if (SpatialGrid.Instance != null)
        {
            SpatialGrid.Instance.Register(this);
            _lastGridPosition = transform.position;
            _isInGrid = true;
        }
    }
    
    private float _nextLogicUpdateTime;
    private const float LOGIC_UPDATE_INTERVAL = 0.1f;
    
    /// <summary>
    /// Merkezi tick — EnemyManager tarafından çağrılır.
    /// MonoBehaviour.Update() KULLANILMIYOR (1500 native→managed overhead yok).
    /// </summary>
    public void Tick()
    {
        if (_isDead) return;
        if (_data == null) return;

        // Slow efekti güncelle (süre kontrolü)
        UpdateSpeedWithModifiers();
        
        // Stun kontrolü - stunned iken hiçbir şey yapma
        if (IsStunned) return;
        
        // 1. Logic Update (Throttled - 10 FPS)
        // Karar verme mekanizması (hedef seçimi, saldırı kararı vb.)
        if (Time.time >= _nextLogicUpdateTime)
        {
            _nextLogicUpdateTime = Time.time + LOGIC_UPDATE_INTERVAL + UnityEngine.Random.Range(0f, 0.05f); // Dağıtık update
            
            // Hedef kontrolü
            if (_target == null || (_targetTower != null && _targetTower.IsDead) ||
                (_targetPlayer != null && PlayerStats.Instance != null && PlayerStats.Instance.IsDead) ||
                (_targetNPC != null && _targetNPC.IsDead))
            {
                FindTarget();
            }
            
            if (_data.behaviorType == EnemyBehaviorType.Smart)
            {
                UpdateSmartTarget();
            }
            
            // Attack logic (Menzil kontrolü vb.)
            HandleAttack();
            
            // Grid Update (Her logic update'te bir kontrol etse yeter)
            if (SpatialGrid.Instance != null && _isInGrid)
            {
                if (Vector3.SqrMagnitude(transform.position - _lastGridPosition) > 1f)
                {
                    SpatialGrid.Instance.Move(this, _lastGridPosition);
                    _lastGridPosition = transform.position;
                }
            }
        }
        
        // 2. Movement Update (Every Frame - 60+ FPS)
        // Hareketin akıcı olması için her frame çalışmalı (Interpolation)
        HandleMovement();

        // 3. Knockback Update (Her frame)
        ApplyKnockbackMovement();
    }
    
    /// <summary>
    /// Hareket yönetimi.
    /// </summary>
    /// <summary>
    /// Hareket yönetimi.
    /// </summary>
    private float _nextCollisionCheckTime;
    private const float COLLISION_CHECK_INTERVAL = 0.4f; // ~2.5 FPS (Optimized: 0.15 → 0.4)
    private Vector3 _cachedSafeMoveDir;
    private float _cachedTargetY; // Yerçekimi hedefi
    
    private float _nextSeparationCheckTime;
    private const float SEPARATION_CHECK_INTERVAL = 0.2f; // ~5 FPS
    private Vector3 _cachedSeparationVec;

    private void HandleMovement()
    {
        if (_target == null)
        {
            FindTarget();
            return;
        }
        
        // 1. Direction Calculation
        Vector3 direction = (_target.position - transform.position);
        direction.y = 0f;
        float distSqr = direction.sqrMagnitude; // Optimization: Distance yerine SqrMagnitude
        Vector3 finalMoveDir = direction.normalized;

        // 2. Separation Logic (Throttled)
        if (Time.time >= _nextSeparationCheckTime)
        {
            _nextSeparationCheckTime = Time.time + SEPARATION_CHECK_INTERVAL + UnityEngine.Random.Range(0f, 0.05f);
            
            if (SpatialGrid.Instance != null && _data.separationRadius > 0 && _data.separationForce > 0)
            {
                if (SpatialGrid.Instance.GetNeighbors(transform.position, _data.separationRadius, _separationNeighbors) > 0)
                {
                    Vector3 separationAccum = Vector3.zero;
                    foreach (var neighbor in _separationNeighbors)
                    {
                        if (neighbor == this) continue;
                        
                        Vector3 pushDir = transform.position - neighbor.transform.position;
                        pushDir.y = 0;
                        
                        float pushDistSqr = pushDir.sqrMagnitude;
                        if (pushDistSqr > 0.0001f) // 0.01^2
                        {
                            // Optimized: Sqrt işleminden kaçınmak için pushDistSqr kullanıyoruz ama 
                            // formül (1 - dist/radius) olduğu için gerçek dist lazım :(
                            // Mecburen sqrt alacağız ama sadece yakın komşular için
                            float dist = Mathf.Sqrt(pushDistSqr);
                            separationAccum += (pushDir / dist) * (1f - (dist / _data.separationRadius));
                        }
                    }
                    _cachedSeparationVec = separationAccum * _data.separationForce;
                }
                else
                {
                    _cachedSeparationVec = Vector3.zero;
                }
            }
        }
        
        // Apply Cached Separation
        if (_cachedSeparationVec != Vector3.zero)
        {
            finalMoveDir += _cachedSeparationVec;
            finalMoveDir.Normalize();
        }

        // 3. Range Check (Optimized)
        float rangeSqr = _data.attackRange * _data.attackRange;
        if (_data != null && (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both))
        {
            if ((_isAttackingTower || _isAttackingNPC || _targetPlayer != null) && distSqr <= rangeSqr)
            {
                _moveDirection = Vector3.zero;
                return;
            }
        }
        
        // 4. Collision/Obstacle Avoidance (Throttled Manual Physics)
        if (Time.time >= _nextCollisionCheckTime)
        {
            _nextCollisionCheckTime = Time.time + COLLISION_CHECK_INTERVAL + UnityEngine.Random.Range(0f, 0.05f);
            
            // A. Obstacle Check (SphereCast vs Towers/Walls)
            float checkRadius = 0.4f; // Enemy genişliği
            float checkDistance = (_currentSpeed * COLLISION_CHECK_INTERVAL * 3.5f) + checkRadius; 
            
            if (Physics.SphereCast(transform.position + Vector3.up * 1f, checkRadius * 0.8f, finalMoveDir, out RaycastHit hit, checkDistance, _obstacleLayer))
            {
                // Engel var!
                // 1. Durdur veya Kaydır
                _cachedSafeMoveDir = Vector3.ProjectOnPlane(finalMoveDir, hit.normal).normalized;
                
                // Eğer kaydırılan yönde de engel varsa tamamen dur (Köşe sıkışması)
                if (Physics.Raycast(transform.position + Vector3.up * 1f, _cachedSafeMoveDir, checkRadius + 0.2f, _obstacleLayer))
                {
                    _cachedSafeMoveDir = Vector3.zero;
                }
            }
            else
            {
                _cachedSafeMoveDir = finalMoveDir;
            }
            
            // B. Ground Check (Optimized: Y-Clamp)
            _cachedTargetY = _groundYLevel;
        }
        
        _moveDirection = _cachedSafeMoveDir;

        // Animasyon: hareket/duraksama durumuna göre clip seç (throttled logic'e bağlı değil,
        // her frame çalışır ama PlayAnimation içindeki guard ile gereksiz set'ler engellenir)
        if (_animEntity != null)
        {
            if (_moveDirection.sqrMagnitude > 0.01f)
            {
                _animEntity.PlayAnimation("Walk");
                if (_cachedCameraTransform == null)
                    _cachedCameraTransform = Camera.main?.transform;
                if (_cachedCameraTransform != null)
                    _animEntity.SetMovementDirection(_moveDirection, _cachedCameraTransform);
            }
            else
            {
                _animEntity.PlayAnimation("Idle");
            }
        }

        // 5. Apply Movement (Transform)
        if (_moveDirection.sqrMagnitude > 0.001f)
        {
            Vector3 currentPos = transform.position;
            Vector3 moveStep = _moveDirection * _currentSpeed * Time.deltaTime;
            
            // Y eksenini yumuşatarak uygula (Snap Gravity)
            float newY = Mathf.Lerp(currentPos.y, _cachedTargetY, 10f * Time.deltaTime);
            
            // Transform ile hareket (High FPS)
            transform.position = new Vector3(currentPos.x + moveStep.x, newY, currentPos.z + moveStep.z);
        
            // 6. Rotation Optimization - DISABLED by User Request
            /*
            if (Vector3.Dot(transform.forward, _moveDirection) < 0.996f) 
            {
                transform.forward = Vector3.Lerp(transform.forward, _moveDirection, 12f * Time.deltaTime);
            }
            */
        }
        else
        {
            // Hareket etmese bile yere oturt
            Vector3 currentPos = transform.position;
            if (Mathf.Abs(currentPos.y - _cachedTargetY) > 0.01f)
            {
                 float newY = Mathf.Lerp(currentPos.y, _cachedTargetY, 5f * Time.deltaTime);
                 transform.position = new Vector3(currentPos.x, newY, currentPos.z);
            }
        }
    }
    
    /// <summary>
    /// Saldırı yönetimi.
    /// </summary>
    private void HandleAttack()
    {
        if (_target == null) return;
        if (_data == null) return;
        
        float distSqr = (transform.position - _target.position).sqrMagnitude;

        // Melee saldırı: Temas gerekli
        if (_data.attackType == EnemyAttackType.Melee || _data.attackType == EnemyAttackType.Both)
        {
            if (distSqr < 1.5f * 1.5f) // Temas mesafesi
            {
                PerformMeleeAttack();
            }
        }

        // Ranged saldırı: Menzil içinde
        if (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both)
        {
            if (distSqr <= _data.attackRange * _data.attackRange)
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
        else if (_isAttackingNPC && _targetNPC != null && !_targetNPC.IsDead)
        {
            _targetNPC.TakeDamage(_data.playerDamage);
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
        else if (_isAttackingNPC && _targetNPC != null && !_targetNPC.IsDead)
        {
            _targetNPC.TakeDamage(_data.playerDamage);
        }
        else if (_targetPlayer != null && PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            PlayerStats.Instance.TakeDamage(_data.playerDamage);
        }
    }
    
    /// <summary>
    /// Yerçekimi uygula.
    /// </summary>
    // ApplyGravity kaldırıldı (Transform movement kullanılıyor)
    
    /// <summary>
    /// Hedef bul - BehaviorType'a göre.
    /// </summary>
    private void FindTarget()
    {
        _targetTower = null;
        _targetPlayer = null;
        _targetNPC = null;
        _isAttackingTower = false;
        _isAttackingNPC = false;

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
    /// Oyuncu veya NPC hedefini bul. Hangisi yakınsa onu seç.
    /// Ritual aktifken NPC de potansiyel hedef olarak değerlendirilir.
    /// </summary>
    private void FindPlayerTarget()
    {
        Transform playerTransform = null;
        bool playerAlive = false;

        if (PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            playerTransform = PlayerStats.Instance.transform;
            playerAlive = true;
        }

        // NPC hedef adayı
        RitualNPC npc = RitualNPC.ActiveInstance;
        bool npcAlive = npc != null && !npc.IsDead;

        // Her iki hedef de yoksa
        if (!playerAlive && !npcAlive)
        {
            _target = null;
            return;
        }

        // Sadece oyuncu varsa
        if (playerAlive && !npcAlive)
        {
            _target = playerTransform;
            _targetPlayer = playerTransform;
            _targetNPC = null;
            _isAttackingTower = false;
            _isAttackingNPC = false;
            return;
        }

        // Sadece NPC varsa
        if (!playerAlive && npcAlive)
        {
            _target = npc.transform;
            _targetNPC = npc;
            _targetPlayer = null;
            _isAttackingTower = false;
            _isAttackingNPC = true;
            return;
        }

        // Her ikisi de varsa: mesafe karşılaştırması (yakın olanı seç)
        float playerDistSqr = (playerTransform.position - transform.position).sqrMagnitude;
        float npcDistSqr = (npc.transform.position - transform.position).sqrMagnitude;

        if (npcDistSqr < playerDistSqr)
        {
            // NPC daha yakın
            _target = npc.transform;
            _targetNPC = npc;
            _targetPlayer = null;
            _isAttackingTower = false;
            _isAttackingNPC = true;
        }
        else
        {
            // Oyuncu daha yakın (veya eşit)
            _target = playerTransform;
            _targetPlayer = playerTransform;
            _targetNPC = null;
            _isAttackingTower = false;
            _isAttackingNPC = false;
        }
    }
    
    /// <summary>
    /// Akıllı hedef bulma: Kule varsa kule, yoksa oyuncu/NPC (pasif kuleleri görmezden gel).
    /// Öncelik: Aktif Kule > (NPC vs Player yakın olan)
    /// </summary>
    private void FindSmartTarget()
    {
        // Önce aktif kuleleri kontrol et
        Tower nearestActiveTower = FindNearestActiveTower();

        if (nearestActiveTower != null)
        {
            _target = nearestActiveTower.transform;
            _targetTower = nearestActiveTower;
            _targetNPC = null;
            _isAttackingTower = true;
            _isAttackingNPC = false;
            return;
        }

        // Aktif kule yoksa oyuncu/NPC'den yakın olanı seç
        FindPlayerTarget();
    }
    
    /// <summary>
    /// En yakın aktif kuleyi bul (pasif kuleleri görmezden gel).
    /// </summary>
    /// <summary>
    /// En yakın aktif kuleyi bul (pasif kuleleri görmezden gel).
    /// </summary>
    private Tower FindNearestActiveTower()
    {
        if (_data == null) return null;
        
        // 1. Spatial Grid varsa onu kullan (En hızlı - O(1))
        if (SpatialGrid.Instance != null)
        {
            return SpatialGrid.Instance.GetNearestTower(transform.position, _data.towerDetectionRange);
        }

        // 2. Fallback: Eski liste yöntemi (Grid yoksa)
        if (GridSystem.Instance == null) return null;
        
        List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
        Tower nearestTower = null;
        float nearestDistance = _data.towerDetectionRange;
        
        foreach (Tower tower in allTowers)
        {
            if (tower == null) continue;
            if (tower.IsPassive) continue;
            
            float distSqr = (transform.position - tower.transform.position).sqrMagnitude;

            if (distSqr <= _data.towerDetectionRange * _data.towerDetectionRange && distSqr < nearestDistance * nearestDistance)
            {
                nearestDistance = Mathf.Sqrt(distSqr);
                nearestTower = tower;
            }
        }
        
        return nearestTower;
    }
    
    /// <summary>
    /// Smart düşmanlar için hedef güncelleme (kule spawn olursa hedef değiştir).
    /// NPC hedefi de değerlendirilir.
    /// </summary>
    private void UpdateSmartTarget()
    {
        // Throttling: Her karenin çalışmasına gerek yok (Performans)
        if (Time.time < _nextTargetSearchTime) return;
        _nextTargetSearchTime = Time.time + 0.2f + UnityEngine.Random.Range(0f, 0.1f); // 0.2-0.3s arası rastgele

        // NPC'ye saldırıyorsa ve NPC öldüyse, yeni hedef bul
        if (_isAttackingNPC && (_targetNPC == null || _targetNPC.IsDead))
        {
            FindSmartTarget();
            return;
        }

        // Oyuncuya veya NPC'ye gidiyorsa, yakında aktif kule var mı kontrol et
        if (!_isAttackingTower && (_targetPlayer != null || _isAttackingNPC))
        {
            Tower nearbyTower = FindNearestActiveTower();
            if (nearbyTower != null)
            {
                // Yeni kule bulundu, hedef değiştir
                _target = nearbyTower.transform;
                _targetTower = nearbyTower;
                _targetNPC = null;
                _isAttackingTower = true;
                _isAttackingNPC = false;
            }
            else
            {
                // Kule yok ama NPC/Player arasında yakın olan değişmiş olabilir
                FindPlayerTarget();
            }
        }
        // Şu an kuleye saldırıyorsa, kule pasif oldu mu kontrol et
        else if (_isAttackingTower && _targetTower != null)
        {
            if (_targetTower.IsPassive || _targetTower.IsDead)
            {
                // Kule pasif/ölü, NPC/oyuncu arasından seç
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

        // Hasar yazisi
        DamageNumberManager.Spawn(damage, transform.position);

        if (_currentHP <= 0)
        {
            _currentHP = 0;
            Die();
        }
    }

    #region Knockback System

    private Vector3 _knockbackVelocity;
    private float _knockbackDecay = 8f; // Knockback'in ne kadar hızlı azalacağı

    /// <summary>
    /// Düşmana geri itme kuvveti uygula.
    /// </summary>
    public void ApplyKnockback(Vector3 direction, float force)
    {
        if (_isDead) return;

        // Zero/NaN direction guard — (0,0,0).normalized = NaN, transform'u zehirler.
        if (direction.sqrMagnitude < 1e-6f || float.IsNaN(direction.x) || float.IsNaN(direction.y) || float.IsNaN(direction.z)) return;

        // Knockback velocity ekle (mevcut knockback'e eklenir)
        _knockbackVelocity += direction.normalized * force;
    }

    /// <summary>
    /// Update'te çağrılır, knockback'i uygular ve zamanla azaltır.
    /// </summary>
    private void ApplyKnockbackMovement()
    {
        if (_knockbackVelocity.sqrMagnitude < 0.01f)
        {
            _knockbackVelocity = Vector3.zero;
            return;
        }

        // Knockback'i pozisyona uygula
        transform.position += _knockbackVelocity * Time.deltaTime;

        // Knockback'i zamanla azalt
        _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, _knockbackDecay * Time.deltaTime);
    }

    #endregion

    #region Slow & Stun System

    private float _slowEndTime;
    private float _slowMultiplier = 1f;
    private float _stunEndTime;

    /// <summary>
    /// Düşmanı belirli süre yavaşlat.
    /// </summary>
    /// <param name="slowPercent">Yavaşlama yüzdesi (0.3 = %30 yavaşlama)</param>
    /// <param name="duration">Süre (saniye)</param>
    public void ApplySlow(float slowPercent, float duration)
    {
        if (_isDead) return;

        // Daha güçlü slow veya süre uzatma
        float newSlowMultiplier = 1f - slowPercent;
        
        if (newSlowMultiplier < _slowMultiplier || Time.time + duration > _slowEndTime)
        {
            _slowMultiplier = Mathf.Min(_slowMultiplier, newSlowMultiplier);
            _slowEndTime = Mathf.Max(_slowEndTime, Time.time + duration);
            
            // Hızı güncelle
            UpdateSpeedWithModifiers();
        }
    }

    /// <summary>
    /// Düşmanı belirli süre sersemlet (tamamen durdur).
    /// </summary>
    /// <param name="duration">Süre (saniye)</param>
    public void ApplyStun(float duration)
    {
        if (_isDead) return;

        // Stun süresini uzat veya yenile
        _stunEndTime = Mathf.Max(_stunEndTime, Time.time + duration);
    }

    /// <summary>
    /// Düşman şu an sersemletilmiş mi?
    /// </summary>
    public bool IsStunned => Time.time < _stunEndTime;

    /// <summary>
    /// Modifier'ları dikkate alarak hızı güncelle.
    /// </summary>
    private void UpdateSpeedWithModifiers()
    {
        if (_data == null) return;

        // Slow süresi bittiyse sıfırla
        if (Time.time >= _slowEndTime)
        {
            _slowMultiplier = 1f;
        }

        _currentSpeed = _data.moveSpeed * _slowMultiplier;
    }

    #endregion
    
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

        // Death animasyonu oynat; bitince havuza gönder
        float deathDuration = 0.1f;
        if (_animEntity != null && _data != null && _data.animationData != null)
        {
            _animEntity.PlayAnimation("Death");
            float clipDur = _data.animationData.GetClipDuration("Death");
            if (clipDur > 0f) deathDuration = clipDur;
        }
        StartCoroutine(ReturnToPoolDelay(deathDuration));
    }
    
    private System.Collections.IEnumerator ReturnToPoolDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    
    /// <summary>
    /// Menzilde mi kontrol et.
    /// </summary>
    public bool IsInRange(Vector3 position, float range)
    {
        return (transform.position - position).sqrMagnitude <= range * range;
    }
    
    private void OnDrawGizmos()
    {
        if (_data == null) return;
        /*
        // Düşman görselleştirme (küçük kırmızı küre)
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Kule tespit menzili (sarı daire)
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _data.towerDetectionRange);
        */
    }
    
    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;
        
        /*// Saldırı menzili (ranged için - magenta)
        if (_data.attackType == EnemyAttackType.Ranged || _data.attackType == EnemyAttackType.Both)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, _data.attackRange);
        }
        */
        // Hedef çizgisi
        if (_target != null)
        {
            if (_isAttackingTower)
            {
                Gizmos.color = Color.cyan; // Kuleye saldırıyor
            }
            else if (_isAttackingNPC)
            {
                Gizmos.color = Color.yellow; // NPC'ye saldırıyor
            }
            else
            {
                Gizmos.color = Color.green; // Oyuncuya gidiyor
            }
            Gizmos.DrawLine(transform.position, _target.position);
            Gizmos.DrawWireSphere(_target.position, 0.3f);
        }
    }
}
