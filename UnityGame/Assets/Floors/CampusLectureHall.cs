using UnityEngine;

internal sealed partial class CampusFloorMesh
{
    const float HallRowSpacing=.53f;
    internal static Vector3 HallSeat(CampusRoom room,int index)
    {
        int row=index/4,column=index%4;
        float side=column<2?-1:1;
        float distance=column==0 || column==3?1.54f:.70f;
        return new Vector3(side*distance,HallRowRise(row),-room.depth*.5f+.41f+row*HallRowSpacing);
    }

    static float HallRowRise(int row)=>(3-row)*.11f;

    void LectureHall(CampusRoom room,RoomProgress progress)
    {
        bool conference=room.hall=="conference";
        float w=room.width,back=room.depth*.5f;
        string wool=conference?"3A6669":progress.interior>=1?"844E65":"784848";
        string oak=progress.interior==2?"E7BC83":"CBA172";
        string casework="5B4B50",brass="DDBC81";
        for(int row=0;row<4;row++){
            float z=HallSeat(room,row*4).z-.011f,rise=HallRowRise(row);
            Box(0,.154f+rise*.5f,z+.035f,w-.19f,rise,HallRowSpacing,"817869");
            Box(0,.157f+rise,z+.035f,w-.25f,.010f,HallRowSpacing-.021f,oak);
            Box(0,.165f+rise,z+.035f,1.0f,.017f,HallRowSpacing-.025f,conference?"4E716E":"73505C");
            for(int step=-1;step<=1;step+=2)
                Box(step*.46f,.177f+rise,z+.29f,.07f,.018f,.035f,brass);
            for(int bank=-1;bank<=1;bank+=2){
                float desk=bank*1.12f,deskZ=z+.238f;
                Box(desk,.57f+rise,deskZ,1.52f,.054f,.223f,casework);
                Box(desk,.603f+rise,deskZ,1.55f,.019f,.228f,oak);
                Box(desk,.55f+rise,deskZ-.115f,1.49f,.026f,.017f,brass);
                foreach(float side in new[]{-.65f,.65f})
                    Box(desk+side,.35f+rise,deskZ,.075f,.35f,.073f,casework);
            }
            for(int col=0;col<4;col++){
                var chair=HallSeat(room,row*4+col);
                float x=chair.x;
                Box(x,.225f+rise,z,.28f,.13f,.24f,casework);
                Box(x,.345f+rise,z,.380f,.082f,.266f,wool);
                Box(x,.426f+rise,z-.131f,.39f,.29f,.078f,casework);
                Box(x,.492f+rise,z-.177f,.327f,.137f,.018f,wool);
                Box(x,.579f+rise,z-.137f,.365f,.031f,.081f,oak);
                for(int side=-1;side<=1;side+=2)
                    Box(x+side*.191f,.392f+rise,z,.045f,.055f,.24f,brass);
                if((row+col)%3!=1){
                    Box(x,.621f+rise,z+.252f,.198f,.019f,.093f,col%2==0?"EADCB9":"80A3A0");
                    Box(x+.071f,.634f+rise,z+.265f,.091f,.009f,.014f,"9F765A");
                }
            }
        }

        float stage=back-.37f;
        Box(0,.197f,stage,w-.25f,.088f,.67f,oak);
        Box(0,.217f,stage-.331f,w-.35f,.039f,.022f,brass);
        HallStageLight(room,stage,oak);
        float screenWidth=conference?3.65f:Mathf.Min(2.65f,w*.31f);
        wallIndex=roomIndex;
        Box(0,1.303f,back-.085f,screenWidth+.13f,.697f,.084f,casework);
        luminous=progress.equipment>0?.25f:0;
        Box(0,1.308f,back-.137f,screenWidth,.614f,.018f,progress.equipment>=1?"D1E6DE":"B9CBC5");
        for(int i=0;i<5;i++){
            float chart=-screenWidth*.40f+i*screenWidth*.083f;
            float height=.075f+.041f*i;
            Box(chart,1.115f+height*.5f,back-.151f,.095f,height,.012f,conference?"568987":"A97059");
            Box(screenWidth*.20f,1.52f-i*.082f,back-.151f,screenWidth*(.30f-.04f*(i%3)),.021f,.012f,"71958F");
        }
        luminous=0;
        for(int side=-1;side<=1;side+=2){
            float panel=side*(screenWidth*.5f+.55f);
            Box(panel,1.0f,back-.069f,.56f,1.32f,.11f,"83674F");
            for(int slat=0;slat<6;slat++)
                Box(panel+(slat-2.5f)*.081f,1.03f,back-.132f,.061f,1.21f,.028f,oak);
        }
        wallIndex=0;
        if(conference){
            Table(0,stage-.013f,2.4f,.335f);
            for(int i=-1;i<=1;i++)Microphone(i*.70f,stage);
            for(int side=-1;side<=1;side+=2){
                float display=side*4.38f;
                Box(display,.74f,stage,1.47f,.23f,.23f,"394F5D");
                Box(display,.766f,stage-.124f,1.33f,.138f,.023f,"85B9B0");
                Box(display,.36f,stage,.138f,.56f,.16f,casework);
                for(int bar=0;bar<7;bar++)
                    Box(display+(bar-3)*.153f,.758f+(bar%2)*.034f,stage-.14f,.079f,.023f,.015f,brass);
                Mat(side*5.65f,-.19f,1.8f,1.9f,"A2977F");
                Books(side*6.70f,back-.47f,.89f);
                Planter(side*6.40f,-back+.34f);
            }
        }else{
            float lectern=-2.54f;
            Box(lectern,.49f,stage,.35f,.56f,.27f,casework);
            Box(lectern,.763f,stage,.49f,.066f,.32f,oak);
            Box(lectern,.495f,stage-.141f,.268f,.282f,.024f,brass);
            Microphone(lectern,stage,.80f);
        }
    }

