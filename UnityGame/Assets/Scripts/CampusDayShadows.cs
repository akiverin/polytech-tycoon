using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A single ground pass keeps the adjoining roofs from casting a darker seam at their hinge.
public sealed class CampusDayShadows : MonoBehaviour
{
    Material material;
    Mesh patch, lanterns, windows;
    Material glass, spill;
    static readonly int Cast = Shader.PropertyToID("_Cast");

    void Start()
    {
        Shader shader = Resources.Load<Shader>("Shaders/CampusGroundLight");
        if (!shader) return;
        material = new Material(shader);
        material.SetFloat("_MainRoof",CampusArchitecture.MainRoof);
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
        AddWindowSpill();
        LateUpdate();
    }

    void AddWindowSpill()
    {
        var shader=Resources.Load<Shader>("Shaders/CampusWindowSpill");
        if(!shader)return;
        spill=new Material(shader);
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var windowsAndFloor=new List<Vector3>();
        var faces=new List<int>();
        void Fan(Vector3 origin,Vector3 tip,Vector3 across,float mouth,float end,float kind,Vector3 window){
            int first=vertices.Count;
            vertices.Add(origin-across*mouth);vertices.Add(origin+across*mouth);
            vertices.Add(tip-across*end);vertices.Add(tip+across*end);
            uv.Add(new Vector2(-1,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(-1,1));uv.Add(new Vector2(1,1));
            for(int i=0;i<4;i++)windowsAndFloor.Add(new Vector3(window.x,window.y,kind));
            faces.Add(first);faces.Add(first+2);faces.Add(first+1);
            faces.Add(first+1);faces.Add(first+2);faces.Add(first+3);
        }

        // Positions follow the original folded façade and its painted room grid.
        foreach(int room in new[]{1,3,6,11,12,15}){
            float x=(room+.50f)/.71f-12.65f;
            float slope=x<-.65f?4.65f/11.85f:-.80f/11.95f;
            float z=2.65f+(x+.65f)*slope;
            Vector3 outward=new Vector3(slope,0,-1).normalized;
            Vector3 across=new Vector3(1,0,slope).normalized;
            var sill=new Vector3(x,.89f+CampusArchitecture.MainElevation,z)+outward*.05f;
            var path=new Vector3(x,.139f,z);
            // A broad trapezoid on the ground and a thinner shaft above it.
            float length=3.55f+room%4*.53f;
            Fan(path+outward*.32f,path+outward*length,across,.30f,1.12f,0,sill);
            Fan(sill,path+outward*(length-.3f),across,.29f,.92f,1,sill);
            if(room==3 || room==11 || room==15){
                var high=sill+Vector3.up*1.14f+across*.16f;
                Fan(high,path+outward*(length+1.5f)+across*.16f,across,.23f,.84f,1,high);
            }
        }
        // The vestibule lights run down the stairs and meet on the approach.
        var foyer=new Vector3(-.70f,.69f,.95f);
        Fan(new Vector3(-.70f,.61f,.72f),new Vector3(-.70f,.14f,-2.7f),Vector3.right,1.14f,1.68f,2,foyer);
        Fan(new Vector3(-.70f,.14f,-.5f),new Vector3(-.70f,.14f,-4.25f),Vector3.right,1.10f,1.84f,2,foyer);
        // The lower workshop wing has its own windows on the park side.
        foreach(float x in new[]{-9.05f,-5.25f,-.75f,4.75f,7.55f}){
            var sill=new Vector3(x,.66f,22.17f);
            Fan(new Vector3(x,.137f,22.19f),new Vector3(x+.17f,.137f,25.9f),Vector3.right,.26f,.89f,0,sill);
            Fan(sill,new Vector3(x+.17f,.137f,25.55f),Vector3.right,.245f,.76f,1,sill);
        }
        windows=new Mesh{name="Свет из окон на площади"};
        windows.SetVertices(vertices);windows.SetUVs(0,uv);windows.SetUVs(1,windowsAndFloor);windows.SetTriangles(faces,0);
        windows.UploadMeshData(true);
        var obj=new GameObject(windows.name){layer=gameObject.layer};
        obj.transform.SetParent(transform,false);
        obj.AddComponent<MeshFilter>().sharedMesh=windows;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.sharedMaterial=spill;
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
        material.SetVector(Cast, new Vector4(direction.x, direction.y, CampusClock.ShadowStrength, CampusClock.Sunlight));
    }

    void OnDestroy()
    {
        if (lanterns) Destroy(lanterns);
        if (glass) Destroy(glass);
        if (windows) Destroy(windows);
        if (spill) Destroy(spill);
        if (patch) Destroy(patch);
        if (material) Destroy(material);
    }
}
