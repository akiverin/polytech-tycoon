using UnityEngine;

// The channels mix materials on the existing lawn. Only the transition from the street needs geometry.
internal sealed class CampusGroundPaths
{
    enum Layer { Drive, Parking }

    const int Size=1024;
    const float MinX=-65, MinZ=-49, Extent=144, Cell=Extent/Size;
    static Texture2D texture;
    const float PondNorth=-10.85f, PondSouth=-41f, PondJoinOverlap=3.2f;
    static readonly Vector3[] WestBank=CampusSite.Curve(
        CampusSite.Point(-25,PondNorth),CampusSite.Point(-31,-11.2f),CampusSite.Point(-36.7f,-11.95f),
        CampusSite.Point(-41.20f,-13.7f),CampusSite.Point(-43.55f,-17.2f),CampusSite.Point(-45.15f,-24),
        CampusSite.Point(-44.8f,-28),CampusSite.Point(-41.4f,-33),CampusSite.Point(-34,-37.6f),
        CampusSite.Point(-29.65f,-39.65f),CampusSite.Point(-27.14f,PondSouth));
    readonly Color32[] pixels=new Color32[Size*Size];

    internal static void Apply(Material ink)
    {
        if(!texture){
            var mask=new CampusGroundPaths();
            mask.CutWestPond();
            foreach(var road in CampusSite.Drives)mask.Stroke(road,CampusSite.DriveHalfWidth,Layer.Drive);
            var parking=CampusSite.Parking;
            var center=CampusSite.Point(parking.center.x,parking.center.y);
            // Close-set stamps fill the irregular edge of the gravel lot.
            for(float z=parking.yMin+.70f;z<=parking.yMax-.55f;z+=.42f)
                mask.Stamp(new Vector3(parking.xMin+.73f,0,z),new Vector3(parking.xMax-.73f,0,z),.80f,Layer.Parking);
            mask.Stroke(new[]{center+Vector3.left*9.1f,center+Vector3.right*9.1f},1.95f,Layer.Parking);
            texture=new Texture2D(Size,Size,TextureFormat.RGBA32,false,true){
                name="Покрытия земли кампуса",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(mask.pixels);
            texture.Apply(false,true);
        }
        ink.EnableKeyword("CAMPUS_TERRAIN_PATHS");
        ink.SetTexture("_CampusGroundPaths",texture);
        ink.SetVector("_CampusPathMap",new Vector4(MinX,MinZ,1/Extent,0));
    }

    static float OldWestEdge(float z)=>Mathf.Lerp(-25,-29.25f,Mathf.InverseLerp(PondNorth,PondSouth,z));

    static float WestEdge(float z)
    {
        for(int i=1;i<WestBank.Length;i++){
            Vector3 next=WestBank[i];
            if(z<next.z)continue;
            Vector3 prev=WestBank[i-1];
            return Mathf.Lerp(prev.x,next.x,Mathf.InverseLerp(prev.z,next.z,z));
        }
        return WestBank[^1].x;
    }

    internal static bool NearWestPond(Vector3 point,float margin)
        =>point.z<=PondNorth+margin && point.z>=PondSouth-margin &&
          point.x>=WestEdge(point.z)-margin && point.x<=OldWestEdge(point.z)+margin;

    void CutWestPond()
    {
        for(int row=0;row<Size;row++){
            float z=MinZ+(row+.5f)*Cell;
            if(z>PondNorth || z<PondSouth)continue;
            float edge=WestEdge(z),original=OldWestEdge(z);
            float widthFade=Mathf.Clamp01((original-edge)*.52f);
            int first=Mathf.Max(0,Mathf.FloorToInt((edge-1.6f-MinX)/Cell));
            int last=Mathf.Min(Size-1,Mathf.CeilToInt((original+PondJoinOverlap-MinX)/Cell));
            for(int col=first;col<=last;col++){
                float x=MinX+(col+.5f)*Cell;
                float signed=x-edge;
                int index=row*Size+col;
                Color32 pixel=pixels[index];
                pixel.r=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f+signed/Cell));
                float shoulder=(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(-signed/1.35f)))*widthFade;
                pixel.a=(byte)Mathf.RoundToInt(255*shoulder);
                pixels[index]=pixel;
            }
        }
    }

    internal static void BuildWestPond(Transform parent)
    {
        var water=new Vector3[WestBank.Length*2];
        var uv=new Vector2[water.Length];
        var triangles=new int[(WestBank.Length-1)*6];
        var shallows=new CampusPropMesh();
        Vector3 Lip(Vector3 p,float x,float y)=>new(p.x+x,y,p.z);
        for(int i=0;i<WestBank.Length;i++){
            var bank=WestBank[i];
            float width=Mathf.Clamp01((OldWestEdge(bank.z)-bank.x)*.58f);
            int index=i*2;
            water[index]=Lip(bank,-.37f*width,-.404f);
            water[index+1]=new Vector3(OldWestEdge(bank.z)+PondJoinOverlap+.35f,-.404f,bank.z);
            uv[index]=new Vector2(water[index].x,bank.z)/12;
            uv[index+1]=new Vector2(water[index+1].x,bank.z)/12;
            if(i==0)continue;
            int face=(i-1)*6;
            triangles[face]=index-2;triangles[face+1]=index;triangles[face+2]=index+1;
            triangles[face+3]=index-2;triangles[face+4]=index+1;triangles[face+5]=index-1;
            var back=WestBank[i-1];
            float prevWidth=Mathf.Clamp01((OldWestEdge(back.z)-back.x)*.58f);
            var dry=i%5==1?new Color32(167,152,112,255):new Color32(170,155,113,255);
            var wet=i%5==2?new Color32(134,127,99,255):new Color32(143,135,105,255);
            shallows.Face(dry,Lip(back,-.26f*prevWidth,-.147f),Lip(bank,-.26f*width,-.147f),
                Lip(bank,.56f*width,-.204f),Lip(back,.56f*prevWidth,-.204f));
            shallows.Face(wet,Lip(back,.56f*prevWidth,-.204f),Lip(bank,.56f*width,-.204f),
                Lip(bank,1.30f*width,-.410f),Lip(back,1.30f*prevWidth,-.410f));
        }

        var mesh=new Mesh{name="Западный плёс пруда",vertices=water,uv=uv,triangles=triangles};
        mesh.UploadMeshData(true);
        var obj=new GameObject(mesh.name){layer=8};
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Shaders/CampusPond")){
            mainTexture=Resources.Load<Texture2D>("CampusModel/surface12")
        };
        shallows.Build(parent,"Песчаный берег между прудом и улицей",
            new Material(Resources.Load<Shader>("Shaders/CampusSurface")),Vector3.zero);
    }

    void Stroke(Vector3[] route,float halfWidth,Layer layer)
    {
        for(int i=1;i<route.Length;i++)Stamp(route[i-1],route[i],halfWidth,layer);
    }

    void Stamp(Vector3 a,Vector3 b,float halfWidth,Layer layer)
    {
        float reach=halfWidth+.30f;
        int left=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach-MinX)/Cell));
        int right=Mathf.Min(Size-1,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+reach-MinX)/Cell));
        int front=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.z,b.z)-reach-MinZ)/Cell));
        int back=Mathf.Min(Size-1,Mathf.CeilToInt((Mathf.Max(a.z,b.z)+reach-MinZ)/Cell));
        for(int z=front;z<=back;z++)
            for(int x=left;x<=right;x++){
                var point=new Vector3(MinX+(x+.5f)*Cell,0,MinZ+(z+.5f)*Cell);
                CampusSite.Project(point,a,b,out var at);
                float distance=Mathf.Sqrt(CampusSite.GroundDistanceSquared(point,at));
                byte opacity=(byte)Mathf.RoundToInt(255*Mathf.Clamp01((reach-distance)/.46f));
                if(opacity==0)continue;
                int index=z*Size+x;
                Color32 pixel=pixels[index];
                switch(layer){
                    case Layer.Drive: if(opacity>pixel.g)pixel.g=opacity;break;
                    case Layer.Parking: if(opacity>pixel.b)pixel.b=opacity;break;
                }
                pixels[index]=pixel;
            }
    }

    internal static void BuildApron(Transform parent,Shader shader)
    {
        const int steps=30;
        var vertices=new Vector3[(steps+1)*2];
        var uv=new Vector2[vertices.Length];
        var colors=new Color32[vertices.Length];
        var triangles=new int[steps*6];
        var curb=CampusSite.StreetMouth;
        var across=new Vector3(CampusTraffic.Slope,0,1).normalized;
        for(int i=0;i<=steps;i++){
            float t=i/(float)steps;
            float distance=4.7f*t;
            var center=curb+CampusSite.RoadRight*distance;
            center.y=CampusSite.RampHeight(distance);
            float lip=1-Mathf.Sqrt(1-Mathf.Pow(1-Mathf.Clamp01(distance/2.5f),2));
            float width=Mathf.Lerp(CampusSite.DriveHalfWidth,CampusSite.DriveMouth/across.z,lip);
            for(int side=0;side<2;side++){
                int index=i*2+side;
                Vector3 p=center+across*(side==0?-width:width);
                vertices[index]=p;uv[index]=new Vector2(p.x,p.z)/8.5f;
                colors[index]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.SmoothStep(0,1,t)));
            }
            if(i==0)continue;
            int face=(i-1)*6,end=i*2;
            triangles[face]=end-2;triangles[face+1]=end;triangles[face+2]=end+1;
            triangles[face+3]=end-2;triangles[face+4]=end+1;triangles[face+5]=end-1;
        }
        var mesh=new Mesh{name="Плавное примыкание к улице",vertices=vertices,uv=uv,colors32=colors,triangles=triangles};
        mesh.UploadMeshData(true);
        var obj=new GameObject(mesh.name){layer=8};
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var ink=new Material(shader){mainTexture=Resources.Load<Texture2D>("CampusModel/surface13")};
        ink.EnableKeyword("CAMPUS_PAVING");
        ink.SetFloat("_CampusRoadApron",1);
        obj.AddComponent<MeshRenderer>().sharedMaterial=ink;
    }
}
