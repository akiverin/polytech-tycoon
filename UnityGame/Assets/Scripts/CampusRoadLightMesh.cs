using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Batch decorative lights without Unity Light components or a second camera/depth pass.
internal sealed class CampusRoadLightMesh
{
    internal enum Kind { Beam, Lens, Tail, Halo, Pool, Suspended, Haze }
    static Material material;
    readonly List<Vector3> corners=new(), coordinates=new();
    readonly List<Vector2> receivers=new();
    readonly List<Color32> colors=new();
    readonly List<int> triangles=new();

    internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint,Kind kind,
        float receiver=0,float bottom=0)
    {
        int start=corners.Count;
        corners.Add(a);corners.Add(b);corners.Add(c);corners.Add(d);
        coordinates.Add(new(-1,bottom,(int)kind));coordinates.Add(new(1,bottom,(int)kind));
        coordinates.Add(new(-1,1,(int)kind));coordinates.Add(new(1,1,(int)kind));
        for(int i=0;i<4;i++){colors.Add(tint);receivers.Add(new(receiver,0));}
        triangles.Add(start);triangles.Add(start+2);triangles.Add(start+1);
        triangles.Add(start+1);triangles.Add(start+2);triangles.Add(start+3);
    }

    internal void Lens(float x,float y,float z,float width,float height,Color32 tint,Kind kind=Kind.Lens)
        =>Quad(new(x-width,y-height,z),new(x+width,y-height,z),new(x-width,y+height,z),new(x+width,y+height,z),
            tint,kind,0,-1);

    internal void PathPool(Vector3 center,Vector3 across,Vector3 along,Color32 tint)
        =>Quad(center-across-along,center+across-along,center-across+along,center+across+along,tint,Kind.Pool,0,-1);

    internal void Haze(Vector3 emitter,Vector3 landing,Vector3 axis,float mouth,float spread,Color32 tint)
        =>Quad(emitter-axis*mouth,emitter+axis*mouth,landing-axis*spread,landing+axis*spread,tint,Kind.Haze);

    internal void RoadPatch(float x,float near,float tip,float far,float mouth,float width,float worldOffset,Color32 tint,Kind kind)
    {
        for(int receiver=1;receiver<=2;receiver++){
            // Keep the reflection flush with the road and lift it only over the painted crossing.
            float y=(receiver==1?CampusStreet.RailTop:CampusStreet.CrossingTop)+.004f-worldOffset;
            Quad(new(x-mouth,y,near),new(x+mouth,y,near),new(tip-width,y,far),new(tip+width,y,far),
                tint,kind,receiver,kind==Kind.Pool?-1:0);
        }
    }

    internal Transform Build(Transform parent,string name)
    {
        if(!material){
            material=new Material(Resources.Load<Shader>("Shaders/CampusVehicleLight"));
            var axis=new Vector2(CampusTraffic.Slope,1).normalized;
            var datum=CampusTraffic.Road(0,0,0);
            material.SetVector("_RoadAxis",new Vector4(axis.x,axis.y,datum.x,
                CampusTraffic.Crosswalk/axis.y));
        }
        var mesh=new Mesh{name=name};
        mesh.SetVertices(corners);mesh.SetColors(colors);
        mesh.SetUVs(0,coordinates);mesh.SetUVs(1,receivers);mesh.SetTriangles(triangles,0);
        mesh.UploadMeshData(true);
        var lamp=new GameObject(name){layer=parent.gameObject.layer};
        lamp.transform.SetParent(parent,false);
        lamp.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=lamp.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;
        return lamp.transform;
    }
}
