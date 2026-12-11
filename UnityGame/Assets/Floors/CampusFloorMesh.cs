using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Opaque faces, repeating point-sampled grain and an explicit four-tone lighting ramp.
// One mesh per floor keeps the complete T-shaped plan inexpensive on WebGL.
internal sealed partial class CampusFloorMesh
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Vector2> architectural = new();
    int wallIndex,roomIndex;
    float luminous;
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    static readonly Dictionary<string,Color> Palette = new Dictionary<string,Color>();
    static readonly int CutawaysProperty=Shader.PropertyToID("_CampusCutaways");
    static readonly int WallHeightsProperty=Shader.PropertyToID("_CampusWallHeights");
    static readonly float[] appliedWallHeights=new float[64];
    static bool cutawaysOn;
    FloorFootprint section;
    readonly float[] tone = {1f,.77f,.87f,.82f,.90f};

    internal static void ApplyCutaways(float[] heights=null)
    {
        if(heights!=null){
            for(int i=0;i<heights.Length;i++){
                if(heights[i]==appliedWallHeights[i])continue;
                System.Array.Copy(heights,appliedWallHeights,heights.Length);
                Shader.SetGlobalFloatArray(WallHeightsProperty,appliedWallHeights);
                break;
            }
        }
        bool enable=heights!=null;
        if(cutawaysOn==enable)return;
        cutawaysOn=enable;
        Shader.SetGlobalInt(CutawaysProperty,enable?1:0);
    }

    public static Material CreateMaterial()
    {
        var mat = new Material(Resources.Load<Shader>("Plans/CampusFloorInk"));
        mat.SetTexture("_LiftInlays",Resources.Load<Texture2D>("Plans/LiftInlays"));
        mat.SetTexture("_PropAtlas",CampusSelectedModels.Palette);
        mat.mainTexture=CampusPropMesh.SurfacePrint;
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

    void Prop(string id,Vector3 position,float yaw,Vector3 scale)
    {
        var model=CampusSelectedModels.Model(id);
        var points=model.vertices;
        var rotation=Quaternion.Euler(0,yaw,0);
        int first=vertices.Count;
        foreach(var point in points){
            var p=position+rotation*Vector3.Scale(point,scale);
            vertices.Add(section.Local(p.x,p.y,p.z));
            architectural.Add(new Vector2(0,-5));
        }
        uv.AddRange(model.uv);
        colors.AddRange(model.colors32);
        foreach(int index in model.triangles)indices.Add(first+index);
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float w,float h,CampusFinish finish=CampusFinish.Mineral)
    {
        int n=vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        if(luminous>=-1 && a.y==b.y && a.y==c.y && a.y==d.y){
            // Daylight patches and contact strips share the underlying floor's texels.
            uv.Add(new Vector2(a.x,a.z)); uv.Add(new Vector2(b.x,b.z));
            uv.Add(new Vector2(c.x,c.z)); uv.Add(new Vector2(d.x,d.z));
        }else{
            uv.Add(Vector2.zero); uv.Add(new Vector2(w,0)); uv.Add(new Vector2(w,h)); uv.Add(new Vector2(0,h));
        }
        // The room's tall wall, including its window frame, is lowered as one piece.
        int cutIndex=0;
        if(wallIndex>0){
            var local=Quaternion.Inverse(section.Rotation)*((a+b+c+d)*.25f-section.Position);
            if(Mathf.Abs(local.z-section.depth*.5f)<.22f)cutIndex=wallIndex;
        }
        color.a=(float)finish*.25f;
        for (int i=0;i<4;i++) {colors.Add(color);architectural.Add(new Vector2(cutIndex,luminous));}
        indices.Add(n); indices.Add(n+2); indices.Add(n+1); indices.Add(n); indices.Add(n+3); indices.Add(n+2);
    }

    void Box(float x,float y,float z,float w,float h,float d,string tint,float yaw=0,CampusFinish finish=CampusFinish.Enamel)
    {
        if (w<=0 || d<=0 || h<=0) return;
        Color col=Ink(tint);
        var p=section.Local(x,y-h*.5f,z);
        Quaternion orientation=section.Rotation;
        if(yaw!=0)orientation*=Quaternion.Euler(0,yaw,0);
        var right=orientation*Vector3.right*(w*.5f);
        var fwd=orientation*Vector3.forward*(d*.5f);
        var up=Vector3.up*h;
        var a=p-right-fwd; var b=p+right-fwd; var c=p+right+fwd; var e=p-right+fwd;
        Quad(a+up,b+up,c+up,e+up,col*tone[0],w,d,finish);
        Quad(a,b,b+up,a+up,col*tone[1],w,h,finish);
        Quad(c,e,e+up,c+up,col*tone[2],w,h,finish);
        Quad(e,a,a+up,e+up,col*tone[3],d,h,finish);
        Quad(b,c,c+up,b+up,col*tone[4],d,h,finish);
    }

    void Chair(float x,float z,bool flip=false,float depthScale=1)
    {
        void Part(float xx,float y,float zz,float width,float height,float depth,string tint)
            => Box(xx,y,z+(zz-z)*depthScale,width,height,depth*depthScale,tint);
        float rear=flip?.13f:-.13f;
        Part(x,.305f,z,.30f,.065f,.29f,"273E48");
        Part(x,.347f,z-.01f,.284f,.032f,.255f,flip?"AD7B54":"62958A");
        Part(x,.337f,z-rear,.265f,.021f,.029f,flip?"D6A579":"88B3A1");
        for (int side=-1;side<=1;side+=2){
            float leg=x+side*.115f;
            Part(leg,.23f,z-rear,.033f,.15f,.038f,"314955");
            Part(leg,.367f,z+rear,.033f,.418f,.042f,"314955");
            Part(leg,.242f,z,.038f,.032f,.248f,"4A5E63");
            Part(leg,.165f,z-rear,.045f,.021f,.052f,"253845");
        }
        // A bent, two-piece back leaves a working handhold. Its top flares past the posts.
        float backZ=z+rear*depthScale, rake=Mathf.Sign(rear)*.042f*depthScale;
        Vector3 Back(float dx,float y,float inset)=>section.Local(x+dx,y,
            backZ+rake*(y-.43f)/.18f+inset);
        void Slat(float bottom,float top,float foot,float crown,string tint)
        {
            float lip=Mathf.Sign(rear)*.032f*depthScale;
            Vector3 a=Back(-foot,bottom,0),b=Back(foot,bottom,0),c=Back(crown,top,0),d=Back(-crown,top,0);
            Vector3 e=Back(-foot,bottom,lip),f=Back(foot,bottom,lip),g=Back(crown,top,lip),h=Back(-crown,top,lip);
            Color finish=Ink(tint);
            Quad(a,b,c,d,finish,.27f,top-bottom,CampusFinish.Timber);
            Quad(f,e,h,g,finish*.89f,.27f,top-bottom,CampusFinish.Timber);
            Quad(d,c,g,h,finish*1.12f,.29f,.033f,CampusFinish.Timber);
            Quad(a,d,h,e,finish*.77f,.04f,top-bottom);
            Quad(b,f,g,c,finish*.84f,.04f,top-bottom);
        }
        Slat(.439f,.525f,.120f,.145f,flip?"AD7B54":"50857C");
        Slat(.552f,.61f,.143f,.125f,flip?"CE9969":"78A294");
    }

    void Table(float x,float z,float w,float d)
    {
        Box(x,.626f,z,w,.071f,d,"946C49");
        Box(x,.665f,z,w+.009f,.023f,d+.01f,"D5AD76",finish:CampusFinish.Timber);
        Box(x,.562f,z,w-.126f,.065f,Mathf.Max(.12f,d-.11f),"887556");
        for(int side=-1;side<=1;side+=2){
            float leg=x+side*(w*.5f-.09f);
            Box(leg,.383f,z,.056f,.409f,Mathf.Min(.125f,d*.4f),"53625A");
            Box(leg,.186f,z,.068f,.047f,d*.83f,"465650");
        }
    }

    // A single laminate sheet bends over a chamfered front edge. The inset corners
    // clear the two steel side frames without changing the walking or seating footprint.
    void FittedDesktop(float x,float z,float width,float depth,Color face,Color edge,CampusFinish finish)
    {
        float w=width*.5f,d=depth*.5f,cut=Mathf.Min(.075f,depth*.23f);
        Vector3 P(float dx,float dz,float h=.68f)=>section.Local(x+dx,h,z+dz);
        Vector3[] top={P(-w+cut,-d),P(w-cut,-d),P(w,-d+cut),P(w,d),P(-w,d),P(-w,-d+cut)};
        Quad(top[5],top[2],top[3],top[4],face,width,depth-cut,finish);
        Quad(top[0],top[1],top[2],top[5],face,width,cut,finish);
        for(int i=0;i<top.Length;i++){
            Vector3 a=top[i],b=top[(i+1)%top.Length],lower=Vector3.down*.075f;
            Quad(a+lower,b+lower,b,a,edge*(i<2?.92f:.82f),Vector3.Distance(a,b),.075f,finish);
        }
    }

    void ClassroomDesk(Studio subject,float x,float z,float width,float depth,int interior)
    {
        bool lab=subject==Studio.Computing || subject==Studio.Engineering;
        string wood=lab?"A3BAB2":interior==2?"E4B26E":"D3AC78";
        string edge=lab?"406C73":"906649";
        // Paired steel legs and a recessed modesty rail read clearly behind the seated sprites.
        FittedDesktop(x,z,width,depth,Ink(wood),Ink(edge),lab?CampusFinish.Enamel:CampusFinish.Timber);
        Box(x,.495f,z+depth*.32f,width-.17f,.17f,.035f,lab?"385560":"776050");
        float foot=depth*.35f;
        for(int side=-1;side<=1;side+=2){
            float leg=x+side*(width*.5f-.072f);
            Strut(new Vector3(leg,.18f,z-foot),new Vector3(leg,.60f,z+.023f),.048f,"405B60");
            Strut(new Vector3(leg,.18f,z+foot),new Vector3(leg,.60f,z+.023f),.048f,"344C59");
            Box(leg,.168f,z,.073f,.032f,depth*.84f,"304453");
        }
        // An open wire book shelf stays above the knees on the far half of the desk.
        float shelf=z+depth*.11f;
        for(int rail=0;rail<3;rail++)
            Box(x,.49f,shelf+rail*.042f,width-.18f,.021f,.017f,"85938A");
        Box(x,.485f,shelf-.01f,width-.16f,.034f,.025f,"62766E");
    }

    void ClassroomContact(float x,float z,float width,float depth,string tint,float y)
    {
        // A stepped silhouette below the furniture keeps feet grounded without an extra draw pass.
        Color color=Ink(tint);
        float l=x-width*.5f,r=x+width*.5f,n=z-depth*.5f,f=z+depth*.5f;
        void Strip(float a,float b,float start,float end)
        {
            Quad(section.Local(a,y,start),section.Local(b,y,start),section.Local(b,y,end),section.Local(a,y,end),color,b-a,end-start);
        }
        Strip(l+.052f,r-.052f,n,n+.043f);
        Strip(l,r,n+.043f,f-.043f);
        Strip(l+.052f,r-.052f,f-.043f,f);
    }

    void Mat(float x,float z,float w,float d,string tint)
    {
        Box(x,.162f,z,w,.008f,d,tint,finish:CampusFinish.Cloth);
    }
    void Books(float x,float z,float w)
    {
        Box(x,.72f,z,w,1.08f,.31f,"987352",finish:CampusFinish.Timber);
        string[] cloth={"BC7862","698D90","BFA56C","70864F","835F59"};
        for (int row=0;row<3;row++)
        {
            float y=.30f+row*.36f;
            Box(x,y,z-.09f,w+.045f,.055f,.44f,"DBB98B",finish:CampusFinish.Timber);
            int count=Mathf.Max(1,Mathf.FloorToInt(w/.16f));
            for (int i=0;i<count;i++){
                float xx=x-w*.5f+.09f+i*.155f;
                Box(xx,y+.13f,z-.19f,.113f,.19f+.028f*((i+row)%3),.15f,cloth[(i+2*row)%cloth.Length]);
                if((i+row)%3==0)Box(xx,y+.169f,z-.268f,.071f,.020f,.012f,"D7BA83");
            }
        }
    }

    public static Vector3 Seat(CampusRoom room,int index)
    {
        if(room.IsHall)return HallSeat(room,index);
        float column=index%4-1.5f;
        float x=column*Mathf.Min(.68f,room.width*.21f)+Mathf.Sign(column)*.055f;
        float weight=Mathf.InverseLerp(1.70f,3,room.depth);
        float z=index/4==0?Mathf.Lerp(-room.depth*.5f+.37f,-.66f,weight):
            Mathf.Lerp(room.depth*.5f-.55f,.45f,weight);
        return new Vector3(x,0,z);
    }

    internal static float ClassroomFurnitureDepth(CampusRoom room)=>Mathf.Lerp(.70f,1,Mathf.InverseLerp(1.70f,3,room.depth));

    internal static Rect StudentBench(CampusRoom room,int pair,bool workshop)
    {
        Vector3 a=Seat(room,pair), b=Seat(room,pair+1);
        float x=(a.x+b.x)*.5f, depthScale=ClassroomFurnitureDepth(room);
        float width=Mathf.Min(workshop?1.055f:Mathf.Min(1.07f,room.width*.38f),2*Mathf.Abs(x)-.38f);
        float depth=(workshop?.45f:.42f)*depthScale;
        float z=a.z+(workshop?.405f:.383f)*depthScale;
        return new Rect(x-width*.5f,z-depth*.5f,width,depth);
    }

    // The main corridor runs along Z only in the stem of the T plan. The
    // cafeteria also spans both classroom rows, at the end of the V plan.
    public static bool SideDoor(CampusRoom room) =>
        (room.id.StartsWith("2-") && room.z < -4) || room.kind=="canteen";

    public static int DoorSide(CampusRoom room)
    {
        if (SideDoor(room)) return room.x>0 ? -1 : 1;
        float offset = (Quaternion.Inverse(room.Rotation) * room.Position).z;
        return offset >= 0 ? -1 : 1;
    }

    internal static Vector3 CorridorAt(FloorPlan plan,float x,float lane,float y=.17f)
    {
        if(plan.building!=1 || x>=0)return new Vector3(x,y,lane);
        var wing=plan.slabs[0];
        var axis=wing.Rotation*Vector3.right;
        return new Vector3(x,y,wing.z+(x-wing.x)*axis.z/axis.x+lane);
    }

    enum Studio { Seminar, Computing, Print, Design, Broadcast, Engineering }
    static readonly string[] Titles = {
        "Семинарная аудитория", "Компьютерный класс", "Мастерская печати",
        "Студия дизайна", "Медиастудия", "Инженерная лаборатория"
    };
    static readonly string[] Accents = {"3B6C62","3D6F8F","A85945","AF6E49","66527B","417773"};
    static readonly string[] ClassSurfaces={"D6B38B","B6C3CC","C8B2A0","D4B498","BBB4CA","ACBDB4"};
    static readonly string[] ClassSeams={"BB9873","9CAEB9","AB9584","BC9A83","9E96AE","94AAA1"};
    static readonly string[] ClassContacts={"BE9F7D","9EAEB6","B7A092","BF9E82","A7A0B2","99AEA3"};

    static Studio Specialty(CampusRoom room, int floor)
    {
        int suffix = 0;
        foreach (char c in room.code)
            if (c >= '0' && c <= '9') suffix = (suffix * 10 + c - '0') % 100;
        if (floor == 8) return suffix % 2 == 0 ? Studio.Computing : Studio.Engineering;
        if (floor == 6) return suffix % 2 == 0 ? Studio.Broadcast : Studio.Print;
        if (floor == 4) return suffix % 2 == 0 ? Studio.Design : Studio.Computing;
        return (Studio)((suffix + 5) % 6);
    }

    public static string RoomType(CampusRoom room, int floor) =>
        CampusStudios.For(room.Key)?.Name ?? (room.kind == "class" ? Titles[(int)Specialty(room,floor)] : room.name);

    void Octagon(float x,float y,float z,float radius,float height,string tint)
    {
        Color color=Ink(tint);
        Vector3 bottom=section.Local(x,y-height*.5f,z), up=Vector3.up*height;
        Vector3 a=section.Rotation*new Vector3(radius,0,0);
        for (int i=1;i<=8;i++)
        {
            float angle=i*Mathf.PI/4;
            Vector3 b=section.Rotation*new Vector3(radius*Mathf.Cos(angle),0,radius*Mathf.Sin(angle));
            Quad(bottom+a,bottom+b,bottom+b+up,bottom+a+up,color*(.75f+.16f*Mathf.Cos(angle-.65f)),radius,height);
            Quad(bottom+up,bottom+a+up,bottom+b+up,bottom+up,color,radius,radius);
            a=b;
        }
    }

    // Square-section struts also form table lamps, equipment handles and studio tripods.
    void Strut(Vector3 from,Vector3 to,float size,string tint)
    {
        Vector3 axis=(to-from).normalized;
        Vector3 side=Vector3.Cross(axis, Mathf.Abs(axis.y)>.9f ? Vector3.forward : Vector3.up).normalized*size*.5f;
        Vector3 depth=Vector3.Cross(axis,side).normalized*size*.5f;
        Vector3 a=from-side-depth,b=from+side-depth,c=from+side+depth,d=from-side+depth;
        Vector3 shift=to-from;
        a=section.Local(a.x,a.y,a.z); b=section.Local(b.x,b.y,b.z);
        c=section.Local(c.x,c.y,c.z); d=section.Local(d.x,d.y,d.z);
        shift=section.Rotation*shift;
        Color col=Ink(tint);
        Quad(a,b,b+shift,a+shift,col*.78f,size,shift.magnitude);
        Quad(b,c,c+shift,b+shift,col*.90f,size,shift.magnitude);
        Quad(c,d,d+shift,c+shift,col*.84f,size,shift.magnitude);
        Quad(d,a,a+shift,d+shift,col*.73f,size,shift.magnitude);
        Quad(a+shift,b+shift,c+shift,d+shift,col,size,size);
    }

    void Monitor(float x,float surface,float z,bool bright)
    {
        Box(x,surface+.027f,z,.21f,.046f,.14f,"526267");
        Box(x,surface+.12f,z,.045f,.17f,.044f,"718183");
        Box(x,surface+.29f,z,.43f,.28f,.065f,"384D55");
        Box(x,surface+.29f,z-.036f,.37f,.22f,.01f,bright?"85BEBA":"7394A4");
        Box(x-.05f,surface+.32f,z-.044f,.19f,.032f,.009f,"D3E5D4");
        Box(x-.092f,surface+.26f,z-.044f,.11f,.017f,.009f,"CBDBC8");
        Box(x,surface+.021f,z-.16f,.31f,.033f,.10f,"CBD4CA");
    }

    void DeskLamp(float x,float surface,float z)
    {
        Octagon(x,surface+.018f,z,.093f,.035f,"B29A64");
        Strut(new Vector3(x,surface+.023f,z),new Vector3(x+.028f,surface+.27f,z),.035f,"A58B5B");
        Box(x+.03f,surface+.265f,z-.045f,.23f,.083f,.15f,"477C72");
        Box(x+.03f,surface+.218f,z-.045f,.18f,.018f,.12f,"F5DEA1");
    }

    void Equipment(Studio studio,float x,float z,int tier)
    {
        switch (studio)
        {
            case Studio.Seminar:
                // A teaching atlas on a brass meridian stand.
                Table(x,z,.56f,.40f);
                Octagon(x,.713f,z,.12f,.06f,"88754E");
                Strut(new Vector3(x,.72f,z),new Vector3(x+.055f,.84f,z),.046f,"AD935E");
                Octagon(x+.032f,.89f,z,.125f,.12f,"779C9A");
                Octagon(x+.032f,.967f,z,.09f,.04f,"8AA6A1");
                Box(x+.045f,.91f,z-.113f,.095f,.065f,.025f,"A1B079");
                break;
            case Studio.Computing:
                // Server tower with inset ventilation and amber disk indicators.
                Box(x,.57f,z,.41f,.84f,.35f,"506470");
                Box(x,.58f,z-.185f,.34f,.76f,.032f,"394E59");
                for (int i=0;i<5;i++){
                    Box(x,.31f+i*.12f,z-.208f,.26f,.061f,.027f,"718388");
                    Box(x+.083f,.31f+i*.12f,z-.225f,.022f,.025f,.012f,"E8BE72");
                }
                break;
            case Studio.Print:
                Box(x,.37f,z,.68f,.42f,.47f,"4C6F70");
                Box(x,.62f,z,.76f,.12f,.55f,"C6BF9E");
                for (int s=-1;s<=1;s+=2) Box(x+s*.23f,.79f,z,.10f,.25f,.40f,"567F80");
                Box(x,.81f,z-.06f,.47f,.14f,.22f,"384E54");
                Box(x,.74f,z-.23f,.36f,.023f,.33f,"ECE5CF");
                for (int i=0;i<3;i++) Box(x-.1f+i*.09f,.758f,z-.27f,.064f,.012f,.10f,
                    i==0?"76A8A9":i==1?"CA8084":"D9B967");
                break;
            case Studio.Design:
                for (int s=-1;s<=1;s+=2)
                    Strut(new Vector3(x+s*.22f,.16f,z-.11f),new Vector3(x+s*.07f,1.08f,z+.08f),.055f,"A67D54");
                Strut(new Vector3(x,.16f,z+.23f),new Vector3(x,1f,z+.065f),.053f,"927354");
                Box(x,.82f,z,.54f,.48f,.05f,"EEE4C8");
                Box(x-.1f,.79f,z-.029f,.19f,.19f,.018f,"C68764");
                Box(x+.08f,.89f,z-.029f,.15f,.155f,.018f,"73988E");
                Box(x,.58f,z-.028f,.59f,.04f,.12f,"A07A50");
                break;
            case Studio.Broadcast:
                for (int arm=0;arm<3;arm++){
                    float a=arm*Mathf.PI*2/3;
                    Strut(new Vector3(x+Mathf.Cos(a)*.23f,.16f,z+Mathf.Sin(a)*.23f),
                        new Vector3(x,.86f,z),.035f,"586568");
                }
                Box(x,.95f,z,.29f,.22f,.37f,"425760");
                Box(x,.98f,z-.215f,.16f,.145f,.14f,"33474F");
                Box(x,.98f,z-.29f,.104f,.10f,.012f,"7BADAB");
                Box(x-.02f,1.104f,z,.19f,.067f,.18f,"596F71");
                break;
            case Studio.Engineering:
                Box(x,.32f,z,.65f,.30f,.44f,"638481");
                Box(x,.49f,z,.70f,.06f,.49f,"C2B999");
                Octagon(x-.13f,.555f,z,.12f,.12f,"667778");
                Vector3 joint=new Vector3(x-.04f,.88f,z);
                Strut(new Vector3(x-.13f,.59f,z),joint,.11f,"D4A45F");
                Strut(joint,new Vector3(x+.19f,.79f,z-.055f),.083f,"D0A05C");
                Box(x-.04f,.87f,z,.14f,.14f,.13f,"5B7777");
                Box(x+.19f,.76f,z-.055f,.09f,.12f,.09f,"4D6467");
                break;
        }
        if (tier==2) DeskLamp(x-.23f,.67f,z-.06f);
    }

    void SubjectDesk(Studio subject,float x,float z,int upgrades)
    {
        const float top=.684f;
        switch(subject){
            case Studio.Seminar:
                // Open atlas, binding, facing-page coastlines and a brass reading lamp.
                Box(x,top,z,.279f,.022f,.177f,"665541");
                for(int side=-1;side<=1;side+=2)
                    Box(x+side*.065f,top+.018f,z,.128f,.017f,.16f,"E8DAB6");
                Box(x-.062f,top+.03f,z+.015f,.074f,.013f,.047f,"719687");
                Box(x+.05f,top+.031f,z-.035f,.055f,.012f,.064f,"7D9D89");
                if(upgrades>0)DeskLamp(x+.21f,top,z+.04f);
                break;
            case Studio.Computing:
                Monitor(x,top,z+.065f,true);
                Box(x+.185f,top+.024f,z-.114f,.058f,.028f,.086f,"5A6867");
                if(upgrades>0){
                    Box(x+.194f,top+.095f,z+.11f,.062f,.068f,.094f,"425D62");
                    Box(x+.194f,top+.14f,z+.11f,.042f,.025f,.061f,"AAC1B1");
                }
                break;
            case Studio.Print:
                Box(x,top+.035f,z,.275f,.044f,.2f,"E8D9B6");
                for(int i=0;i<3;i++)Box(x-.08f+i*.077f,top+.066f,z,.062f,.017f,.14f,
                    i==0?"459B9D":i==1?"BD6A70":"D29D4D");
                if(upgrades>0){Box(x+.21f,top+.048f,z,.077f,.086f,.073f,"597F85");Box(x+.21f,top+.104f,z,.068f,.026f,.064f,"E6C795");}
                break;
            case Studio.Design:
                Box(x,top+.02f,z,.257f,.022f,.197f,"AB8F65");
                Box(x,top+.038f,z,.225f,.014f,.175f,"EADFC9");
                Box(x-.035f,top+.05f,z,.091f,.016f,.085f,"CF7957");
                Box(x+.058f,top+.05f,z+.033f,.072f,.016f,.05f,"629A95");
                if(upgrades>0){
                    Octagon(x+.19f,top+.048f,z+.045f,.055f,.092f,"83644F");
                    for(int i=0;i<3;i++)Box(x+.157f+i*.024f,top+.123f+i*.011f,z+.045f,.014f,.119f,.014f,
                        i==0?"D57C5E":i==1?"668C9D":"DDB879");
                }
                break;
            case Studio.Broadcast:
                Box(x,top+.021f,z,.278f,.035f,.188f,"405B60");
                for(int j=0;j<4;j++){
                    Box(x-.095f+j*.059f,top+.045f,z-.015f,.017f,.012f,.085f,"71918C");
                    Box(x-.095f+j*.059f,top+.061f,z-.040f+(j%3)*.025f,.029f,.019f,.029f,j==3?"E2A56C":"D5DAC2");
                }
                if(upgrades>0){
                    Octagon(x+.20f,top+.018f,z,.056f,.032f,"556362");
                    Strut(new Vector3(x+.2f,top+.03f,z),new Vector3(x+.17f,top+.16f,z),.023f,"536367");
                    Octagon(x+.16f,top+.185f,z,.038f,.084f,"344D56");
                }
                break;
            case Studio.Engineering:
                Box(x,top+.026f,z,.247f,.035f,.164f,"467767");
                for(int j=0;j<3;j++){
                    Box(x-.074f+j*.062f,top+.054f,z+.013f,.033f,.021f,.064f,"384F53");
                    Box(x-.074f+j*.062f,top+.061f,z-.045f,.025f,.025f,.021f,j==2?"D88350":"C3B779");
                }
                if(upgrades>0){Box(x+.185f,top+.092f,z,.122f,.16f,.12f,"B79A67");Box(x+.185f,top+.126f,z-.066f,.077f,.055f,.014f,"8DBEB1");}
                break;
        }
    }

    void FacultyBoard(Studio studio,float x,float z,float width,int equipment)
    {
        string accent=Accents[(int)studio];
        float margin=width*.34f;
        if(studio==Studio.Design || studio==Studio.Print){
            for(int i=0;i<3;i++){
                float sx=x+(i-1)*width*.22f;
                Box(sx,1.04f,z-.065f,width*.16f,.25f,.017f,"E6DDC5");
                Box(sx,1.051f,z-.078f,width*.115f,.135f,.015f,i==0?"D88264":i==1?"71A39B":"E2BB73");
            }
        }else if(studio==Studio.Broadcast || studio==Studio.Engineering){
            float old=.995f;
            for(int i=0;i<8;i++){
                float height=1.006f+.069f*Mathf.Sin(i*(studio==Studio.Broadcast?1.66f:.86f));
                float sx=x-margin+i*width*.09f;
                Strut(new Vector3(sx,old,z-.082f),new Vector3(sx+width*.09f,height,z-.082f),.017f,"E3BC75");
                old=height;
            }
        }else{
            for(int i=0;i<4;i++){
                float xx=x+margin*.08f+i*width*.085f;
                float yy=.98f+i*.045f+(i%2)*.031f;
                Box(xx,yy,z-.07f,.041f,.041f,.023f,"D5B46C");
                if(i>0)Strut(new Vector3(xx-width*.085f,yy-.045f+(i%2==0?.031f:-.031f),z-.07f),new Vector3(xx,yy,z-.07f),.013f,"ADC9BB");
            }
        }
        if(equipment>0){
            Box(x,1.32f,z-.014f,width+.085f,.059f,.083f,"485B5A");
            Box(x,1.348f,z-.039f,width*.82f,.014f,.052f,"EBCC88");
        }
        if(equipment>1){
            Box(x-margin,1.39f,z-.069f,.22f,.078f,.105f,"445C60");
            Box(x-margin-.068f,1.39f,z-.13f,.043f,.043f,.019f,accent);
        }
    }

    void Classroom(CampusRoom r,RoomProgress rec,int floor)
    {
        var studio=Specialty(r,floor);
        float w=r.width,d=r.depth,back=d*.5f;
        float boardWidth=Mathf.Min(1.38f,w*.34f);
        // Keep the doorway and the center aisle open even when the rear wall faces the hall.
        float bx=!SideDoor(r) && DoorSide(r)>0 ? w*.29f : 0;
        float bz=back-.075f;
        wallIndex=roomIndex;
        Box(bx,1.026f,bz+.006f,boardWidth+.105f,.59f,.073f,"524C44");
        Box(bx,1.025f,bz-.019f,boardWidth+.063f,.54f,.052f,"B68A51");
        Box(bx,1.025f,bz-.034f,boardWidth,.49f,.026f,rec.interior>=2?"DFE8DD":"304A4C");
        string chalk=rec.interior>=2?"738E89":"D0D9BE";
        for (int n=0;n<3;n++) Box(bx-boardWidth*.23f,1.14f-n*.085f,bz-.051f,boardWidth*(.28f-.045f*n),.021f,.014f,chalk);
        Box(bx+boardWidth*.18f,1.02f,bz-.051f,.033f,.18f,.014f,chalk);
        Box(bx+boardWidth*.22f,.94f,bz-.051f,.17f,.02f,.014f,chalk);
        Box(bx,.75f,bz-.04f,boardWidth+.10f,.045f,.10f,"CDA676");
        for(int i=0;i<3;i++)
            Box(bx-boardWidth*.29f+i*.105f,.782f,bz-.108f,.070f,.016f,.037f,i==0?"EBDAB7":i==1?"D69A64":"88AF9F");
        FacultyBoard(studio,bx,bz,boardWidth,rec.equipment);
        if(studio==Studio.Seminar && w>=3.9f && DoorSide(r)<0){
            float chart=w*.26f;
            Box(chart,1.10f,bz,.39f,.48f,.039f,"99754C");
            Box(chart,1.10f,bz-.024f,.35f,.44f,.020f,"EFDDB4");
            Box(chart,1.24f,bz-.041f,.28f,.043f,.014f,"A96548");
            Box(chart-.052f,1.13f,bz-.041f,.09f,.088f,.014f,"83A99C");
            Box(chart+.003f,1.09f,bz-.041f,.077f,.095f,.014f,"78988E");
            Box(chart+.067f,1.15f,bz-.041f,.055f,.063f,.014f,"BDAB70");
            Box(chart, .98f,bz-.041f,.22f,.021f,.014f,"B7A58B");
        }
        wallIndex=0;
        for (int i=0;i<rec.Seats;i+=2)
        {
            var a=Seat(r,i); var b=Seat(r,i+1);
            var bench=StudentBench(r,i,false);
            float center=bench.center.x,dz=bench.center.y;
            float deskWidth=bench.width,deskDepth=bench.height;
            float chairDepth=ClassroomFurnitureDepth(r);
            string contact=ClassContacts[(int)studio];
            ClassroomContact(center+.025f,dz-.002f,deskWidth+.075f,deskDepth+.06f,contact,.164f);
            ClassroomContact(a.x+.024f,a.z-.015f,.36f,.354f*chairDepth,contact,.166f);
            ClassroomContact(b.x+.024f,b.z-.015f,.36f,.354f*chairDepth,contact,.166f);
            ClassroomDesk(studio,center,dz,deskWidth,deskDepth,rec.interior);
            Chair(a.x,a.z,depthScale:chairDepth); Chair(b.x,b.z,depthScale:chairDepth);
            SubjectDesk(studio,a.x,dz,rec.equipment);
            if(studio==Studio.Computing || studio==Studio.Broadcast)SubjectDesk(studio,b.x,dz,rec.equipment);
            else{
                Box(b.x,.689f,dz,.19f,.032f,.14f,Accents[(int)studio]);
                Box(b.x+.006f,.711f,dz-.005f,.146f,.015f,.111f,"E3D8BA");
                Box(b.x,.722f,dz+.032f,.134f,.014f,.039f,Accents[(int)studio]);
            }
        }
        // Installation alcove at the east corner; instructor uses the west side.
        if(d>=2.45f)Equipment(studio,w*.5f-.46f,back-.32f,rec.interior);
        // Put floor equipment opposite a side door and keep it on desktops in shallow rooms.
        if(d>=2.45f && rec.equipment>=2 && w>3.7f){
            float side=SideDoor(r) && DoorSide(r)>0?-1:1;
            float sx=side*(w*.5f-.365f),sz=back-1.10f;
            Table(sx,sz,.54f,.392f);
            SubjectDesk(studio,sx,sz,rec.equipment);
        }
        if (rec.interior>=1){
            float x=-w*.5f+.19f;
            Octagon(x,.32f,back-.20f,.13f,.28f,"B17D58");
            Octagon(x,.55f,back-.20f,.15f,.21f,"75936D");
            Octagon(x+.075f,.69f,back-.20f,.107f,.14f,"94AA73");
            Box(bx+boardWidth*.39f,1.41f,bz,.21f,.20f,.05f,"AC8B61");
            Box(bx+boardWidth*.39f,1.41f,bz-.03f,.15f,.14f,.018f,"F3E4C5");
            Box(bx+boardWidth*.39f,1.43f,bz-.046f,.02f,.065f,.012f,"5C6E65");
        }
        if (rec.interior>=2){
            Box(bx,1.37f,bz-.02f,boardWidth+.10f,.075f,.14f,"677F7D");
            Box(bx+.22f,1.055f,bz-.05f,.24f,.13f,.016f,"8CB3AD");
        }
    }

    // The animation and furnishings share these anchors. The centre line provides
    // an unobstructed aisle from the doorway to the back pair of tables.
    static readonly Vector2[] lunchLine={
        new(-.33f,-2.24f),new(.22f,-2.24f),new(.77f,-2.24f),new(1.32f,-2.24f),
        new(1.66f,-1.60f),new(1.12f,-1.03f),new(.48f,-1.03f),new(-.16f,-1.03f)
    };
    public static Vector3 DiningTill(CampusRoom room,int counter=0) => room.Local(-.90f,.17f,-2.35f);
    internal static int LastDiningSlot=>lunchLine.Length-1;
    public static Vector3 DiningQueue(CampusRoom room,int rank)
    {
        var p=lunchLine[Mathf.Clamp(rank,0,lunchLine.Length-1)];
        return room.Local(p.x,.17f,p.y);
    }
    internal static Vector2 LunchSeat(int i)
    {
        int table=i/2;
        float x=(table%2==0?-.94f:.94f)+(i%2==0?-.29f:.29f);
        return new Vector2(x,table<2?2.32f:.85f);
    }
    internal static Rect DiningTable(int firstChair)
    {
        var chair=LunchSeat(firstChair);
        return new Rect(chair.x+.29f-.50f,chair.y+.38f-.25f,1,.50f);
    }

    public static Vector3 DiningSeat(CampusRoom room,int seat)
    {
        var p=LunchSeat(seat);
        return room.Local(p.x,.17f,p.y);
    }
    public static Vector3 DiningSeatApproach(CampusRoom room,int seat)
    {
        var p=LunchSeat(seat);
        return room.Local(p.x,.17f,p.y-.32f);
    }

    void ServingPot(float x,float z,bool second)
    {
        Octagon(x,.91f,z,.176f,.10f,"466563");
        Octagon(x,.959f,z,.19f,.032f,"D4DECD");
        Octagon(x,.976f,z,.15f,.019f,second?"79A973":"BF7634");
        for (int i=0;i<4;i++){
            float a=(i+.17f)*1.6f;
            Box(x+.071f*Mathf.Cos(a),.988f,z+.067f*Mathf.Sin(a),.034f,.015f,.033f,second?"D5BC67":"E6AF60");
        }
        for(int side=-1;side<=1;side+=2)Box(x+side*.20f,.926f,z,.062f,.034f,.062f,"617C77");
    }

    internal const float TrayReturnX=1.96f;

    void CanteenWall(float w,float d)
    {
        float rear=d*.5f-.085f;
        wallIndex=roomIndex;
        Box(0,.486f,rear+.035f,w-.10f,.63f,.05f,"67998A");
        Box(0,.825f,rear+.023f,w-.10f,.055f,.066f,"EBBA75");
        for (int i=0;i<13;i++)
            Box(-w*.45f+i*w*.075f,.49f,rear+.001f,.014f,.57f,.017f,"85AC98");
        for (int side=-1;side<=1;side+=2)
            Window(side*w*.345f,rear,1.08f);

        // A low patterned tile dado wraps the dining wall below the cutaway.
        wallIndex=0;
        float edge=-w*.5f+.052f;
        Box(edge,.398f,0,.063f,.39f,d-.12f,"648E80");
        Box(edge+.01f,.596f,0,.073f,.041f,d-.14f,"D5B879");
        for(int i=0;i<22;i++)
            Box(edge+.039f,.40f,-d*.47f+i*d*.045f,.017f,.35f,.021f,"8AAE98");

        // A self-supporting illustrated board stands just behind the chef's station.
        float z=.17f;
        Box(edge+.11f,.88f,z,.075f,1.34f,.78f,"836849");
        for(int face=-1;face<=1;face+=2){
            float panel=edge+.11f+face*.045f,ink=panel+face*.018f;
            Box(panel,1.11f,z,.02f,.65f,.67f,"325952");
            for(int row=0;row<3;row++){
                float y=1.28f-.17f*row;
                Box(ink,y,z+face*.17f,.025f,.072f,.12f,row==0?"E9A962":row==1?"D38363":"8AB2A2");
                Box(ink,y,z-face*.076f,.025f,.029f,.228f,"DDD0AD");
                Box(ink,y-.047f,z-face*.102f,.025f,.014f,.15f,"ACC2AA");
            }
        }
        // Tray return stays outside the doorway, within arm's reach of the final route point.
        float x=TrayReturnX;
        Box(x,.426f,.73f,.41f,.49f,.31f,"526D64");
        Box(x,.69f,.73f,.46f,.052f,.365f,"D2BC8E");
        for(int i=0;i<4;i++){
            Box(x,.73f+i*.022f,.73f,.31f,.021f,.23f,"5C8279");
            Box(x,.743f+i*.022f,.618f,.30f,.012f,.02f,"B2C7AA");
        }
        for(int end=-1;end<=1;end+=2){
            Box(end*(w*.5f-.19f),.168f,1.90f,.14f,.014f,2.94f,"D1BD91");
            for(int j=0;j<7;j++)
                Box(end*(w*.5f-.19f),.178f,.57f+j*.415f,.089f,.012f,.093f,j%2==0?"74998A":"F0D8A5");
        }
    }

    void Canteen(CampusRoom r,RoomProgress rec)
    {
        float w=r.width,d=r.depth;
        const float bar=-1.49f;
        int menu=rec.menu,service=rec.service;
        CanteenWall(w,d);
        // Keep the new counter in the footprint used by the cook and checkout routes.
        Prop("canteen-counter",new Vector3(bar,.158f,-1.64f),90,new Vector3(1.02f,.77f,.60f));
        // Even the first canteen has a hand-lettered day's menu with dish symbols.
        float mz=d*.5f-.085f;
        wallIndex=roomIndex;
        Box(-.32f,1.23f,mz,1.28f,.47f,.083f,"8F6547");
        Box(-.32f,1.23f,mz-.057f,1.17f,.38f,.024f,"345E56");
        for(int i=0;i<3;i++){
            float xx=-.69f+i*.35f;
            Box(xx,1.20f,mz-.078f,.16f,.075f,.024f,i>menu?"678475":"EFD1A0");
            Box(xx,1.26f,mz-.08f,.22f,.032f,.025f,i>menu?"678475":"E3B779");
            Box(xx-.043f,1.325f,mz-.08f,.028f,.073f,.023f,i>menu?"678475":"E2CB9E");
        }
        wallIndex=0;
        if(menu>0)ServingPot(bar,-2.70f,true);
        if(menu>1){
            Box(bar,.9f,-.62f,.47f,.072f,.30f,"D9B184");
            for(int i=0;i<4;i++){
                float xx=bar+(i%2-.5f)*.18f,zz=-.62f+(i/2-.5f)*.13f;
                Octagon(xx,.97f,zz,.07f,.061f,"B26949");Octagon(xx,1.008f,zz,.062f,.027f,"EAC7A5");
            }
        }
        if(service>1){
            Box(-1.73f,.56f,-3.29f,.59f,.74f,.39f,"8B5546");
            Box(-1.73f,.96f,-3.29f,.59f,.073f,.43f,"D1AF87");
            Box(-1.73f,1.065f,-3.29f,.317f,.15f,.25f,"3D625D");
            Octagon(-1.73f,1.22f,-3.29f,.109f,.17f,"AD8051");
        }
        for(int i=0;i<rec.DiningSeats;i+=2){
            var left=LunchSeat(i);var right=LunchSeat(i+1);
            Rect table=DiningTable(i);
            float x=table.center.x,z=table.center.y;
            Table(x,z,table.width-.01f,table.height-.01f);
            Box(x,.687f,z,.17f,.020f,.44f,"A05742");
            for(int j=0;j<4;j++)Box(x,.702f,z-.15f+j*.095f,.164f,.012f,.018f,"DEC28E");
            Octagon(x-.34f,.731f,z+.14f,.065f,.106f,"B77852");
            Octagon(x-.34f,.806f,z+.14f,.06f,.06f,"658B61");
            Octagon(x-.367f,.85f,z+.14f,.035f,.055f,"8BAB6E");
            Box(x,.74f,z+.07f,.095f,.084f,.09f,"98B3A1");
            Box(x,.81f,z+.07f,.057f,.069f,.049f,"D5CCA9");
            Chair(left.x,left.y);Chair(right.x,right.y);
        }
        for(int i=0;i<lunchLine.Length;i++){
            var p=lunchLine[i];Mat(p.x,p.y,.17f,.035f,"B79564");
        }
        // Narrow standing counters keep staff lunch places separate from the students' table queue.
        for(int side=-1;side<=1;side+=2){
            float x=side*1.98f;
            Box(x,.86f,2.38f,.26f,.078f,2.43f,"BC8961");
            Box(x,.903f,2.38f,.28f,.024f,2.47f,"E7BE81");
            for(int j=0;j<4;j++){
                float z=1.42f+j*.61f;
                Box(x,.933f,z,.13f,.032f,.13f,"4C817F");
                Octagon(x,.987f,z,.051f,.10f,j%2==0?"E2BC73":"E19C7A");
            }
        }
        // Floor inlay divides the serving lane from the sunlit lunch tables.
        Mat(0,.27f,w-.23f,.025f,"6C9181");
        Mat(0,.33f,w-.23f,.014f,"DFBD87");
    }

    void Washroom(float w,float d,int tier)
    {
        for (int i=-1;i<=1;i+=2)
        {
            float x=i*w*.24f,z=d*.25f;
            Box(x,.55f,z+.16f,w*.24f,.40f,.16f,"D5E0D3");
            Octagon(x,.32f,z-.08f,.165f,.24f,"DFE6D8");
            Octagon(x,.454f,z-.08f,.185f,.056f,"F5EEDB");
            Octagon(x,.486f,z-.08f,.11f,.013f,"A6BEB9");
        }
        Box(0,.61f,d*.23f,.065f,.83f,d*.42f,"A1B5A7");
        float sx=w*.32f,sz=-d*.24f;
        Box(sx,.62f,sz,.38f,.12f,.29f,"EBEAD9");
        Box(sx,.68f,sz-.01f,.23f,.018f,.16f,"AFCCC7");
        Box(sx+.12f,.75f,sz,.032f,.13f,.032f,"7D9691");
        if (tier>=1) {
            Box(w*.46f,.95f,sz,.058f,.49f,.43f,"B9C9BD");
            Box(w*.43f,.95f,sz,.018f,.40f,.34f,"A0BCBF");
            Box(sx,.39f,sz,.31f,.34f,.23f,"7F9D90");
        }
        if (tier>=2) {
            Box(-w*.45f,.86f,sz,.12f,.26f,.22f,"CFDBCE");
            Box(-w*.38f,.81f,sz,.02f,.045f,.17f,"819998");
            Box(-w*.46f,.64f,d*.29f,.08f,.045f,.54f,"A9AEA0");
            Octagon(-w*.35f,.33f,sz-.24f,.12f,.34f,"78958C");
        }
    }

    void Cloakroom(float w,float d,int tier,int storage)
    {
        string[] coats={"996952","557E83","BE9768","6E8468","9C6965","62728B"};
        float front=d*.075f, back=d*.414f, mid=(front+back)*.5f;
        int perRack=3+storage;
        for(int rack=0;rack<6;rack++){
            float x=(rack-2.5f)*w*.15f;
            for(int end=0;end<2;end++){
                float z=end==0?front:back;
                Box(x,.204f,z,.44f,.083f,.12f,"607C78");
                Box(x,.688f,z,.054f,.90f,.054f,"74928B");
            }
            Box(x,1.14f,mid,.069f,.056f,back-front+.086f,"647F79");
            for(int hook=0;hook<perRack;hook++){
                float z=Mathf.Lerp(front+.082f,back-.08f,(hook+.5f)/perRack);
                int pattern=rack*3+hook;
                float length=.43f+.055f*(pattern%3);
                string cloth=coats[(rack+hook*2)%coats.Length];
                Box(x,1.081f,z,.026f,.089f,.024f,"CFB087");
                Box(x,1.035f,z,.30f,.032f,.037f,"B79C73");
                Box(x,1.026f-length*.5f,z,.30f,length,.093f,cloth,finish:CampusFinish.Cloth);
                Box(x-.161f,.888f,z,.075f,.22f,.087f,cloth,-6,CampusFinish.Cloth);
                Box(x+.165f,.885f,z,.074f,.228f,.087f,cloth,6,CampusFinish.Cloth);
                Box(x+.022f,.858f,z-.050f,.021f,.23f,.014f,"796F62");
            }
            if(tier>=2){
                Box(x,1.215f,front,.17f,.11f,.05f,"4B827D");
                for(int mark=0;mark<1+rack%3;mark++)
                    Box(x-.036f+mark*.037f,1.219f,front-.029f,.017f,.049f,.016f,"E3C990");
            }
        }

        for(int side=-1;side<=1;side+=2){
            float x=side*w*.24f,z=-d*.35f;
            Box(x,.53f,z,w*.32f,.73f,.54f,tier==0?"927458":"759692");
            Box(x,.93f,z,w*.33f,.08f,.62f,"D2AE80");
            Box(x,.57f,z-.285f,w*.31f,.074f,.023f,"D7C498");
            Box(x+side*.30f,.988f,z,.28f,.021f,.22f,"E8D5A9");
            if(tier>=1){
                Box(x,.392f,-d*.073f,w*.23f,.10f,.26f,"C09D72");
                Box(x,.27f,-d*.073f,w*.17f,.16f,.16f,"678583");
            }
        }
        Mat(0,-d*.16f,.76f,.58f,"9EAB92");
    }

    void ReadingRunner(float w,float d)
    {
        float length=w*.79f,depth=Mathf.Min(.77f,d*.125f);
        Mat(0,0,length,depth,"769489");
        for(int side=-1;side<=1;side+=2)
            Box(0,.169f,side*depth*.38f,length-.08f,.006f,.033f,"DDC89A");
        for(int i=-5;i<=5;i++)
            Box(i*length*.084f,.171f,0,.068f,.006f,.076f,"ACC2A4");
    }

    void ArchiveDisplay(float x,float z)
    {
        // Flat files hold oversize prints. A tilted exhibition rack shows two illustrated covers.
        Box(x,.42f,z,1.23f,.51f,.46f,"83644B");
        for(int i=0;i<3;i++){
            Box(x,.254f+i*.148f,z-.232f,1.17f,.128f,.029f,"B28B60");
            Box(x,.267f+i*.148f,z-.261f,.172f,.030f,.033f,"E0C89B");
        }
        Box(x,.69f,z,1.30f,.065f,.52f,"D6AE78");
        for(int i=0;i<2;i++){
            float xx=x+(i-.5f)*.48f;
            Box(xx,.92f,z+.06f,.34f,.42f,.07f,i==0?"557A78":"AF6D50");
            Box(xx,.973f,z+.018f,.23f,.17f,.025f,i==0?"CFB87D":"DDBB82");
            Box(xx-.034f,.972f,z+.001f,.093f,.116f,.016f,i==0?"7C9F91":"C17557");
            Box(xx,.803f,z+.012f,.20f,.014f,.022f,"DAC9A7");
        }
    }

    void LibraryPlanter(float x,float z)
    {
        Octagon(x,.378f,z,.18f,.39f,"AD805C");
        Octagon(x,.564f,z,.195f,.076f,"D3AB74");
        for(int i=0;i<5;i++){
            float a=i*2.39f,dx=.12f*Mathf.Cos(a),dz=.12f*Mathf.Sin(a);
            float h=.69f+.04f*i;
            Strut(new Vector3(x,.58f,z),new Vector3(x+dx,h,z+dz),.028f,"5B7A58");
            Octagon(x+dx,h+.038f,z+dz,.088f,.10f,i%2==0?"739A70":"8FA46B");
        }
    }

    void Library(CampusRoom r,RoomProgress rec)
    {
        float w=r.width,d=r.depth;
        bool digital=r.x<0; // Wing at the pond-side chevron's left end.
        if(digital){
            for(int row=0;row<2;row++)for(int col=0;col<2;col++){
                float x=(col-.5f)*w*.40f,z=(row==0?-1:1)*d*.26f;
                float desk=Mathf.Min(2.40f,w*.28f);
                Table(x,z,desk,.69f);
                for(int seat=-1;seat<=1;seat+=2){
                    float sx=x+seat*desk*.245f;
                    Chair(sx,z-.52f);Monitor(sx,.68f,z+.04f,true);
                    if(rec.equipment>0)Box(sx+.24f,.72f,z,.092f,.063f,.11f,"52666A");
                }
                if(rec.interior>0)DeskLamp(x,.68f,z+.12f);
                if(rec.interior>1){
                    // Cork-lined carrels, a cable channel and personal reading lights.
                    Box(x,.860f,z+.294f,desk,.36f,.050f,"698C86");
                    Box(x,1.05f,z+.292f,desk+.035f,.038f,.072f,"BDAB7C");
                    Box(x-desk*.21f,.865f,z+.259f,.195f,.142f,.018f,"DECBA2");
                    Box(x-desk*.21f,.878f,z+.245f,.134f,.023f,.011f,"8B9F84");
                }
            }
            if(rec.equipment>1)Equipment(Studio.Computing,-w*.43f,d*.38f,0);
            wallIndex=roomIndex;
            for(int i=-1;i<=1;i++)Window(i*w*.27f,d*.5f-.069f,1.58f);
            wallIndex=0;
            ReadingRunner(w,d);
            if(rec.interior>1){
                ArchiveDisplay(-w*.38f,d*.42f);
                LibraryPlanter(w*.38f,d*.395f);
            }
            return;
        }
        // Banks run on either side of a through-aisle. Keep a low foreground profile.
        for(int i=0;i<3;i++)for(int j=0;j<2;j++){
            float x=(i-1)*w*.26f,z=(j==0?.23f:-.22f)*d;
            float span=w*.18f;
            Books(x,z,span);
            for(int s=-1;s<=1;s+=2)Box(x+s*(span*.5f-.042f),.72f,z-.05f,.075f,1.12f,.39f,"785839");
            Box(x,1.274f,z-.02f,span+.11f,.058f,.43f,"BC8959");
            Box(x,1.309f,z,span*.21f,.035f,.09f,"C7A261");
        }
        if(rec.interior>0){
            Table(-w*.36f,-d*.40f,1.14f,.48f);DeskLamp(-w*.36f,.68f,-d*.40f);
        }
        if(rec.equipment>0){
            Table(w*.34f,-d*.41f,1.1f,.45f);Monitor(w*.34f,.68f,-d*.41f,true);
        }
        ReadingRunner(w,d);
        Prop("library-nook",new Vector3(0,.155f,d*.5f-.48f),180,new Vector3(.92f,.77f,.90f));
        if(rec.interior>1){
            LibraryPlanter(w*.40f,d*.41f);
            LibraryPlanter(-w*.40f,d*.41f);
        }
    }
    // The panels and the geometric detailing live in the regular floor batch.
    // The cutaway car samples the same artwork, so both depictions have the same livery.
    internal static Rect LiftArtUV(bool second,bool tile)
    {
        float x=second?64f:0f;
        return Rect.MinMaxRect((x+.5f)/128f,(tile?.5f:24.5f)/64f,(x+63.5f)/128f,(tile?23.5f:63.5f)/64f);
    }

    void LiftInlay(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool second,bool tile)
    {
        int first=uv.Count;
        luminous=-4f;
        Quad(a,b,c,d,Color.white,1,1);
        luminous=0;
        var rect=LiftArtUV(second,tile);
        uv[first]=rect.min;uv[first+1]=new Vector2(rect.xMax,rect.yMin);
        uv[first+2]=rect.max;uv[first+3]=new Vector2(rect.xMin,rect.yMax);
    }

    void LiftReadout(float y,float z,float facing,int floor,bool second)
    {
        Box(0,y,z,.47f,.20f,.052f,"334954");
        string digit=Numerals[Mathf.Clamp(floor,0,9)];
        const float px=.022f;
        // Pixels sit flush with the enamel board. The number indicates the current floor.
        float face=z+facing*.028f;
        string led=second?"AFE8C7":"FFE4A0";
        for(int i=0;i<digit.Length;i++){
            if(digit[i]!='1')continue;
            float x=-facing*(.039f+(i%3-1)*px),h=y+(2-i/3)*px;
            Quad(section.Local(x-px*.5f,h-px*.5f,face),section.Local(x+px*.5f,h-px*.5f,face),
                section.Local(x+px*.5f,h+px*.5f,face),section.Local(x-px*.5f,h+px*.5f,face),Ink(led),.02f,.02f);
        }
        Box(facing*.093f,y+.005f,face,.077f,.021f,.005f,led);
        Box(facing*.093f,y+.030f,face,.034f,.028f,.005f,led);
    }

    void Elevator(CampusRoom room,int level)
    {
        float w=room.width,mid=-room.depth*.12f,back=mid-.49f,front=mid+.49f;
        bool second=room.id.EndsWith("-b",System.StringComparison.Ordinal);
        string accent=second?"75AEA4":"D3A071",stripe=second?"A7D1B7":"EACA91";
        Box(0,.177f,mid,w*.90f,.045f,1.08f,"4D6469");
        float fx=w*.39f;
        LiftInlay(section.Local(-fx,.201f,front),section.Local(fx,.201f,front),
            section.Local(fx,.201f,back),section.Local(-fx,.201f,back),second,true);
        // Corridor sill, two inset tracks and the bevel under the open leaves.
        Box(0,.194f,front+.10f,w*.86f,.04f,.18f,"9AA79E");
        for(int i=0;i<2;i++)Box(0,.217f,front+.056f+i*.059f,w*.76f,.008f,.016f,"4F696C");
        Box(0,.243f,back,w*.86f,.085f,.13f,"4B6468");

        // The bank is seen from both sides of the cutaway. On the outer face a pair
        // of pocket doors carries a continuous enamel mural, split at the gasket.
        Box(0,.879f,back,w*.86f,1.348f,.115f,"415B62");
        Box(0,.856f,back-.07f,w*.78f,1.219f,.043f,"90A59E");
        for(int side=-1;side<=1;side+=2){
            float x=side*w*.197f;
            Box(x,.800f,back-.098f,w*.375f,.995f,.026f,side<0?"9FB3A8":"ACBDB1");
            Box(x,.456f,back-.117f,w*.36f,.170f,.015f,side<0?"71938E":"82A09A");
        }
        float mural=w*.342f,z=back-.115f;
        LiftInlay(section.Local(-mural,.588f,z),section.Local(mural,.588f,z),
            section.Local(mural,1.223f,z),section.Local(-mural,1.223f,z),second,false);
        Box(0,.82f,z-.008f,.023f,1.013f,.012f,"455F62");
        Box(0,1.256f,z,w*.69f,.026f,.018f,stripe);
        Box(0,1.462f,back,w*.90f,.12f,.18f,"456068");
        Box(0,1.527f,back,w*.88f,.030f,.16f,"A8B5A7");
        LiftReadout(1.405f,back-.106f,-1,level,second);

        // A warm rail and a glass inset face the occupied side of the cabin.
        Box(0,1.084f,back+.063f,w*.66f,.49f,.034f,"496473");
        Box(0,1.10f,back+.085f,w*.60f,.395f,.018f,"8DAAA6");
        Box(-w*.106f,1.216f,back+.098f,w*.31f,.027f,.009f,"C6D3BE");
        Box(-w*.19f,1.180f,back+.098f,w*.13f,.021f,.009f,"ACBDB1");
        foreach(float side in new[]{-1f,1f}){
            float x=side*w*.408f;
            Box(x,.52f,mid,.072f,.66f,1.01f,"557477");
            Box(x,.861f,mid,.082f,.035f,.99f,"CAD0B4");
            Box(x,1.145f,back+.19f,.065f,.55f,.32f,"77918E");
            Box(x,.877f,front,.123f,1.36f,.11f,"526B70");
            Box(x,1.052f,front+.058f,.082f,.93f,.019f,accent);
            Box(x,.875f,back-.045f,.084f,1.34f,.134f,"698481");
            Box(side*w*.309f,.715f,back+.107f,.044f,.058f,.11f,"5A7476");
        }
        Box(0,.748f,back+.166f,w*.70f,.047f,.045f,"CFC5A6");
        Box(0,1.49f,front,w*.89f,.13f,.15f,"3D565F");
        Box(0,1.558f,front,w*.87f,.035f,.14f,accent);
        Box(0,1.425f,front-.01f,w*.54f,.018f,.084f,"F5E0AF");
        LiftReadout(1.49f,front+.08f,1,level,second);
        float call=w*.408f;
        Box(call,.82f,front+.077f,.11f,.235f,.029f,"3B5359");
        Box(call,.845f,front+.096f,.049f,.052f,.015f,stripe);
    }

    void Staircase(CampusRoom room,int floor)
    {
        const float h=CampusStairs.Level, front=CampusStairs.Start, run=CampusStairs.Tread;
        const float rise=CampusStairs.Rise, lane=CampusStairs.Lane;
        float back=front-CampusStairs.Steps*run;
        Box(0,h-.053f,(front+room.depth*.5f)*.5f,room.width-.10f,.106f,room.depth*.5f-front,"C9B89B");
        if(floor==1)Box(lane,h-.045f,(front+back)*.5f,1.30f,.09f,front-back,"BFB092");
        if(floor==4)Box(-lane,h-.045f,(front+back)*.5f,1.30f,.09f,front-back,"BFB092");
        for(int bank=0;bank<2;bank++){
            bool up=bank==0;
            if(up && floor==4 || !up && floor==1)continue;
            float x=up?-lane:lane, slope=up?rise:-rise;
            for(int step=0;step<CampusStairs.Steps;step++){
                float top=h+(step+1)*slope,z=front-(step+.5f)*run;
                Box(x,top-.10f,z,1.22f,.20f,run+.009f,"9F9C91");
                Box(x,top-.027f,z+run*.40f,1.22f,.054f,.054f,"C6C1AE");
                foreach(float side in new[]{-.589f,.589f}){
                    Box(x+side*.88f,top+.001f,z,.158f,.028f,run,"8F5145");
                    Box(x+side,top+.255f,z,.032f,.53f,.035f,"343C3B");
                    Box(x+side,top+.54f,z,.064f,.053f,run+.015f,"A16B43");
                }
            }
            Box(x,h+slope*CampusStairs.Steps-.09f,(back-room.depth*.5f)*.5f,1.24f,.18f,back+room.depth*.5f,"B4ADA0");
        }
        foreach(float x in new[]{-1.27f,1.27f}){
            Box(x,.48f,front+.10f,.054f,.62f,.057f,"383B39");
            Box(x,.79f,front+.10f,.088f,.063f,.086f,"A16B43");
        }
    }

    void ServiceImprovements(CampusRoom r,RoomProgress rec)
    {
        if(rec.equipment==0)return;
        float w=r.width,d=r.depth;
        if(r.kind=="wc"){
            // Wall-mounted fittings leave the turning space in front of the basins open.
            float x=w*.445f,z=-d*.24f;
            Box(x,.86f,z-.21f,.09f,.225f,.173f,"6C968D");
            Box(x-.05f,.812f,z-.21f,.025f,.055f,.095f,"D3D7C5");
            if(rec.equipment>=2){
                Box(x,.93f,z+.26f,.12f,.29f,.22f,"C6D9CB");
                Box(x-.073f,.818f,z+.26f,.024f,.070f,.15f,"607F79");
            }
        }else if(r.kind=="cloak"){
            float x=-w*.32f,z=-d*.39f;
            Box(x,.52f,z,.51f,.68f,.36f,"836647");
            Box(x,.891f,z,.566f,.063f,.42f,"C9A975");
            Box(x,.985f,z,.21f,.129f,.16f,"4C6565");
            if(rec.equipment>=2)Monitor(x,.922f,z,true);
        }
    }

    void UnpackedCarton(CampusRoom room,int floor,float x,float z)
    {
        const float h=.405f;
        Box(x,.272f,z,.30f,.22f,.28f,"9F8566");
        Box(x,.393f,z,.264f,.025f,.241f,"574E46");
        var card=Ink("CCB18A");
        Vector3 P(float dx,float y,float dz)=>section.Local(x+dx,y,z+dz);
        Quad(P(-.15f,h,-.14f),P(.15f,h,-.14f),P(.15f,.34f,-.21f),P(-.15f,.34f,-.21f),card,.3f,.095f);
        Quad(P(-.15f,h,.14f),P(.15f,h,.14f),P(.15f,.46f,.19f),P(-.15f,.46f,.19f),card*.87f,.3f,.09f);
        Quad(P(-.15f,h,-.14f),P(-.15f,h,.14f),P(-.205f,.48f,.14f),P(-.205f,.48f,-.14f),card*.92f,.28f,.09f);
        var subject=Specialty(room,floor);
        if(subject==Studio.Print || subject==Studio.Design){
            // Rolled sheets for the printing and drawing studios.
            for(int i=0;i<3;i++){
                float rollX=x+(i-1)*.067f,rollZ=z+(i%2)*.045f;
                float height=.092f+i*.055f;
                Octagon(rollX,h+height*.5f,rollZ,.035f,height,"E0CCA3");
                Octagon(rollX,h+height+.001f,rollZ,.018f,.004f,"74644F");
            }
        }else{
            for(int i=0;i<3;i++){
                float fileX=x+(i-1)*.071f,height=.11f+.045f*(i%2);
                Box(fileX,h+height*.5f,z,.049f,height,.175f,i==0?Accents[(int)subject]:"869287",finish:CampusFinish.Cloth);
                Box(fileX,h+height,z,.032f,.012f,.149f,"E8DABB");
            }
        }
    }

    void Fixtures(CampusRoom r,RoomProgress rec,int floor)
    {
        float w=r.width,d=r.depth;
        if(r.kind=="lift"){ Elevator(r,floor); return; }
        if(r.kind=="stairs"){ Staircase(r,floor); return; }
        var workshop=CampusStudios.For(r.Key);
        if(workshop!=null && rec!=null){Workshop(r,workshop.Craft,rec);return;}
        if(rec==null){
            if (r.kind!="blank"){
                float x=-w*.5f+.45f,z=d*.32f;
                Box(x,.37f,z,.43f,.42f,.39f,"B8A183");
                Box(x,.59f,z,.085f,.018f,.39f,"DBCCAA");
                Box(x,.38f,z-.202f,.16f,.09f,.015f,"DFD7BB");
                if(r.kind=="class"){
                    UnpackedCarton(r,floor,x+.37f,z+.07f);
                    PackingStencil(r,floor);
                    if(workshop!=null)WorkshopSign(r,workshop.Craft,false);
                }
            }
            return;
        }
        switch(r.kind){
            case "class":
                if(r.IsHall)LectureHall(r,rec);
                else Classroom(r,rec,floor);
                break;
            case "library": Library(r,rec); break;
            case "canteen": Canteen(r,rec); break;
            case "wc": Washroom(w,d,rec.interior); break;
            case "cloak": Cloakroom(w,d,rec.interior,rec.equipment); break;
        }
        ServiceImprovements(r,rec);
    }

    void Window(float x,float z,float width)
    {
        Box(x,1.169f,z,width+.043f,.505f,.052f,"58666A");
        Box(x,1.174f,z-.029f,width,.473f,.022f,"C6C4B7");
        float halfPane=(width-.060f)*.5f;
        float face=z-.049f;
        var left=section.Local(x-halfPane,.966f,face);
        var right=section.Local(x+halfPane,.966f,face);
        var up=Vector3.up*.410f;
        // Continue the view outside across neighbouring lights in the same room.
        float skyStart=left.x*.73f+left.z*.41f;
        int first=uv.Count;
        luminous=-2;
        Quad(left,right,right+up,left+up,Color.white,width,1);
        for(int i=first;i<first+4;i++)uv[i]+=Vector2.right*skyStart;
        luminous=0;
        float sash=x+(x>=0?1:-1)*width*.12f;
        float opener=(x+(x>=0?1:-1)*halfPane+sash)*.5f;
        Box(sash,1.171f,z-.062f,.025f,.422f,.018f,"C6CBC0");
        Box(opener,1.251f,z-.063f,Mathf.Abs(opener-sash)*2,.023f,.019f,"B7C2BE");
        Box(sash,1.139f,z-.078f,.043f,.015f,.024f,"687778");
        Box(x,.919f,z-.055f,width+.067f,.049f,.140f,"D3C0A2");
    }

    static readonly string[] Numerals={
        "111101101101111","010110010010111","111001111100111","111001111001111","101101111001001",
        "111100111001111","111100111101111","111001010010010","111101111101111","111101111001111"
    };

    // An enamel door plate stays readable on close-up even when floating labels are off.
    void NumberPlate(CampusRoom room,float side,float span,float gap,bool lateral,string accent)
    {
        if(room.kind!="class")return;
        int n=Mathf.Min(5,room.code.Length);
        float px=.0195f,wide=(n*4+2)*px;
        float along=Mathf.Min(span*.5f-wide*.55f,gap*.5f+wide*.64f);
        float x=lateral?side*(room.width*.5f+.061f):along;
        float z=lateral?along:side*(room.depth*.5f+.061f);
        float face=.019f;
        Box(x,.405f,z,lateral?face:wide,.148f,lateral?wide:face,accent);
        for(int pos=0;pos<n;pos++){
            int d=room.code[pos]-'0';
            if(d<0 || d>9)continue;
            string glyph=Numerals[d];
            for(int j=0;j<15;j++){
                if(glyph[j]!='1')continue;
                float shift=(pos*4+j%3-(n*4-2)*.5f)*px;
                float dx=lateral?x+side*.013f:x-side*shift;
                float dz=lateral?z+side*shift:z+side*.013f;
                Box(dx,.445f-j/3*px,dz,lateral?.014f:px*.92f,px*.92f,lateral?px*.92f:.014f,"F5E8BC");
            }
        }
    }

    void PackingStencil(CampusRoom room,int floor)
    {
        // Department colours on the moving crates distinguish the locked rooms without furnishing them.
        var category=Specialty(room,floor);
        float x=-room.width*.5f+.45f,z=room.depth*.32f;
        Box(x,.395f,z-.204f,.17f,.07f,.018f,Accents[(int)category]);
        for(int i=0;i<1+(int)category%3;i++)
            Box(x-.05f+i*.045f,.395f,z-.216f,.019f,.04f,.011f,"F0DEB8");
    }

    void Walls(CampusRoom r,bool opened,int floor)
    {
        float w=r.width,d=r.depth;
        float doorSide=r.VerticalAccess?1:DoorSide(r);
        string plaster=opened?"E7D7B5":"C8C5B7";
        var studio=CampusStudios.For(r.Key);
        string accent=r.IsHall?"776169":studio!=null?WorkshopPaint[(int)studio.Craft]:r.kind=="class"?Accents[(int)Specialty(r,floor)]:r.kind=="canteen"?"688F70":r.kind=="wc"?"72A0A3":"8C8573";
        bool sideDoor=SideDoor(r);
        bool libraryDoor=r.bend!=0 && r.kind=="library";
        float span=sideDoor?d:w;
        float gap=Mathf.Min(r.kind=="stairs"?1.43f:r.IsHall?1.39f:.91f,span*.53f),wing=(span-gap)*.5f;
        if(sideDoor || doorSide<0 || libraryDoor) Box(0,.83f,d*.5f,w,1.36f,.082f,plaster);
        if(sideDoor || doorSide>0 || libraryDoor) Box(0,.235f,-d*.5f,w,.17f,.08f,plaster);
        for(int s=-1;s<=1;s+=2){
            if(s!=r.bend && (!sideDoor || s!=doorSide)) {
                Box(s*w*.5f,.40f,0,.079f,.50f,d,plaster);
                Box(s*w*.5f,.655f,0,.09f,.035f,d,"EDE2CB");
            }
            float along=s*(gap+wing)*.5f;
            if(sideDoor) {
                float dx=doorSide*w*.5f;
                Box(dx,.40f,along,.079f,.50f,wing,plaster);
                Box(dx,.655f,along,.09f,.035f,wing,"EDE2CB");
                Box(dx,.39f,s*gap*.5f,.13f,.48f,.085f,opened?"AB835B":"A5977F");
            } else if(!libraryDoor) {
                float dz=doorSide*d*.5f;
                float height=doorSide>0?1.35f:.22f;
                Box(along,.15f+height*.5f,dz,wing,height,.08f,plaster);
                Box(along,.249f,dz-.04f,wing,.062f,.025f,opened?accent:"ADA792");
                Box(s*gap*.5f,.39f,dz,.085f,.48f,.13f,opened?"AB835B":"A5977F");
            }
        }
        float rear=d*.5f-.068f;
        if(r.kind=="class"){
            // A two-tone chair rail gives each department its own colour at eye level.
            if(!sideDoor && doorSide<0 && opened){
                Box(0,.60f,rear+.047f,w-.10f,.55f,.041f,accent);
                Box(0,.882f,rear+.034f,w-.09f,.033f,.066f,"C8B283");
            }
            float pane=r.IsHall?Mathf.Min(.99f,w*.12f):Mathf.Min(.65f,w*.14f),dx=w*.39f;
            if(!sideDoor && doorSide<0 && (!opened || studio==null || (studio.Craft!=StudioCraft.Cinema && studio.Craft!=StudioCraft.Sound)))
                for(int side=-1;side<=1;side+=2)Window(side*dx,rear,pane);
        }
        if(r.bend!=0)BendWalls(r,plaster,opened,doorSide);
        if(r.Accessible && !libraryDoor){
            NumberPlate(r,doorSide,span,gap,sideDoor,opened?"345A53":"686F65");
            float sign=Mathf.Min(span*.42f,gap*.5f+.20f);
            if(sideDoor){
                if(r.kind!="class")Box(doorSide*w*.5f,.34f,sign,.12f,.13f,.24f,opened?accent:"8B8979");
                if(r.kind!="class")Box(doorSide*(w*.5f+.073f),.34f,sign,.015f,.019f,.13f,"E1DAC0");
                Box(doorSide*(w*.5f-.025f),.17f,0,.18f,.02f,gap,opened?"B8A171":"A6A08E");
            } else {
                if(r.kind!="class")Box(sign,.34f,doorSide*d*.5f,.24f,.13f,.12f,opened?accent:"8B8979");
                if(r.kind!="class")Box(sign,.34f,doorSide*(d*.5f+.073f),.34f,.019f,.015f,"E1DAC0");
                Box(0,.17f,doorSide*(d*.5f-.025f),gap,.02f,.18f,opened?"B8A171":"A6A08E");
            }
        }
    }

    void WindowLight(CampusRoom room,string surface,CampusFinish finish)
    {
        float w=room.width,d=room.depth;
        Color floor=Ink(surface);
        bool lateral=SideDoor(room);
        int outside=-DoorSide(room);
        Vector3 AperturePoint(float along,float depth)
            =>lateral?section.Local(outside*(w*.5f-depth),.1563f,along):
                section.Local(along,.1563f,outside*(d*.5f-depth));
        float span=lateral?d:w,reach=lateral?w:d;
        // Separate glints from each rear window run diagonally across the floor in short pixel steps.
        for(int side=-1;side<=1;side+=2)
        {
            float pane=Mathf.Min(.75f,span*.20f),origin=side*span*.32f;
            float limit=Mathf.Min(1.16f,reach*.43f);
            for(int step=0;step<7;step++)
            {
                float t=step/7f;
                float near=.092f+limit*t,far=.092f+limit*(step+1)/7f;
                float center=origin+outside*(.06f+.32f*t);
                float spread=pane*(.5f+.19f*t);
                float left=Mathf.Max(-span*.5f+.082f,center-spread),right=Mathf.Min(span*.5f-.082f,center+spread);
                if(right<=left)continue;
                luminous=-(1-t*.85f);
                Quad(AperturePoint(left,far),AperturePoint(right,far),
                    AperturePoint(right,near),AperturePoint(left,near),floor,right-left,far-near,finish);
            }
        }
        luminous=0;
    }

    void ClassroomEntrance(CampusRoom room)
    {
        bool lateral=SideDoor(room);
        int side=DoorSide(room);
        float span=lateral?room.depth:room.width;
        float door=side*(lateral?room.width:room.depth)*.5f;
        float gap=Mathf.Min(room.IsHall?1.39f:.91f,span*.49f);
        void Mark(float along,float inward,float width,float depth,float height,string color)
        {
            float across=door-side*inward;
            if(lateral)Box(across,height,along,depth,.008f,width,color);
            else Box(along,height,across,width,.008f,depth,color);
        }
        // Mint enamel identifies the selected doorway, including when its room labels are hidden.
        Mark(0,.026f,gap-.075f,.124f,.185f,"315751");
        Mark(0,.029f,gap-.12f,.067f,.192f,"91D8BB");
        float tile=Mathf.Min(.09f,gap*.12f);
        for(int i=-2;i<=2;i++)
        {
            float inward=.17f+(.115f-Mathf.Abs(i)*.041f);
            Mark(i*tile,inward,tile,.046f,.161f,"3A776A");
        }
    }

    void Flooring(CampusRoom r,bool opened,int tier,int floor)
    {
        float w=r.width,d=r.depth;
        bool tile=r.kind=="wc" || r.kind=="clinic" || r.kind=="canteen" || r.kind=="lift" ||
            (r.kind=="class" && Specialty(r,floor)==Studio.Engineering);
        string surface=opened?(tile?"BDCCBB":tier>0?"DAB589":"D6B38C"):"C5C3B5";
        string seam=opened?(tile?"A0B2A4":"C19D75"):"B9B9AB";
        var studio=opened?CampusStudios.For(r.Key):null;
        if(opened && r.kind=="class" && studio==null){
            int subject=(int)Specialty(r,floor);
            surface=tier==2 && subject==0?"DEB68B":ClassSurfaces[subject];
            seam=ClassSeams[subject];
        }
        if(studio!=null){
            surface=StudioFloors[(int)studio.Craft];
            seam=StudioJoints[(int)studio.Craft];
            tile=studio.Craft==StudioCraft.Print || studio.Craft==StudioCraft.Robotics;
        }
        var finish=opened && !tile?CampusFinish.Timber:CampusFinish.Mineral;
        Box(0,.139f,0,w-.12f,.03f,d-.12f,surface,finish:finish);
        if(r.bend!=0)BendFloor(r,surface,seam,opened,finish);
        if(opened && r.kind=="class" && !r.IsHall && (studio==null || studio.Craft!=StudioCraft.Cinema && studio.Craft!=StudioCraft.Sound))
            WindowLight(r,surface,finish);
        for (float z=-d*.5f+.64f;z<d*.5f-.15f;z+=.67f)
            Box(0,.156f,z,w-.19f,.006f,.018f,seam);
        if(tile){
            for(float x=-w*.5f+.66f;x<w*.5f-.15f;x+=.67f)
                Box(x,.157f,0,.016f,.007f,d-.19f,seam);
        } else {
            for(float z=-d*.5f+.34f;z<d*.5f-.35f;z+=1.34f)
                for(float x=-w*.5f+.93f;x<w*.5f-.2f;x+=1.77f)
                    Box(x,.157f,z,.017f,.006f,.61f,seam);
        }
    }

    internal Mesh BuildRoomMarker(CampusRoom room)
    {
        section=room;
        ClassroomEntrance(room);
        return Bake("Маркер выбранной аудитории");
    }

    public Mesh Build(FloorPlan plan,AcademicState state)
    {
        if(plan.building==1)BuildJoinedSlab(plan.slabs[0],plan.slabs[1]);
        else BuildStemSlab(plan.slabs[0],plan.slabs[1],plan.level>1?CampusStairs.Room(plan):null);
        var lobby=CampusLobby.Room(plan);
        if(lobby!=null)EntryHall();
        for(int i=0;i<plan.rooms.Length;i++){
            var r=plan.rooms[i];
            section=r;
            if(r.kind=="lobby"){Lobby(r);continue;}
            var rec=state.Get(r.Key);
            bool opened=rec!=null || r.VerticalAccess || r.kind=="security" || r.kind=="clinic";
            if(r.kind!="stairs"){
                const string edge="AC997F";
                Box(0,.082f,0,r.width,.091f,r.depth,edge);
                if(r.bend!=0)BendBand(new BendExtension(r),.128f,edge);
                Flooring(r,opened,rec==null?0:rec.interior,plan.level);
            }
            roomIndex=wallIndex=i+1;
            Walls(r,opened,plan.level);
            wallIndex=0;
            if(r.kind=="security")SecurityOffice(r,state);
            else if(r.kind=="clinic")ClinicFixtures(r,state);
            else Fixtures(r,rec,plan.level);
        }
        if(lobby!=null)Checkpoint(lobby,state);
        if(state.Available(plan) && AcademicState.HasLounge(plan))Lounge(plan,state);
        return Bake("План "+plan.building+" / "+plan.level);
    }

    Mesh Bake(string name)
    {
        var mesh=new Mesh {name=name};
        if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,architectural);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
        return mesh;
    }
}