    void HallStageLight(CampusRoom room,float stage,string oak)
    {
        float pane=Mathf.Min(.99f,room.width*.12f),window=room.width*.39f;
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<6;i++){
                float t=i/6f;
                float center=side*window-.15f*t;
                luminous=-(1-t*.81f);
                Box(center,.243f,stage+.237f-i*.099f,pane*(.92f+t*.3f),.002f,.098f,oak);
            }
        luminous=0;
    }

    void Microphone(float x,float z,float y=.68f)
    {
        Box(x,y,z,.11f,.026f,.078f,"526267");
        Box(x,y+.10f,z,.025f,.19f,.021f,"3A474F");
        Box(x,y+.19f,z-.035f,.055f,.046f,.059f,"6C8683");
    }

    void Planter(float x,float z)
    {
        Box(x,.285f,z,.35f,.24f,.35f,"8B6359");
        Box(x,.411f,z,.395f,.042f,.396f,"BB8D6F");
        Box(x,.575f,z,.073f,.32f,.069f,"678059");
        Box(x-.061f,.65f,z,.14f,.121f,.18f,"80995D");
        Box(x+.059f,.72f,z,.16f,.14f,.131f,"A0AD72");
    }

    void Lobby(CampusRoom room)
    {
        const string tile="D9D0BA",frame="386670",blue="78A4B3";
        float edge=room.width*.5f,outer=room.depth*.5f;
        Box(0,.08f,0,room.width,.105f,room.depth,tile);
        Box(0,.142f,0,room.width-.036f,.028f,room.depth-.014f,"C8C5B2");
        for(int row=0;row<7;row++){
            float z=-outer+.22f+row*.466f;
            Box(0,.157f,z,room.width-.09f,.009f,.018f,"9D9F91");
            foreach(float x in new[]{-.90f,.90f})
                Box(x,.158f,z+.20f,.016f,.008f,.38f,"B2AB99");
        }
        Box(0,.161f,outer-.33f,1.67f,.017f,.46f,"465D5C");
        for(int rib=0;rib<6;rib++)
            Box(0,.173f,outer-.52f+rib*.075f,1.56f,.009f,.019f,"719090");
        foreach(float side in new[]{-1f,1f}){
            float x=side*(edge-.09f);
            Box(x,.24f,.38f,.152f,.15f,2.42f,frame);
            Box(x,.84f,.53f,.051f,1.04f,2.10f,blue);
            Box(x,.69f,.53f,.064f,.047f,2.15f,"B2CDD0");
            for(int post=0;post<4;post++)
                Box(x,.84f,-.54f+post*.72f,.093f,1.07f,.092f,frame);
            Box(side*.96f,.95f,outer-.032f,.13f,1.55f,.126f,frame);
            Box(side*1.151f,.95f,outer-.031f,.31f,1.49f,.047f,"5A879A");
            Box(side*1.143f,1.475f,outer-.060f,.253f,.081f,.012f,"B7CCD0");
        }
        Box(0,1.925f,outer-.02f,room.width+.04f,.236f,.17f,"AF644B");
        Box(0,1.821f,outer-.120f,1.55f,.077f,.036f,"E7C692");
        luminous=.24f;
        Box(0,1.799f,outer-.011f,1.29f,.024f,.11f,"F5E0A9");
        luminous=0;
        // Enamel chevrons keep the lift approach readable on a rotated camera.
        for(int i=0;i<4;i++){
            Box(-.07f*(4-i),.165f,-.78f+i*.093f,.092f,.009f,.044f,"608782");
            Box(.07f*(4-i),.165f,-.78f+i*.093f,.092f,.009f,.044f,"608782");
        }
    }
}
