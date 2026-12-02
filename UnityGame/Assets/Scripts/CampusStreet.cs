using UnityEngine;

// The centre strip is reserved for trams. The sidewalks continue along the pond,
// past both pairs of stops and into the surrounding park.
internal static class CampusStreet
{
    const float End=122f;
    static readonly Vector3 Axis=new Vector3(CampusTraffic.Slope,0,1).normalized;
    static readonly Vector3 Right=new Vector3(Axis.z,0,-Axis.x);
    static readonly Quaternion Along=Quaternion.LookRotation(Axis);
    static Vector3 Road(float z,float lane,float y)=>CampusTraffic.Road(z,lane,y);

    static void Surface(Transform parent,Material ink,string name,float from,float to,
        float left,float right,float height,int texture,float tile)
    {
        var corners=new[]{Road(from,left,height),Road(to,left,height),Road(to,right,height),Road(from,right,height)};
        Pavers(parent,ink,name,corners,texture,tile);
    }

    static void Pavers(Transform parent,Material ink,string name,Vector3[] corners,int texture,float tile)
    {
        var mesh=new Mesh{name=name};
        mesh.vertices=corners;
        mesh.uv=System.Array.ConvertAll(corners,p=>new Vector2(p.x/tile,p.z/tile));
        mesh.colors32=new Color32[]{new(255,255,255,255),new(255,255,255,255),new(255,255,255,255),new(255,255,255,255)};
        mesh.triangles=new[]{0,1,2,0,2,3};
        var layer=new GameObject(name){layer=8};
        layer.transform.SetParent(parent,false);
        layer.AddComponent<MeshFilter>().sharedMesh=mesh;
        layer.AddComponent<MeshRenderer>().sharedMaterial=new Material(ink){mainTexture=Resources.Load<Texture2D>("CampusModel/surface"+texture)};
    }

    internal static void Build(Transform parent,Material ink,float[] campus,float[] park)
    {
        Surface(parent,ink,"Две полосы улицы Прянишникова",-End,End,-4.75f,4.75f,.108f,13,8.5f);
        Surface(parent,ink,"Брусчатка трамвайного полотна",-End,End,-2.83f,2.83f,.115f,14,4f);
        foreach(int side in new[]{-1,1}){
            float a=side*4.76f,b=side*6.28f;
            Surface(parent,ink,side>0?"Пешеходная дорожка вдоль пруда":"Парковый тротуар",
                -End,End,Mathf.Min(a,b),Mathf.Max(a,b),.164f,14,4f);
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
            markings.Box(track,.120f,0,1.30f,.019f,End*2,"827B73");
            for(float z=-End;z<End;z+=.84f)
                markings.Box(track,.136f,z,1.1f,.018f,.14f,"746455");
            foreach(float edge in new[]{-.43f,.43f}){
                markings.Box(track+edge,.151f,0,.087f,.022f,End*2,"3D4A51");
                markings.Box(track+edge,.164f,0,.033f,.014f,End*2,"B4BFB8");
            }
            for(float z=-100;z<=100;z+=11f){
                if(Mathf.Abs(z-CampusTraffic.Crosswalk)<5 || Mathf.Abs(z-31.7f)<5)continue;
                DirectionArrow(markings,side*3.67f,z,side);
            }
        }
        // Placement in the rotated mesh is along the physical axis, so converging
        // travel directions share the same pedestrian refuge and the same ledger line.
        Crossing(markings,CampusTraffic.Crosswalk);
        Crossing(markings,31.7f);
        var pavement=markings.Build(parent,"Рельсы, бордюры и разметка",ink,Road(0,0,0));
        pavement.localRotation=Along;

        Link(parent,ink,CampusTraffic.PathPoint(CampusTraffic.Crosswalk),CampusTraffic.WalkPoint(true,0));
        Link(parent,ink,CampusTraffic.PathPoint(-10f),new Vector3(-15.55f,.17f,-9.20f),true);
        Link(parent,ink,CampusTraffic.PathPoint(31.7f),new Vector3(-14.3f,.17f,29.3f));

        var signs=new CampusPropMesh();
        AddCrossingPoles(signs,CampusTraffic.Crosswalk);
        AddCrossingPoles(signs,31.7f);
        for(int i=0;i<4;i++){
            int side=i<2?1:-1;
            bool tram=(i&1)!=0;
            AddStop(parent,ink,board,campus[i],side,tram,false);
            AddStop(parent,ink,board,park[i],side,tram,true);
        }
        signs.Build(parent,"Знаки пешеходных переходов",ink,Vector3.zero);
    }

