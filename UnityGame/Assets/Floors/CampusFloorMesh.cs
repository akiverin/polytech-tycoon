using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Opaque faces, repeating point-sampled grain and an explicit four-tone lighting ramp.
// One mesh per floor keeps the complete T-shaped plan inexpensive on WebGL.
internal sealed class CampusFloorMesh
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Vector2> architectural = new();
    int wallIndex,roomIndex;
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
            byte v=(byte)(random.Next(8)==0 ? random.Next(243,248) : random.Next(252,256));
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
        // The room's tall wall, including its window frame, is lowered as one piece.
        int cutIndex=0;
        if(wallIndex>0){
            var local=Quaternion.Inverse(section.Rotation)*((a+b+c+d)*.25f-section.Position);
            if(Mathf.Abs(local.z-section.depth*.5f)<.22f)cutIndex=wallIndex;
        }
        for (int i=0;i<4;i++) {colors.Add(color);architectural.Add(new Vector2(cutIndex,0));}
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

    enum Studio { Seminar, Computing, Print, Design, Broadcast, Engineering }
    static readonly string[] Titles = {
        "Семинарная аудитория", "Компьютерный класс", "Мастерская печати",
        "Студия дизайна", "Медиастудия", "Инженерная лаборатория"
    };
    static readonly string[] Accents = {"537F76","5C8496","B77654","BD8057","8C748D","6C8F8A"};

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
        room.kind == "class" ? Titles[(int)Specialty(room,floor)] : room.name;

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

    void Classroom(CampusRoom r,RoomProgress rec,int floor)
    {
        var studio=Specialty(r,floor);
        float w=r.width,d=r.depth,back=d*.5f;
        float boardWidth=Mathf.Min(1.38f,w*.34f);
        // Keep the doorway and the center aisle open even when the rear wall faces the hall.
        float bx=!SideDoor(r) && DoorSide(r)>0 ? w*.29f : 0;
        float bz=back-.075f;
        wallIndex=roomIndex;
        Box(bx,1.025f,bz,boardWidth+.065f,.54f,.055f,"A18661");
        Box(bx,1.025f,bz-.034f,boardWidth,.49f,.026f,rec.interior>=2?"DEE5D8":"456761");
        string chalk=rec.interior>=2?"738E89":"D0D9BE";
        for (int n=0;n<3;n++) Box(bx-boardWidth*.23f,1.14f-n*.085f,bz-.051f,boardWidth*(.28f-.045f*n),.021f,.014f,chalk);
        Box(bx+boardWidth*.18f,1.02f,bz-.051f,.033f,.18f,.014f,chalk);
        Box(bx+boardWidth*.22f,.94f,bz-.051f,.17f,.02f,.014f,chalk);
        Box(bx,.75f,bz-.04f,boardWidth+.10f,.045f,.10f,"CDA676");
        wallIndex=0;
        for (int i=0;i<rec.Seats;i+=2)
        {
            var a=Seat(r,i); var b=Seat(r,i+1);
            float dz=a.z+.34f*Mathf.Min(1,d/3);
            Table((a.x+b.x)*.5f,dz,Mathf.Min(1.07f,w*.38f),Mathf.Min(.42f,d*.14f));
            Chair(a.x,a.z); Chair(b.x,b.z);
            if (studio==Studio.Computing){
                Monitor(a.x,.681f,dz+.06f,true); Monitor(b.x,.681f,dz+.06f,false);
            } else {
                Box(a.x,.689f,dz,.22f,.023f,.16f,"F5E9D1");
                Box(a.x,.705f,dz,.012f,.011f,.15f,"C1A985");
                Box(b.x,.691f,dz,.18f,.026f,.14f,Accents[(int)studio]);
            }
        }
        // Installation alcove at the east corner; instructor uses the west side.
        Equipment(studio, w*.5f-.46f,back-.32f,rec.interior);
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

    void Canteen(float w,float d,int tier)
    {
        float x=-w*.33f;
        Box(x,.48f,0,.68f,.65f,d*.68f,"729D89");
        Box(x,.835f,0,.81f,.08f,d*.7f,"D5C9AE");
        for (int n=-1;n<=1;n++)
        {
            float z=n*d*.23f;
            Table(w*.16f,z,1.30f,.59f);
            Chair(w*.16f-.28f,z-.47f); Chair(w*.16f+.28f,z+.47f,true);
            Octagon(x,.91f,z,.18f,.058f,"AEBDB4");
            Octagon(x,.95f,z,.139f,.037f,n==0?"CE9469":"BCC378");
            if (tier>=1){
                Box(w*.16f,.69f,z,.35f,.036f,.27f,"679387");
                Octagon(w*.16f-.035f,.721f,z,.092f,.024f,"EEE4C8");
            }
        }
        if (tier>=1) {
            for (int end=-1;end<=1;end+=2)
                Box(x+.19f,1.02f,end*d*.22f,.035f,.35f,.035f,"6F817C");
            Box(x+.17f,1.19f,0,.30f,.038f,d*.46f,"B4CCC2");
        }
        if (tier>=2) {
            float cz=-d*.26f;
            Box(x,1f,cz,.47f,.24f,.32f,"7D6358");
            Box(x,1.17f,cz-.04f,.47f,.10f,.40f,"C8BA9E");
            Octagon(x,1.315f,cz,.115f,.17f,"637D78");
            Octagon(x-.10f,.944f,cz-.15f,.058f,.10f,"E8DEBD");
            Box(w*.36f,.56f,d*.4f,.60f,.80f,.37f,"87A69A");
            Box(w*.36f,.66f,d*.4f-.195f,.49f,.31f,.035f,"B5CABB");
        }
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

    void Cloakroom(float w,float d,int tier)
    {
        float z=d*.27f;
        string[] coats={"9D725B","618188","A49270","717F68","9C6F69","707B90"};
        for (int i=0;i<6;i++) {
            float x=(i-2.5f)*w*.13f;
            Box(x,.82f,z,.21f,.54f,.17f,coats[i]);
            Box(x,.98f,z,.29f,.18f,.16f,coats[i]);
            Box(x,1.12f,z,.025f,.12f,.025f,"CEB086");
        }
        Box(0,1.19f,z,w*.88f,.055f,.065f,"6D827D");
        for (int end=-1;end<=1;end+=2) Box(end*w*.43f,.67f,z,.067f,1.03f,.065f,"84928B");
        if(tier>=1){
            Box(0,.43f,-d*.20f,w*.66f,.12f,.39f,"BB976C");
            for (int i=-1;i<=1;i+=2) Box(i*w*.24f,.29f,-d*.20f,.075f,.23f,.30f,"657871");
        }
        if(tier>=2) for(int i=0;i<3;i++){
            float x=(i-1)*.34f;
            Box(x,.84f,-d*.39f,.32f,1.17f,.27f,"72908B");
            Box(x+.087f,.83f,-d*.39f-.15f,.032f,.10f,.022f,"D8CAAA");
        }
    }

    void Library(CampusRoom r,int tier)
    {
        float w=r.width,d=r.depth;
        bool reading=r.code=="reading";
        int rows=reading?1:2;
        for(int bank=-1;bank<=1;bank++) {
            float x=bank*w*.31f;
            for(int j=0;j<rows;j++) Books(x,(j+.18f)*d*.30f,w*.20f);
            float z=-d*.28f;
            Table(x,z,1.85f,.65f);
            Chair(x-.45f,z-.5f); Chair(x+.45f,z-.5f);
            Box(x+.39f,.704f,z,.28f,.065f,.19f,"8B7663");
            if(tier>=1) DeskLamp(x-.12f,.68f,z);
            if(tier>=2 && (bank==0 || reading)) Monitor(x+.39f,.68f,z+.08f,true);
        }
        if(tier>=1 && reading) Books(w*.34f,d*.33f,w*.16f);
        if(tier>=2 && !reading) Books(-w*.41f,-d*.05f,w*.10f);
    }

    void Elevator(float w,float d,int level)
    {
        float z=-d*.12f;
        Box(0,.165f,z,w*.80f,.025f,d*.42f,"879C95");
        Box(0,.86f,z-.46f,w*.82f,1.38f,.09f,"879F9C");
        Box(0,.83f,z-.398f,w*.68f,1.20f,.022f,"A8BAB0");
        for (int s=-1;s<=1;s+=2){
            Box(s*w*.40f,.86f,z,.08f,1.38f,.96f,"7B8C88");
            Box(s*w*.34f,.84f,z+.45f,w*.12f,1.32f,.11f,"C1C9B9");
        }
        Box(w*.39f,1.03f,z+.513f,.13f,.25f,.022f,"546F6A");
        Box(w*.39f,1.065f,z+.53f,.055f,.035f,.018f,"E5C278");
        Box(0,1.35f,z-.37f,.36f,.16f,.035f,"405B5D");
        for (int i=0;i<level;i++)
            Box((i%4-1.5f)*.055f,1.37f-i/4*.056f,z-.346f,.034f,.037f,.014f,"EACE8B");
        Box(0,.77f,z-.37f,w*.68f,.05f,.07f,"C4C8B5");
    }

    void Fixtures(CampusRoom r,RoomProgress rec,int floor)
    {
        float w=r.width,d=r.depth;
        if(r.kind=="lift"){ Elevator(w,d,floor); return; }
        if(rec==null){
            if (r.kind!="blank"){
                float x=-w*.5f+.45f,z=d*.32f;
                Box(x,.37f,z,.43f,.42f,.39f,"B8A183");
                Box(x,.59f,z,.085f,.018f,.39f,"DBCCAA");
                Box(x,.38f,z-.202f,.16f,.09f,.015f,"DFD7BB");
                if(r.kind=="class"){
                    Box(x+.37f,.286f,z+.07f,.29f,.25f,.28f,"A99074");
                    Box(x+.37f,.422f,z+.07f,.075f,.018f,.28f,"D4C19B");
                }
            }
            return;
        }
        switch(r.kind){
            case "class": Classroom(r,rec,floor); break;
            case "library": Library(r,rec.interior); break;
            case "canteen": Canteen(w,d,rec.interior); break;
            case "wc": Washroom(w,d,rec.interior); break;
            case "cloak": Cloakroom(w,d,rec.interior); break;
        }
    }

    void Window(float x,float z,float width)
    {
        Box(x,1.17f,z,width,.48f,.05f,"647D80");
        Box(x,1.17f,z-.033f,width-.057f,.411f,.018f,"A1BEBA");
        Box(x,1.17f,z-.046f,.024f,.42f,.018f,"DCCFB4");
        Box(x,1.235f,z-.047f,width-.04f,.02f,.018f,"DCE3CA");
        Box(x,.919f,z-.043f,width+.07f,.048f,.135f,"C5B599");
    }

    void Walls(CampusRoom r,bool opened,int floor)
    {
        float w=r.width,d=r.depth;
        float doorSide=r.kind=="lift"?1:DoorSide(r);
        string plaster=opened?"E6DDC5":"D2CBB9";
        string accent=r.kind=="class"?Accents[(int)Specialty(r,floor)]:r.kind=="canteen"?"688F70":r.kind=="wc"?"72A0A3":"8C8573";
        bool sideDoor=SideDoor(r);
        float span=sideDoor?d:w;
        float gap=Mathf.Min(.91f,span*.49f),wing=(span-gap)*.5f;
        if(sideDoor || doorSide<0) Box(0,.83f,d*.5f,w,1.36f,.082f,plaster);
        if(sideDoor || doorSide>0) Box(0,.235f,-d*.5f,w,.17f,.08f,plaster);
        for(int s=-1;s<=1;s+=2){
            if(!sideDoor || s!=doorSide) {
                Box(s*w*.5f,.40f,0,.079f,.50f,d,plaster);
                Box(s*w*.5f,.655f,0,.09f,.035f,d,"EDE2CB");
            }
            float along=s*(gap+wing)*.5f;
            if(sideDoor) {
                float dx=doorSide*w*.5f;
                Box(dx,.40f,along,.079f,.50f,wing,plaster);
                Box(dx,.655f,along,.09f,.035f,wing,"EDE2CB");
                Box(dx,.39f,s*gap*.5f,.13f,.48f,.085f,opened?"AB835B":"A5977F");
            } else {
                float dz=doorSide*d*.5f;
                float height=doorSide>0?1.35f:.22f;
                Box(along,.15f+height*.5f,dz,wing,height,.08f,plaster);
                Box(along,.249f,dz-.04f,wing,.062f,.025f,opened?accent:"ADA792");
                Box(s*gap*.5f,.39f,dz,.085f,.48f,.13f,opened?"AB835B":"A5977F");
            }
        }
        float rear=d*.5f-.068f;
        if(r.kind=="class"){
            float pane=Mathf.Min(.65f,w*.14f),dx=w*.39f;
            for(int side=-1;side<=1;side+=2)
                Window(side*dx,rear,pane);
        }
        if(r.Accessible){
            float sign=Mathf.Min(span*.42f,gap*.5f+.20f);
            if(sideDoor){
                Box(doorSide*w*.5f,.34f,sign,.12f,.13f,.24f,opened?accent:"8B8979");
                Box(doorSide*(w*.5f+.073f),.34f,sign,.015f,.019f,.13f,"E1DAC0");
                Box(doorSide*(w*.5f-.025f),.17f,0,.18f,.02f,gap,opened?"B8A171":"A6A08E");
            } else {
                Box(sign,.34f,doorSide*d*.5f,.24f,.13f,.12f,opened?accent:"8B8979");
                Box(sign,.34f,doorSide*(d*.5f+.073f),.34f,.019f,.015f,"E1DAC0");
                Box(0,.17f,doorSide*(d*.5f-.025f),gap,.02f,.18f,opened?"B8A171":"A6A08E");
            }
        }
    }

    void Flooring(CampusRoom r,bool opened,int tier,int floor)
    {
        float w=r.width,d=r.depth;
        bool tile=r.kind=="wc" || r.kind=="canteen" || r.kind=="lift" ||
            (r.kind=="class" && Specialty(r,floor)==Studio.Engineering);
        string surface=opened?(tile?"C1C8B5":tier>0?"DAB88F":"D4B899"):"C6C1AE";
        string seam=opened?(tile?"ACB7A8":"C5A687"):"B9B49F";
        Box(0,.139f,0,w-.12f,.03f,d-.12f,surface);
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

    public Mesh Build(FloorPlan plan,AcademicState state,CampusRoom selected)
    {
        foreach (var s in plan.slabs){
            section=s;
            Box(0,-.25f,0,s.width,.44f,s.depth,"A77560");
            Box(0,-.015f,0,s.width-.04f,.09f,s.depth-.04f,"DBC8A3");
        }
        for(int i=0;i<plan.rooms.Length;i++){
            var r=plan.rooms[i];
            section=r;
            var rec=state.Get(r.Key);
            bool opened=rec!=null || r.kind=="lift";
            Box(0,.082f,0,r.width,.091f,r.depth,r==selected?"D99842":"AC997F");
            Flooring(r,opened,rec==null?0:rec.interior,plan.level);
            roomIndex=wallIndex=i+1;
            Walls(r,opened,plan.level);
            wallIndex=0;
            Fixtures(r,rec,plan.level);
        }
        var mesh=new Mesh {name="План "+plan.building+" / "+plan.level};
        if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,architectural);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
        return mesh;
    }
}
