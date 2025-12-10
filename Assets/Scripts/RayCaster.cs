using UnityEngine;
using System.Collections.Generic;

public class RayCaster : MonoBehaviour
{
    [Header("Render Settings")]
    public int imageWidth = 640;
    public int imageHeight = 480;

    [Header("Scene References")]
    public PinholeCameraController renderCamera;
    public GameObject[] sceneObjects;
    public Light[] sceneLights;
    public BlackHoleController[] blackHoles;

    [Header("Rendering Options")]
    public bool useBlackHoles = true;
    public Color backgroundColor = Color.black;

    [Header("Output")]
    public Texture2D outputTexture;

    // Internal data
    private List<Triangle> sceneTriangles;
    private List<LightData> lightData;

    // Call this to render the scene
    public void RenderScene()
    {
        Debug.Log("Starting ray casting render...");
        System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Step 1: Extract scene data
        ExtractSceneGeometry();
        ExtractLightData();

        // Step 2: Create output texture
        outputTexture = new Texture2D(imageWidth, imageHeight);

        // Step 3: Ray cast for each pixel
        int totalPixels = imageWidth * imageHeight;
        int pixelsProcessed = 0;

        for (int y = 0; y < imageHeight; y++)
        {
            for (int x = 0; x < imageWidth; x++)
            {
                Color pixelColor = CastRayForPixel(x, y);
                outputTexture.SetPixel(x, y, pixelColor);
                pixelsProcessed++;
            }

            // Progress indicator every 50 rows
            if (y % 50 == 0)
            {
                float progress = (float)pixelsProcessed / totalPixels * 100f;
                Debug.Log($"Progress: {progress:F1}% ({y}/{imageHeight} rows)");
            }
        }

        // Step 4: Apply and save
        outputTexture.Apply();
        stopwatch.Stop();
        Debug.Log($"Rendering complete! Time: {stopwatch.Elapsed.TotalSeconds:F2} seconds");

        // Save the texture
        SaveTexture();

        // Display it
        DisplayTexture();
    }

    void ExtractSceneGeometry()
    {
        sceneTriangles = new List<Triangle>();

        foreach (GameObject obj in sceneObjects)
        {
            MeshFilter mf = obj.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogWarning($"Object {obj.name} has no MeshFilter or Mesh!");
                continue;
            }

            Mesh mesh = mf.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            int[] triangles = mesh.triangles;

            // Get material color
            Color objectColor = Color.white;
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                objectColor = renderer.sharedMaterial.color;
            }

