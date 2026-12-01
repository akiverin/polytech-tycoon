using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Opaque faces, repeating point-sampled grain and an explicit four-tone lighting ramp.
// One mesh per floor keeps the complete T-shaped plan inexpensive on WebGL.
internal sealed class CampusFloorMesh
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    static readonly Dictionary<string,Color> Palette = new Dictionary<string,Color>();
    FloorFootprint section;
    readonly float[] tone = {1f,.77f,.87f,.82f,.90f};

    public static Material CreateMaterial()
    {
        var mat = new Material(Resources.Load<Shader>("Plans/CampusFloorInk"));
        var grain = new Texture2D(32,32,TextureFormat.RGB24,false) { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat };
        var pixels = new Color32[32*32];
        var random = new System.Random(84352);
        for (int i=0;i<pixels.Length;i++)
        {
            byte v=(byte)(random.Next(8)==0 ? random.Next(223,243) : random.Next(248,256));
            pixels[i]=new Color32(v,v,v,255);
        }
        grain.SetPixels32(pixels); grain.Apply(false,true); mat.mainTexture=grain;
        return mat;
    }

    static Color Ink(string value)
    {
        if (!Palette.TryGetValue(value,out var color))
        {
            ColorUtility.TryParseHtmlString("#"+value,out color);
            Palette.Add(value,color);
        }
        return color;
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float w,float h)
    {
        int n=vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uv.Add(Vector2.zero); uv.Add(new Vector2(w,0)); uv.Add(new Vector2(w,h)); uv.Add(new Vector2(0,h));
        for (int i=0;i<4;i++) colors.Add(color);
        indices.Add(n); indices.Add(n+2); indices.Add(n+1); indices.Add(n); indices.Add(n+3); indices.Add(n+2);
    }

    void Box(float x,float y,float z,float w,float h,float d,string tint)
    {
        if (w<=0 || d<=0 || h<=0) return;
        Color col=Ink(tint);
        var p=section.Local(x,y-h*.5f,z);
        var right=section.Rotation*Vector3.right*(w*.5f);
        var fwd=section.Rotation*Vector3.forward*(d*.5f);
        var up=Vector3.up*h;
        var a=p-right-fwd; var b=p+right-fwd; var c=p+right+fwd; var e=p-right+fwd;
        Quad(a+up,b+up,c+up,e+up,col*tone[0],w,d);
        Quad(a,b,b+up,a+up,col*tone[1],w,h);
        Quad(c,e,e+up,c+up,col*tone[2],w,h);
        Quad(e,a,a+up,e+up,col*tone[3],d,h);
        Quad(b,c,c+up,b+up,col*tone[4],d,h);
    }

    void Chair(float x,float z,bool flip=false)
    {
        Box(x,.32f,z,.30f,.09f,.30f,"657D75");
        Box(x,.20f,z,.11f,.22f,.13f,"555B56");
        Box(x,.48f,z+(flip?.13f:-.13f),.31f,.29f,.055f,"729188");
    }

    void Table(float x,float z,float w,float d)
    {
        Box(x,.63f,z,w,.09f,d,"D8AE78");
        for (int side=-1;side<=1;side+=2)
            Box(x+side*(w*.5f-.09f),.38f,z,.075f,.46f,d*.68f,"5A6560");
    }

    void Books(float x,float z,float w)
    {
        Box(x,.72f,z,w,1.08f,.31f,"987352");
        string[] cloth={"BC7862","698D90","BFA56C","70864F","835F59"};
        for (int row=0;row<3;row++)
        {
            float y=.30f+row*.36f;
            Box(x,y,z-.09f,w+.045f,.055f,.44f,"DBB98B");
            int count=Mathf.Max(1,Mathf.FloorToInt(w/.16f));
            for (int i=0;i<count;i++)
                Box(x-w*.5f+.09f+i*.155f,y+.13f,z-.19f,.113f,.19f+.028f*((i+row)%3),.15f,cloth[(i+2*row)%cloth.Length]);
        }
    }

    public static Vector3 Seat(CampusRoom r,int n)
    {
        float col=(n%4-1.5f)*Mathf.Min(.68f,r.width*.21f);
        float dz=(n/4==0 ? -.66f : .45f)*Mathf.Min(1,r.depth/3);
        return new Vector3(col,0,dz);
    }

    void Classroom(CampusRoom r,RoomProgress rec,int floor)
    {
        float back=r.depth*.5f;
        Box(0,1.03f,back-.08f,Mathf.Min(2.15f,r.width*.65f),.52f,.055f,rec.interior>=2?"DFDDCB":"405F5B");
        Box(0,.76f,back-.12f,Mathf.Min(2.20f,r.width*.67f),.035f,.09f,"B89864");
        if (rec.interior<2)
        {
            Box(-.24f,1.15f,back-.12f,.29f,.025f,.02f,"E9DBB4");
            Box(.12f,1.04f,back-.12f,.17f,.022f,.02f,"E9DBB4");
        }
        for (int i=0;i<rec.Seats;i+=2)
        {
            var a=Seat(r,i); var b=Seat(r,i+1);
            float dz=a.z+.34f*Mathf.Min(1,r.depth/3);
            Table((a.x+b.x)*.5f,dz,Mathf.Min(1.19f,r.width*.40f),Mathf.Min(.42f,r.depth*.14f));
            Chair(a.x,a.z); Chair(b.x,b.z);
            Box(a.x,.69f,dz,.22f,.025f,.16f,"F5E9D1");
            Box(b.x,.69f,dz,.18f,.025f,.13f,"8B9F96");
        }
        if (rec.interior>0)
        {
            float x=-r.width*.40f,z=back-.37f;
            Box(x,.33f,z,.22f,.28f,.22f,"B97B53");
            Box(x,.62f,z,.19f,.36f,.20f,"71885A"); Box(x+.09f,.65f,z,.17f,.22f,.15f,"829963");
        }
        if (floor>=6)
        {
            float x=r.width*.34f,z=back-.42f;
            Box(x,.40f,z,.52f,.55f,.39f,"7D9290");
            Box(x,.84f,z,.45f,.34f,.10f,"536F74");
            Box(x,.84f,z-.06f,.34f,.22f,.03f,"9AB6AE");
        }
    }

    void Fixtures(CampusRoom r,RoomProgress rec,int level)
    {
        float w=r.width,d=r.depth;
        if (r.kind=="lift")
        {
            Box(0,.86f,0,w*.85f,1.38f,.43f,"607C7A");
            for (int i=-1;i<=1;i+=2) Box(i*w*.18f,.83f,-.245f,w*.34f,1.18f,.05f,"BBC9BD");
            Box(w*.37f,1.05f,-.25f,.12f,.18f,.04f,"E4B961");
            return;
        }
        if (rec==null)
        {
            if (r.kind!="blank")
            {
                Box(-w*.27f,.40f,d*.13f,w*.19f,.39f,d*.19f,"B59B77");
                Box(-w*.27f,.608f,d*.13f,.11f,.025f,d*.19f,"EBCCA0");
            }
            return;
        }
        switch(r.kind)
        {
            case "class": Classroom(r,rec,level); break;
            case "library":
                for (int i=-1;i<=1;i++) for (int j=0;j<2;j++) Books(i*w*.31f,.15f+j*d*.32f,w*.20f);
                for (int i=-1;i<=1;i++) { float x=i*w*.31f,z=-d*.30f;Table(x,z,1.9f,.62f);Chair(x-.4f,z-.52f);Chair(x+.4f,z-.52f); }
                break;
            case "canteen":
                Box(-w*.35f,.54f,0,.61f,.83f,d*.69f,"69968A");
                for (int i=-1;i<=1;i++) { float z=i*d*.25f; Table(.35f,z,1.40f,.62f);Chair(.06f,z-.51f);Chair(.63f,z+.50f,true);Box(-w*.35f,.99f,z,.43f,.07f,.49f,"E6C58B"); }
                break;
            case "cloak":
                for (int i=0;i<6;i++) { float x=(i-2.5f)*w*.14f;Box(x,.83f,d*.24f,.20f,.75f,.15f,i%2==0?"946C56":"637B85"); }
                Box(0,1.26f,d*.24f,w*.88f,.075f,.09f,"526A67");
                break;
            case "wc":
                for (int i=-1;i<=1;i+=2) { Box(i*w*.23f,.40f,d*.23f,w*.27f,.32f,.54f,"F0E9D9");Box(i*w*.23f,.66f,d*.31f,w*.24f,.37f,.18f,"D3DACD"); }
                Box(0,.67f,0,.075f,1f,d*.71f,"A2B0A3");break;
        }
    }

    public Mesh Build(FloorPlan plan,AcademicState state,CampusRoom selected)
    {
        foreach (var s in plan.slabs)
        {
            section=s;
            Box(0,-.25f,0,s.width,.44f,s.depth,"A77560");
            Box(0,-.015f,0,s.width-.04f,.09f,s.depth-.04f,"DBC8A3");
        }
        foreach (var r in plan.rooms)
        {
            section=r;var rec=state.Get(r.Key);
            float w=r.width,d=r.depth;
            Box(0,.082f,0,w,.091f,d,r==selected?"D99942":"BA9B77");
            Box(0,.139f,0,w-.12f,.03f,d-.12f,rec==null?"C8C0A7":rec.interior>0?"DAB88F":"CDAA81");
            Box(0,.84f,d*.5f,w,1.36f,.09f,rec==null?"D6CCB5":"E6D6AF");
            Box(-w*.5f,.47f,0,.085f,.63f,d,"D9C6A7");
            Box(w*.5f,.47f,0,.085f,.63f,d,"DBCCB3");
            if (r.kind=="class")
            {
                float pane=Mathf.Min(.61f,w*.20f),dx=w*.26f;
                for (int side=-1;side<=1;side+=2)
                {
                    Box(side*dx,1.12f,d*.5f-.061f,pane,.44f,.04f,"89A4A3");
                    Box(side*dx,1.12f,d*.5f-.089f,.035f,.44f,.02f,"E8DCC2");
                }
            }
            Fixtures(r,rec,plan.level);
        }
        var mesh=new Mesh {name="План "+plan.building+" / "+plan.level};
        if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
        return mesh;
    }
}
