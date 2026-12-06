using UnityEngine;

internal sealed partial class CampusFloorMesh
{
    static readonly string[] WorkshopPaint={"4D7B84","A15E54","575A76","4D6863","A67F46"};
    static readonly string[] WorkshopAccent={"E7B068","E69576","BC9BC0","ABC783","ECC163"};

    static readonly string[] StudioFloors={"B4C2B2","C6AC8F","92949F","87978C","ABB7AE"};
    static readonly string[] StudioJoints={"9AACA2","B09983","838591","778C82","8FA39B"};

    void Signal(float x,float y,float z,float w,float h,float d,string tint,float channel)
    {
        luminous=channel;Box(x,y,z,w,h,d,tint);luminous=0;
    }

    void WorkshopSign(CampusRoom room,StudioCraft craft,bool opened)
    {
        string paint=WorkshopPaint[(int)craft],accent=WorkshopAccent[(int)craft];
        float x=DoorSide(room)>0?room.width*.269f:0;
        float z=room.depth*.5f-.085f;
        wallIndex=roomIndex;
        Box(x,1.08f,z,1.48f,.64f,.055f,"5A544B");
        Box(x,1.08f,z-.035f,1.42f,.57f,.033f,opened?paint:"7B8279");
        float front=z-.070f;
        switch(craft){
            case StudioCraft.Models:
                // Elevation drawing in drafting ink, with ground line and window bays.
                Box(x, .96f,front,1.12f,.023f,.012f,accent);
                for(int i=0;i<5;i++){
                    float y=1.015f+.030f*i;
                    Box(x-.46f+.214f*i,y,front,.18f,.09f+.055f*i,.013f,"BCCDC0");
                    Box(x-.46f+.214f*i,y,front-.01f,.095f,.035f,.011f,paint);
                }
                break;
            case StudioCraft.Print:
                for(int i=0;i<4;i++){
                    string[] inks={"58A5A9","CC7D86","E7BA66","354752"};
                    Box(x-.48f+.31f*i,1.09f,front,.235f,.35f,.018f,"E7D7AE");
                    Box(x-.48f+.31f*i,1.105f,front-.015f,.187f,.22f,.012f,inks[i]);
                }
                break;
            case StudioCraft.Sound:
                for(int i=0;i<15;i++){
                    float h=.070f+.28f*Mathf.Abs(Mathf.Sin(i*.51f)*Mathf.Cos(i*.87f));
                    if(opened)Signal(x-.568f+i*.081f,1.087f,front,.042f,h,.018f,i%4==0?accent:"A0BCA7",1+i%4);
                    else Box(x-.568f+i*.081f,1.087f,front,.042f,h,.018f,"B4B9A7");
                }
                break;
            case StudioCraft.Cinema:
                Box(x,1.08f,front,1.12f,.32f,.016f,"373E46");
                for(int i=0;i<6;i++)for(int s=-1;s<=1;s+=2)
                    Box(x-.48f+i*.186f,1.08f+s*.114f,front-.013f,.065f,.036f,.013f,"DAC79A");
                for(int i=0;i<3;i++)Box(x-.31f+i*.31f,1.08f,front-.014f,.233f,.143f,.012f,i%2==0?accent:"83AAA3");
                break;
            case StudioCraft.Robotics:
                for(int i=0;i<5;i++)Box(x-.44f+.22f*i,.965f,front,.15f,.042f,.014f,accent);
                Strut(new Vector3(x-.36f,1f,front),new Vector3(x-.17f,1.23f,front),.058f,"DFCA93");
                Strut(new Vector3(x-.17f,1.23f,front),new Vector3(x+.22f,1.13f,front),.053f,"DFCA93");
                Box(x+.25f,1.12f,front,.14f,.09f,.016f,"96BCA6");
                break;
        }
        wallIndex=0;
    }

