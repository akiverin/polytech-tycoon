using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Each channel is one seamless, point-sampled tile. Keep all finishes in one draw.
internal enum CampusFinish { Plain, Enamel, Timber, Mineral, Cloth }

internal sealed class CampusPropMesh
{
    internal static readonly int PrintProperty=Shader.PropertyToID("_CampusSurfacePrint");
    static Texture2D print;
    internal static Texture2D SurfacePrint=>print ? print : print=Resources.Load<Texture2D>("Plans/surface-finishes");

    readonly List<Vector3> pos=new();
    readonly List<int> tris=new();
    readonly List<Color32> colors=new();
    readonly List<Vector3> printUv;
    static readonly Dictionary<string,Color> palette=new();
    readonly CampusFinish stock;
    Matrix4x4 placement=Matrix4x4.identity;

    internal CampusPropMesh(CampusFinish stock=CampusFinish.Enamel)
    {
        this.stock=stock;
        if(stock!=CampusFinish.Plain)printUv=new List<Vector3>();
    }
    internal int VertexCount=>pos.Count;
    internal int IndexCount=>tris.Count;
    internal void AppendTo(Vector3[] vertices,Color32[] tints,int[] indices,int firstVertex,int firstIndex)
    {
        pos.CopyTo(vertices,firstVertex);
        colors.CopyTo(tints,firstVertex);
        for(int i=0;i<tris.Count;i++)indices[firstIndex+i]=firstVertex+tris[i];
    }
    internal void Place(Vector3 origin,Quaternion rotation)=>placement=Matrix4x4.TRS(origin,rotation,Vector3.one);
    internal void Place(Matrix4x4 transform)=>placement=transform;

    internal static Color Ink(string tint)
    {
        if(palette.TryGetValue(tint,out var color))return color;
        ColorUtility.TryParseHtmlString("#"+tint,out color);
        palette[tint]=color;
        return color;
    }

    int FaceAxis(Vector3 a,Vector3 b,Vector3 d)
    {
        if(printUv==null)return 0;
        Vector3 n=Vector3.Cross(b-a,d-a);
        float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
        return y>=x && y>=z ? 1 : x>z ? 0 : 2;
    }

    void Vertex(Vector3 p,int axis,Color32 ink,CampusFinish finish)
    {
        pos.Add(placement.MultiplyPoint3x4(p));
        colors.Add(ink);
        // Keep the weave attached to the part as the vehicle or barrier turns.
        printUv?.Add(new Vector3(axis==0?p.z:p.x,axis==1?p.z:p.y,(float)finish));
    }

    public void Face(Color color,params Vector3[] points)
    {
        int first=pos.Count,axis=FaceAxis(points[0],points[1],points[points.Length-1]);
        Color32 ink=color;
        foreach(var p in points)Vertex(p,axis,ink,stock);
        for(int i=1;i<points.Length-1;i++){tris.Add(first);tris.Add(first+i);tris.Add(first+i+1);}
    }

    public void Face(Color color,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        =>Quad(color,a,b,c,d,FaceAxis(a,b,d),stock);

    void Quad(Color color,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int axis,CampusFinish finish)
    {
        int first=pos.Count;
        Color32 ink=color;
        Vertex(a,axis,ink,finish);Vertex(b,axis,ink,finish);
        Vertex(c,axis,ink,finish);Vertex(d,axis,ink,finish);
        tris.Add(first);tris.Add(first+1);tris.Add(first+2);
        tris.Add(first);tris.Add(first+2);tris.Add(first+3);
    }

    public void Box(float x,float y,float z,float w,float h,float d,string tint,byte? circuit=null,CampusFinish? finish=null)
    {
        Color c=Ink(tint);
        var surface=finish??stock;
        float a=w/2,b=h/2,e=d/2;
        Vector3 P(int sx,int sy,int sz)=>new Vector3(x+a*sx,y+b*sy,z+e*sz);
        Color Shade(float multiplier){
            Color shaded=c*multiplier;
            if(circuit.HasValue)shaded.a=circuit.Value/255f;
            return shaded;
        }
        Quad(Shade(1),P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),1,surface);
        Quad(Shade(.82f),P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),2,surface);
        Quad(Shade(.93f),P(-1,-1,1),P(-1,1,1),P(1,1,1),P(1,-1,1),2,surface);
        Quad(Shade(.66f),P(-1,-1,-1),P(-1,1,-1),P(-1,1,1),P(-1,-1,1),0,surface);
        Quad(Shade(.74f),P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),0,surface);
    }

    public Transform Build(Transform parent,string name,Material material,Vector3 position)
    {
        var obj=new GameObject(name);obj.layer=8;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
        var mesh=new Mesh{name=name};
        if(pos.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(pos);mesh.SetTriangles(tris,0);mesh.SetColors(colors);
        if(printUv!=null && material.HasProperty(PrintProperty) && material.GetFloat("_CampusFacade")==0 &&
           material.GetFloat("_Write")>0 && !material.mainTexture){
            mesh.SetUVs(0,printUv);
            material.SetTexture(PrintProperty,SurfacePrint);
        }
        mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;return obj.transform;
    }
}
