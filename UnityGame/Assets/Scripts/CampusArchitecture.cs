using System.Collections.Generic;
using UnityEngine;

internal static class CampusArchitecture
{
    internal const float MainElevation=.96f;
    internal const float MainRoof=9.6f+MainElevation;
    const float Landing=.504f;
    const string BlueFrame="23507C", BlueEdge="41688C", Glass="4B718B";
    const string Orange="BF6149", Stone="C2C0B2", Iron="526469";

    internal static void Build(Transform parent,Shader shader)
    {
        var opaque=new Material(shader);
        var glazing=new Material(shader);
        glazing.SetFloat("_CampusFacade",2);
        BuildPlinth(parent,opaque);
        BuildEntrance(parent,opaque,glazing);
        BuildAirConditioners(parent,opaque);
        BuildBrickWing(parent,opaque,glazing);
    }

    internal static void RaiseMainBuilding(int surface,Vector3[] vertices)
    {
        // The baked façade, roof, signs and stairwell glazing each have their own surface.
        // The solid layer also holds site furniture, so only move the roof fixtures and rear core.
        bool shell=surface>=0 && surface<=5 || surface==10 || surface==15;
        if(!shell && surface!=7)return;
        for(int i=0;i<vertices.Length;i++){
            Vector3 p=vertices[i];
            if(shell || p.y>=9.3f || (p.x> -1.55f && p.x<.28f && p.z>=7f && p.z<8.53f && p.y>=.005f))
                vertices[i].y+=MainElevation;
        }
    }

    static void BuildPlinth(Transform parent,Material opaque)
    {
        var baseMesh=new CampusPropMesh(CampusFinish.Mineral);
        var corners=new[]{
            new Vector3(-2.66f,0,1.861f),new Vector3(-12.5f,0,-2),new Vector3(-12.5f,0,3),
            new Vector3(-.65f,0,7.65f),new Vector3(11.3f,0,6.85f),
            new Vector3(11.3f,0,1.85f),new Vector3(1.54f,0,2.503f)
        };
        for(int i=1;i<corners.Length;i++){
            Vector3 a=corners[i-1],b=corners[i],edge=b-a;
            Vector3 outward=Vector3.Cross(edge,Vector3.up).normalized;
            Color concrete=i==2 || i==5 ? new Color32(143,140,130,255) : new Color32(174,167,151,255);
            void Band(Vector3 left,Vector3 right,float from,float to,float relief,Color tone)
            {
                Vector3 lip=outward*relief,low=Vector3.up*from,high=Vector3.up*to;
                baseMesh.Face(tone,left+low+lip,left+high+lip,right+high+lip,right+low+lip);
            }
            Band(a,b,-.12f,MainElevation,0,concrete);
            Band(a,b,.065f,Landing,.006f,concrete*.88f);
            Band(a,b,Landing-.024f,Landing+.005f,.011f,concrete*1.07f);
            int panels=Mathf.CeilToInt(edge.magnitude/1.26f);
            for(int j=1;j<panels;j++){
                Vector3 joint=Vector3.Lerp(a,b,j/(float)panels);
                Band(joint,joint+edge.normalized*.018f,.08f,Landing-.028f,.009f,concrete*.76f);
            }
        }
        baseMesh.Box(-.65f,MainElevation*.5f,7.69f,1.50f,MainElevation,1.27f,"999A8D");
        baseMesh.Build(parent,"Цоколь первого корпуса",opaque,Vector3.zero);
    }

