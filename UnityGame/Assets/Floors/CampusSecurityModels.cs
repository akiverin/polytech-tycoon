using UnityEngine;

internal sealed partial class CampusFloorMesh
{
    void SecurityOffice(CampusRoom room,AcademicState state)
    {
        float d=room.depth;
        Mat(0,-.17f,room.width*.88f,d*.68f,"879D9A");
        float deskZ=.28f;
        Box(-.88f,.53f,deskZ,2.1f,.72f,.52f,"46615D");
        Box(-.88f,.895f,deskZ,2.21f,.09f,.64f,"AB8B62");
        Box(-.88f,.61f,deskZ+.265f,1.94f,.065f,.025f,"6F9990");
        Monitor(-1.45f,.94f,deskZ,state.HasSecurity(SecurityUpgrade.Cameras));
        Box(-.58f,.956f,deskZ+.04f,.36f,.023f,.20f,"E6D7B3");
        Box(-.54f,.972f,deskZ+.08f,.22f,.009f,.018f,"827A65");
        Box(.02f,.99f,deskZ+.12f,.09f,.13f,.08f,"283F42");
        Box(.02f,1.07f,deskZ+.12f,.019f,.10f,.022f,"415961");

        ChairBox(-.88f,-.48f);
        Box(1.63f,.67f,-d*.29f,.68f,1.02f,.41f,"4D797A");
        for(int i=0;i<3;i++){
            Box(1.63f,.44f+i*.29f,-d*.29f+.211f,.61f,.020f,.017f,"B0BCAB");
            Box(1.64f,.51f+i*.29f,-d*.29f+.227f,.115f,.028f,.019f,"D5C7A7");
        }
        Box(1.22f,.54f,-d*.34f,.076f,.71f,.108f,"485B59");
        Box(1.22f,.91f,-d*.34f,.16f,.028f,.13f,"DBC16F");
        Box(1.22f,.94f,-d*.34f,.115f,.042f,.10f,"F5DEA7");
        if(state.HasSecurity(SecurityUpgrade.HandheldDetectors)){
            Box(-.64f,.956f,deskZ-.18f,.34f,.045f,.084f,"293D44");
            Box(-.77f,.988f,deskZ-.18f,.031f,.019f,.033f,"93DCC1");
        }
    }

    void ChairBox(float x,float z)
    {
        Box(x,.46f,z,.41f,.080f,.41f,"577B7A");
        Box(x,.63f,z-.19f,.43f,.31f,.078f,"345B61");
        Box(x,.785f,z-.19f,.44f,.039f,.085f,"779C91");
        for(int side=-1;side<=1;side+=2)
            Box(x+side*.155f,.29f,z,.048f,.25f,.31f,"3B5351");
    }

    void Checkpoint(CampusRoom lobby,AcademicState state)
    {
        section=lobby;
        if(state.HasSecurity(SecurityUpgrade.Turnstiles)){
            // Two readers flank the central accessible lane and leave the corridor junction open.
            const float z=-.82f;
            foreach(float side in new[]{-1f,1f}){
                float x=side*1.04f;
                Box(x,.22f,z,.36f,.11f,.50f,"485F60");
                Box(x,.56f,z,.30f,.68f,.39f,"8FA8A5");
                Box(x,.88f,z,.327f,.075f,.414f,"3B5A63");
                Box(x,.923f,z+.075f,.13f,.013f,.103f,"86CFAC");
                Box(x-side*.20f,.765f,z,.24f,.047f,.045f,"B6CBC3");
            }
        }
        if(state.HasSecurity(SecurityUpgrade.DetectorGate)){
            const float z=.18f;
            foreach(float side in new[]{-1f,1f}){
                float x=side*.79f;
                Box(x,.21f,z,.23f,.096f,.39f,"3F5555");
                Box(x,1.05f,z,.11f,1.75f,.15f,"728B8B");
                Box(x,1.07f,z+.084f,.032f,1.14f,.025f,"9BC7B6");
            }
            Box(0,1.931f,z,1.70f,.15f,.19f,"526C71");
            Box(0,1.938f,z+.11f,.57f,.064f,.028f,"294A52");
            Box(.21f,1.94f,z+.127f,.053f,.023f,.012f,"B0EAAB");
        }
        if(state.HasSecurity(SecurityUpgrade.Cameras)){
            Box(-1.45f,.986f,-1.32f,.065f,.758f,.071f,"315866");
            Box(-1.45f,1.36f,-1.23f,.072f,.096f,.29f,"607274");
            Box(-1.45f,1.34f,-1.067f,.156f,.091f,.152f,"CED6C4");
            Box(-1.45f,1.34f,-.988f,.095f,.049f,.024f,"30585F");
        }
        section=new FloorFootprint();
        if(state.HasSecurity(SecurityUpgrade.Sirens))
            WarningBeacon(9.56f,.71f,-.60f);
        if(state.HasSecurity(SecurityUpgrade.FireSafety)){
            FireMarker(5.36f,.59f);
            FireMarker(11.57f,.59f);
        }
    }

    void WarningBeacon(float x,float y,float z)
    {
        Box(x,y,z,.27f,.24f,.11f,"963E35");
        Box(x,y,z+.064f,.20f,.17f,.039f,"CA5B47");
        for(int row=0;row<3;row++)
            Box(x,y+(row-1)*.031f,z+.086f,.11f,.015f,.012f,"623A36");
        Box(x,y+.094f,z+.074f,.111f,.044f,.017f,"E79860");
    }

    void FireMarker(float x,float z)
    {
        Box(x,.29f,z,.24f,.23f,.14f,"A77254");
        Octagon(x,.48f,z+.021f,.076f,.34f,"B95148");
        Box(x,.658f,z+.021f,.164f,.045f,.094f,"D57A58");
        Box(x,.69f,z+.021f,.115f,.025f,.075f,"3E5551");
        Box(x,.46f,z+.099f,.10f,.089f,.014f,"E9D1A8");
        Box(x,.87f,z,.22f,.22f,.04f,"985047");
        Box(x,.87f,z+.026f,.085f,.115f,.01f,"F4DCCA");
    }
}