    void Workshop(CampusRoom room,StudioCraft craft,RoomProgress rec)
    {
        float w=room.width,back=room.depth*.5f;
        string paint=WorkshopPaint[(int)craft],accent=WorkshopAccent[(int)craft];
        // Paired benches use the same physical seat anchors as the teaching group.
        for(int i=0;i<rec.Seats;i+=2){
            var a=Seat(room,i);var b=Seat(room,i+1);
            var bench=StudentBench(room,i,true);
            float x=bench.center.x,z=bench.center.y,chairDepth=ClassroomFurnitureDepth(room);
            Table(x,z,bench.width,bench.height);
            Box(x,.682f,z,bench.width-.015f,.012f,bench.height-.022f,
                craft==StudioCraft.Cinema?"445659":craft==StudioCraft.Models?"79A296":paint);
            Chair(a.x,a.z,depthScale:chairDepth);Chair(b.x,b.z,depthScale:chairDepth);
            switch(craft){
                case StudioCraft.Models: ScaleModel(a.x,.692f,z,i+rec.equipment);SubjectDesk(Studio.Design,b.x,z,rec.equipment);break;
                case StudioCraft.Print: SubjectDesk(Studio.Print,a.x,z,rec.equipment);PaperRack(b.x,.692f,z);break;
                case StudioCraft.Sound: SubjectDesk(Studio.Broadcast,a.x,z,rec.equipment);Keybed(b.x,.692f,z);break;
                case StudioCraft.Cinema: Slate(a.x,.692f,z);SubjectDesk(Studio.Computing,b.x,z,rec.equipment);break;
                case StudioCraft.Robotics: SubjectDesk(Studio.Engineering,a.x,z,rec.equipment);Rover(b.x,.702f,z,rec.equipment);break;
            }
        }
        // All tall tools occupy the wall-side alcove. The door, cross aisle and lecturer's spot stay clear.
        float mx=w*.5f-.49f,mz=back-.385f;
        switch(craft){
            case StudioCraft.Models: ModelShop(mx,mz,rec.equipment);break;
            case StudioCraft.Print: PrintingLine(mx,mz,rec.equipment);break;
            case StudioCraft.Sound: StudioDesk(mx,mz,rec.equipment);break;
            case StudioCraft.Cinema: CameraTripod(mx,mz,rec.equipment);break;
            case StudioCraft.Robotics:
                RobotBench(mx,mz,rec.equipment);
                Prop("electronics-bench",new Vector3(mx-1.15f,.155f,mz),180,Vector3.one*.75f);
                break;
        }
        WorkshopBackdrop(room,craft,rec.interior);
        WorkshopSign(room,craft,true);
        if(rec.interior>=1){
            float side=DoorSide(room)>0 ? 1 : -1;
            // Flat colour, pins and padding belong to the room, not its equipment budget.
            for(int i=0;i<4;i++){
                float sx=side*(w*.49f-.10f-i*.145f);
                Box(sx,.84f,back-.08f,.110f,.50f+.07f*(i%2),.08f,i%2==0?paint:accent);
            }
            Mat(-w*.5f+.27f,0,.19f,room.depth*.68f,paint);
        }
        if(rec.interior>=2){
            float x=-w*.5f+.17f;
            LibraryPlanter(x,back-.18f);
            for(int side=-1;side<=1;side+=2)
                Box(side*w*.344f,1.46f,back-.09f,.47f,.055f,.115f,accent);
        }
    }

