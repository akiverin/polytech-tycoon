using UnityEngine;

// Silhouettes and materials stay readable from the top-down street camera.
internal static class CampusRoadVehicles
{
    internal readonly struct Design
    {
        internal readonly string Name, Paint, Shadow, Glint;
        internal readonly float Length, Width, LampX, LampY;
        internal Design(string name,string paint,string shadow,string glint,float length,float width,float lampX,float lampY)
        {
            Name=name;Paint=paint;Shadow=shadow;Glint=glint;
            Length=length;Width=width;LampX=lampX;LampY=lampY;
        }
    }

    internal static readonly Design[] Designs={
        new("Седан","BC6852","8B433C","DC9773",2.42f,1.10f,.37f,.51f),
        new("Хетчбэк","D59543","9D6839","F1BC66",2.13f,1.04f,.35f,.48f),
        new("Внедорожник","557F68","375549","8FA785",2.76f,1.24f,.43f,.57f),
        new("Универсал","687FA6","495675","A3AAC4",2.81f,1.08f,.36f,.51f),
        new("Городское такси","E4AC43","9C672E","F5D078",2.50f,1.11f,.39f,.50f),
        new("Микроавтобус","73929D","506873","ABC3C0",2.72f,1.24f,.42f,.57f),
        new("Фургон доставки","44988B","356A66","91C1AB",3.19f,1.29f,.42f,.54f),
        new("Кампусный пикап","9E544E","693F40","C87F6C",2.95f,1.16f,.39f,.56f),
        new("Трактор","799848","4B6739","A9B766",2.82f,1.22f,.33f,.58f),
    };
    const string TireGlint="4B5154", Rim="9A9D88", Rail="42505A", Glass="4F707E",
        Window="729DA4", Reflection="A7C2B9", Dark="2D3C47", Bumper="6D7163";

    internal static Transform Build(int index,Transform parent,Material ink)
    {
        var d=Designs[index];
        var m=new CampusPropMesh();
        if(index==8)Tractor(m,d);
        else{
            Chassis(m,d);
            switch(index){
                case 0: Sedan(m,d,false);break;
                case 1: Hatchback(m,d);break;
                case 2: Wagon(m,d,true);break;
                case 3: Wagon(m,d,false);break;
                case 4: Sedan(m,d,true);break;
                case 5: Minibus(m,d);break;
                case 6: Delivery(m,d);break;
                case 7: Pickup(m,d);break;
            }
        }
        Lights(m,d);
        var car=m.Build(parent,d.Name,ink,Vector3.zero);
        CampusVehicleLights.Car(car,d.LampX,d.Length*.5f,d.LampY,index==8?3.5f:4.7f);
        return car;
    }

    static void Chassis(CampusPropMesh m,Design d)
    {
        float end=d.Length*.5f;
        // A pressed skirt with clipped corners follows the outline of the bumpers.
        BodyBand(m,0,.145f,.395f,d.Width-.04f,d.Length-.04f,.12f,Dark);
        BodyBand(m,.01f,.320f,.60f,d.Width,d.Length-.074f,.13f,d.Paint);
        BodyBand(m,0,.35f,.435f,d.Width+.01f,d.Length-.022f,.14f,d.Shadow);
        m.Box(0,.309f,end-.026f,d.Width-.09f,.090f,.051f,Bumper);
        m.Box(0,.309f,-end+.025f,d.Width-.06f,.090f,.050f,Rail);
        foreach(float side in new[]{-1f,1f})foreach(float z in new[]{-end*.60f,end*.57f})
            Wheel(m,side,d.Width*.48f,.205f,z,.211f,.165f,false);
    }

