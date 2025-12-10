using UnityEngine;

public class LightSourceController : MonoBehaviour
{
    [Header("Light Position")]
    public Vector3 lightPosition;
    
    [Header("Light Intensity")]
    [Range(0f, 10f)]
    public float lightIntensity = 1f;
    
    [Header("Light Color (Optional)")]
    public Color lightColor = Color.white;
    
    private Light lightComponent;
    
    void Start()
    {
        lightComponent = GetComponent<Light>();
        
        // Initialize from current values if not set
        if (lightPosition == Vector3.zero && transform.position != Vector3.zero)
        {
            lightPosition = transform.position;
        }
        if (lightComponent != null)
        {
            lightIntensity = lightComponent.intensity;
            lightColor = lightComponent.color;
        }
    }
    
    void Update()
    {
        // Update position
        transform.position = lightPosition;
        
        // Update light properties
        if (lightComponent != null)
        {
            lightComponent.intensity = lightIntensity;
            lightComponent.color = lightColor;
        }
    }
}