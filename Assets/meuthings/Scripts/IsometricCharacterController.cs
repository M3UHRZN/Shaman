using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// İzometrik oyunlar için karakter kontrolcüsü.
/// Karakter hareket yönüne döner, kameraya dokunmaz.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class IsometricCharacterController : MonoBehaviour
{
    [Header("Hareket Ayarları")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Hareket Yönü")]
    [SerializeField] private float movementAngleOffset = 45f;

    private CharacterController _controller;
    private Vector3 _velocity;
    private Vector2 _moveInput;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        ReadInput();
        HandleMovement();
        ApplyGravity();
    }

    private void ReadInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float h = 0f, v = 0f;
            
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) v += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
            
            _moveInput = new Vector2(h, v);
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
            
            // Hareket yönüne dön
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    private void ApplyGravity()
    {
        _velocity.y = _controller.isGrounded ? -2f : _velocity.y + gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }
}
