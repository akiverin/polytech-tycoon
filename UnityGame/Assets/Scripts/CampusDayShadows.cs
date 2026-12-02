using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A single ground pass keeps the adjoining roofs from casting a darker seam at their hinge.
public sealed class CampusDayShadows : MonoBehaviour
{
    Material material;
    Mesh patch, beams;
    Material spill;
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
        AddLightBeams();
        LateUpdate();
    }

    void AddLightBeams()
    {
        var shader=Resources.Load<Shader>("Shaders/CampusWindowSpill");
        if(!shader)return;
        spill=new Material(shader);
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var windowsAndFloor=new List<Vector3>();
        var faces=new List<int>();
        void Fan(Vector3 origin,Vector3 tip,Vector3 across,float mouth,float end,float kind,float circuit,float band=0){
            int first=vertices.Count;
            vertices.Add(origin-across*mouth);vertices.Add(origin+across*mouth);
            vertices.Add(tip-across*end);vertices.Add(tip+across*end);
            uv.Add(new Vector2(-1,0));uv.Add(new Vector2(1,0));uv.Add(new Vector2(-1,1));uv.Add(new Vector2(1,1));
            for(int i=0;i<4;i++)windowsAndFloor.Add(new Vector3(circuit,band,kind));
            faces.Add(first);faces.Add(first+2);faces.Add(first+1);
            faces.Add(first+1);faces.Add(first+2);faces.Add(first+3);
        }

        // The ribbon shaders and these beams use the same circuit atlas, including its bottom two bands.
        foreach(float x in new[]{-10.23f,-7.21f,-4.43f,3.55f,5.87f,8.35f,10.43f}){
            float slope=x<-.65f?4.65f/11.85f:-.80f/11.95f;
            float z=2.65f+(x+.65f)*slope;
            Vector3 outward=new Vector3(slope,0,-1).normalized;
            Vector3 across=new Vector3(1,0,slope).normalized;
            var sill=new Vector3(x,.73f+CampusArchitecture.MainElevation,z)+outward*.072f;
            var path=new Vector3(x,.139f,z);
            float length=3.12f+Mathf.Repeat(x*.77f,1.35f);
            Fan(path+outward*.29f,path+outward*length,across,.30f,.98f,0,x,7);
            Fan(sill,path+outward*(length-.3f),across,.25f,.76f,1,x,7);
            var high=sill+Vector3.up*1.12f;
            if(x< -7 || x>8)
                Fan(high,path+outward*(length+1.5f),across,.25f,.69f,1,x,6);
        }

        // The entrance retains a low courtesy light after the final classroom circuits are off.
        Fan(new Vector3(-.70f,.61f,.72f),new Vector3(-.70f,.14f,-2.7f),Vector3.right,1.14f,1.68f,2,0);
        Fan(new Vector3(-.70f,.14f,-.5f),new Vector3(-.70f,.14f,-4.25f),Vector3.right,1.10f,1.84f,2,0);
        foreach(int bay in new[]{1,4,7,10,14}){
            float x=CampusArchitecture.ParkBrickWindowX(bay);
            float circuit=CampusArchitecture.BrickCircuit(CampusArchitecture.ParkBrickFace,bay,CampusArchitecture.ParkBrickBays,0)/255f;
            var sill=new Vector3(x,.59f,22.17f);
            Fan(new Vector3(x,.137f,22.19f),new Vector3(x+.17f,.137f,25.9f),Vector3.right,.26f,.89f,4,circuit);
            Fan(sill,new Vector3(x+.17f,.137f,25.55f),Vector3.right,.245f,.76f,5,circuit);
        }
        foreach(var anchor in CampusLakeside.LampPositions){
            var head=anchor+new Vector3(0,2.622f,.28f);
            var pavement=new Vector3(anchor.x,.148f,anchor.z+.61f);
            Fan(head,pavement,Vector3.right,.14f,1.02f,3,0);
            Fan(head,pavement,Vector3.forward,.11f,.86f,3,0);
        }
        beams=new Mesh{name="Пиксельный свет набережной и фасадов"};
        beams.SetVertices(vertices);beams.SetUVs(0,uv);beams.SetUVs(1,windowsAndFloor);beams.SetTriangles(faces,0);
        beams.UploadMeshData(true);
        var obj=new GameObject(beams.name){layer=gameObject.layer};
        obj.transform.SetParent(transform,false);
        obj.AddComponent<MeshFilter>().sharedMesh=beams;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.sharedMaterial=spill;
    }

    void LateUpdate()
    {
        if (!material) return;
        Vector2 direction = CampusClock.GroundShadow;
        material.SetVector(Cast, new Vector4(direction.x, direction.y, CampusClock.ShadowStrength, CampusClock.Sunlight));
    }

    void OnDestroy()
    {
        if (beams) Destroy(beams);
        if (spill) Destroy(spill);
        if (patch) Destroy(patch);
        if (material) Destroy(material);
    }
}