    static void BuildEntrance(Transform parent,Material opaque,Material glazing)
    {
        var entry=new CampusPropMesh();
        var panes=new CampusPropMesh(CampusFinish.Plain);
        // The doors meet the existing arrival path at the top of the four steps.
        const float center=-.56f;
        const float face=.82f;
        BuildForecourt(parent,opaque);
        for(int i=0;i<5;i++){
            float z=-3.48f+i*.96f;
            entry.Box(.38f,.075f,z,9.86f,.008f,.016f,"777E77");
            entry.Box(-3.9f+(i%3)*1.13f,.076f,z+.31f,.52f,.008f,.075f,"92958C");
        }
        for(int i=0;i<4;i++){
            float top=Landing*(i+1)/4,z=-.35f+i*.31f;
            float depth=(i==3?2.66f:1.54f)-z;
            entry.Box(center,top*.5f,z+depth*.5f,4.26f,top,depth,Stone,finish:CampusFinish.Mineral);
            entry.Box(center,top-.012f,z+.055f,4.25f,.022f,.068f,BlueEdge);
        }

        // A folded coping caps the red panels. The zinc deck slopes back to the facade.
        const float frontLip=.459f, rearLip=2.66f, canopyHalf=2.35f;
        Vector3 Deck(float across,float depth)=>new(center+across,
            Mathf.Lerp(2.237f,2.184f,Mathf.InverseLerp(frontLip,rearLip,depth)),depth);
        entry.Box(center,1.832f,1.565f,4.63f,.056f,2.16f,"633F39");
        for(int panel=0;panel<6;panel++){
            float left=-canopyHalf+panel*(canopyHalf/3),right=left+canopyHalf/3;
            var nearL=Deck(left,frontLip);var nearR=Deck(right,frontLip);
            var farL=Deck(left,rearLip);var farR=Deck(right,rearLip);
            Color tone=CampusPropMesh.Ink(panel%3==1?"CB7055":Orange);
            entry.Face(tone,new Vector3(nearL.x,1.851f,frontLip),nearL,nearR,new Vector3(nearR.x,1.851f,frontLip));
            entry.Face(CampusPropMesh.Ink(panel%2==0?"BDA28A":"B69A85"),nearL,farL,farR,nearR);
            entry.Box(nearL.x+.009f,2.043f,frontLip-.005f,.016f,.372f,.012f,"9F5141");
            if(panel>0)entry.Face(CampusPropMesh.Ink("D0B9A1"),nearL,nearL+new Vector3(.016f,.014f,0),
                farL+new Vector3(.016f,.014f,0),farL);
        }
        foreach(float side in new[]{-1f,1f}){
            var near=Deck(side*canopyHalf,frontLip);var far=Deck(side*canopyHalf,rearLip);
            entry.Face(CampusPropMesh.Ink("A85C4D"),near,far,new Vector3(far.x,1.854f,rearLip),
                new Vector3(near.x,1.854f,frontLip));
        }
        entry.Box(center,2.237f,frontLip,4.732f,.033f,.045f,"DE9677");
        entry.Box(center,1.879f,frontLip-.008f,4.686f,.029f,.031f,"99523F");
        for(int i=-1;i<=1;i++)
            entry.Box(center+i*1.17f,1.794f,face-.11f,.39f,.025f,.095f,"F5D49C");

        entry.Box(center,.588f,face,4.24f,.18f,.12f,Orange);
        entry.Box(center,1.44f,face,4.24f,.062f,.13f,BlueFrame);
        entry.Box(center,1.80f,face,4.24f,.07f,.14f,BlueFrame);
        for(int i=0;i<7;i++)
            entry.Box(center+(i-3)*.70f,1.157f,face,.062f,1.31f,.11f,BlueFrame);
        for(int i=0;i<6;i++){
            float x=center+(i-2.5f)*.70f;
            if(i==2 || i==3){
                // Full-height glazed door leaves recessed behind the outer mullions.
                entry.Box(x,.621f,face+.082f,.667f,.154f,.080f,BlueFrame);
                entry.Box(x,1.455f,face+.082f,.667f,.058f,.080f,BlueFrame);
                foreach(float jamb in new[]{-.314f,.314f})
                    entry.Box(x+jamb,1.039f,face+.078f,.044f,.82f,.066f,BlueFrame);
                panes.Box(x,1.065f,face+.105f,.593f,.735f,.025f,"426E82");
                entry.Box(x,1.065f,face+.074f,.53f,.043f,.044f,"ABACA0");
            }else{
                panes.Box(x,1.022f,face+.015f,.631f,.687f,.022f,Glass);
                panes.Box(x-.12f,1.254f,face-.006f,.25f,.095f,.023f,"849BAA");
                panes.Box(x+.16f,1.061f,face-.01f,.10f,.26f,.023f,"5A8295");
            }
            panes.Box(x,1.618f,face+.016f,.632f,.287f,.019f,"617F96");
        }
        // A double-sided enamel blade marks building I above the right-hand jamb.
        const float blade=1.46f, h=1.64f;
        entry.Box(blade,h+.20f,face-.19f,.052f,.055f,.44f,"58666A");
        entry.Box(blade,h,face-.325f,.082f,.41f,.326f,"244B5B");
        foreach(float side in new[]{-1f,1f}){
            float paintX=blade+side*.046f;
            entry.Box(paintX,h,face-.325f,.010f,.347f,.264f,"387880");
            entry.Box(paintX+side*.008f,h,face-.325f,.012f,.211f,.047f,"F5DB9D");
            foreach(float y in new[]{h-.101f,h+.101f})
                entry.Box(paintX+side*.008f,y,face-.325f,.012f,.028f,.105f,"F5DB9D");
        }
        foreach(float side in new[]{-1f,1f}){
            float x=center+side*2.10f;
            float depth=side<0?1.13f:1.75f;
            float z=face+depth*.5f;
            panes.Box(x,1.14f,z,.045f,1.17f,depth,"57778D");
            entry.Box(x,.60f,z,.12f,.18f,depth,Orange);
            entry.Box(x,1.44f,z,.10f,.062f,depth,BlueFrame);
            entry.Box(x,1.79f,z,.115f,.08f,depth,BlueFrame);
            for(int i=1;i<=3;i++)
                entry.Box(x,1.158f,face+depth*i/3f,.102f,1.30f,.065f,BlueFrame);
        }
        foreach(float x in new[]{center-.15f,center+.15f})
            entry.Box(x,1.01f,face+.022f,.045f,.24f,.072f,"A7BCB9");
        entry.Box(center-.36f,1.23f,face-.055f,.38f,.135f,.021f,"DFE2DA");
        WriteEntrance(entry,center-.36f,1.23f,face-.068f);
        float sideDoor=center+2.10f;
        entry.Box(sideDoor+.043f,1.152f,1.224f,.042f,1.23f,.652f,BlueFrame);
        panes.Box(sideDoor+.072f,1.18f,1.224f,.027f,1.045f,.543f,Glass);
        entry.Box(sideDoor+.093f,1.04f,1.386f,.05f,.24f,.033f,"B4C3C0");

        // The rail follows the side ramp and leaves the door path unobstructed.
        const float rampCenter=2.55f;
        var start=new Vector3(rampCenter,.083f,-3.23f);
        var finish=new Vector3(rampCenter,.502f,1.02f);
        var edge=Vector3.right*.77f;
        entry.Box(2.03f,.25f,1.28f,2.60f,.504f,.67f,Stone);
        ColorUtility.TryParseHtmlString("#B4B5AF",out Color ramp);
        entry.Face(ramp,start-edge,finish-edge,finish+edge,start+edge);
        entry.Face(ramp*.79f,start-edge,start-edge+Vector3.down*.14f,finish-edge+Vector3.down*.34f,finish-edge);
        entry.Face(ramp*.79f,start+edge,finish+edge,finish+edge+Vector3.down*.34f,start+edge+Vector3.down*.14f);
        foreach(float side in new[]{-1f,1f}){
            Vector3 offset=edge*side;
            float railEnd=side<0?.82f:1f;
            for(int i=0;i<=6;i++){
                Vector3 p=Vector3.Lerp(start,finish,i*railEnd/6f)+offset;
                entry.Box(p.x,p.y+.235f,p.z,.042f,.49f,.048f,Iron);
            }
            foreach(float y in new[]{.22f,.47f}){
                Vector3 a=start+offset+Vector3.up*y,b=Vector3.Lerp(start,finish,railEnd)+offset+Vector3.up*y;
                Vector3 half=Vector3.right*.026f;
                entry.Face(new Color32(143,156,154,255),a-half,b-half,b+half,a+half);
                entry.Face(new Color32(101,119,123,255),a-half,b-half,b-half-Vector3.up*.034f,a-half-Vector3.up*.034f);
            }
        }
        entry.Box(center,.515f,face-.21f,1.7f,.024f,.21f,"484D50");
        for(int i=0;i<14;i++)
            entry.Box(center+(i-6.5f)*.115f,.531f,face-.21f,.026f,.009f,.196f,"62686A");
        entry.Box(3.76f,.282f,-.37f,.32f,.423f,.32f,"485453");
        entry.Box(3.76f,.508f,-.37f,.38f,.053f,.38f,"7D8680");
        entry.Box(3.76f,.538f,-.37f,.21f,.016f,.20f,"35454A");
        for(int i=0;i<6;i++)
            entry.Box(3.76f+(i-2.5f)*.051f,.280f,-.539f,.043f,.338f,.023f,"987555");
        entry.Build(parent,"Синий вестибюль, ступени и пандус",opaque,Vector3.zero);
        panes.Build(parent,"Остекление входа",glazing,Vector3.zero);
    }

