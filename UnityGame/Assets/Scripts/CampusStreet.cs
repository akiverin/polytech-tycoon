using UnityEngine;

// The centre strip is reserved for trams. The sidewalks continue along the pond,
// past the campus stops and into the surrounding park.
internal static class CampusStreet
{
    const float End=122f;
    const float DriveStart=CampusSite.DriveZ-CampusSite.DriveMouth, DriveEnd=CampusSite.DriveZ+CampusSite.DriveMouth;
    internal const float SidewalkInner=4.76f, SidewalkOuter=7.08f, SidewalkY=.164f;
    internal const float RailTop=.138f, CrossingTop=.199f;
    static readonly Vector3 Axis=new Vector3(CampusTraffic.Slope,0,1).normalized;
    static readonly Vector3 Right=new Vector3(Axis.z,0,-Axis.x);
    static readonly Quaternion Along=Quaternion.LookRotation(Axis);
    static Vector3 Road(float z,float lane,float y)=>CampusTraffic.Road(z,lane,y);

    static void Surface(Transform parent,Material ink,string name,float from,float to,
        float left,float right,float height,string texture,float tile)
    {
        var corners=new[]{Road(from,left,height),Road(to,left,height),Road(to,right,height),Road(from,right,height)};
        Pavers(parent,ink,name,corners,texture,tile);
    }

    static void Pavers(Transform parent,Material ink,string name,Vector3[] corners,string texture,float tile)
    {
        var mesh=new Mesh{name=name};
        mesh.vertices=corners;
        mesh.uv=System.Array.ConvertAll(corners,p=>new Vector2(p.x/tile,p.z/tile));
        mesh.colors32=new Color32[]{new(255,255,255,255),new(255,255,255,255),new(255,255,255,255),new(255,255,255,255)};
        mesh.triangles=new[]{0,1,2,0,2,3};
        var layer=new GameObject(name){layer=8};
        layer.transform.SetParent(parent,false);
        layer.AddComponent<MeshFilter>().sharedMesh=mesh;
        var paving=new Material(ink){mainTexture=Resources.Load<Texture2D>("CampusModel/"+texture)};
        paving.EnableKeyword("CAMPUS_PAVING");
        layer.AddComponent<MeshRenderer>().sharedMaterial=paving;
    }

    internal static Signals Build(Transform parent,Material ink,Transform[] stops)
    {
        Surface(parent,ink,"Две полосы улицы Прянишникова",-End,End,-4.75f,4.75f,.108f,"surface13",8.5f);
        Surface(parent,ink,"Бетонные плиты трамвайных путей",-End,End,-2.83f,2.83f,.115f,"tram-concrete",3.9f);
        foreach(int side in new[]{-1,1}){
            float a=side*SidewalkInner,b=side*SidewalkOuter;
            Surface(parent,ink,side>0?"Пешеходная дорожка вдоль пруда":"Парковый тротуар",
                -End,side>0?DriveStart:End,Mathf.Min(a,b),Mathf.Max(a,b),SidewalkY,"surface14",4f);
            if(side>0)Surface(parent,ink,"Тротуар за въездом",DriveEnd,End,a,b,SidewalkY,"surface14",4f);
        }
        var markings=new CampusPropMesh();
        var stopModels=new CampusStopModels(ink);
        foreach(int side in new[]{-1,1}){
            // Low masonry retains the walkway on the water side without obscuring it.
            if(side<0){
                markings.Box(-7.05f,-.175f,0,.18f,.65f,End*2,"9A886D");
                markings.Box(-4.75f,.115f,0,.125f,.095f,End*2,"D2C2A4");
            }else{
                float start=DriveStart/Axis.z,end=DriveEnd/Axis.z;
                markings.Box(7.05f,-.175f,(start-End)*.5f,.18f,.65f,End+start,"9A886D");
                markings.Box(7.05f,-.175f,(end+End)*.5f,.18f,.65f,End-end,"9A886D");
                markings.Box(4.75f,.115f,(start-End)*.5f,.125f,.095f,End+start,"D2C2A4");
                markings.Box(4.75f,.115f,(end+End)*.5f,.125f,.095f,End-end,"D2C2A4");
            }
            markings.Box(side*2.85f,.127f,0,.064f,.019f,End*2,"AEA48E");
            if(side<0)markings.Box(-4.46f,.113f,0,.06f,.020f,End*2,"A9AEA4");
            else{
                float start=DriveStart/Axis.z,end=DriveEnd/Axis.z;
                markings.Box(4.46f,.113f,(start-End)*.5f,.06f,.020f,End+start,"A9AEA4");
                markings.Box(4.46f,.113f,(end+End)*.5f,.06f,.020f,End-end,"A9AEA4");
            }
            float track=side*1.15f;
            markings.Box(track,2.24f,0,.019f,.019f,End*2,"4B5A5D");
            for(float z=-112;z<End;z+=19f){
                markings.Box(side*6.16f,1.30f,z,.081f,2.58f,.077f,"596769");
                markings.Box(side*6.16f,2.58f,z,.113f,.13f,.106f,"798D85");
                markings.Box(side*3.86f,2.27f,z,4.72f,.025f,.022f,"657477");
            }
            for(float z=-End+.6f;z<End;z+=2.75f)
                markings.Box(side*1.41f,.117f,z,2.82f,.007f,.028f,"727D7F");
            foreach(float edge in new[]{-.43f,.43f}){
                markings.Box(track+edge,.123f,0,.10f,.014f,End*2,"444F54");
                markings.Box(track+edge,RailTop-.0045f,0,.034f,.009f,End*2,"BBC2BF");
            }
            for(float z=-100;z<=100;z+=11f){
                if(Mathf.Abs(z-CampusTraffic.Crosswalk)<5)continue;
                DirectionArrow(markings,side*3.67f,z,side);
            }
        }
        // Placement in the rotated mesh is along the physical axis, so converging
        // travel directions share the same pedestrian refuge and the same ledger line.
        Crossing(markings,CampusTraffic.Crosswalk);
        var pavement=markings.Build(parent,"Рельсы, бордюры и разметка",ink,Road(0,0,0));
        pavement.localRotation=Along;
        CampusStreetLighting.Build(parent,ink,Road(0,0,0),Along);

        for(int i=0;i<4;i++){
            int side=i<2?1:-1;
            bool tram=(i&1)!=0;
            float lane=side*(tram?2.36f:5.53f);
            Quaternion direction=side>0?Along:Along*Quaternion.Euler(0,180,0);
            stops[i]=stopModels.Build(parent,Road(CampusTraffic.StopZ(i),lane,0),direction,tram);
        }
        return BuildSignals(parent,ink);
    }

