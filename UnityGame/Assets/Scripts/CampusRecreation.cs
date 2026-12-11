using UnityEngine;

internal sealed class CampusRecreation
{
    internal static readonly Vector3 Court=CampusSite.CourtSite, Fishing=new(23.8f,0,-6.8f);
    internal static readonly Vector3 FishingShelter=Fishing+new Vector3(-2.80f,0,.90f);
    readonly Transform[] court=new Transform[3], fishing=new Transform[3];
    readonly Transform[] rods=new Transform[4], floats=new Transform[4];
    readonly CampusProjectVisit[] players=new CampusProjectVisit[6], anglers=new CampusProjectVisit[4];
    readonly Transform ball;
    readonly Transform closedCourt,closedFishing;
    static readonly float[] Platforms={-2.64f,-.89f,.88f,2.63f};

    internal CampusRecreation(Transform parent,Material ink)
    {
        closedCourt=LockedPlot(parent,ink,Court+new Vector3(0,0,-2.36f),false);
        closedFishing=LockedPlot(parent,ink,Fishing+new Vector3(0,0,1.05f),true);
        ball=BuildCourt(parent,ink);
        BuildFishing(parent,ink);
    }

    static Transform LockedPlot(Transform parent,Material ink,Vector3 position,bool shore)
    {
        var lot=new CampusPropMesh();
        int planks=shore?4:7;
        for(int i=0;i<planks;i++){
            float x=(i-(planks-1)*.5f)*.56f;
            lot.Box(x,.68f,0,.51f,.56f,.09f,i%2==0?"A58266":"B99570");
            lot.Box(x,.885f,-.049f,.43f,.035f,.023f,"D4AD78");
            if(i%3==0){
                lot.Box(x,.58f,.02f,.10f,1.15f,.14f,"4E6461");
                lot.Box(x,1.17f,.02f,.15f,.041f,.163f,"798D85");
            }
        }
        lot.Box(0,.56f,.061f,planks*.56f,.059f,.05f,"DDC08D");
        lot.Box(0,1.29f,.015f,.99f,.61f,.09f,"485B5C");
        lot.Box(0,1.29f,-.037f,.83f,.46f,.04f,shore?"426E72":"536F65");
        string[] symbol=shore?new[]{".XX..X","XXXXXX",".XX..X"}:new[]{".XXX.","XX.XX","XXXXX","XX.XX",".XXX."};
        for(int y=0;y<symbol.Length;y++)for(int x=0;x<symbol[y].Length;x++)
            if(symbol[y][x]=='X')
                lot.Box((x-(symbol[y].Length-1)*.5f)*.065f,1.29f+((symbol.Length-1)*.5f-y)*.062f,-.064f,.061f,.058f,.01f,"DCCCA2");
        return lot.Build(parent,shore?"Место для рыбацкого клуба":"Закрытая спортплощадка",ink,position);
    }