    internal const float ForecourtY=.073f;

    static void BuildForecourt(Transform parent,Material opaque)
    {
        const float y=ForecourtY;
        var points=new[]{
            new Vector3(-5.65f,y,-.55f),new Vector3(-5.06f,y,.64f),new Vector3(5.54f,y,.98f),
            new Vector3(6.11f,y,.30f),new Vector3(6.10f,y,-3.33f),new Vector3(5.12f,y,-3.96f),
            new Vector3(-4.20f,y,-3.96f),new Vector3(-5.63f,y,-3.01f)
        };
        var mesh=new Mesh{name="Асфальт перед главным входом"};
        mesh.vertices=points;
        mesh.uv=System.Array.ConvertAll(points,p=>new Vector2(p.x/6f,p.z/6f));
        mesh.colors32=System.Array.ConvertAll(points,p=>new Color32(231,233,238,255));
        mesh.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5,0,5,6,0,6,7};
        var court=new GameObject(mesh.name);
        court.transform.SetParent(parent,false);
        court.AddComponent<MeshFilter>().sharedMesh=mesh;
        var paving=new Material(opaque){
            mainTexture=Resources.Load<Texture2D>("CampusModel/surface13")
        };
        paving.EnableKeyword("CAMPUS_PAVING");
        court.AddComponent<MeshRenderer>().sharedMaterial=paving;
    }

    static void BuildAirConditioners(Transform parent,Material opaque)
    {
        var vents=new CampusPropMesh();
        for(int wing=0;wing<2;wing++){
            float left=wing==0?-12.50f:-.65f,right=wing==0?-.65f:11.30f;
            float slope=wing==0?4.65f/11.85f:-.8f/11.95f;
            var rotation=Quaternion.LookRotation(new Vector3(slope,0,-1));
            for(int row=0;row<3;row++){
                float sill=9.6f*(1-(46+(1+row*2)*33)/284f);
                for(int bay=0;bay<5;bay++){
                    if((row+bay+wing+1)%3==0)continue;
                    float x=Mathf.Lerp(left,right,(bay+.53f+(row%2)*.15f)/5f);
                    float z=2.65f+(x+.65f)*slope;
                    vents.Place(new Vector3(x,sill-.067f+MainElevation,z),rotation);
                    vents.Box(0,0,.117f,.483f,.257f,.211f,"B9BBB5");
                    vents.Box(0,.134f,.119f,.495f,.032f,.218f,"CED2C9");
                    vents.Box(-.053f,-.005f,.228f,.282f,.205f,.022f,"676F70");
                    for(int slat=0;slat<6;slat++){
                        float y=-.083f+slat*.031f;
                        vents.Box(-.053f,y,.242f,slat==0||slat==5?.159f:.231f,.012f,.02f,"989F9A");
                    }
                    vents.Box(.159f,-.043f,.237f,.035f,.071f,.015f,"DFD7BB");
                    foreach(float side in new[]{-.16f,.16f}){
                        vents.Box(side,-.146f,.108f,.048f,.025f,.216f,Iron);
                        vents.Box(side,-.210f,.030f,.036f,.147f,.036f,Iron);
                    }
                }
            }
        }
        vents.Build(parent,"Кондиционеры и крепления главного фасада",opaque,Vector3.zero);
    }

    static void WriteEntrance(CampusPropMesh entry,float x,float y,float z)
    {
        string[] letters={"110101110101110","101101010101101","111101101101111","011010010111101"};
        const float pixel=.018f;
        for(int i=0;i<letters.Length;i++)
            for(int dot=0;dot<15;dot++)
                if(letters[i][dot]=='1')
                    entry.Box(x+(4*i+dot%3-7)*pixel,y+(2-dot/3)*pixel,z,pixel,.92f*pixel,.006f,"355978");
    }

    internal const int ParkBrickFace=6, ParkBrickBays=16;
    internal static float ParkBrickWindowX(int bay)=>9.85f-.14f-(bay+.5f)*20.72f/ParkBrickBays;

    internal static byte BrickCircuit(int face,int bay,int bays,int floor)
    {
        int start=0,group=0;
        while(start<bays){
            int remaining=bays-start;
            int length=remaining<=3?remaining:remaining==4?2:2+(face+floor+group)%2;
            if(bay<start+length)break;
            start+=length;group++;
        }
        return (byte)(26+(group*73+floor*31+face*43)%210);
    }

    static void BuildBrickWing(Transform parent,Material opaque,Material glazing)
    {
        const float roofY=4.40f;
        var outline = new[] {
            new Vector3(-11.15f,0,17.90f),new Vector3(-2.65f,0,17.90f),
            new Vector3(-2.65f,0,11.19f),new Vector3(1.35f,0,11.19f),
            new Vector3(1.35f,0,17.90f),new Vector3(9.85f,0,17.90f),
            new Vector3(9.85f,0,22.10f),new Vector3(-11.15f,0,22.10f)
        };
        var ribs=new CampusPropMesh();
        var windows=new CampusPropMesh(CampusFinish.Plain);
        var points=new List<Vector3>();
        var uv=new List<Vector2>();
        var colors=new List<Color32>();
        var triangles=new List<int>();
        for(int i=0;i<outline.Length;i++){
            var a=outline[i];var b=outline[(i+1)%outline.Length];
            float length=Vector3.Distance(a,b);
            var x=(b-a)/length;
            var outside=Vector3.Cross(Vector3.up,x);
            var midpoint=(a+b)*.5f;
            var basis=Quaternion.LookRotation(outside);
            ribs.Place(midpoint,basis);
            windows.Place(midpoint,basis);
            int start=points.Count;
            points.Add(a);points.Add(b);points.Add(b+Vector3.up*roofY);points.Add(a+Vector3.up*roofY);
            uv.Add(Vector2.zero);uv.Add(new Vector2(length*.94f,0));
            uv.Add(new Vector2(length*.94f,roofY*.94f));uv.Add(new Vector2(0,roofY*.94f));
            byte shade=(byte)(i==0 || i==4 || i==7?235:253);
            for(int j=0;j<4;j++)colors.Add(new Color32(shade,shade,shade,255));
            triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
            triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);

            ribs.Box(0,.15f,.01f,length,.30f,.09f,"ADADA7");
            ribs.Box(0,.31f,.03f,length,.038f,.108f,"D0CAB8");
            ribs.Box(0,4.35f,.036f,length+.035f,.09f,.12f,"86534D");
            ribs.Box(0,4.45f,.070f,length+.085f,.115f,.17f,"B07865");
            ribs.Box(0,4.525f,.078f,length+.10f,.041f,.186f,"DBA488");
            ribs.Box(0,2.27f,.026f,length,.049f,.077f,"83564F");
            int count=Mathf.Max(2,Mathf.RoundToInt((length-.29f)/1.32f));
            for(int j=0;j<count;j++){
                float step=(length-.28f)/count;
                float pos=-length*.5f+.14f+step*(j+.5f);
                for(int f=0;f<4;f++){
                    // The skybridge meets an uninterrupted opening at the third landing.
                    if(i==2 && f==2)continue;
                    float level=.77f+f*1.08f;
                    ribs.Box(pos,level,.014f,.66f,.78f,.024f,"754C48");
                    ribs.Box(pos,level,.034f,.58f,.70f,.025f,"D8D1BF");
                    ribs.Box(pos,level+.394f,.049f,.72f,.107f,.072f,"D5C9B6");
                    ribs.Box(pos,level-.366f,.059f,.67f,.049f,.095f,"7D5B53");
                    byte circuit=BrickCircuit(i,j,count,f);
                    windows.Box(pos,level,.049f,.484f,.605f,.031f,"58778B",circuit);
                    windows.Box(pos-.118f,level+.12f,.067f,.165f,.235f,.012f,"829BA3",circuit);
                    ribs.Box(pos,level,.080f,.029f,.647f,.016f,"DDD6C7");
                    ribs.Box(pos,level+.15f,.082f,.52f,.018f,.018f,"C5C6BB");
                    if(f==0 && (i==6 || i==0)){
                        for(int bar=-1;bar<=1;bar++)
                            ribs.Box(pos+bar*.125f,level,.09f,.016f,.57f,.017f,Iron);
                    }
                }
                if((j+2*i)%5==1 && i!=2){
                    ribs.Box(pos+.40f,1.62f,.122f,.28f,.23f,.22f,"C4C3B5");
                    for(int slat=0;slat<5;slat++)
                        ribs.Box(pos+.40f,1.545f+slat*.036f,.236f,.209f,.015f,.016f,"687170");
                }
                if(j%4==0 && i!=2)
                    for(int row=0;row<8;row++)
                        ribs.Box(pos-step*.45f,.46f+row*.48f,.048f,.31f,.135f,.091f,"CFBDA8");
            }
            foreach(float end in new[]{-1f,1f}){
                float pos=end*(length*.5f-.20f);
                ribs.Box(pos,2.16f,.068f,.048f,4.26f,.055f,"74574E");
                for(int clamp=0;clamp<4;clamp++)
                    ribs.Box(pos,.45f+clamp*1.01f,.075f,.082f,.044f,.054f,"AF9985");
            }
        }
        CampusRoofs.Build(parent,opaque,roofY+.05f);
        var shell=new Mesh{name="Кирпичные стены учебного корпуса"};
        shell.SetVertices(points);shell.SetUVs(0,uv);shell.SetColors(colors);shell.SetTriangles(triangles,0);
        var walls=new GameObject(shell.name);
        walls.transform.SetParent(parent,false);
        walls.AddComponent<MeshFilter>().sharedMesh=shell;
        walls.AddComponent<MeshRenderer>().sharedMaterial=new Material(opaque){
            mainTexture=Resources.Load<Texture2D>("CampusModel/campus-brick")
        };
        ribs.Build(parent,"Карнизы, обрамления и кровля кирпичного корпуса",opaque,Vector3.zero);
        var brickGlazing=new Material(glazing);
        brickGlazing.SetFloat("_CampusFacade",4);
        windows.Build(parent,"Вертикальное остекление кирпичного корпуса",brickGlazing,Vector3.zero);
    }
}
