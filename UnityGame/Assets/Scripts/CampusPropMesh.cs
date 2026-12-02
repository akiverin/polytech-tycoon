using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusPropMesh
{
    readonly List<Vector3> pos=new();readonly List<int> tris=new();readonly List<Color32> colors=new();
    Matrix4x4 placement=Matrix4x4.identity;
    internal void Place(Vector3 origin,Quaternion rotation)=>placement=Matrix4x4.TRS(origin,rotation,Vector3.one);
    internal void Place(Matrix4x4 transform)=>placement=transform;
    public void Face(Color color,params Vector3[] points){
        int first=pos.Count;foreach(var p in points){pos.Add(placement.MultiplyPoint3x4(p));colors.Add(color);}
        for(int i=1;i<points.Length-1;i++){tris.Add(first);tris.Add(first+i);tris.Add(first+i+1);}
    }
    public void Box(float x,float y,float z,float w,float h,float d,string tint,byte? circuit=null){
        ColorUtility.TryParseHtmlString("#"+tint,out var c);float a=w/2,b=h/2,e=d/2;
        Vector3 P(int sx,int sy,int sz)=>new Vector3(x+a*sx,y+b*sy,z+e*sz);
        Color Shade(float multiplier){
            Color shaded=c*multiplier;
            if(circuit.HasValue)shaded.a=circuit.Value/255f;
            return shaded;
        }
        Face(Shade(1),P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1));
        Face(Shade(.82f),P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1));
        Face(Shade(.93f),P(-1,-1,1),P(-1,1,1),P(1,1,1),P(1,-1,1));
        Face(Shade(.66f),P(-1,-1,-1),P(-1,1,-1),P(-1,1,1),P(-1,-1,1));
        Face(Shade(.74f),P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1));
    }
    public Transform Build(Transform parent,string name,Material material,Vector3 position){
        var obj=new GameObject(name);obj.layer=8;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
        var mesh=new Mesh{name=name};mesh.SetVertices(pos);mesh.SetTriangles(tris,0);mesh.SetColors(colors);mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj.transform;
    }
}
