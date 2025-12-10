using UnityEngine;

public class PinholeCameraController : MonoBehaviour
{
    [Header("Pinhole Camera Parameters")]
    [Tooltip("Camera position in world space")]
    public Vector3 cameraCenter = new Vector3(0, 0, -10);
    
    [Tooltip("Field of view in degrees")]
    [Range(20f, 120f)]
    public float fieldOfView = 60f;
    
    [Tooltip("Direction the camera is looking (will be normalized)")]
    public Vector3 viewingDirection = Vector3.forward;
    
    [Header("Optional: Up vector")]
    public Vector3 upVector = Vector3.up;
    
    private Camera cam;
    
    void Start()
    {
        cam = GetComponent<Camera>();
        UpdateCamera();
    }
    
    void Update()
    {
        UpdateCamera();
    }
    
    public void UpdateCamera()
    {
        // Update position (center)
        transform.position = cameraCenter;
        
        // Update viewing direction
        if (viewingDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(viewingDirection.normalized, upVector);
        }
        
        // Update field of view
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
        }
    }
    
    // These methods will be useful for your ray caster
    public Vector3 GetPosition()
    {
        return cameraCenter;
    }
    
    public Vector3 GetViewDirection()
    {
        return viewingDirection.normalized;
    }
    
    public float GetFOV()
    {
        return fieldOfView;
    }
    
    public Vector3 GetRightVector()
    {
        return transform.right;
    }
    
    public Vector3 GetUpVector()
    {
        return transform.up;
    }
}