    Transform BuildCourt(Transform parent,Material ink)
    {
        var baseMesh=new CampusPropMesh();
        baseMesh.Box(0,.055f,0,10.33f,.21f,5.75f,"AA9B79");
        baseMesh.Box(0,.163f,0,10.07f,.06f,5.39f,"385C62");
        for(int i=0;i<20;i++)foreach(float side in new[]{-1f,1f}){
            float x=(i-9.5f)*.51f,z=side*2.736f;
            baseMesh.Box(x,.171f,z,.467f,.086f,.21f,i%3==0?"A79982":"B8A88C");
            if(i%4==0){
                baseMesh.Box(x,.219f,z,.35f,.012f,.156f,"657371");
                for(int notch=0;notch<3;notch++)
                    baseMesh.Box(x-.12f+notch*.12f,.227f,z,.031f,.008f,.13f,"3B5357");
            }
        }
        const string chalk="EFE3B3";
        for(int row=0;row<8;row++){
            float x=-4.224f+.608f*(row+.5f);
            string left=row%2==0?"618F77":"557F70",right=row%2==0?"5F8F78":"608574";
            baseMesh.Box(x-2.0f*.24f,.2f,0,.606f,.02f,4.34f,left);
            baseMesh.Box(-x+2.0f*.24f,.2f,0,.606f,.02f,4.34f,right);
        }
        baseMesh.Box(0,.212f,0,.042f,.015f,4.38f,chalk);
        foreach(float side in new[]{-1f,1f}){
            baseMesh.Box(0,.21f,2.20f*side,9.42f,.016f,.047f,chalk);
            baseMesh.Box(4.71f*side,.21f,0,.047f,.016f,4.42f,chalk);
            baseMesh.Box(4.18f*side,.216f,0,.038f,.012f,2.02f,chalk);
            foreach(float mark in new[]{-1f,1f})
                baseMesh.Box(4.43f*side,.214f,1.0f*mark,.54f,.013f,.04f,chalk);
            // The metal goal opens towards the center of the court.
            float gx=side*4.68f;
            foreach(float z in new[]{-.79f,.79f}){
                baseMesh.Box(gx,.67f,z,.095f,.94f,.085f,"F5E7BA");
                baseMesh.Box(gx+side*.21f,.31f,z,.44f,.13f,.071f,"BD886D");
            }
            baseMesh.Box(gx,1.13f,0,.095f,.088f,1.65f,"F5E7BA");
            for(int j=-4;j<=4;j++)baseMesh.Box(gx+side*.23f,.64f,j*.167f,.034f,.70f,.026f,"849E91");
            for(int j=0;j<5;j++)baseMesh.Box(gx+side*.238f,.28f+j*.14f,0,.029f,.024f,1.47f,"849E91");
        }
        for(int j=0;j<20;j++){
            float angle=j*.31416f;
            baseMesh.Box(Mathf.Cos(angle)*.56f,.216f,Mathf.Sin(angle)*.56f,.095f,.013f,.095f,chalk);
        }
        for(int i=0;i<54;i++){
            float x=(Mathf.Repeat(i*.618034f,1)-.5f)*8.8f,z=(Mathf.Repeat(i*.41421356f,1)-.5f)*3.95f;
            baseMesh.Box(x,.211f,z,.052f+i%3*.020f,.004f,.041f,i%3==0?"7AA18A":"679684");
        }
        foreach(float side in new[]{-1f,1f}){
            baseMesh.Box(side*4.77f,.469f,2.77f,.072f,.58f,.085f,"596F71");
            baseMesh.Box(side*4.77f,.789f,2.77f,.28f,.23f,.078f,"476867");
            baseMesh.Box(side*4.77f,.799f,2.725f,.204f,.154f,.02f,"E1BD79");
        }
        court[0]=baseMesh.Build(parent,"Поле для мини-футбола",ink,Court);

        var training=new CampusPropMesh();
        for(int i=0;i<4;i++){
            float x=-3.6f+i*2.15f;
            training.Box(x,.95f,2.68f,.08f,1.85f,.08f,"4B5864");
            training.Box(x,.14f,2.68f,.19f,.15f,.19f,"877460");
        }
        training.Box(-.375f,1.84f,2.68f,6.6f,.071f,.069f,"4B5864");
        for(int j=0;j<10;j++)training.Box(-2.77f+j*.17f,.26f,2.73f,.086f,.20f,.086f,j%2==0?"E38A54":"F0B866");
        training.Box(1.09f,.37f,2.64f,1.36f,.61f,.43f,"795E56");
        training.Box(1.09f,.69f,2.62f,1.46f,.089f,.52f,"E5C598");
        for(int j=0;j<3;j++){
            float x=-3.07f+j*.52f;
            training.Box(x,.119f,2.78f,.36f,.056f,.35f,"506569");
            training.Box(x,.221f,2.78f,.27f,.15f,.24f,"CD8259");
            training.Box(x,.345f,2.78f,.14f,.104f,.14f,"D99962");
            training.Box(x,.412f,2.78f,.071f,.046f,.086f,"E1AB70");
        }
        for(int i=0;i<5;i++){
            training.Box(.43f+i*.29f,.735f,2.635f,.217f,.033f,.41f,"B79A74");
            training.Box(.43f+i*.29f,.381f,2.412f,.033f,.43f,.018f,"9F7961");
        }
        training.Box(3.55f,.42f,2.70f,.68f,.65f,.34f,"55746D");
        training.Box(3.55f,.76f,2.70f,.74f,.067f,.40f,"8C9C86");
        for(int i=0;i<3;i++)
            training.Box(3.34f+i*.21f,.54f,2.518f,.136f,.028f,.037f,"C5B687");
        court[1]=training.Build(parent,"Тренажёры и инвентарь",ink,Court);

        var stand=new CampusPropMesh();
        CampusBenches.LitterBin(stand,-3.69f,CampusBenches.Lawn,3.53f);
        var floods=new CampusPropMesh();
        for(int row=0;row<3;row++){
            float z=3.0f+row*.43f,h=.17f+row*.24f;
            stand.Box(0,h,z,6.52f,.27f,.4f,"674D43");
            for(int j=0;j<9;j++)stand.Box(-2.8f+j*.70f,h+.17f,z,.65f,.083f,.38f,j%2==0?"DFAB75":"B9845D");
        }
        for(int side=-1;side<=1;side+=2){
            stand.Box(side*4.97f,1.44f,2.58f,.099f,2.86f,.10f,"4A5865");
            stand.Box(side*4.97f,2.80f,2.47f,.54f,.186f,.43f,"333F4C");
            for(int j=-1;j<=1;j++)floods.Box(side*4.97f+j*.14f,2.695f,2.37f,.106f,.048f,.196f,"F2DCA1");
            stand.Box(side*4.97f,1.02f,2.58f,.159f,.218f,.17f,"637D78");
            stand.Box(side*4.97f,2.913f,2.46f,.47f,.049f,.37f,"677F7D");
        }
        stand.Box(0,1.65f,3.98f,1.88f,.69f,.12f,"45545F");
        for(int j=0;j<4;j++)stand.Box(-.66f+j*.42f,1.65f,3.895f,.225f,.207f,.03f,j%2==0?"DABF82":"A7CAA2");
        foreach(float side in new[]{-1f,1f}){
            stand.Box(side*.77f,.90f,3.99f,.075f,1.45f,.13f,"526E6D");
            stand.Box(side*3.47f,.61f,3.45f,.085f,.98f,1.25f,"5A7470");
            stand.Box(side*3.47f,1.15f,3.45f,.104f,.09f,1.37f,"8E9D84");
        }
        court[2]=stand.Build(parent,"Трибуна и табло",ink,Court);
        var floodMaterial=new Material(ink);
        floodMaterial.SetFloat("_CampusFacade",3);
        floods.Build(court[2],"Светодиоды спортивных прожекторов",floodMaterial,Vector3.zero);

        var round=new CampusPropMesh();
        round.Box(0,.035f,0,.135f,.16f,.158f,"FAEDD2");
        round.Box(-.046f,.054f,-.049f,.059f,.068f,.065f,"494759");
        round.Box(.061f,.037f,.043f,.03f,.056f,.062f,"535267");
        for(int i=0;i<players.Length;i++){
            float side=(i%2==0?-1:1)*1.8f,z=(i/2-1)*1.30f;
            var lap=new Vector3[17];
            for(int j=0;j<lap.Length;j++){
                float a=j*Mathf.PI*2/(lap.Length-1);
                lap[j]=Court+new Vector3(side+Mathf.Sin(a)*1.05f,.21f,z-Mathf.Cos(a)*.37f);
            }
            players[i]=new CampusProjectVisit(parent,CampusVenue.Court,i,14-i,
                new CampusFootpath(CampusLakeside.ToCourt[^1],Court+new Vector3(0,.21f,-1.96f),lap[0]),new CampusFootpath(lap));
        }
        return round.Build(court[0],"Футбольный мяч",ink,Vector3.up*.29f);
    }