    static void BodyBand(CampusPropMesh mesh,float z,float bottom,float top,float width,float length,float cut,string tint)
    {
        float w=width*.5f,l=length*.5f;
        Vector3[] lid={new(-w+cut,top,z+l),new(w-cut,top,z+l),new(w,top,z+l-cut),
            new(w,top,z-l+cut),new(w-cut,top,z-l),new(-w+cut,top,z-l),
            new(-w,top,z-l+cut),new(-w,top,z+l-cut)};
        var pigment=CampusPropMesh.Ink(tint);
        mesh.Face(pigment,lid);
        for(int i=0;i<lid.Length;i++){
            Vector3 a=lid[i],b=lid[(i+1)%lid.Length],drop=Vector3.up*(bottom-top);
            float light=.77f+.10f*(b.x-a.x)/Mathf.Max(.12f,(b-a).magnitude);
            mesh.Face(pigment*light,a,b,b+drop,a+drop);
        }
    }

    static void Lights(CampusPropMesh m,Design d)
    {
        float end=d.Length*.5f;
        foreach(float side in new[]{-1f,1f}){
            m.Box(side*d.LampX,d.LampY,end+.008f,.176f,.104f,.031f,"EFE6B9");
            m.Box(side*d.LampX,d.LampY+.026f,end+.028f,.105f,.026f,.014f,"FFF0D0");
            m.Box(side*d.LampX,d.LampY-.03f,-end-.012f,.167f,.091f,.035f,"963D3F");
            m.Box(side*d.LampX,d.LampY-.017f,-end-.033f,.107f,.037f,.012f,"E18259");
        }
        m.Box(0,.435f,-end-.014f,.28f,.083f,.028f,"E3D8B1");
        m.Box(0,.436f,-end-.032f,.13f,.023f,.011f,"646963");
    }

    static readonly Vector2[] TireOutline={
        new(-.76f,1),new(.76f,1),new(.76f,.76f),new(1,.76f),new(1,-.76f),new(.76f,-.76f),
        new(.76f,-1),new(-.76f,-1),new(-.76f,-.76f),new(-1,-.76f),new(-1,.76f),new(-.76f,.76f)
    };
    static readonly Color32 TireSide=new(48,55,69,255), TireRolling=new(42,49,61,255),
        TireShoulder=new(69,75,79,255);

    internal static void Wheel(CampusPropMesh m,float side,float halfWidth,float y,float z,float radius,float depth,bool tractor)
    {
        float x=side*halfWidth;
        Vector3 Point(float face,float u,float v)=>new(x+face*depth*.5f,y+v*radius,z+u*radius);
        void Cap(float face,float left,float right,float height){
            m.Face(TireSide,Point(face,left,-height),Point(face,right,-height),
                Point(face,right,height),Point(face,left,height));
        }
        // Three adjoining rectangles cover one stepped extrusion without coplanar overlap.
        for(int bank=-1;bank<=1;bank+=2){
            Cap(bank,-.76f,.76f,1);
            Cap(bank,-1,-.76f,.76f);
            Cap(bank,.76f,1,.76f);
        }
        for(int i=0;i<TireOutline.Length;i++){
            Vector2 a=TireOutline[i],b=TireOutline[(i+1)%TireOutline.Length];
            m.Face(a.y+b.y>1.45f?TireShoulder:TireRolling,
                Point(-1,a.x,a.y),Point(-1,b.x,b.y),Point(1,b.x,b.y),Point(1,a.x,a.y));
        }
        m.Box(x+side*depth*.52f,y,z,.022f,radius*1.14f,radius*1.14f,tractor?"804E30":TireGlint);
        m.Box(x+side*depth*.58f,y,z,.019f,radius*.61f,radius*.61f,tractor?"D0AC5C":Rim);
        if(tractor){
            foreach(float step in new[]{-.53f,0,.53f}){
                m.Box(x,y+radius*.97f,z+radius*step,depth*1.13f,.037f,radius*.19f,TireGlint);
                m.Box(x+side*depth*.56f,y+radius*step,z+radius*.77f,.022f,.036f,radius*.22f,TireGlint);
            }
        }
    }