    void WorkshopBackdrop(CampusRoom room,StudioCraft craft,int interior)
    {
        float w=room.width,z=room.depth*.5f-.071f,side=w*.335f;
        wallIndex=roomIndex;
        switch(craft){
            case StudioCraft.Models:
                // Mounted drafting boards with elevation and section rulings below the windows.
                for(int i=-1;i<=1;i+=2){
                    float x=i*side;
                    Box(x,.67f,z,.61f,.39f,.033f,"567885");
                    for(int j=0;j<4;j++)Box(x-.214f+j*.14f,.67f,z-.024f,.010f,.31f,.012f,"90ACAF");
                    for(int j=0;j<3;j++)Box(x,.57f+j*.104f,z-.024f,.52f,.010f,.012f,"90ACAF");
                    Strut(new Vector3(x-.19f,.60f,z-.038f),new Vector3(x+.15f,.76f,z-.038f),.020f,"EAC591");
                }
                break;
            case StudioCraft.Print:
                for(int i=0;i<6;i++){
                    float x=-side+i*.116f;
                    string[] paper={"639396","8FA9A2","B8717A","D39D86","D8B669","DBC99D"};
                    Box(x,.615f,z,.109f,.47f-.035f*(i%3),.038f,paper[i]);
                }
                Box(-side+.29f,.895f,z-.01f,.75f,.043f,.068f,"846449");
                break;
            case StudioCraft.Sound:
                Box(0,.81f,z+.015f,w-.10f,1.30f,.051f,"555C71");
                for(int i=0;i<14;i++){
                    float x=(i-6.5f)*(w-.25f)/14;
                    if(Mathf.Abs(x)>.77f){
                        Box(x,1.081f,z-.037f,.16f,.69f,.085f,i%2==0?"444E63":"716B82");
                        Box(x-.045f,1.10f,z-.092f,.032f,.53f,.028f,"899398");
                    }
                    Box(x,.654f,z-.052f,.046f,.28f,.054f,"AE957F");
                }
                break;
            case StudioCraft.Cinema:
                Box(0,.807f,z,w-.10f,1.23f,.077f,"6D9880");
                for(int i=-1;i<=1;i+=2)
                    for(int j=0;j<3;j++){
                        float x=i*(w*.48f-.11f-j*.12f);
                        Box(x,.862f,z-.061f,.161f,1.19f-.061f*(j%2),.097f,j%2==0?"465E5C":"526C63");
                    }
                Box(0,1.452f,z-.049f,w-.16f,.070f,.12f,"3F5956");
                if(interior>0){
                    for(int i=-1;i<=1;i+=2)Box(i*w*.335f,1.366f,z-.123f,.217f,.087f,.137f,"C8B287");
                }
                break;
            case StudioCraft.Robotics:
                for(int s=-1;s<=1;s+=2){
                    // Two separate perforated parts panels frame the entrance; leave the rear doorway open.
                    float x=s*side;
                    Box(x,.68f,z,.74f,.43f,.049f,"7D9291");
                    for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                        Box(x-.27f+i*.133f,.54f+j*.111f,z-.037f,.029f,.029f,.011f,"516969");
                }
                break;
        }
        wallIndex=0;
        if(craft==StudioCraft.Cinema || craft==StudioCraft.Robotics){
            float x=w*.5f-.16f;
            for(int i=0;i<6;i++){
                float at=-.84f+i*.28f;
                Mat(x,at,.13f,.096f,craft==StudioCraft.Cinema?"BDB99B":"E4B867");
            }
        }
    }

    void ScaleRoof(float x,float y,float z,float width,float depth)
    {
        var a=section.Local(x-width*.5f,y,z-depth*.5f);
        var b=section.Local(x+width*.5f,y,z-depth*.5f);
        var c=section.Local(x+width*.5f,y,z+depth*.5f);
        var d=section.Local(x-width*.5f,y,z+depth*.5f);
        var ridgeFront=section.Local(x,y+.059f,z-depth*.5f);
        var ridgeBack=section.Local(x,y+.059f,z+depth*.5f);
        Quad(a,d,ridgeBack,ridgeFront,Ink("C49674"),depth,width);
        Quad(ridgeFront,ridgeBack,c,b,Ink("A7755E"),depth,width);
        Quad(a,b,ridgeFront,ridgeFront,Ink("DFCA9F"),depth,width);
        Quad(c,d,ridgeBack,ridgeBack,Ink("BE9C75"),depth,width);
    }

    void ScaleModel(float x,float surface,float z,int variant)
    {
        Box(x,surface+.015f,z,.28f,.028f,.208f,"8B765F");
        Box(x,surface+.032f,z,.258f,.012f,.19f,"E0D3AE");
        for(int i=0;i<3;i++){
            float h=.057f+((i+variant)%3)*.033f;
            Box(x-.082f+i*.074f,surface+.043f+h*.5f,z,.072f,h,.114f,"F2E4C6");
            if(i==1)ScaleRoof(x-.082f+i*.074f,surface+.043f+h,z,.088f,.131f);
            else Box(x-.082f+i*.074f,surface+.049f+h,z,.081f,.012f,.12f,"ABBDB2");
        }
        Octagon(x+.081f,surface+.079f,z-.064f,.028f,.054f,"779579");
    }

