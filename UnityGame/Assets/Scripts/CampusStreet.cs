using UnityEngine;

// The centre strip is reserved for trams. The sidewalks continue along the pond,
// past the campus stops and into the surrounding park.
internal static class CampusStreet
{
    const float End=122f;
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
        layer.AddComponent<MeshRenderer>().sharedMaterial=new Material(ink){mainTexture=Resources.Load<Texture2D>("CampusModel/"+texture)};
    }

    internal static Signals Build(Transform parent,Material ink,float[] campus,Transform[] stops)
    {
        Surface(parent,ink,"Две полосы улицы Прянишникова",-End,End,-4.75f,4.75f,.108f,"surface13",8.5f);
        Surface(parent,ink,"Бетонные плиты трамвайных путей",-End,End,-2.83f,2.83f,.115f,"tram-concrete",3.9f);
        foreach(int side in new[]{-1,1}){
            float a=side*4.76f,b=side*6.28f;
            Surface(parent,ink,side>0?"Пешеходная дорожка вдоль пруда":"Парковый тротуар",
                -End,End,Mathf.Min(a,b),Mathf.Max(a,b),.164f,"surface14",4f);
        }
        var markings=new CampusPropMesh();
        var board=new Material(ink){mainTexture=Resources.Load<Texture2D>("CampusModel/street-stop")};
        foreach(int side in new[]{-1,1}){
            // Low masonry retains the walkway on the water side without obscuring it.
            markings.Box(side*6.25f,-.175f,0,.18f,.65f,End*2,"9A886D");
            markings.Box(side*4.75f,.115f,0,.125f,.095f,End*2,"D2C2A4");
            markings.Box(side*2.85f,.127f,0,.064f,.019f,End*2,"AEA48E");
            markings.Box(side*4.46f,.113f,0,.06f,.020f,End*2,"A9AEA4");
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
                markings.Box(track+edge,.133f,0,.034f,.009f,End*2,"BBC2BF");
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

        Link(parent,ink,CampusTraffic.PathPoint(CampusTraffic.Crosswalk),CampusTraffic.WalkPoint(true,0));
        Link(parent,ink,CampusTraffic.PathPoint(-10f),new Vector3(-15.55f,.17f,-9.20f),true);
        Link(parent,ink,CampusTraffic.PathPoint(31.7f),new Vector3(-14.3f,.17f,29.3f));

        for(int i=0;i<4;i++){
            int side=i<2?1:-1;
            stops[i]=AddStop(parent,ink,board,campus[i],side,(i&1)!=0);
        }
        return BuildSignals(parent,ink);
    }

    static void Link(Transform parent,Material ink,Vector3 from,Vector3 to,bool quay=false)
    {
        from.y=to.y=.172f;
        Vector3 flat=to-from,left=Vector3.Cross(Vector3.up,flat.normalized)*.76f;
        Pavers(parent,ink,"Ответвление тротуара",new[]{from-left,to-left,to+left,from+left},"surface14",4f);
        if(!quay)return;

        float length=flat.magnitude;
        var bridge=new CampusPropMesh();
        bridge.Box(0,-.116f,0,1.52f,.22f,length,"A19179");
        for(int side=-1;side<=1;side+=2){
            bridge.Box(side*.70f,.42f,0,.082f,.081f,length-.34f,"705D4C");
            bridge.Box(side*.70f,.18f,0,.055f,.054f,length-.39f,"8F765D");
            for(int i=-1;i<=1;i++)
                bridge.Box(side*.70f,.03f,i*(length-.54f)*.5f,.087f,1.06f,.085f,"695C4E");
        }
        var link=bridge.Build(parent,"Мостик набережной",ink,(from+to)*.5f);
        link.localRotation=Quaternion.LookRotation(flat);
    }

    static void Crossing(CampusPropMesh street,float z)
    {
        float along=z/Axis.z;
        street.Box(0,.177f,along,9.42f,.016f,1.58f,"7D8077");
        for(int i=-9;i<=9;i++){
            float x=i*.49f;
            street.Box(x,.191f,along,.262f,.015f,1.36f,"EEE2BE");
        }
        foreach(int side in new[]{-1,1}){
            street.Box(side*4.82f,.187f,along,.21f,.028f,1.46f,"D0A45D");
            street.Box(side*3.73f,.136f,along-side*2.08f,1.57f,.024f,.103f,"F3DDB1");
            street.Box(side*1.15f,.168f,along-side*2.08f,1.43f,.024f,.103f,"F3DDB1");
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
        var roadLenses=new[]{new CampusPropMesh(),new CampusPropMesh(),new CampusPropMesh()};
        var pedestrianIcons=new[]{new CampusPropMesh(),new CampusPropMesh()};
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
            foreach(bool tram in new[]{false,true}){
                float x=tram?side*2.39f:xx-side*.41f;
                if(tram)housings.Box(x,1.16f,zz,.083f,2.11f,.083f,"35464A");
                float height=tram?2.36f:2.60f;
                housings.Box(x,height,zz,.35f,.86f,.29f,"263842");
                housings.Box(x,height+.463f,zz,.39f,.07f,.34f,"536460");
                for(int aspect=0;aspect<tint.Length;aspect++){
                    float y=height+.245f-aspect*.244f;
                    foreach(int mirror in new[]{-1,1}){
                        housings.Box(x,y+housingsGap,zz+mirror*.172f,.272f,.049f,.143f,"314149");
                        housings.Box(x,y,zz+mirror*.152f,.223f,.215f,.023f,"182932");
                        var lens=roadLenses[aspect];
                        float z=zz+mirror*.173f;
                        lens.Box(x,y,z,.155f,.209f,.024f,tint[aspect]);
                        lens.Box(x,y,z,.213f,.140f,.024f,tint[aspect]);
                        lens.Box(x-.032f,y+.039f,z+mirror*.019f,.072f,.062f,.015f,"FFF4DC");
                    }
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

    static void PixelPerson(CampusPropMesh picture,float x,float y,float z,string tint,bool walking)
    {
        picture.Box(x,y+.122f,z,.025f,.061f,.063f,tint);
        picture.Box(x,y+.027f,z,.025f,.095f,.075f,tint);
        picture.Box(x,y-.025f,z,.025f,.045f,.159f,tint);
        picture.Box(x,y-.092f,z-.032f,.025f,.100f,.040f,tint);
        picture.Box(x,y-.093f,z+(walking?.059f:.031f),.025f,.097f,.037f,tint);
        if(walking)picture.Box(x,y-.137f,z-.073f,.025f,.030f,.063f,tint);
    }

    static Transform AddStop(Transform parent,Material ink,Material board,float z,int side,bool tram)
    {
        var stop=new CampusPropMesh();
        float shoulder=side*(tram?2.36f:5.53f);
        var site=Road(z,shoulder,0f);
        string accent=tram?"3467A0":"408286";
        stop.Box(0,.108f,0,tram?1.06f:1.55f,.176f,7.70f,"A99A86");
        stop.Box(0,.199f,0,tram?1.04f:1.52f,.028f,7.63f,"DBCCAF");
        int count=tram?18:20;
        for(int i=0;i<count;i++){
            float spacing=6.9f/count;
            stop.Box(-side*(tram?.33f:.61f),.22f,-3.45f+spacing*(i+.5f),.095f,.023f,.12f,"E9B868");
        }
        if(!tram){
            float back=side*.51f;
            for(int i=-1;i<=1;i+=2){
                stop.Box(back,1.16f,-.78f+i*1.37f,.105f,1.97f,.128f,"466369");
                stop.Box(-side*.48f,1.16f,-.78f+i*1.37f,.095f,1.97f,.11f,"466369");
                stop.Box(back-side*.28f,.47f,-.78f+i*.91f,.1f,.50f,.105f,"44575A");
            }
            stop.Box(back,1.26f,-.78f,.075f,1.51f,2.69f,"708F89");
            stop.Box(back-side*.05f,1.53f,-1.23f,.025f,.077f,1.68f,"BBD2B5");
            stop.Box(back-side*.05f,1.65f,-.43f,.025f,.071f,.70f,"BBD2B5");
            for(int i=-1;i<=1;i++)
                stop.Box(back-side*.25f+i*.11f,.68f,-.78f,.09f,.07f,1.97f,"A77152");
            stop.Box(0,2.17f,-.78f,1.40f,.13f,3.04f,"313F48");
            stop.Box(0,2.27f,-.78f,1.27f,.10f,2.96f,accent);
            for(int i=-7;i<=7;i++)
                stop.Box(0,2.33f,-.78f+i*.19f,1.09f,.028f,.037f,"6C9990");
        }
        float flag=side*(tram?.19f:.44f), signZ=side*2.72f;
        stop.Box(flag,1.36f,signZ,.076f,2.28f,.086f,"52696B");
        stop.Box(flag,2.30f,signZ,.10f,.33f,tram?.50f:.83f,accent);
        stop.Box(flag-side*.068f,2.32f,signZ,.057f,.208f,tram?.34f:.24f,"E5E8DC");
        stop.Box(flag-side*.1f,2.324f,signZ,.014f,.071f,tram?.207f:.174f,"324C61");
        stop.Box(flag-side*.11f,2.258f,signZ+.064f,.014f,.034f,.044f,"293F46");
        stop.Box(flag-side*.11f,2.258f,signZ-.064f,.014f,.034f,.044f,"293F46");
        if(tram){
            float face=flag-side*.108f;
            Vector3 a=new(face,2.374f,signZ-.047f), b=new(face,2.422f,signZ), c=new(face,2.374f,signZ+.047f);
            var stroke=Vector3.up*.015f;
            stop.Face(new Color32(47,64,78,255),a,b,b+stroke,a+stroke);
            stop.Face(new Color32(47,64,78,255),b,c,c+stroke,b+stroke);
        }
        stop.Box(flag,1.35f,signZ,.07f,.49f,.455f,tram?"DCDED3":"C9B89B");
        for(int row=0;row<4;row++)
            stop.Box(flag-side*.039f,1.49f-row*.092f,signZ,.01f,.021f,.285f,row==0?accent:"6A7D77");
        string title="Прянишникова · "+(tram?"трамвай":"автобус");
        var shelter=stop.Build(parent,title,ink,site);
        shelter.localRotation=Along;
        if(!tram)StopSign(shelter,board,side);
        return shelter;
    }

    static void StopSign(Transform shelter,Material board,int side)
    {
        float x=-side*.673f,y=2.015f,v=.5f;
        const float span=2.5f;
        var mesh=new Mesh{name="Название остановки"};
        float left=-.78f+side*span*.5f,right=-.78f-side*span*.5f;
        mesh.vertices=new[]{
            new Vector3(x,y,left),new Vector3(x,y,right),
            new Vector3(x,y+.31f,right),new Vector3(x,y+.31f,left)
        };
        mesh.uv=new[]{new Vector2(0,v),new Vector2(1,v),new Vector2(1,v+.5f),new Vector2(0,v+.5f)};
        mesh.colors32=new Color32[]{new(255,255,255,255),new(255,255,255,255),new(255,255,255,255),new(255,255,255,255)};
        mesh.triangles=new[]{0,1,2,0,2,3};
        var sign=new GameObject(mesh.name){layer=8};
        sign.transform.SetParent(shelter,false);
        sign.AddComponent<MeshFilter>().sharedMesh=mesh;
        sign.AddComponent<MeshRenderer>().sharedMaterial=board;
    }
}