    static void Hood(CampusPropMesh m,Design d,float y,float front,float depth,float width)
    {
        float w=width*.5f,f=front+depth*.5f,r=front-depth*.5f;
        Vector3 a=new(-w,y+.069f,r),b=new(w,y+.069f,r);
        Vector3 c=new(w-.059f,y+.014f,f),e=new(-w+.059f,y+.014f,f);
        var paint=CampusPropMesh.Ink(d.Paint);
        m.Face(paint,a,b,c,e);
        Vector3 low=Vector3.down*.102f;
        m.Face(paint*.81f,a,e,e+low,a+low);m.Face(paint*.87f,b,c,c+low,b+low);
        m.Face(paint*.78f,e,c,c+low,e+low);
        // Embossed folds run along the hood; the radiator sits behind a narrow grille.
        foreach(float side in new[]{-1f,1f}){
            Vector3 rear=Vector3.Lerp(a,b,.5f+side*.36f)+Vector3.up*.003f;
            Vector3 nose=Vector3.Lerp(e,c,.5f+side*.29f)+Vector3.up*.003f;
            m.Face(CampusPropMesh.Ink(d.Glint),rear,rear+Vector3.right*.025f,nose+Vector3.right*.008f,nose);
        }
        m.Box(0,d.LampY-.016f,d.Length*.5f+.014f,width*.42f,.071f,.030f,Dark);
        m.Box(0,d.LampY-.007f,d.Length*.5f+.031f,width*.34f,.019f,.009f,Rim);
    }

    static void Cabin(CampusPropMesh m,Design d,float width,float front,float back,float baseY,float roofY,int panes)
    {
        float height=roofY-baseY, length=front-back;
        // Steeper screens on utility cabs, a longer rake on the saloon and estate.
        float rake=panes>=4 || height>.57f ? .09f : Mathf.Min(.24f,length*.18f);
        float rearRake=Mathf.Min(rake*.68f,length*.10f);
        float lowerHalf=width*.5f, upperHalf=lowerHalf-.055f;
        Vector3 Corner(float side,float station,float rise)
        {
            float near=front-rake*rise,far=back+rearRake*rise;
            return new Vector3(side*Mathf.Lerp(lowerHalf,upperHalf,rise),baseY+rise*height,Mathf.Lerp(far,near,station));
        }
        // Paint the window bands and seals directly on the sloping facets.
        void EndPane(float station)
        {
            float face=station==0?-1:1;
            Vector3 P(float x,float y,float lift)=>Corner(x,station,y)+new Vector3(0,lift*.5f,face*lift);
            m.Face(CampusPropMesh.Ink(d.Shadow),P(-1,0,0),P(1,0,0),P(1,1,0),P(-1,1,0));
            m.Face(CampusPropMesh.Ink(Dark),P(-.93f,.055f,.001f),P(.93f,.055f,.001f),P(.91f,.95f,.001f),P(-.91f,.95f,.001f));
            m.Face(CampusPropMesh.Ink(Glass),P(-.87f,.11f,.003f),P(.87f,.11f,.003f),P(.84f,.88f,.003f),P(-.84f,.88f,.003f));
            m.Face(CampusPropMesh.Ink(Window),P(-.81f,.78f,.006f),P(.59f,.78f,.006f),P(.72f,.60f,.006f),P(-.58f,.60f,.006f));
            m.Face(CampusPropMesh.Ink(Reflection),P(-.78f,.81f,.007f),P(-.30f,.81f,.007f),P(-.21f,.74f,.007f),P(-.72f,.74f,.007f));
        }
        EndPane(0);EndPane(1);
        for(int bank=-1;bank<=1;bank+=2){
            float side=bank;
            Vector3 P(float station,float y,float lift)=>Corner(side,station,y)+Vector3.right*(side*lift);
            m.Face(CampusPropMesh.Ink(d.Shadow),P(0,0,0),P(1,0,0),P(1,1,0),P(0,1,0));
            for(int i=0;i<panes;i++){
                float a=(i+.085f)/panes,b=(i+.915f)/panes;
                m.Face(CampusPropMesh.Ink(Dark),P(a,.075f,.002f),P(b,.075f,.002f),P(b,.95f,.002f),P(a,.95f,.002f));
                m.Face(CampusPropMesh.Ink(Window),P(a+.015f,.16f,.004f),P(b-.015f,.16f,.004f),P(b-.022f,.85f,.004f),P(a+.024f,.85f,.004f));
                m.Face(CampusPropMesh.Ink(Reflection),P(a+.038f,.80f,.006f),P(b-.045f,.80f,.006f),P(b-.075f,.70f,.006f),P(a+.06f,.70f,.006f));
                float z=Mathf.Lerp(back,front,a+.09f/panes);
                m.Box(side*(d.Width*.5f+.009f),baseY-.055f,z,.024f,.027f,.127f,Dark);
            }
            m.Box(side*(d.Width*.5f+.03f),baseY+.014f,front-.05f,.12f,.081f,.116f,Dark);
        }
        float roofFront=front-rake,roofBack=back+rearRake;
        float capLength=roofFront-roofBack,capCenter=(roofFront+roofBack)*.5f;
        m.Box(0,roofY+.015f,capCenter,upperHalf*2+.024f,.06f,capLength+.036f,d.Paint);
        m.Box(0,roofY+.05f,capCenter,upperHalf*2-.07f,.023f,capLength-.077f,d.Paint);
        m.Box(-upperHalf*.65f,roofY+.064f,capCenter-.01f,.038f,.009f,capLength*.76f,d.Glint);
    }