    void PaperRack(float x,float y,float z)
    {
        string[] inks={"599CA1","BB6D82","E4AD5B"};
        for(int i=0;i<3;i++){
            Box(x+.013f*i,y+.015f+.021f*i,z-.009f*i,.22f,.022f,.16f,"E5D7B5");
            Box(x+.05f+.013f*i,y+.029f+.021f*i,z-.009f*i,.058f,.005f,.13f,inks[i]);
        }
    }

    void Keybed(float x,float y,float z)
    {
        Box(x,y+.028f,z,.345f,.052f,.155f,"374D55");
        for(int i=0;i<8;i++){
            float xx=x-.146f+i*.042f;
            Box(xx,y+.062f,z-.018f,.033f,.016f,.105f,"EEE1BB");
            if(i%4!=3)Box(xx+.017f,y+.077f,z+.008f,.016f,.016f,.064f,"424B55");
        }
    }

    void Slate(float x,float y,float z)
    {
        Box(x,y+.020f,z,.27f,.034f,.175f,"364C50");
        for(int i=0;i<4;i++)Box(x-.105f+i*.060f,y+.045f,z+.043f,.038f,.014f,.049f,"E8D8B1");
        Box(x-.02f,y+.043f,z-.028f,.17f,.012f,.018f,"93ABA2");
    }

    void Rover(float x,float y,float z,int tier)
    {
        Box(x,y+.044f,z,.221f,.066f,.142f,"D5A257");
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
            Box(x+i*.079f,y+.036f,z+j*.079f,.059f,.074f,.052f,"46535A");
        Signal(x,y+.087f,z-.043f,.103f,.032f,.054f,"86B5A4",3);
        if(tier>0)Box(x+.06f,y+.134f,z+.026f,.024f,.11f,.023f,"B1B8A1");
    }

    void ModelShop(float x,float z,int tier)
    {
        Table(x,z,.72f,.60f);
        ScaleModel(x-.12f,.684f,z,0);ScaleModel(x+.14f,.684f,z+.055f,1);
        for(int i=0;i<3;i++)Box(x-.21f+i*.064f,.735f,z+.21f,.048f,.097f,.067f,"C8A56E");
        if(tier>0){
            Box(x,.88f,z+.245f,.65f,.34f,.048f,"486B75");
            for(int i=0;i<4;i++)Box(x-.24f+i*.13f,.885f,z+.21f,.019f,.23f,.016f,"91B8B8");
        }
        if(tier>1){
            for(int end=-1;end<=1;end+=2)Box(x+end*.28f,.845f,z-.09f,.046f,.32f,.065f,"768E88");
            Box(x,1.025f,z-.09f,.65f,.072f,.096f,"AAAC98");
            Box(x+.05f,.941f,z-.09f,.099f,.12f,.076f,"56736D");
            Signal(x+.05f,.868f,z-.09f,.028f,.029f,.034f,"E4A265",1);
        }
    }

    void PrintingLine(float x,float z,int tier)
    {
        Box(x,.41f,z,.78f,.48f,.55f,"557577");
        Box(x,.675f,z,.82f,.075f,.57f,"B6BEA9");
        for(int s=-1;s<=1;s+=2)Box(x+s*.29f,.83f,z+.03f,.105f,.26f,.36f,"6C9092");
        for(int i=0;i<3;i++)Box(x,.834f,z-.077f+i*.088f,.58f,.113f,.078f,i==0?"465B60":i==1?"CA7483":"629DA0");
        Box(x,.742f,z-.26f,.43f,.026f,.28f,"F2DEAE");
        for(int i=0;i<3;i++)Box(x-.13f+i*.112f,.764f,z-.308f,.075f,.018f,.134f,i==0?"71A8A8":i==1?"CB7F90":"D6B064");
        if(tier>0){
            Box(x,.88f,z+.229f,.51f,.28f,.064f,"5D7675");
            for(int i=0;i<4;i++)Signal(x-.16f+i*.105f,.91f,z+.183f,.065f,.059f,.025f,i==3?"E2AE6D":"84BDAC",i+1);
        }
        if(tier>1)for(int i=0;i<3;i++){
            float xx=x-.20f+i*.205f;
            Octagon(xx,1.13f,z+.16f,.083f,.28f,i==0?"75AAA9":i==1?"B36B83":"DCB061");
            Octagon(xx,1.29f,z+.16f,.087f,.035f,"B4BCAE");
        }
    }

