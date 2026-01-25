using UnityEngine;

/// <summary>
/// CharacterController ile Rigidbody objelerini itmeyi sağlar.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class CharacterPush : MonoBehaviour
{
    [SerializeField] private float pushForce = 2f;
    [SerializeField] private LayerMask pushableLayers = ~0;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody rb = hit.collider.attachedRigidbody;
        
        if (rb == null || rb.isKinematic) return;
        if (((1 << hit.gameObject.layer) & pushableLayers) == 0) return;
        
        // Aşağı itme yok
        if (hit.moveDirection.y < -0.3f) return;
        
        Vector3 pushDir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        rb.AddForce(pushDir * pushForce, ForceMode.Impulse);
    }
}
