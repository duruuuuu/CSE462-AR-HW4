using UnityEngine;
using UnityEngine.UI;

public class ObjectController : MonoBehaviour
{
    [Header("Position")]
    public Vector3 position;
    
    [Header("Rotation")]
    public Vector3 rotation;
    
    [Header("Scale")]
    public float scale = 1f;
    
    void Update()
    {
        transform.position = position;
        transform.rotation = Quaternion.Euler(rotation);
        transform.localScale = Vector3.one * scale;
    }
}