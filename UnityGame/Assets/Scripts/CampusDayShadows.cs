using UnityEngine;
using UnityEngine.Rendering;

// A single ground pass keeps the adjoining roofs from casting a darker seam at their hinge.
public sealed class CampusDayShadows : MonoBehaviour
{
    Material material;
    Mesh patch;
    static readonly int Cast = Shader.PropertyToID("_Cast");

    void Start()
    {
        Shader shader = Resources.Load<Shader>("Shaders/CampusGroundLight");
        if (!shader) return;
        material = new Material(shader);
        patch = new Mesh { name = "Освещение площади" };
        const float y = .09f;
        patch.vertices = new[] {
            new Vector3(-26, y, -9), new Vector3(24, y, -9),
            new Vector3(24, y, 25), new Vector3(-26, y, 25)
        };
        patch.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        patch.UploadMeshData(true);

        var ground = new GameObject(patch.name) { layer = gameObject.layer };
        ground.transform.SetParent(transform, false);
        ground.AddComponent<MeshFilter>().sharedMesh = patch;
        var renderer = ground.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = material;
        LateUpdate();
    }

    void LateUpdate()
    {
        if (!material) return;
        Vector2 direction = CampusClock.GroundShadow;
        material.SetVector(Cast, new Vector4(direction.x, direction.y, CampusClock.Sunlight, 0f));
    }

    void OnDestroy()
    {
        if (patch) Destroy(patch);
        if (material) Destroy(material);
    }
}
