using UnityEngine;

public sealed class AkAnaWall : MonoBehaviour
{
    [SerializeField] private Transform _visual;

    private AkAnaWallAnchor _first;
    private AkAnaWallAnchor _second;

    public void Configure(AkAnaWallAnchor first, AkAnaWallAnchor second)
    {
        _first = first;
        _second = second;

        Vector3 start = first.transform.position;
        Vector3 end = second.transform.position;
        Vector3 direction = end - start;
        direction.y = 0f;

        transform.SetPositionAndRotation(
            (start + end) * 0.5f + Vector3.up * 1.5f,
            direction.sqrMagnitude > 0f ? Quaternion.LookRotation(direction) : Quaternion.identity);

        if (_visual != null)
            _visual.localScale = new Vector3(
                first.Data.akAnaWallHalfWidth * 2f, 3f, direction.magnitude);
    }

    public void Deactivate()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
