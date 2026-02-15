using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// İzometrik karakter kontrolcüsü.
/// PlayerInput komponenti ile çalışır - ShamanInput kullanır.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class IsometricCharacterController : MonoBehaviour
{
    [Header("Hareket Ayarları")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Hareket Yönü")]
    [SerializeField] private float movementAngleOffset = 45f;

    private CharacterController _controller;
    private PlayerInput _playerInput;
    private InputAction _moveAction;
    private Vector3 _velocity;
    private Vector2 _moveInput;
    private bool _movementLocked;

    // Auto-movement variables
    private bool _isAutoMoving;
    private Vector3 _autoMoveTarget;
    private float _autoMoveStopDistance;
    private System.Action _onAutoMoveComplete;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _playerInput = GetComponent<PlayerInput>();
        
        // PlayerInput'tan Move action'ı al
        _moveAction = _playerInput.actions["Move"];
    }

    private void Update()
    {
        ReadInput();
        HandleMovement();
        ApplyGravity();
    }

    private void ReadInput()
    {
        if (_moveAction != null)
        {
            _moveInput = _moveAction.ReadValue<Vector2>();
        }
    }

    private void HandleMovement()
    {
        if (_movementLocked)
        {
            _controller.Move(Vector3.zero);
            return;
        }

        // 1. Manuel Giriş Kontrolü (WASD / Stick)
        Vector3 input = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
        
        // Eğer oyuncu manuel giriş yaparsa, otomatik hareketi iptal et
        if (input.magnitude >= 0.1f)
        {
            if (_isAutoMoving)
            {
                CancelAutoMove();
            }
            
            float rad = movementAngleOffset * Mathf.Deg2Rad;
            float x = input.x * Mathf.Cos(rad) - input.z * Mathf.Sin(rad);
            float z = input.x * Mathf.Sin(rad) + input.z * Mathf.Cos(rad);
            
            Vector3 moveDir = new Vector3(x, 0f, z);
            MoveAndRotate(moveDir);
        }
        // 2. Otomatik Hareket
        else if (_isAutoMoving)
        {
            Vector3 offset = _autoMoveTarget - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            
            if (distance > _autoMoveStopDistance)
            {
                Vector3 moveDir = offset.normalized;
                MoveAndRotate(moveDir);
            }
            else
            {
                // Hedefe ulaşıldı
                _controller.Move(Vector3.zero); // Dur
                CompleteAutoMove();
            }
        }
    }

    private void MoveAndRotate(Vector3 moveDir)
    {
         _controller.Move(moveDir * moveSpeed * Time.deltaTime);
        
        if (moveDir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// Karaktere belirli bir noktaya gitme emri verir.
    /// </summary>
    public void MoveToTarget(Vector3 targetPosition, float stopDistance, System.Action onComplete = null)
    {
        _isAutoMoving = true;
        _autoMoveTarget = targetPosition;
        _autoMoveStopDistance = stopDistance;
        _onAutoMoveComplete = onComplete;
    }

    public void CancelAutoMove()
    {
        _isAutoMoving = false;
        _onAutoMoveComplete = null;
    }

    public void SetMovementLocked(bool isLocked)
    {
        _movementLocked = isLocked;
        if (isLocked)
        {
            CancelAutoMove();
            _moveInput = Vector2.zero;
        }
    }

    private void CompleteAutoMove()
    {
        _isAutoMoving = false;
        var callback = _onAutoMoveComplete;
        _onAutoMoveComplete = null;
        callback?.Invoke();
    }

    private void ApplyGravity()
    {
        _velocity.y = _controller.isGrounded ? -2f : _velocity.y + gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }
    
    // PlayerInput Send Messages için (opsiyonel)
    public void OnMove(InputValue value)
    {
        if (_movementLocked)
        {
            _moveInput = Vector2.zero;
            return;
        }

        _moveInput = value.Get<Vector2>();
    }
}
