using UnityEngine;

internal static class CampusLobby
{
    internal static CampusRoom Room(FloorPlan plan)
        => plan?.building==1 && plan.level==1
            ? System.Array.Find(plan.rooms,room=>room.kind=="lobby") : null;

    internal static Vector3 Door(FloorPlan plan)
    {
        var room=Room(plan);
        return room.Local(0,.17f,room.depth*.5f+.022f);
    }

    internal static Vector3 Hall(FloorPlan plan)
    {
        var room=Room(plan);
        return new Vector3(room.x,.17f,0);
    }
}

internal sealed partial class CampusFloorMesh
{
    void EntryHall()
    {
        section=new FloorFootprint();
        const float left=.53f,right=13.94f,mid=(left+right)*.5f,span=right-left;
        Box(mid,.083f,0,span,.122f,1.30f,"D7C8AA");
        Quad(new Vector3(-.06f,.048f,-.53f),new Vector3(left,.145f,-.65f),
            new Vector3(left,.145f,.65f),new Vector3(-.06f,.048f,.45f),Ink("CDC1A7"),left+.06f,1.30f);
        Box(mid,.149f,0,span,.010f,.78f,"CDC5B0");
        for(int i=0;i<22;i++){
            float x=left+.285f+i*.610f;
            Box(x,.154f,0,.012f,.006f,1.24f,"B4AA96");
        }
        foreach(float side in new[]{-1f,1f}){
            Box(mid,.153f,side*.405f,span,.008f,.061f,"818F85");
            Box(mid,.158f,side*.45f,span,.005f,.017f,"E4D7B3");
        }
        Box(2.02f,.152f,-.41f,2.77f,.008f,.19f,"759590");
        for(int i=0;i<2;i++){
            float x=1.29f+i*1.46f;
            for(int j=0;j<3;j++)
                Box(x+(j-1)*.064f,.161f,-.405f,.028f,.006f,.079f,"C5D0B7");
        }
        WaitingBay();
    }

    void WaitingBay()
    {
        section=new FloorFootprint{x=4.94f,z=-2.30f};
        const string frame="4E6262";
        Box(0,.081f,-.025f,2.71f,.108f,3.35f,"B8A88D");
        Box(0,.145f,-.025f,2.64f,.026f,3.27f,"BCBBA9");
        for(int i=0;i<5;i++)
            Box(0,.161f,-1.34f+i*.60f,2.53f,.006f,.015f,"A4A594");
        foreach(float side in new[]{-1f,1f}){
            Box(side*1.31f,.42f,0,.081f,.54f,3.10f,"C9C1AD");
            Box(side*1.31f,.697f,0,.101f,.037f,3.11f,"DED5BE");
            Box(side*1.26f,.208f,0,.031f,.104f,3.07f,"81938A");
        }
        Box(0,.405f,-1.64f,2.69f,.50f,.105f,"C4C1AF");
        Box(0,.665f,-1.64f,2.71f,.036f,.128f,"DFD7C1");
        Box(0,.163f,1.55f,1.77f,.01f,.22f,"8B978A");
        Box(0,.169f,1.58f,1.69f,.007f,.035f,"DBCCAB");

        // The machine faces into the waiting bay, beside the wall and beyond the hall.
        Prop("vending-machine",new Vector3(.55f,.158f,-.95f),-112,Vector3.one*.81f);
        const float benchX=-.75f,benchZ=.27f;
        Mat(benchX,benchZ,1.22f,.57f,"A5A999");
        for(int i=0;i<2;i++){
            float x=benchX+(i-.5f)*.96f;
            Box(x,.295f,benchZ,.059f,.264f,.35f,frame);
            Box(x,.455f,benchZ-.14f,.049f,.273f,.046f,frame);
        }
        for(int i=0;i<4;i++)
            Box(benchX,.435f,benchZ-.13f+i*.081f,1.14f,.059f,.066f,i%2==0?"B88662":"C49A70");
        Box(benchX,.588f,benchZ-.168f,1.14f,.096f,.051f,"AA795E");
        Planter(-.90f,-1.23f);
    }

    void Lobby(CampusRoom room)
    {
        const string frame="315866", glass="7DABB0", stone="C4C0AE", accent="AD5C47";
        float edge=room.width*.5f,outer=room.depth*.5f;
        Box(0,.081f,0,room.width,.107f,room.depth,stone);
        Box(0,.142f,0,room.width-.036f,.028f,room.depth-.014f,"D2CCB6");
        Box(0,.157f,-.15f,1.92f,.009f,room.depth-.34f,"B9C1B3");
        for(int row=0;row<8;row++){
            float z=-outer+.21f+row*.45f;
            Box(0,.164f,z,room.width-.095f,.007f,.016f,"A4A597");
        }
        foreach(float side in new[]{-1f,1f}){
            Box(side*.973f,.166f,-.12f,.025f,.008f,room.depth-.4f,"718F89");
            float x=side*(edge-.057f);
            Box(x,.237f,0,.104f,.152f,room.depth-.06f,frame);
            for(int panel=0;panel<4;panel++){
                float z=-1.24f+panel*.82f;
                Box(x,.51f,z,.048f,.38f,.76f,glass);
                Box(x,.702f,z,.067f,.038f,.766f,"BDD0CB");
                Box(x,.574f,z-.13f,.051f,.029f,.44f,"95BABC");
                Box(x,.48f,z-.402f,.094f,.52f,.065f,frame);
            }
            Box(side*1.021f,.905f,outer-.055f,.107f,1.46f,.125f,frame);
            Box(side*1.247f,.603f,outer-.051f,.349f,.855f,.051f,"688F9A");
            Box(side*1.245f,.791f,outer-.081f,.335f,.036f,.020f,"CBD4CB");
            Box(side*1.414f,.91f,outer-.055f,.095f,1.46f,.11f,frame);
        }
        Box(0,.148f,outer-.027f,2.04f,.031f,.164f,"929F97");
        Box(0,.173f,outer-.42f,1.86f,.023f,.53f,"405B60");
        for(int rib=0;rib<6;rib++)
            Box(0,.188f,outer-.622f+rib*.078f,1.71f,.009f,.019f,"6F8F90");
        Box(0,.049f,outer+.115f,room.width+.08f,.116f,.37f,"B7A58C");
        Box(0,.074f,outer+.230f,room.width+.16f,.046f,.16f,"C6B292");
        Box(0,1.69f,outer-.02f,room.width+.10f,.148f,.255f,accent);
        Box(0,1.778f,outer-.02f,room.width+.125f,.036f,.263f,"CD8361");
        Box(0,1.621f,outer+.020f,1.81f,.066f,.07f,frame);
        luminous=.24f;
        Box(0,1.579f,outer+.021f,1.68f,.016f,.103f,"F5E0A9");
        luminous=0;
        LobbySign(outer+.115f);

        // The inlaid chevrons point into the unobstructed aisle, visible above the ribbed mat.
        for(int row=0;row<3;row++)
            for(int i=-2;i<=2;i++)
                Box(i*.10f,.174f,-.82f+row*.265f+Mathf.Abs(i)*.055f,.089f,.008f,.042f,"648580");
    }

    void LobbySign(float z)
    {
        string[] letters={"110101110101110","101101010101101","111101101101111","010101101111101"};
        const float pixel=.025f;
        for(int letter=0;letter<letters.Length;letter++)
            for(int i=0;i<15;i++){
                if(letters[letter][i]!='1')continue;
                float x=-(letter*4+i%3-7)*pixel;
                Box(x,1.683f+(2-i/3)*pixel,z,pixel*.93f,pixel*.93f,.012f,"F5EBD3");
            }
    }
}
