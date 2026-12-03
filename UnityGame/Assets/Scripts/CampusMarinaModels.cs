using UnityEngine;

internal static class CampusMarinaModels
{
    const string Steel="456065", Trim="758A83", Honey="D3A677", DarkWood="9E7656";
    const string Green="4F837E", Warm="EBD3A1", Red="C16A52";

    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}

    internal static Transform Build(Transform parent,Material ink,Transform[] upgrades)
    {
        var pontoon=new CampusPropMesh();
        Deck(pontoon,0,.3075f,1.74f,2.925f);
        Deck(pontoon,.66f,-1.65f,3.05f,.99f);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<3;i++)Post(pontoon,side*.818f,1.47f-i*1.52f,i!=1);
            pontoon.Box(side*.854f,.24f,.75f,.047f,.045f,1.36f,Trim);
            pontoon.Box(side*.854f,.382f,.75f,.046f,.043f,1.34f,Trim);
            pontoon.Box(side*.896f,-.176f,-1.17f,.12f,.29f,.22f,"59635B");
        }
        pontoon.Box(0,.112f,1.781f,1.54f,.043f,.085f,"AAA698");
        for(int i=0;i<11;i++)pontoon.Box((i-5)*.136f,.139f,1.743f,.091f,.016f,.085f,"D7C49A");
        var pier=pontoon.Build(parent,"Береговой настил яхт-клуба",ink,new Vector3(6.65f,0,-9.60f));

        var hut=new CampusPropMesh();
        hut.Box(0,.057f,0,2.25f,.336f,1.22f,"A28E78");
        for(int row=0;row<5;row++)
            hut.Box(0,.227f,(row-2)*.24f,2.225f,.036f,.225f,row%2==0?Honey:DarkWood);
        hut.Box(0,.745f,0,1.91f,1.045f,.84f,Green);
        for(int row=0;row<8;row++){
            float y=.282f+row*.118f;
            hut.Box(0,y,-.429f,1.90f,.086f,.025f,row%3==0?"548D87":"467470");
            hut.Box(0,y,.429f,1.90f,.086f,.024f,row%3==0?"548D87":"467470");
        }
        hut.Box(.25f,.919f,.462f,1.21f,.54f,.05f,Steel);
        hut.Box(.25f,.919f,.497f,1.096f,.437f,.024f,"87A5A2");
        hut.Box(.11f,.919f,.515f,.035f,.46f,.023f,Warm);
        hut.Box(.25f,.923f,.52f,1.08f,.026f,.018f,"C8CDAC");
        hut.Box(.06f,.672f,.60f,1.58f,.093f,.293f,Honey);
        hut.Box(.06f,.715f,.643f,1.54f,.027f,.192f,Warm);
        hut.Box(-.78f,.718f,.463f,.26f,.80f,.049f,Steel);
        hut.Box(-.78f,.708f,.498f,.205f,.702f,.024f,"79928E");
        hut.Box(-.73f,.672f,.516f,.039f,.028f,.018f,"F2C880");
        hut.Box(-.184f,.744f,.606f,.232f,.033f,.118f,"BC8968");
        hut.Box(.57f,.753f,.626f,.195f,.062f,.135f,"E3BC83");

        // Two pitches of ribbed metal; the eaves and striped awning read from both camera sides.
        Roof(hut);
        for(int i=0;i<10;i++){
            float x=(i-4.5f)*.194f;
            string stripe=i%2==0?"659489":"EBDABC";
            hut.Face(Paint(stripe),new Vector3(x-.095f,1.234f,.438f),new Vector3(x+.095f,1.234f,.438f),
                new Vector3(x+.095f,1.096f,.82f),new Vector3(x-.095f,1.096f,.82f));
            hut.Box(x,1.065f,.815f,.188f,.071f,.043f,stripe);
        }
        hut.Box(-.571f,1.46f,.48f,.78f,.438f,.058f,"466C66");
        hut.Box(-.571f,1.681f,.49f,.815f,.034f,.062f,"789890");
        Sign(hut,-.57f,1.47f,.518f);
        for(int side=-1;side<=1;side+=2){
            hut.Box(side*.95f,.737f,.43f,.098f,1.05f,.077f,Trim);
            hut.Box(side*1.019f,.795f,-.026f,.034f,.44f,.56f,Steel);
            hut.Box(side*1.043f,.807f,-.031f,.023f,.351f,.465f,"89A2A0");
        }
        upgrades[0]=hut.Build(parent,"Павильон яхт-клуба",ink,new Vector3(4.66f,0,-7.78f));
        var hot=new Material(ink);hot.SetFloat("_CampusFacade",3);
        var lanterns=new CampusPropMesh();
        for(int side=-1;side<=1;side+=2){
            lanterns.Box(side*.72f,.998f,.481f,.104f,.142f,.063f,Warm);
            lanterns.Box(side*.72f,.965f,.519f,.095f,.040f,.023f,"F8E9BB");
        }
        lanterns.Build(upgrades[0],"Подсветка кассы яхт-клуба",hot,Vector3.zero);

        var rack=new CampusPropMesh();
        rack.Box(-.06f,.122f,0,1.24f,.153f,.44f,Steel);
        rack.Box(-.06f,.23f,0,1.27f,.071f,.46f,"AB8D69");
        for(int i=0;i<5;i++){
            float x=(i-2)*.21f;
            rack.Box(x,.60f,.048f,.047f,.82f,.056f,"C89B62");
            rack.Box(x,1.057f,.049f,i%2==0?.152f:.111f,.254f,.066f,i%2==0?Red:Warm);
            rack.Box(x,1.075f,.088f,.061f,.147f,.019f,"E4B985");
        }
        rack.Box(-.051f,.537f,.031f,1.237f,.074f,.112f,Green);
        upgrades[1]=rack.Build(parent,"Вёсла и спасательные жилеты",ink,new Vector3(8.43f,.04f,-7.63f));
        var flag=new CampusPropMesh();
        flag.Box(0,1.045f,0,.066f,2.10f,.071f,Steel);
        flag.Box(0,2.111f,0,.102f,.086f,.103f,"C9B482");
        flag.Box(.273f,1.794f,0,.56f,.29f,.043f,Red);
        flag.Box(.273f,1.805f,.025f,.52f,.059f,.014f,Warm);
        flag.Box(.457f,1.726f,.029f,.17f,.038f,.013f,"CBD9B8");
        flag.Box(-.36f,.59f,0,.51f,.72f,.078f,Steel);
        flag.Box(-.36f,.61f,.046f,.385f,.526f,.024f,Warm);
        for(int row=0;row<4;row++)flag.Box(-.35f,.755f-row*.091f,.064f,.296f,.035f,.012f,row==1?"709890":"8C8A70");
        upgrades[2]=flag.Build(pier,"Флаг и табло регаты",ink,new Vector3(1.0f,.10f,.73f));

        var extra=new CampusPropMesh();
        extra.Box(1.25f,.148f,-2.023f,.87f,.095f,.67f,Steel);
        extra.Box(1.29f,.421f,-2.032f,.53f,.532f,.48f,Green);
        extra.Box(1.29f,.725f,-2.032f,.63f,.083f,.54f,Trim);
        extra.Box(1.289f,.537f,-1.78f,.39f,.20f,.044f,"374C57");
        extra.Box(1.16f,.53f,-1.745f,.097f,.064f,.024f,"96D6B0");
        extra.Box(1.402f,.53f,-1.745f,.097f,.064f,.025f,"ECC87E");
        extra.Box(2.07f,.981f,-2.01f,.087f,1.68f,.089f,Steel);
        extra.Box(1.662f,1.845f,-2.01f,.899f,.091f,.081f,Trim);
        extra.Box(1.27f,1.522f,-2.01f,.026f,.54f,.027f,"846C52");
        extra.Box(1.27f,1.24f,-2.01f,.132f,.12f,.063f,Red);
        upgrades[3]=extra.Build(pier,"Автоматическая швартовочная станция",ink,Vector3.zero);
        return pier;
    }

    internal static Transform Berths(Transform pier,Material ink)
    {
        var deck=new CampusPropMesh();
        Deck(deck,1.74f,-4.675f,.74f,5.06f);
        for(int i=0;i<5;i++)Post(deck,1.987f,-2.16f-i*1.18f,i==0);
        return deck.Build(pier,"Посадочная дорожка флотилии",ink,Vector3.zero);
    }

    static void Roof(CampusPropMesh mesh)
    {
        const float span=2.18f;
        for(int side=-1;side<=1;side+=2)
            mesh.Face(Paint(Steel),new Vector3(-1.087f,1.312f,side*.596f),new Vector3(1.087f,1.312f,side*.596f),
                new Vector3(1.087f,1.567f,0),new Vector3(-1.087f,1.567f,0));
        for(int slat=0;slat<13;slat++){
            float x=-span*.5f+slat*span/13f;
            Color32 dark=Paint(slat%3==0?"667D7D":"4A6267");
            Color32 bright=Paint(slat%3==0?"86958B":"6F8481");
            float next=x+span/13f-.008f;
            mesh.Face(dark,new Vector3(x,1.33f,-.60f),new Vector3(next,1.33f,-.60f),
                new Vector3(next,1.58f,0),new Vector3(x,1.58f,0));
            mesh.Face(bright,new Vector3(x,1.58f,0),new Vector3(next,1.58f,0),
                new Vector3(next,1.327f,.60f),new Vector3(x,1.327f,.60f));
        }
        for(int side=-1;side<=1;side+=2){
            float x=side*1.080f;
            mesh.Face(Paint("3B615F"),new Vector3(x,1.298f,-.57f),new Vector3(x,1.298f,.57f),new Vector3(x,1.572f,0));
            mesh.Box(0,1.321f,side*.583f,span+.036f,.069f,.072f,Steel);
        }
        mesh.Box(0,1.591f,0,span+.056f,.062f,.102f,"9AA59B");
    }

    static void Sign(CampusPropMesh mesh,float x,float y,float z)
    {
        string[] sail={"...X...","..XX...",".XXX...","XXXX...","....X..","XXXXXX.",".XXXX.."};
        for(int row=0;row<sail.Length;row++)
            for(int col=0;col<sail[row].Length;col++)
                if(sail[row][col]=='X')
                    mesh.Box(x+(col-3)*.061f,y+(3-row)*.048f,z,.058f,.044f,.017f,row<5?"F5E3B6":"DF9873");
    }

    static void Post(CampusPropMesh mesh,float x,float z,bool tape)
    {
        mesh.Box(x,-.008f,z,.169f,.65f,.172f,Steel);
        mesh.Box(x,.328f,z,.199f,.044f,.203f,Trim);
        if(tape)mesh.Box(x,.259f,z,.178f,.111f,.183f,Warm);
    }

    static void Deck(CampusPropMesh mesh,float x,float z,float width,float depth)
    {
        mesh.Box(x,-.109f,z,width,.291f,depth,"61726C");
        int rows=Mathf.RoundToInt(depth/.195f);
        for(int i=0;i<rows;i++){
            float pitch=depth/rows;
            float offset=z-depth*.5f+(i+.5f)*pitch;
            mesh.Box(x,.068f,offset,width-.031f,.072f,pitch-.010f,i%4==0?DarkWood:Honey);
            mesh.Box(x+(i%3-1)*width*.177f,.106f,offset-.021f,width*.46f,.009f,.018f,"E5BE8C");
            for(int side=-1;side<=1;side+=2)
                mesh.Box(x+side*(width*.5f-.125f),.104f,offset,.017f,.012f,.026f,"6F6C60");
        }
    }
}
