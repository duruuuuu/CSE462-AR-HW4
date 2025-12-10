using UnityEngine;

public class BlackHoleController : MonoBehaviour
{
    [Header("Black Hole Properties")]
    [Tooltip("Position of the black hole in world space")]
    public Vector3 position;

    [Tooltip("How strongly the black hole attracts rays")]
    [Range(0.1f, 10f)]
    public float strength = 1f;

    [Tooltip("Radius of influence - rays within this distance are affected")]
    [Range(1f, 20f)]
    public float influenceRadius = 5f;

    void Start()
    {
        // Initialize position from current transform
        if (position == Vector3.zero && transform.position != Vector3.zero)
        {
            position = transform.position;
        }
    }

    void Update()
    {
        // Keep position synced
        transform.position = position;
    }

    // Helper method for your ray caster
    public bool IsRayAffected(Vector3 rayOrigin, Vector3 rayDirection, float rayDistance)
    {
        // Check if ray passes within influence radius
        Vector3 toBlackHole = position - rayOrigin;
        float projectionLength = Vector3.Dot(toBlackHole, rayDirection);

        // If behind ray origin, not affected
        if (projectionLength < 0) return false;

        // Check closest approach distance
        Vector3 closestPoint = rayOrigin + rayDirection * projectionLength;
        float distance = Vector3.Distance(closestPoint, position);

        return distance < influenceRadius;
    }

    void OnDrawGizmos()
    {
        // Visualize influence radius in Scene view
        Gizmos.color = new Color(1f, 0f, 1f, 0.3f); // Purple transparent
        Gizmos.DrawWireSphere(position, influenceRadius);

        // Draw black hole center
        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(position, 0.3f);
    }
}