    static void Sedan(CampusPropMesh m,Design d,bool taxi)
    {
        float end=d.Length*.5f;
        Hood(m,d,.627f,end*.64f,end*.58f,d.Width*.90f);
        m.Box(0,.608f,-end*.75f,d.Width*.92f,.124f,end*.41f,d.Paint);
        Cabin(m,d,.87f,.39f,-.79f,.587f,.91f,2);
        if(!taxi)return;
        m.Box(0,1.00f,-.01f,.34f,.10f,.213f,Dark);
        m.Box(0,1.059f,-.01f,.29f,.048f,.165f,"FFF4CD");
        foreach(float side in new[]{-1f,1f})for(int i=0;i<7;i++)
            m.Box(side*.563f,.521f+(i%2)*.061f,.54f-i*.154f,.017f,.060f,.15f,Dark);
    }

    static void Hatchback(CampusPropMesh m,Design d)
    {
        Hood(m,d,.59f,.69f,.59f,.94f);
        Cabin(m,d,.92f,.37f,-.91f,.574f,1.015f,2);
        m.Box(0,.951f,-.94f,.99f,.071f,.23f,d.Shadow);
        m.Box(0,.961f,-1.043f,.70f,.019f,.035f,d.Glint);
    }

    static void Wagon(CampusPropMesh m,Design d,bool rugged)
    {
        float end=d.Length*.5f,width=d.Width;
        Hood(m,d,rugged?.717f:.629f,end*.65f,end*.55f,width*.92f);
        Cabin(m,d,width*.86f,.48f,-end+.123f,rugged?.65f:.58f,rugged?1.14f:.97f,3);
        if(!rugged){
            m.Box(0,.917f,-end+.091f,width*.90f,.045f,.17f,d.Shadow);
            return;
        }
        m.Box(0,.41f,end+.028f,.71f,.145f,.071f,"89948B");
        foreach(float side in new[]{-1f,1f}){
            m.Box(side*.40f,1.25f,-.35f,.054f,.104f,1.19f,Dark);
            foreach(float z in new[]{-end*.60f,end*.58f})
                m.Box(side*(width*.49f),.464f,z,.098f,.08f,.53f,Dark);
        }
        foreach(float z in new[]{-.85f,-.34f,.14f})m.Box(0,1.26f,z,.86f,.039f,.041f,Bumper);
    }

    static void Minibus(CampusPropMesh m,Design d)
    {
        m.Box(0,.665f,-.13f,1.225f,.477f,2.38f,d.Paint);
        Cabin(m,d,1.14f,1.15f,-1.272f,.726f,1.211f,4);
        m.Box(0,.72f,1.291f,1.08f,.18f,.09f,d.Glint);
        foreach(float side in new[]{-1f,1f}){
            m.Box(side*.623f,.635f,-.077f,.018f,.087f,2.46f,"D5D5B6");
            m.Box(side*.62f,.557f,-.52f,.018f,.15f,.031f,d.Shadow);
        }
        m.Box(0,1.31f,-.52f,.49f,.107f,.60f,"BAC5B2");
    }

