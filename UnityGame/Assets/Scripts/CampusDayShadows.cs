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
        var sprite=Resources.Load<Texture2D>("CampusModel/promenade-lantern");
        if(!sprite)return;
        glass=new Material(shader){mainTexture=sprite};
        float[] lamps={-18,-10,-3,6,14};
        var vertices=new Vector3[lamps.Length*4];
        var offsets=new Vector2[vertices.Length];
        var uv=new Vector2[vertices.Length];
        var indices=new int[lamps.Length*6];
        const float height=3.45f;
        float texel=height/sprite.height;
        for(int i=0;i<lamps.Length;i++){
            int first=i*4;
            for(int corner=0;corner<4;corner++){
                bool right=(corner&1)!=0,top=corner>=2;
                vertices[first+corner]=new Vector3(lamps[i],-.014f,-5.8f);
                offsets[first+corner]=new Vector2(((right?sprite.width:0)-15.5f)*texel,top?height:0);
                uv[first+corner]=new Vector2(right?1:0,top?1:0);
            }
            int start=i*6;
            indices[start]=first;indices[start+1]=first+2;indices[start+2]=first+1;
            indices[start+3]=first+1;indices[start+4]=first+2;indices[start+5]=first+3;
        }
        lanterns=new Mesh{name="Чугунные фонари набережной"};
        lanterns.vertices=vertices;lanterns.uv=uv;lanterns.uv2=offsets;lanterns.triangles=indices;
        lanterns.bounds=new Bounds(new Vector3(-2,1.8f,-5.8f),new Vector3(35,4,3));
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
