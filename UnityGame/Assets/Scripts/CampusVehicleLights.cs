using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class CampusVehicleLights
{
    static Material material;
    static readonly Color32 Warm=new(255,232,174,255), Tail=new(255,80,54,220);
    readonly List<Vector3> corners=new();
    readonly List<Vector2> coordinates=new(), parts=new();
    readonly List<Color32> colors=new();
    readonly List<int> triangles=new();

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint,bool lens)
    {
        int start=corners.Count;
        corners.Add(a);corners.Add(b);corners.Add(c);corners.Add(d);
        float bottom=lens?-1:0;
        coordinates.Add(new(-1,bottom));coordinates.Add(new(1,bottom));
        coordinates.Add(new(1,1));coordinates.Add(new(-1,1));
        for(int i=0;i<4;i++){colors.Add(tint);parts.Add(new Vector2(lens?1:0,0));}
        triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
        triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
    }

    void Lens(float x,float y,float z,float width,float height,Color32 tint)
    {
        Quad(new(x-width,y-height,z),new(x+width,y-height,z),new(x+width,y+height,z),new(x-width,y+height,z),tint,true);
    }

    void Spill(float x,float z,float length,float width,Color32 tint)
    {
        const float h=.092f;
        Quad(new(x-.15f,h,z),new(x+.15f,h,z),new(x+width,h,z+length),new(x-width,h,z+length),tint,false);
    }

    internal static void Street(Transform vehicle,bool tram)
    {
        var rig=new CampusVehicleLights();
        rig.AddPairs(.49f,.65f,tram?2.95f:2.075f,tram?5.7f:5.1f,.097f,.056f);
        rig.Lens(0,1.22f,tram?2.979f:2.103f,.235f,.036f,new Color32(255,188,109,245));
        if(tram)rig.Lens(0,1.38f,-2.962f,.25f,.047f,new Color32(255,197,105,207));
        rig.Build(vehicle);
    }

    internal static void Car(Transform vehicle,float halfWidth,float halfLength,float height,float reach)
    {
        var rig=new CampusVehicleLights();
        rig.AddPairs(halfWidth,height,halfLength,reach,.076f,.039f);
        rig.Build(vehicle);
    }

    internal static void Boat(Transform vehicle)
    {
        var rig=new CampusVehicleLights();
        rig.Lens(-.29f,.42f,.76f,.043f,.045f,new Color32(255,99,69,235));
        rig.Lens(.29f,.42f,.76f,.043f,.045f,new Color32(119,255,158,235));
        rig.Lens(0,.67f,-1.23f,.034f,.038f,Warm);
        rig.Build(vehicle);
    }

    void AddPairs(float side,float y,float length,float reach,float width,float height)
    {
        foreach(float x in new[]{-side,side}){
            Lens(x,y,length+.042f,width,height,Warm);
            Lens(x,y-.03f,-length-.04f,width,height,Tail);
            Spill(x*1.26f,length+.04f,reach,reach*.24f,Warm);
            Spill(x,-length-.05f,-reach*.25f,reach*.09f,new Color32(255,94,66,100));
        }
    }

    void Build(Transform parent)
    {
        if(!material)material=new Material(Resources.Load<Shader>("Shaders/CampusVehicleLight"));
        var mesh=new Mesh{name="Пиксельные фары, габариты и отблеск"};
        mesh.SetVertices(corners);mesh.SetColors(colors);
        mesh.SetUVs(0,coordinates);mesh.SetUVs(1,parts);mesh.SetTriangles(triangles,0);mesh.UploadMeshData(true);
        var lamp=new GameObject(mesh.name){layer=parent.gameObject.layer};
        lamp.transform.SetParent(parent,false);
        lamp.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=lamp.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
}