    void StudioDesk(float x,float z,int tier)
    {
        Table(x,z,.80f,.56f);Keybed(x-.06f,.684f,z-.045f);
        int speakers=tier==0?1:2;
        for(int i=0;i<speakers;i++){
            float sx=x+(i==0?.255f:-.255f);
            Box(sx,.95f,z+.16f,.17f,.52f,.18f,"4C505F");
            Box(sx,.90f,z+.059f,.111f,.123f,.027f,"758486");
            Box(sx,1.075f,z+.058f,.071f,.066f,.027f,"BCAED0");
        }
        for(int i=0;i<6;i++)Signal(x-.17f+i*.055f,.735f,z+.06f,.034f,.021f,.046f,i<4?"82B598":"D5B06D",i+1);
        if(tier>1){
            Strut(new Vector3(x-.16f,.71f,z+.16f),new Vector3(x-.14f,1.13f,z-.026f),.036f,"5A6268");
            Strut(new Vector3(x-.14f,1.13f,z-.026f),new Vector3(x+.008f,1.17f,z-.10f),.032f,"8E9286");
            Octagon(x+.025f,1.12f,z-.105f,.055f,.115f,"3B4D56");
        }
    }

    void CameraTripod(float x,float z,int tier)
    {
        var mount=new Vector3(x,.97f,z);
        for(int i=0;i<3;i++){
            float a=i*2.0944f;
            var foot=new Vector3(x+Mathf.Cos(a)*.273f,.184f,z+Mathf.Sin(a)*.268f);
            Strut(foot,mount,.055f,"65747A");
            Box(foot.x,.191f,foot.z,.088f,.061f,.081f,"3A5056");
        }
        Box(x,1.08f,z,.30f,.23f,.25f,"344D56");
        Box(x,1.09f,z-.152f,.19f,.15f,.12f,"53696A");
        Box(x,1.09f,z-.224f,.145f,.12f,.038f,"8AA8AA");
        Signal(x-.075f,1.18f,z-.129f,.055f,.044f,.018f,"DB8A72",2);
        Box(x+.18f,1.13f,z+.023f,.081f,.073f,.11f,"B79A67");
        if(tier>0){
            float lx=x-.389f;
            Octagon(lx,.198f,z+.12f,.13f,.043f,"475757");
            Box(lx,.81f,z+.12f,.046f,1.19f,.048f,"93978C");
            Box(lx,1.40f,z+.116f,.34f,.275f,.115f,"535E5C");
            Signal(lx,1.40f,z+.046f,.285f,.23f,.036f,"EED7A1",1);
        }
        if(tier>1){
            Box(x,1.317f,z+.018f,.26f,.176f,.052f,"40545C");
            Signal(x,1.317f,z-.014f,.217f,.129f,.022f,"8BB9A9",3);
            Box(x-.069f,1.317f,z-.027f,.035f,.055f,.014f,"D5C192");
        }
    }

    void RobotBench(float x,float z,int tier)
    {
        Box(x,.407f,z,.80f,.48f,.57f,"617977");
        Box(x,.677f,z,.84f,.080f,.60f,"B0B5A2");
        Octagon(x-.16f,.778f,z,.143f,.136f,"586F6B");
        Vector3 pivot=new Vector3(x-.15f,.841f,z),elbow=new Vector3(x-.045f,1.166f,z+.045f);
        Vector3 wrist=new Vector3(x+.213f,1.075f,z-.027f);
        Strut(pivot,elbow,.11f,"DEA653");Strut(elbow,wrist,.091f,"CF9452");
        Octagon(elbow.x,elbow.y,elbow.z,.085f,.115f,"607576");
        Box(wrist.x,1.038f,wrist.z,.113f,.105f,.088f,"52686A");
        for(int side=-1;side<=1;side+=2)
            Box(wrist.x+side*.047f,.971f,wrist.z,.027f,.084f,.037f,"AAB29D");
        Rover(x+.14f,.724f,z-.094f,0);
        if(tier>0){
            for(int side=-1;side<=1;side+=2)
                Box(x+side*.34f,.824f,z+.22f,.054f,.218f,.055f,"CA9C5C");
            Signal(x+.34f,.960f,z+.22f,.067f,.068f,.061f,"8BC0A3",2);
        }
        if(tier>1){
            Box(x-.265f,1.042f,z+.233f,.179f,.19f,.067f,"3F555B");
            Signal(x-.265f,1.042f,z+.191f,.142f,.143f,.016f,"94CAB8",3);
        }
    }

