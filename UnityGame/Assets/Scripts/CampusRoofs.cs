using System.Collections.Generic;
using UnityEngine;

// The modern roof carries heat exchangers. The older brick wing has glazed monitors
// and folded-metal exhaust cowls. Small grille and impeller details are painted once.
internal static class CampusRoofs
{
    static readonly Vector2 WestUnit=new(-9.259f,1.689f), EastUnit=new(3.480f,4.629f);
    const string Steel="52676A", Seam="859793", Brass="BB966C";

    internal static int[] RemoveExportedUnits(int surface,Vector3[] points,int[] triangles)
    {
        if(surface!=7)return triangles;
        bool OnOldUnit(Vector3 p)
        {
            if(p.y<9.60f || p.y>10.146f)return false;
            Vector2 xz=new(p.x,p.z);
            return (xz-WestUnit).sqrMagnitude<.91f*.91f || (xz-EastUnit).sqrMagnitude<.91f*.91f;
        }
        var keep=new List<int>(triangles.Length);
        for(int i=0;i<triangles.Length;i+=3){
            var a=points[triangles[i]];var b=points[triangles[i+1]];var c=points[triangles[i+2]];
            // Horizontal seams are drawn in the roofing felt; discard their old raised strips.
            if(Mathf.Abs(a.y-9.69f)<.001f && Mathf.Abs(b.y-9.69f)<.001f && Mathf.Abs(c.y-9.69f)<.001f)continue;
            if(OnOldUnit(a) && OnOldUnit(b) && OnOldUnit(c))continue;
            keep.Add(triangles[i]);keep.Add(triangles[i+1]);keep.Add(triangles[i+2]);
        }
        return keep.ToArray();
    }

