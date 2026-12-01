using UnityEngine;
using UnityEngine.Rendering;

// A single ground pass keeps the adjoining roofs from casting a darker seam at their hinge.
public sealed class CampusDayShadows : MonoBehaviour
{
    Material material;
    Mesh patch, lanterns;
    Material glass;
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
        AddLanternGlass();
        LateUpdate();
    }

    void AddLanternGlass()
    {
        Shader shader=Resources.Load<Shader>("Shaders/CampusLanternGlass");
        if(!shader)return;
        glass=new Material(shader);
        float[] lamps={-18,-10,-3,6,14};
        var vertices=new Vector3[lamps.Length*16];
        var uv=new Vector2[vertices.Length];
        var indices=new int[lamps.Length*24];
        int n=0,t=0;
        foreach(float x in lamps){
            var foot=new Vector3(x,2.54f,-5.8f);
            for(int side=0;side<4;side++){
                var turn=Quaternion.Euler(0,side*90,0);
                // Only the inset glass emits. The iron corner mullions retain their silhouette.
                var a=foot+turn*new Vector3(-.144f,0,.158f);
                var b=foot+turn*new Vector3(.144f,0,.158f);
                vertices[n]=a;vertices[n+1]=b;vertices[n+2]=b+Vector3.up*.353f;vertices[n+3]=a+Vector3.up*.353f;
                uv[n]=Vector2.zero;uv[n+1]=Vector2.right;uv[n+2]=Vector2.one;uv[n+3]=Vector2.up;
                indices[t++]=n;indices[t++]=n+1;indices[t++]=n+2;
                indices[t++]=n;indices[t++]=n+2;indices[t++]=n+3;n+=4;
            }
        }
        lanterns=new Mesh{name="Стёкла фонарей"};
        lanterns.vertices=vertices;lanterns.uv=uv;lanterns.triangles=indices;
        lanterns.UploadMeshData(true);
        var obj=new GameObject(lanterns.name){layer=gameObject.layer};
        obj.transform.SetParent(transform,false);
        obj.AddComponent<MeshFilter>().sharedMesh=lanterns;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.sharedMaterial=glass;
    }

    void LateUpdate()
    {
        if (!material) return;
        Vector2 direction = CampusClock.GroundShadow;
        material.SetVector(Cast, new Vector4(direction.x, direction.y, CampusClock.Sunlight, 0f));
    }

    void OnDestroy()
    {
        if (lanterns) Destroy(lanterns);
        if (glass) Destroy(glass);
        if (patch) Destroy(patch);
        if (material) Destroy(material);
    }
}