    // Campus-facing edge at a world Z, including the lateral offset of the rotated road.
    internal static float SidewalkEdgeX(float z)
    {
        Vector3 edge=Road(0,SidewalkOuter,SidewalkY);
        return edge.x+(z-edge.z)*CampusTraffic.Slope;
    }

    static void Crossing(CampusPropMesh street,float z)
    {
        float along=z/Axis.z;
        street.Box(0,.177f,along,9.42f,.016f,1.58f,"7D8077");
        for(int i=-9;i<=9;i++){
            float x=i*.49f;
            street.Box(x,CrossingTop-.0075f,along,.262f,.015f,1.36f,"EEE2BE");
        }
        foreach(int side in new[]{-1,1}){
            street.Box(side*4.82f,.187f,along,.21f,.028f,1.46f,"D0A45D");
            street.Box(side*3.73f,.136f,along-side*CampusTraffic.StopBarOffset,1.57f,.024f,.103f,"F3DDB1");
            street.Box(side*1.15f,.168f,along-side*CampusTraffic.StopBarOffset,1.43f,.024f,.103f,"F3DDB1");
        }
    }

    static void DirectionArrow(CampusPropMesh street,float x,float z,int side)
    {
        street.Box(x,.119f,z,.084f,.018f,.69f,"B4B5A1");
        for(int row=0;row<3;row++)
            street.Box(x,.12f,z+side*(.33f+row*.085f),.34f-row*.088f,.018f,.086f,"CCC7AF");
    }

    internal sealed class Signals
    {
        internal readonly Transform[] drivers=new Transform[3], walkers=new Transform[2];
        int driver=-1,pedestrian=-1;

        internal void Update(bool walk,bool go,bool amber)
        {
            int nextDriver=go?2:amber?1:0,nextPedestrian=walk?1:0;
            if(driver!=nextDriver){
                driver=nextDriver;
                for(int i=0;i<drivers.Length;i++)drivers[i].gameObject.SetActive(i==driver);
            }
            if(pedestrian!=nextPedestrian){
                pedestrian=nextPedestrian;
                for(int i=0;i<walkers.Length;i++)walkers[i].gameObject.SetActive(i==pedestrian);
            }
        }
    }