    void Laptop(float x,float y,float z,int side)
    {
        Box(x,y+.026f,z,.36f,.044f,.21f,"52656D");
        Box(x,y+.054f,z-.007f,.29f,.015f,.143f,"ACB7A8");
        for(int i=0;i<3;i++)Box(x,y+.066f,z+(.032f*i-.045f)*side,.247f,.009f,.016f,"788C89");
        float screen=z+side*.09f;
        Box(x,y+.17f,screen,.36f,.232f,.035f,"344E59");
        Signal(x,y+.173f,screen-side*.022f,.313f,.181f,.015f,"78AFA9",2);
        Box(x-.056f,y+.191f,screen-side*.034f,.121f,.031f,.011f,"BDCFB3");
        Box(x,y+.168f,screen+side*.022f,.054f,.041f,.013f,"79928E");
        for(int i=0;i<3;i++)Box(x-.052f+i*.052f,y+.084f,screen+side*.022f,.033f,.013f,.012f,"607776");
    }

    void LoungeSofa(float x,float z,int toward)
    {
        // The middle seam separates the two actual reservation points, 0.69 metres apart.
        Box(x,.247f,z,1.50f,.17f,.52f,"46695E");
        Box(x,.319f,z-toward*.029f,1.48f,.062f,.48f,"739286");
        for(int side=-1;side<=1;side+=2){
            float sx=x+side*.345f;
            Box(sx,.383f,z,.64f,.114f,.37f,"C18660");
            Box(sx,.441f,z-toward*.10f,.61f,.025f,.055f,"E0A577");
            Box(sx,.569f,z-toward*.206f,.65f,.315f,.144f,"A97354");
            Box(sx,.699f,z-toward*.126f,.59f,.021f,.020f,"CE9268");
            Box(sx,.535f,z-toward*.128f,.029f,.034f,.021f,"926346");
            Box(x+side*.724f,.432f,z,.103f,.338f,.50f,"63877E");
            Box(x+side*.724f,.617f,z,.115f,.051f,.52f,"BF9A6E");
        }
    }

    void Lounge(FloorPlan plan,AcademicState state)
    {
        int count=state.LoungeSeats(plan)/2;
        for(int index=0;index<count;index++){
            float x=CampusStudios.LoungeBay(plan,index);
            section=new FloorFootprint {x=x,z=0};
            wallIndex=0;
            // An inlaid runner, seating and work desks share the existing corridor slab with the classroom doors.
            Mat(0,.35f,1.56f,.50f,index<2?"8A9B82":"7B9892");
            if(index<2){
                LoungeSofa(0,.34f,-1);
                Box(-.43f,.52f,.45f,.24f,.16f,.12f,index==0?"E7B76C":"A1ADA1");
                Box(-.43f,.53f,.385f,.16f,.022f,.012f,"ECE1BD");
            }else{
                Table(0,.51f,1.49f,.20f);
                for(int side=-1;side<=1;side+=2){
                    Chair(side*.345f,.19f);
                    Laptop(side*.345f,.682f,.49f,1);
                }
                Box(0,.724f,.543f,.12f,.077f,.052f,"687768");
                if(index>=3){
                    DeskLamp(-.672f,.68f,.50f);
                    Box(.653f,.712f,.51f,.11f,.058f,.12f,"B68158");
                    Octagon(.65f,.783f,.51f,.06f,.085f,"779469");
                }
                if(index==4){
                    Box(0,.334f,.51f,.085f,.32f,.11f,"426867");
                    Box(0,.431f,.441f,.065f,.025f,.054f,"C6CA9D");
                }
            }
        }
    }
}