    void BuildFishing(Transform parent,Material ink)
    {
        var dock=new CampusPropMesh(CampusFinish.Timber);
        for(int i=0;i<15;i++){
            float z=1.15f-i*.24f;
            dock.Box(0,.09f,z,1.18f,.18f,.226f,i%3==0?"A98159":"C29B72");
            dock.Box((i%3-1)*.19f,.184f,z+.052f,.56f,.008f,.030f,"DFC099");
            foreach(float x in new[]{-.45f,.45f})
                dock.Box(x,.186f,z-.065f,.031f,.009f,.034f,"725D4E");
        }
        for(int i=0;i<22;i++){
            float x=-3.17f+i*.30f;
            dock.Box(x,.09f,-2.51f,.284f,.187f,1.33f,i%4==0?"B28A61":"D3AD80");
            dock.Box(x+.063f,.188f,-2.56f+(i%3-1)*.19f,.026f,.008f,.63f,"E0BC8B");
        }
        foreach(float side in new[]{-1f,1f}){
            dock.Box(side*.60f,.18f,-.48f,.10f,.13f,3.63f,"795F52");
            foreach(float z in new[]{1.12f,.01f,-1.16f})dock.Box(side*.60f,.115f,z,.145f,.92f,.145f,"6C5549");
            foreach(float x in new[]{.88f,2.27f,3.0f})dock.Box(side*x,.115f,-3.00f,.16f,.92f,.16f,"6C5549");
            dock.Box(side*3.22f,.33f,-2.44f,.13f,.26f,1.43f,"A97454");
            dock.Box(side*3.22f,.484f,-2.44f,.16f,.070f,1.49f,"C99867");
            dock.Box(side*2.30f,.253f,-2.03f,1.70f,.10f,.13f,"BC8A5E");
            foreach(float x in new[]{1.06f,2.99f}){
                dock.Box(side*x,.439f,-2.010f,.083f,.54f,.116f,"606E65");
                dock.Box(side*x,.719f,-2.010f,.124f,.076f,.145f,"918F73");
            }
        }
        for(int i=0;i<4;i++){
            float x=Platforms[i];
            dock.Box(x,.31f,-2.43f,.39f,.25f,.40f,i%2==0?"73867E":"A45849");
            dock.Box(x,.44f,-2.43f,.39f,.048f,.40f,"C8B992");
            dock.Box(x-.34f,.31f,-2.51f,.188f,.25f,.18f,"6E7F73");
            dock.Box(x-.34f,.446f,-2.51f,.204f,.039f,.20f,"A8A783");
            dock.Box(x-.34f,.462f,-2.56f,.122f,.026f,.077f,"C7AA77");
        }
        fishing[0]=dock.Build(parent,"Рыбацкий причал",ink,Fishing);

        var shed=new CampusPropMesh();
        shed.Box(0,.67f,0,2.02f,1.43f,1.48f,"8F654B",finish:CampusFinish.Timber);
        shed.Box(0,1.42f,0,2.13f,.16f,1.65f,"6D5141");
        for(int row=0;row<7;row++)shed.Box(0,1.55f+Mathf.Sin(row*Mathf.PI/6)*.22f,-.78f+row*.26f,2.23f,.12f,.27f,
            row%2==0?"2F6969":"43817C");
        shed.Box(.44f,.84f,-.75f,.78f,.53f,.058f,"384D55");
        shed.Box(.44f,.87f,-.789f,.69f,.36f,.03f,"9BB2AA");
        shed.Box(.44f,.88f,-.811f,.054f,.40f,.02f,"E6C795");
        shed.Box(-.54f,.63f,-.75f,.55f,1.06f,.053f,"624C40");
        shed.Box(-.35f,.60f,-.787f,.062f,.071f,.032f,"F0CB78");
        for(int i=0;i<7;i++){
            float y=.235f+i*.153f;
            shed.Box(-1.021f,y,0,.036f,.039f,1.45f,"B58966");
            shed.Box(1.021f,y,0,.036f,.039f,1.45f,"B58966");
        }
        foreach(float x in new[]{-.98f,.97f})
            shed.Box(x,.745f,-.792f,.092f,1.324f,.092f,"B69874");
        shed.Box(-.53f,.077f,-.965f,.84f,.144f,.39f,"A1A591");
        shed.Box(.42f,.11f,-.91f,1.02f,.138f,.31f,"948D75");
        for(int i=0;i<7;i++)shed.Box(.46f,.57f+i*.097f,-.819f,.91f,.037f,.066f,i%2==0?"C49A70":"8D674A");
        shed.Box(.42f,1.27f,-.829f,.93f,.17f,.047f,"D4B378");
        for(int j=0;j<5;j++)shed.Box(.14f+j*.14f,1.28f,-.853f,.075f,.052f,.015f,"466661");
        fishing[1]=shed.Build(parent,"Прокат снастей",ink,Fishing+new Vector3(2.27f,.07f,2.18f));

        var awning=new CampusPropMesh(CampusFinish.Cloth);
        foreach(float x in new[]{-1.42f,1.42f})foreach(float z in new[]{-.55f,.55f})
            awning.Box(x,1.12f,z,.095f,2.19f,.10f,"715441");
        for(int i=0;i<14;i++){
            float x=-1.52f+i*.231f;
            // The striped canvas falls from a ridge pole and ends in a cut valance.
            var fabric=CampusPropMesh.Ink(i%2==0?"D6B87D":"985A4E");
            const float edge=2.193f, half=.1155f;
            Vector3 left=new(x-half,edge,-.78f),right=new(x+half,edge,-.78f);
            Vector3 ridgeL=new(x-half,2.44f,-.03f),ridgeR=new(x+half,2.44f,-.03f);
            awning.Face(fabric,left,ridgeL,ridgeR,right);
            awning.Face(fabric*.88f,ridgeL,new Vector3(left.x,edge,.76f),new Vector3(right.x,edge,.76f),ridgeR);
            awning.Face(fabric*.81f,left,right,right+Vector3.down*.11f,
                right+new Vector3(-.045f,-.19f,0),left+new Vector3(.045f,-.19f,0),left+Vector3.down*.11f);
        }
        awning.Place(new Vector3(0,CampusBenches.Lawn,.12f),Quaternion.Euler(0,180,0));
        CampusBenches.Append(awning,0,0,0);
        awning.Place(Vector3.zero,Quaternion.identity);
        awning.Box(0,2.068f,-.768f,3.35f,.036f,.035f,"D8BE89");
        for(int i=0;i<12;i++)
            awning.Box(-1.41f+i*.256f,1.971f,-.780f,.035f,.071f,.044f,"CDC198");
        fishing[2]=awning.Build(parent,"Навес для рыболовов",ink,FishingShelter);

        for(int i=0;i<anglers.Length;i++){
            float x=Platforms[i];
            anglers[i]=new CampusProjectVisit(parent,CampusVenue.Fishing,i,3+i*3,new CampusFootpath(
                CampusLakeside.ToFishing[^1],Fishing+new Vector3(0,.19f,1.04f),
                Fishing+new Vector3(0,.19f,-2.73f),Fishing+new Vector3(x,.19f,-2.73f),
                Fishing+new Vector3(x,.43f,-2.46f)));
            var pole=new CampusPropMesh();
            pole.Face(new Color32(106,72,48,255),new(0,0,0),new(.038f,.036f,0),new(.044f,.47f,-1.28f),new(.019f,.46f,-1.28f));
            pole.Face(new Color32(210,172,111,255),new(.015f,.46f,-1.28f),new(.039f,.47f,-1.28f),new(.041f,.61f,-2.02f),new(.026f,.61f,-2.02f));
            pole.Face(new Color32(223,225,199,225),new(.031f,.61f,-2.02f),new(.04f,.61f,-2.02f),new(.05f,-.93f,-2.23f),new(.04f,-.93f,-2.23f));
            pole.Box(.016f,.028f,-.09f,.080f,.084f,.22f,"414956");
            rods[i]=pole.Build(fishing[0],"Удочка рыболова",ink,new Vector3(x+.18f,.58f,-2.68f));
            var bobber=new CampusPropMesh();
            bobber.Box(0,.04f,0,.113f,.06f,.109f,"E25C55");
            bobber.Box(0,.086f,0,.04f,.055f,.04f,"EFDD90");
            bobber.Box(0,.009f,0,.26f,.006f,.017f,"B6C7AB");
            floats[i]=bobber.Build(fishing[0],"Рябь у поплавка",ink,new Vector3(x+.22f,-.38f,-4.91f));
        }
    }