    sealed class Skin
    {
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<Color32> colors=new();
        readonly List<int> indices=new();
        internal Matrix4x4 basis=Matrix4x4.identity;

        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 lo,Vector2 hi,Color32 tone)
        {
            int k=vertices.Count;
            vertices.Add(basis.MultiplyPoint3x4(a));vertices.Add(basis.MultiplyPoint3x4(b));
            vertices.Add(basis.MultiplyPoint3x4(c));vertices.Add(basis.MultiplyPoint3x4(d));
            uv.Add(lo);uv.Add(new Vector2(lo.x,hi.y));uv.Add(hi);uv.Add(new Vector2(hi.x,lo.y));
            for(int i=0;i<4;i++)colors.Add(tone);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);
            indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }

        // Rectangles are specified in the pixel artist's top-left image coordinates.
        internal void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,RectInt tile,byte shade=255)
        {
            Vector2 lo=new((tile.xMin+.5f)/128,(96-tile.yMax+.5f)/96);
            Vector2 hi=new((tile.xMax-.5f)/128,(96-tile.yMin-.5f)/96);
            Quad(a,b,c,d,lo,hi,new Color32(shade,shade,shade,255));
        }

        internal void Build(Transform parent,Material baseMaterial,string texture,string title)
        {
            var mesh=new Mesh{name=title};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            var obj=new GameObject(title){layer=8};
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=new Material(baseMaterial){
                mainTexture=Resources.Load<Texture2D>("CampusModel/"+texture)
            };
        }
    }

    static readonly RectInt FanTile=new(0,0,64,64),ServiceTile=new(64,0,64,32),
        IntakeTile=new(64,32,64,32),GlassTile=new(0,64,64,32);

    internal static void Build(Transform parent,Material material,float brickRoof)
    {
        material=new Material(material);
        material.SetFloat("_CampusShell",4);
        var metal=new CampusPropMesh();
        var panels=new Skin();
        void Place(float x,float y,float z,float yaw){
            var frame=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one);
            metal.Place(frame);panels.basis=frame;
        }
        Place(WestUnit.x,CampusArchitecture.MainRoof,WestUnit.y,-21.43f);
        HeatExchanger(metal,panels,true);
        Place(EastUnit.x,CampusArchitecture.MainRoof,EastUnit.y,3.83f);
        HeatExchanger(metal,panels,false);

        // Entry hatch on the existing stair housing; the sign trusses stay clear.
        Place(-.7f,CampusArchitecture.MainRoof,5.7f,0);
        metal.Box(.15f,.46f,-.816f,.495f,.78f,.034f,Steel);
        metal.Box(.15f,.46f,-.838f,.41f,.68f,.016f,"859387");
        metal.Box(.306f,.43f,-.855f,.043f,.088f,.024f,Brass);
        metal.Box(.15f,.895f,-.846f,.586f,.057f,.138f,Seam);

        Place(-3.88f,brickRoof,20.36f,0);
        Monitor(metal,panels,2.52f);
        Place(-.65f,brickRoof,14.77f,90);
        Monitor(metal,panels,1.84f);
        Place(-8.80f,brickRoof,20.16f,0);
        Cowl(metal,.47f,.69f);
        Place(4.86f,brickRoof,20.08f,0);
        Cowl(metal,.53f,.78f);
        Place(6.10f,brickRoof,20.08f,0);
        Cowl(metal,.35f,.48f);

        var roof=new Skin();
        void Deck(float left,float right,float near,float far){
            Vector2 lo=new(left/6,near/6),hi=new(right/6,far/6);
            roof.Quad(new Vector3(left,brickRoof,near),new Vector3(left,brickRoof,far),
                new Vector3(right,brickRoof,far),new Vector3(right,brickRoof,near),lo,hi,new Color32(218,227,223,255));
        }
        Deck(-11.15f,9.85f,17.90f,22.10f);Deck(-2.65f,1.35f,11.19f,17.90f);
        roof.Build(parent,material,"surface15","Рулонная кровля кирпичного корпуса");
        metal.Build(parent,"Вентиляционные установки и фонари мастерских",material,Vector3.zero)
            .GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        panels.Build(parent,material,"roof-equipment","Решётки теплообменников и остекление фонарей");
    }

    static void HeatExchanger(CampusPropMesh metal,Skin panels,bool twin)
    {
        float half=twin?.99f:.87f;
        metal.Box(0,.052f,0,half*2+.16f,.104f,1.12f,"5A6664");
        metal.Box(0,.114f,0,half*2+.07f,.033f,1.026f,Seam);
        metal.Box(0,.314f,0,half*2,.369f,.96f,"A0AD9F");
        metal.Box(0,.512f,0,half*2+.045f,.058f,.993f,"BEC4AD");
        foreach(float side in new[]{-1f,1f}){
            float z=side*.482f;
            panels.Panel(new Vector3(-half+.032f,.148f,z),new Vector3(-half+.032f,.481f,z),
                new Vector3(half-.032f,.481f,z),new Vector3(half-.032f,.148f,z),side<0?ServiceTile:IntakeTile,side<0?(byte)234:(byte)205);
            float x=side*(half+.003f);
            panels.Panel(new Vector3(x,.148f,-.437f),new Vector3(x,.481f,-.437f),
                new Vector3(x,.481f,.437f),new Vector3(x,.148f,.437f),IntakeTile,side<0?(byte)193:(byte)214);
        }
        void Fan(float x){
            const float size=.367f;
            metal.Box(x,.559f,0,.79f,.045f,.79f,Steel);
            panels.Panel(new Vector3(x-size,.583f,-size),new Vector3(x-size,.583f,size),
                new Vector3(x+size,.583f,size),new Vector3(x+size,.583f,-size),FanTile);
        }
        Fan(twin?-.48f:-.39f);
        if(twin)Fan(.48f);
        else{
            // The smaller plant feeds a low discharge hood, with a folded return on the back.
            metal.Box(.415f,.612f,0,.67f,.18f,.76f,"81938D");
            metal.Box(.415f,.723f,-.006f,.74f,.077f,.85f,"AFBAA7");
            panels.Panel(new Vector3(.10f,.55f,-.383f),new Vector3(.10f,.686f,-.383f),
                new Vector3(.73f,.686f,-.383f),new Vector3(.73f,.55f,-.383f),IntakeTile,210);
        }
        // Low insulated pipe on sleepers, connected at both ends.
        float end=half+.61f;
        metal.Box(half+.29f,.22f,.17f,.61f,.13f,.145f,"97A295");
        metal.Box(end,.126f,.17f,.15f,.25f,.145f,Seam);
        metal.Box(end,.032f,.17f,.34f,.064f,.33f,Steel);
        metal.Box(half+.14f,.22f,.17f,.055f,.16f,.173f,Brass);
    }

    static void Monitor(CampusPropMesh metal,Skin panels,float length)
    {
        float edge=length*.5f;
        metal.Box(0,.082f,0,length+.19f,.164f,1.14f,"545F60");
        metal.Box(0,.171f,0,length+.12f,.080f,1.07f,"A18D73");
        ColorUtility.TryParseHtmlString("#7B8C87",out var side);
        foreach(float x in new[]{-edge,edge})
            metal.Face(side,new Vector3(x,.208f,-.48f),new Vector3(x,.76f,.018f),new Vector3(x,.208f,.48f));
        for(int i=0;i<3;i++){
            float a=length*i/3-edge+.023f,b=length*(i+1)/3-edge-.023f;
            foreach(float sign in new[]{-1f,1f}){
                float eave=.486f*sign,ridge=.018f;
                panels.Panel(new Vector3(a,.21f,eave),new Vector3(a,.76f,ridge),
                    new Vector3(b,.76f,ridge),new Vector3(b,.21f,eave),GlassTile,sign<0?(byte)255:(byte)211);
            }
        }
        for(int i=0;i<=3;i++){
            float x=length*i/3-edge;
            foreach(float z in new[]{-.488f,.488f})
                metal.Face(side,new Vector3(x-.027f,.208f,z),new Vector3(x-.027f,.77f,.018f),
                    new Vector3(x+.027f,.77f,.018f),new Vector3(x+.027f,.208f,z));
        }
        metal.Box(0,.773f,.018f,length+.11f,.056f,.096f,"B2BBA7");
    }

    static void Cowl(CampusPropMesh metal,float radius,float height)
    {
        // Faceted pressed metal gives each rotating camera angle its own silhouette.
        metal.Box(0,.04f,0,radius*1.6f,.08f,radius*1.6f,"586663");
        float[] radii={.55f,.55f,.73f,.73f,.66f,.66f,1f,.91f,.38f,0};
        float[] levels={.08f,height*.43f,height*.48f,height*.55f,height*.57f,
            height*.72f,height*.73f,height*.84f,height*.99f,height};
        string[] tones={"91A198","ACB5A2","5E7371","A7B2A0","435D64","C4B48D","768780","9EAD99","B1BBA7"};
        for(int band=1;band<levels.Length;band++){
            ColorUtility.TryParseHtmlString("#"+tones[band-1],out var color);
            for(int i=0;i<8;i++){
                float angle=(i+.5f)*Mathf.PI/4,next=angle+Mathf.PI/4;
                Vector3 P(float a,int tier)=>new(Mathf.Cos(a)*radius*radii[tier],levels[tier],Mathf.Sin(a)*radius*radii[tier]);
                float light=.89f+.11f*Mathf.Cos(angle+.4f);
                metal.Face(new Color(color.r*light,color.g*light,color.b*light),P(angle,band-1),P(angle,band),P(next,band),P(next,band-1));
            }
        }
    }
}