    static Signals BuildSignals(Transform parent,Material ink)
    {
        var lights=new Signals();
        var emissive=new Material(Resources.Load<Shader>("Shaders/CampusSignals"));
        var housings=new CampusPropMesh();
        var roadLenses=new CampusPropMesh[3];
        for(int i=0;i<roadLenses.Length;i++)roadLenses[i]=new CampusPropMesh(CampusFinish.Plain);
        var pedestrianIcons=new[]{new CampusPropMesh(CampusFinish.Plain),new CampusPropMesh(CampusFinish.Plain)};
        string[] tint={"FF5948","FFC24D","76FF99"};
        foreach(int side in new[]{-1,1}){
            float along=CampusTraffic.Crosswalk/Axis.z;
            float xx=side*5.77f,zz=along+side*1.38f;
            housings.Box(xx,1.36f,zz,.101f,2.54f,.103f,"35464A");
            housings.Box(xx,.245f,zz,.205f,.18f,.18f,"766D5B");
            housings.Box(xx-side*.16f,1.48f,zz,.41f,.112f,.09f,"455558");
            housings.Box(xx-side*.33f,1.59f,zz,.28f,.47f,.23f,"293840");
            housings.Box(xx-side*.33f,1.84f,zz,.33f,.068f,.28f,"435052");
            foreach(int mirror in new[]{-1,1}){
                float lensSide=xx-side*.33f+mirror*.167f;
                housings.Box(lensSide,1.59f,zz,.031f,.42f,.196f,"192830");
                PixelPerson(pedestrianIcons[0],lensSide+mirror*.025f,1.59f,zz,"FF6653",false);
                PixelPerson(pedestrianIcons[1],lensSide+mirror*.025f,1.59f,zz,"78FFA8",true);
            }
            // The through movement and the tram tracks share the same signal phase.
            float motorX=xx-side*.41f;
            const float height=2.60f;
            housings.Box(motorX,height,zz,.35f,.86f,.29f,"263842");
            housings.Box(motorX,height+.463f,zz,.39f,.07f,.34f,"536460");
            for(int aspect=0;aspect<tint.Length;aspect++){
                float y=height+.245f-aspect*.244f;
                foreach(int mirror in new[]{-1,1}){
                    housings.Box(motorX,y+housingsGap,zz+mirror*.172f,.272f,.049f,.143f,"314149");
                    housings.Box(motorX,y,zz+mirror*.152f,.223f,.215f,.023f,"182932");
                    var lens=roadLenses[aspect];
                    float z=zz+mirror*.173f;
                    SignalLens(lens,motorX,y,z+mirror*.014f,tint[aspect]);
                    lens.Box(motorX-.032f,y+.039f,z+mirror*.024f,.061f,.049f,.012f,"FFF4DC");
                }
            }
        }
        void Place(Transform t){t.localRotation=Along;}
        Vector3 origin=Road(0,0,0);
        Place(housings.Build(parent,"Светофоры над переходом",ink,origin));
        for(int i=0;i<roadLenses.Length;i++){
            lights.drivers[i]=roadLenses[i].Build(parent,"Свет для водителей "+i,emissive,origin);
            Place(lights.drivers[i]);
        }
        for(int i=0;i<pedestrianIcons.Length;i++){
            lights.walkers[i]=pedestrianIcons[i].Build(parent,"Свет для пешеходов "+i,emissive,origin);
            Place(lights.walkers[i]);
        }
        return lights;
    }
    const float housingsGap=.119f;

    static void SignalLens(CampusPropMesh picture,float x,float y,float z,string tint)
    {
        ColorUtility.TryParseHtmlString("#"+tint,out var color);
        Vector3 V(float h,float v)=>new(x+h,y+v,z);
        picture.Face(color,V(-.066f,-.104f),V(.066f,-.104f),V(.105f,-.065f),V(.105f,.065f),
            V(.066f,.104f),V(-.066f,.104f),V(-.105f,.065f),V(-.105f,-.065f));
    }

    static void PixelPerson(CampusPropMesh picture,float x,float y,float z,string tint,bool walking)
    {
        picture.Box(x,y+.122f,z,.025f,.061f,.063f,tint);
        picture.Box(x,y+.027f,z,.025f,.095f,.075f,tint);
        picture.Box(x,y-.025f,z,.025f,.045f,.159f,tint);
        picture.Box(x,y-.092f,z-.032f,.025f,.100f,.040f,tint);
        picture.Box(x,y-.093f,z+(walking?.059f:.031f),.025f,.097f,.037f,tint);
        if(walking)picture.Box(x,y-.137f,z-.073f,.025f,.030f,.063f,tint);
    }
}
