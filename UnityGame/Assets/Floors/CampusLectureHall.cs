using UnityEngine;

internal sealed partial class CampusFloorMesh
{
    static float HallRowSpacing(CampusRoom room)=>.53f+(room.depth-3)*.29f;

    internal static Vector3 HallSeat(CampusRoom room,int index)
    {
        int row=index/4,column=index%4;
        float side=column<2?-1:1;
        float distance=column==0 || column==3
            ?Mathf.Min(4.44f,room.width*.345f)
            :Mathf.Min(1.34f,room.width*.118f);
        return new Vector3(side*distance,HallRowRise(row),-room.depth*.5f+.41f+row*HallRowSpacing(room));
    }

    static float HallRowRise(int row)=>(3-row)*.11f;

    void LectureHall(CampusRoom room,RoomProgress progress)
    {
        bool conference=room.hall=="conference";
        float w=room.width,back=room.depth*.5f;
        string wool=conference?"3A6669":progress.interior>=1?"844E65":"784848";
        string oak=progress.interior==2?"E7BC83":"CBA172";
        string deskOak=conference?"8C7260":"A47854";
        string casework="5B4B50",brass="DDBC81";
        string aisle=conference?"4E716E":"73505C";
        float spacing=HallRowSpacing(room),tierWidth=conference?w-3.54f:w-.19f;
        float outer=HallSeat(room,3).x,inner=HallSeat(room,2).x;
        float deskWidth=outer-inner+.78f;
        for(int row=0;row<4;row++){
            float z=HallSeat(room,row*4).z-.011f,rise=HallRowRise(row);
            Box(0,.154f+rise*.5f,z+.035f,tierWidth,rise,spacing,"817869");
            Box(0,.157f+rise,z+.035f,tierWidth-.06f,.010f,spacing-.021f,oak);
            Box(0,.165f+rise,z+.035f,1.07f,.017f,spacing-.025f,aisle);
            Box(0,.158f+rise,z+.028f+spacing*.5f,tierWidth-.016f,.020f,.017f,"B28F68");
            for(int step=-1;step<=1;step+=2){
                Box(step*.49f,.177f+rise,z+spacing*.5f,.07f,.018f,.035f,brass);
                Box(step*(tierWidth*.5f-.25f),.168f+rise,z+.029f,.024f,.010f,spacing-.04f,"E0BC84");
            }
            for(int bank=-1;bank<=1;bank+=2){
                float desk=bank*(outer+inner)*.5f,deskZ=z+spacing*.45f;
                Box(desk,.56f+rise,deskZ,deskWidth,.075f,.223f,casework);
                Box(desk,.609f+rise,deskZ,deskWidth+.03f,.022f,.228f,deskOak);
                Box(desk,.618f+rise,deskZ-.110f,deskWidth-.04f,.021f,.017f,brass);
                for(int side=-1;side<=1;side+=2)
                    Box(desk+side*(deskWidth*.5f-.11f),.355f+rise,deskZ,.075f,.35f,.073f,casework);
                Box(desk,.466f+rise,deskZ+.11f,deskWidth-.16f,.11f,.028f,wool);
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
                    float paper=z+spacing*.46f;
                    Box(x,.629f+rise,paper,.198f,.019f,.093f,col%2==0?"EADCB9":"80A3A0");
                    Box(x+.071f,.642f+rise,paper+.013f,.091f,.009f,.014f,"9F765A");
                }
            }
        }

        float stage=back-.37f;
        Box(0,.197f,stage,tierWidth-.09f,.088f,.67f,oak);
        Box(0,.217f,stage-.331f,tierWidth-.18f,.039f,.022f,brass);
        HallStageLight(room,stage,oak);
        float screenWidth=conference?4.8f:Mathf.Min(3.2f,w*.34f);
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
            Box(0,.457f,stage-.04f,2.70f,.45f,.34f,casework);
            Box(0,.546f,stage-.221f,2.46f,.18f,.018f,"638480");
            for(int i=-5;i<=5;i++)
                Box(i*.193f,.436f,stage-.231f,.026f,.215f,.02f,"AF946F");
            Box(0,.694f,stage-.04f,2.77f,.045f,.397f,oak);
            for(int i=-1;i<=1;i++)Microphone(i*.70f,stage);
            for(int side=-1;side<=1;side+=2){
                PresentationStand(side*4.95f,stage,brass);
                float booth=side*(w*.5f-1.10f);
                Mat(booth,-.25f,1.60f,1.72f,aisle);
                Box(booth,.378f,-.15f,1.16f,.419f,.46f,casework);
                Box(booth,.608f,-.15f,1.23f,.050f,.50f,oak);
                for(int i=0;i<3;i++)
                    Box(booth+(i-1)*.243f,.636f,-.17f,.154f,.020f,.149f,i==1?"CB9374":"8EABA1");
                Books(booth,back-.47f,1.28f);
                Planter(booth,-back+.42f);
            }
        }else{
            float lectern=-w*.32f;
            Box(lectern,.49f,stage,.35f,.56f,.27f,casework);
            Box(lectern,.763f,stage,.49f,.066f,.32f,oak);
            Box(lectern,.495f,stage-.141f,.268f,.282f,.024f,brass);
            Microphone(lectern,stage,.80f);
            PresentationStand(w*.30f,stage,brass);
        }
    }

    void PresentationStand(float x,float z,string brass)
    {
        Box(x,.345f,z,.13f,.46f,.15f,"5B4B50");
        Box(x,.714f,z,1.39f,.39f,.16f,"394F5D");
        Box(x,.737f,z-.087f,1.26f,.291f,.017f,"6C9D99");
        Box(x,.826f,z-.10f,.94f,.023f,.014f,"BDD5C4");
        for(int bar=0;bar<7;bar++){
            float height=.028f+(bar*3%5)*.021f;
            Box(x+(bar-3)*.105f,.650f+height*.5f,z-.103f,.061f,height,.014f,brass);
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