            // Extract triangles and convert to WORLD SPACE
            for (int i = 0; i < triangles.Length; i += 3)
            {
                // Transform vertices to world space
                Vector3 v0 = obj.transform.TransformPoint(vertices[triangles[i]]);
                Vector3 v1 = obj.transform.TransformPoint(vertices[triangles[i + 1]]);
                Vector3 v2 = obj.transform.TransformPoint(vertices[triangles[i + 2]]);

                // Transform normals to world space
                Vector3 n0 = obj.transform.TransformDirection(normals[triangles[i]]);
                Vector3 n1 = obj.transform.TransformDirection(normals[triangles[i + 1]]);
                Vector3 n2 = obj.transform.TransformDirection(normals[triangles[i + 2]]);

                Triangle tri = new Triangle(v0, v1, v2, n0, n1, n2, objectColor);
                sceneTriangles.Add(tri);
            }
        }

        Debug.Log($"Extracted {sceneTriangles.Count} triangles from {sceneObjects.Length} objects");
    }

    void ExtractLightData()
    {
        lightData = new List<LightData>();

        foreach (Light light in sceneLights)
        {
            LightData data = new LightData();
            data.position = light.transform.position;
            data.color = light.color;
            data.intensity = light.intensity;
            data.type = light.type;

            if (light.type == LightType.Directional)
            {
                data.direction = light.transform.forward;
            }

            lightData.Add(data);
        }

        Debug.Log($"Extracted {lightData.Count} lights");
    }

    Color CastRayForPixel(int x, int y)
    {
        // Generate ray for this pixel
        Ray ray = GenerateRayForPixel(x, y);

        // Trace the ray
        return TraceRay(ray);
    }

    Ray GenerateRayForPixel(int x, int y)
    {
        // Convert pixel to normalized coordinates [0,1]
        float u = (x + 0.5f) / imageWidth;
        float v = (y + 0.5f) / imageHeight;

        // Convert to NDC [-1, 1]
        float ndcX = 2f * u - 1f;
        float ndcY = 2f * v - 1f;

        // Calculate ray direction using FOV
        float aspectRatio = (float)imageWidth / imageHeight;
        float fovRadians = renderCamera.GetFOV() * Mathf.Deg2Rad;
        float halfHeight = Mathf.Tan(fovRadians / 2f);
        float halfWidth = halfHeight * aspectRatio;

        // Camera space direction
        Vector3 cameraSpaceDir = new Vector3(
            ndcX * halfWidth,
            ndcY * halfHeight,
            1f // Forward
        ).normalized;

        // Transform to world space using camera's basis vectors
        Vector3 forward = renderCamera.GetViewDirection();
        Vector3 right = renderCamera.GetRightVector();
        Vector3 up = renderCamera.GetUpVector();

        Vector3 worldDir = (
            right * cameraSpaceDir.x +
            up * cameraSpaceDir.y +
            forward * cameraSpaceDir.z
        ).normalized;

        return new Ray(renderCamera.GetPosition(), worldDir);
    }

    Color TraceRay(Ray ray)
    {
        // Find closest intersection
        float closestDistance = float.MaxValue;
        Triangle hitTriangle = null;
        Vector3 hitPoint = Vector3.zero;

        if (useBlackHoles && blackHoles.Length > 0)
        {
            // TODO: Implement curved ray tracing with black holes
            return TraceRayWithBlackHoles(ray);
        }
        else
        {
            // Standard straight ray tracing
            foreach (Triangle tri in sceneTriangles)
            {
                if (RayTriangleIntersection(ray, tri, out float distance, out Vector3 intersection))
                {
                    if (distance < closestDistance && distance > 0.001f) // Epsilon to avoid self-intersection
                    {
                        closestDistance = distance;
                        hitTriangle = tri;
                        hitPoint = intersection;
                    }
                }
            }
        }

        // If we hit something, shade it
        if (hitTriangle != null)
        {
            return CalculateLambertianShading(hitPoint, hitTriangle);
        }

        // No hit - return background color
        return backgroundColor;
    }

    Color TraceRayWithBlackHoles(Ray ray)
    {
        // check if this ray is even near a black hole
        bool willBeAffected = false;
        foreach (BlackHoleController blackHole in blackHoles)
        {
            // Check if ray passes within influence radius
            Vector3 toBlackHole = blackHole.position - ray.origin;
            float projectionLength = Vector3.Dot(toBlackHole, ray.direction);

            // If black hole is behind the ray, skip it
            if (projectionLength < 0) continue;

            // Find closest approach distance
            Vector3 closestPoint = ray.origin + ray.direction * Mathf.Min(projectionLength, 100f);
            float distance = Vector3.Distance(closestPoint, blackHole.position);

            if (distance < blackHole.influenceRadius)
            {
                willBeAffected = true;
                break;
            }
        }

        // If not affected by any black hole, just do normal straight ray tracing (FAST!)
        if (!willBeAffected)
        {
            float closestDistance = float.MaxValue;
            Triangle hitTriangle = null;
            Vector3 hitPoint = Vector3.zero;

            foreach (Triangle tri in sceneTriangles)
            {
                if (RayTriangleIntersection(ray, tri, out float distance, out Vector3 intersection))
                {
                    if (distance < closestDistance && distance > 0.001f)
                    {
                        closestDistance = distance;
                        hitTriangle = tri;
                        hitPoint = intersection;
                    }
                }
            }

            if (hitTriangle != null)
            {
                return CalculateLambertianShading(hitPoint, hitTriangle);
            }

            return backgroundColor;
        }

        // Otherwise, do the expensive curved ray tracing
        Vector3 currentPos = ray.origin;
        Vector3 currentDir = ray.direction;

        float maxDistance = 100f;
        float distanceTraveled = 0f;
        int maxSteps = 200;
        int stepCount = 0;

        while (distanceTraveled < maxDistance && stepCount < maxSteps)
        {
            stepCount++;
            bool nearBlackHole = false;

            foreach (BlackHoleController blackHole in blackHoles)
            {
                Vector3 toBlackHole = blackHole.position - currentPos;
                float distance = toBlackHole.magnitude;

                if (distance < blackHole.influenceRadius && distance > 0.1f)
                {
                    nearBlackHole = true;

                    // Quadratic attraction
                    float influenceFactor = blackHole.strength / (distance * distance);
                    influenceFactor = Mathf.Min(influenceFactor, 0.3f);

                    Vector3 attraction = toBlackHole.normalized * influenceFactor;
                    currentDir = (currentDir + attraction).normalized;
                }
            }

            float actualStepSize = nearBlackHole ? 0.2f : 0.5f;
            currentPos = currentPos + currentDir * actualStepSize;
            distanceTraveled += actualStepSize;
        }

        // Ray cast from final curved position
        Ray finalRay = new Ray(currentPos, currentDir);

        float closestDist = float.MaxValue;
        Triangle hitTri = null;
        Vector3 hitPt = Vector3.zero;

        foreach (Triangle tri in sceneTriangles)
        {
            if (RayTriangleIntersection(finalRay, tri, out float distance, out Vector3 intersection))
            {
                if (distance < closestDist && distance > 0.001f)
                {
                    closestDist = distance;
                    hitTri = tri;
                    hitPt = intersection;
                }
            }
        }

        if (hitTri != null)
        {
            return CalculateLambertianShading(hitPt, hitTri);
        }

        return backgroundColor;
    }

    bool RayTriangleIntersection(Ray ray, Triangle tri, out float distance, out Vector3 intersection)
    {
        // Möller-Trumbore algorithm
        distance = 0f;
        intersection = Vector3.zero;

        Vector3 edge1 = tri.v1 - tri.v0;
        Vector3 edge2 = tri.v2 - tri.v0;

        Vector3 h = Vector3.Cross(ray.direction, edge2);
        float a = Vector3.Dot(edge1, h);

        // Ray is parallel to triangle
        if (a > -0.00001f && a < 0.00001f)
            return false;

        float f = 1f / a;
        Vector3 s = ray.origin - tri.v0;
        float u = f * Vector3.Dot(s, h);

        if (u < 0f || u > 1f)
            return false;

        Vector3 q = Vector3.Cross(s, edge1);
        float v = f * Vector3.Dot(ray.direction, q);

        if (v < 0f || u + v > 1f)
            return false;

        // Calculate intersection distance
        float t = f * Vector3.Dot(edge2, q);

        if (t > 0.00001f)
        {
            distance = t;
            intersection = ray.origin + ray.direction * t;
            return true;
        }

        return false;
    }

    Color CalculateLambertianShading(Vector3 hitPoint, Triangle hitTriangle)
    {
        Color finalColor = Color.black;
        Vector3 normal = hitTriangle.GetNormal();

        foreach (LightData light in lightData)
        {
            Vector3 lightDir;
            float lightDistance;

            if (light.type == LightType.Directional)
            {
                // Directional light - parallel rays
                lightDir = -light.direction.normalized;
                lightDistance = float.MaxValue; // Infinite distance
            }
            else
            {
                // Point/Spot light
                Vector3 toLight = light.position - hitPoint;
                lightDistance = toLight.magnitude;
                lightDir = toLight / lightDistance;
            }

            // Check if point is in shadow (optional - can be slow)
            // bool inShadow = IsInShadow(hitPoint, lightDir, lightDistance);
            // if (inShadow) continue;

            // Lambertian shading: I = I_light * color * max(0, N·L)
            float NdotL = Mathf.Max(0, Vector3.Dot(normal, lightDir));

            Color lightContribution = hitTriangle.color * light.color * light.intensity * NdotL;
            finalColor += lightContribution;
        }

        // Clamp to valid color range
        finalColor.r = Mathf.Clamp01(finalColor.r);
        finalColor.g = Mathf.Clamp01(finalColor.g);
        finalColor.b = Mathf.Clamp01(finalColor.b);
        finalColor.a = 1f;

        return finalColor;
    }

    void SaveTexture()
    {
        byte[] bytes = outputTexture.EncodeToPNG();
        string filename = $"raycast_output_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = System.IO.Path.Combine(Application.dataPath, filename);
        System.IO.File.WriteAllBytes(path, bytes);
        Debug.Log($"Saved render to: {path}");
    }

    void DisplayTexture()
    {
        // You can display this in a UI Image component if you want
        Debug.Log("Texture ready! Assign it to a UI Image or check the saved PNG file.");
    }
}

// Helper class for triangle data
[System.Serializable]
public class Triangle
{
    public Vector3 v0, v1, v2;
    public Vector3 n0, n1, n2; // Vertex normals
    public Color color;

    public Triangle(Vector3 vertex0, Vector3 vertex1, Vector3 vertex2,
                    Vector3 normal0, Vector3 normal1, Vector3 normal2, Color col)
    {
        v0 = vertex0;
        v1 = vertex1;
        v2 = vertex2;
        n0 = normal0;
        n1 = normal1;
        n2 = normal2;
        color = col;
    }

    public Vector3 GetNormal()
    {
        // Calculate face normal
        Vector3 edge1 = v1 - v0;
        Vector3 edge2 = v2 - v0;
        return Vector3.Cross(edge1, edge2).normalized;
    }
}

// Helper class for light data
[System.Serializable]
public class LightData
{
    public Vector3 position;
    public Vector3 direction;
    public Color color;
    public float intensity;
    public LightType type;
}