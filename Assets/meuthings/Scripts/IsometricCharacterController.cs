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
        Vector3 input = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
        
        if (input.magnitude >= 0.1f)
        {
            float rad = movementAngleOffset * Mathf.Deg2Rad;
            float x = input.x * Mathf.Cos(rad) - input.z * Mathf.Sin(rad);
            float z = input.x * Mathf.Sin(rad) + input.z * Mathf.Cos(rad);
            
            Vector3 moveDir = new Vector3(x, 0f, z);
            _controller.Move(moveDir * moveSpeed * Time.deltaTime);
            
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    private void ApplyGravity()
    {
        _velocity.y = _controller.isGrounded ? -2f : _velocity.y + gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }
    
    // PlayerInput Send Messages için (opsiyonel)
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }
}