    internal string Attendance(CampusVenue venue)
    {
        if(CampusClock.Raining)return "Занятия на улице прерваны дождём";
        var visitors=venue==CampusVenue.Court?players:anglers;
        int there=0,enRoute=0;
        foreach(var visitor in visitors){
            if(visitor.Participating)there++;
            if(visitor.Approaching)enRoute++;
        }
        if(there>0)return "На площадке · "+there;
        return enRoute>0?"В пути · "+enRoute:"Свободно · гости приходят после занятий";
    }

    internal void Update(AcademicState state,Camera camera)
    {
        int sport=state.courtLevel, fish=state.fishingLevel;
        closedCourt.gameObject.SetActive(sport==0);
        closedFishing.gameObject.SetActive(fish==0);
        for(int i=0;i<3;i++){court[i].gameObject.SetActive(i<sport);fishing[i].gameObject.SetActive(i<fish);}
        float time=Time.time;
        bool play=false;
        for(int i=0;i<players.Length;i++){
            players[i].Tick(i<sport*2 && !CampusClock.Raining,camera,Time.deltaTime);
            play|=players[i].Participating;
        }
        ball.gameObject.SetActive(play);
        ball.localPosition=new Vector3(Mathf.Sin(time*.53f)*2.65f,.22f+Mathf.Abs(Mathf.Sin(time*4))*0.23f,Mathf.Cos(time*.76f)*1.4f);
        ball.Rotate(Vector3.right,Time.deltaTime*180);
        for(int i=0;i<anglers.Length;i++){
            anglers[i].Tick(fish>0 && i<=fish && !CampusClock.Raining,camera,Time.deltaTime);
            bool active=anglers[i].Participating;
            rods[i].gameObject.SetActive(active);
            floats[i].gameObject.SetActive(active);
            if(!active)continue;
            float motion=Mathf.Sin(time*1.29f+i*1.4f);
            rods[i].localRotation=Quaternion.Euler(motion*1.75f,0,0);
            var p=floats[i].localPosition;p.y=-.39f+motion*.025f;
            floats[i].localPosition=p;
        }
    }
}