    static void Link(Transform parent,Material ink,Vector3 from,Vector3 to,bool quay=false)
    {
        from.y=to.y=.172f;
        Vector3 flat=to-from,left=Vector3.Cross(Vector3.up,flat.normalized)*.76f;
        Pavers(parent,ink,"Ответвление тротуара",new[]{from-left,to-left,to+left,from+left},14,4f);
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
            street.Box(side*3.73f,.118f,along+side*2.4f,1.43f,.021f,.076f,"E9DAB6");
        }
    }

    static void DirectionArrow(CampusPropMesh street,float x,float z,int side)
    {
        street.Box(x,.119f,z,.084f,.018f,.69f,"B4B5A1");
        for(int row=0;row<3;row++)
            street.Box(x,.12f,z+side*(.33f+row*.085f),.34f-row*.088f,.018f,.086f,"CCC7AF");
    }

    static void AddCrossingPoles(CampusPropMesh poles,float z)
    {
        foreach(int side in new[]{-1,1}){
            Vector3 p=Road(z+side*1.4f,side*5.96f,.17f);
            poles.Box(p.x,p.y+1.1f,p.z,.07f,2.2f,.074f,"3F5C62");
            poles.Box(p.x,p.y+2.03f,p.z,.45f,.48f,.10f,"EEE0AE");
            poles.Box(p.x,p.y+2.03f,p.z-.10f,.36f,.38f,.06f,"4C7E9E");
            poles.Box(p.x,p.y+2.03f,p.z-.14f,.22f,.13f,.025f,"FCF0CF");
            poles.Box(p.x,p.y+2.14f,p.z-.14f,.073f,.07f,.025f,"FCF0CF");
        }
    }

    static void AddStop(Transform parent,Material ink,Material board,float z,int side,bool tram,bool park)
    {
        var stop=new CampusPropMesh();
        float shoulder=side*(tram?2.36f:5.53f);
        var site=Road(z,shoulder,0f);
        string accent=tram?"B2624C":"408286";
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
        stop.Box(flag-side*.068f,2.32f,signZ,.057f,.208f,.24f,"F5DEAD");
        stop.Box(flag-side*.1f,2.345f,signZ,.014f,.081f,.174f,accent);
        stop.Box(flag-side*.1f,2.24f,signZ+.06f,.014f,.045f,.055f,"293F46");
        stop.Box(flag-side*.1f,2.24f,signZ-.06f,.014f,.045f,.055f,"293F46");
        stop.Box(flag,1.35f,signZ,.07f,.49f,.455f,"C9B89B");
        for(int row=0;row<4;row++)
            stop.Box(flag-side*.039f,1.49f-row*.092f,signZ,.01f,.021f,.285f,row==0?accent:"6A7D77");
        string title=(park?"Садовая аллея":"Прянишникова")+" · "+(tram?"трамвай":"автобус");
        var shelter=stop.Build(parent,title,ink,site);
        shelter.localRotation=Along;
        if(!tram)StopSign(shelter,board,park,side);
    }

    static void StopSign(Transform shelter,Material board,bool park,int side)
    {
        float x=-side*.673f,y=2.015f,v=park?0:.5f;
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