    static void Delivery(CampusPropMesh m,Design d)
    {
        Cabin(m,d,1.11f,1.48f,.302f,.608f,1.11f,1);
        m.Box(0,.677f,1.51f,1.15f,.105f,.12f,d.Glint);
        m.Box(0,.892f,-.614f,1.237f,1.02f,1.82f,"C8B690");
        m.Box(0,1.42f,-.62f,1.27f,.10f,1.927f,"E7D2A6");
        m.Box(0,.89f,-1.542f,1.08f,.90f,.054f,"DAC39B");
        m.Box(0,.89f,-1.574f,.042f,.89f,.019f,"826C59");
        foreach(float side in new[]{-1f,1f}){
            m.Box(side*.626f,1.02f,-.55f,.031f,.34f,1.37f,"93866F");
            m.Box(side*.644f,1.05f,-.55f,.021f,.23f,1.25f,d.Paint);
            m.Box(side*.656f,1.063f,-.67f,.013f,.061f,.75f,"DBDBA9");
            foreach(float y in new[]{.72f,1.17f})m.Box(side*.49f,y,-1.584f,.084f,.064f,.042f,"7A7764");
        }
    }

    static void Pickup(CampusPropMesh m,Design d)
    {
        Hood(m,d,.648f,.96f,.79f,1.02f);
        Cabin(m,d,.975f,.59f,-.38f,.589f,.999f,2);
        m.Box(0,.597f,-.921f,1.12f,.10f,1.06f,"524A44");
        foreach(float side in new[]{-1f,1f})m.Box(side*.50f,.711f,-.923f,.15f,.22f,1.07f,d.Paint);
        m.Box(0,.713f,-1.44f,1.12f,.22f,.09f,d.Shadow);
        m.Box(-.13f,.744f,-.82f,.47f,.27f,.49f,"9C805E");
        m.Box(-.13f,.889f,-.82f,.50f,.048f,.53f,"C3AB76");
        m.Box(.23f,.735f,-1.21f,.31f,.23f,.32f,"697462");
    }

    static void Tractor(CampusPropMesh m,Design d)
    {
        m.Box(0,.39f,.09f,.65f,.24f,2.53f,Dark);
        Cabin(m,d,.875f,.27f,-.81f,.78f,1.56f,1);
        m.Box(0,1.641f,-.278f,1.07f,.117f,1.09f,d.Glint);
        Hood(m,d,.678f,.79f,1.165f,.76f);
        m.Box(0,.553f,1.02f,.70f,.275f,.694f,d.Paint);
        m.Box(0,.486f,1.419f,.70f,.145f,.047f,Rail);
        m.Box(0,.44f,-1.35f,.76f,.145f,.21f,d.Paint);
        for(int bars=0;bars<5;bars++)m.Box((bars-2)*.072f,.545f,1.455f,.026f,.137f,.022f,Dark);
        m.Box(-.29f,1.02f,.50f,.075f,.70f,.075f,Dark);
        m.Box(-.29f,1.38f,.49f,.09f,.049f,.12f,Bumper);
        m.Box(.29f,1.75f,-.64f,.17f,.12f,.16f,"E39440");
        m.Box(.295f,1.802f,-.635f,.083f,.031f,.078f,"F9C777");
        foreach(float side in new[]{-1f,1f}){
            Wheel(m,side,.53f,.432f,-.83f,.441f,.211f,true);
            Wheel(m,side,.40f,.262f,.92f,.272f,.161f,true);
            m.Box(side*.47f,.866f,-.823f,.245f,.09f,.885f,d.Paint);
            m.Box(side*.48f,.81f,-1.223f,.215f,.124f,.113f,d.Shadow);
            m.Box(side*.50f,.49f,.18f,.215f,.069f,.29f,Bumper);
            m.Box(side*.51f,.621f,.18f,.19f,.069f,.255f,Dark);
        }
    }
}
