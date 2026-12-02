using System.Globalization;
using UnityEngine;

internal sealed class CampusProjects : MonoBehaviour
{
    internal static readonly Vector3 Park=new Vector3(23,0,34);
    internal static readonly Vector3 Circuit=new Vector3(33,0,16.5f);
    static CampusProjects instance;
    internal static bool Blocked=>instance && (instance.open || instance.closed==Time.frameCount);
    static readonly CultureInfo Russian=CultureInfo.GetCultureInfo("ru-RU");
    static readonly string[] Tabs={"Парк","Спорт","Рыбалка","Яхты","Полигон"};
    static readonly string[] Titles={"Прогулочный парк","Спортплощадка","Рыболовный клуб","Яхт-клуб","Испытательный полигон"};
    static readonly Color32[] Accents={CampusPalette.Mint,CampusPalette.Peach,new Color32(137,214,255,255),CampusPalette.Violet,CampusPalette.Sun};
    static readonly CampusIcon[] Icons={CampusIcon.Tree,CampusIcon.Ball,CampusIcon.Fish,CampusIcon.Sail,CampusIcon.Lab};
    static readonly string[][] Upgrades={
        new[]{"Дорожки и первые скамейки","Читальная беседка и места для отдыха","Клумбы и новые посетители","В парке открыты все зоны отдыха"},
        new[]{"Разметка, покрытие и ворота","Тренажёры и тренировочный инвентарь","Трибуна, табло и освещение","Площадка готова к соревнованиям"},
        new[]{"Деревянный причал и места для рыбалки","Домик с прокатом снастей","Навес и дополнительные места","Клуб полностью обустроен"},
        new[]{"Понтон и первая яхта","Прокат и усиленная команда","Регаты и новые возможности флота","Вложение в автоматический спуск","Автоматический спуск работает"},
        new[]{"Трасса и учебный болид","Боксы и электрокар","Трибуна, табло и третий прототип","Инженерный центр полностью оснащён"}
    };
    CampusWorld world;
    AcademicState state;
    CampusRecreation recreation;
    CampusMarina marina;
    bool open;
    CampusVenue selection;
    internal static bool MarinaVisible=>instance && instance.open && instance.selection==CampusVenue.Marina;
    int closed=-1,parkTier=-1,circuitTier=-1;
    readonly Transform[] park=new Transform[3], track=new Transform[3], cars=new Transform[3];
    CampusActor[] walkers;
    Material ink;

    internal void Init(CampusWorld view,AcademicState game)
    {
        instance=this;world=view;state=game;
        ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        BuildPark();BuildTrack();recreation=new CampusRecreation(transform,ink);Sync();
    }

    internal static bool KeepTree(float x,float z,int kind)
    {
        if(Mathf.Abs(x-Circuit.x)<10.3f && Mathf.Abs(z-Circuit.z)<6.6f)return false;
        if(kind<8 && Mathf.Abs(x-Park.x)<4.2f && Mathf.Abs(z-Park.z)<4.2f)return false;
        if(Mathf.Abs(x-CampusRecreation.Court.x)<5.4f && Mathf.Abs(z-CampusRecreation.Court.z)<4.15f)return false;
        if(Mathf.Abs(x-CampusRecreation.Fishing.x-1f)<3.35f && Mathf.Abs(z-CampusRecreation.Fishing.z-1.6f)<2.57f)return false;
        return true;
    }

    static Vector3 Loop(float a,float x,float z,float y)=>new Vector3(Mathf.Cos(a)*x,y,Mathf.Sin(a)*z);
    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static void Ring(CampusPropMesh mesh,float rx,float rz,float width,float y,string dark,string light,bool racing=false)
    {
        const int n=48;
        for(int i=0;i<n;i++){
            float alpha=2*Mathf.PI*i/n,beta=2*Mathf.PI*(i+1)/n;
            mesh.Face(Paint(i%3==0?light:dark),Loop(alpha,rx+width,rz+width,y),Loop(beta,rx+width,rz+width,y),
                Loop(beta,rx-width,rz-width,y),Loop(alpha,rx-width,rz-width,y));
            if(!racing)continue;
            string curb=(i/2)%2==0?"E7D7AE":"B4513C";
            foreach(float side in new[]{-1f,1f}){
                float margin=width*side;
                mesh.Face(Paint(curb),Loop(alpha,rx+margin+.15f,rz+margin+.15f,y+.014f),Loop(beta,rx+margin+.15f,rz+margin+.15f,y+.014f),
                    Loop(beta,rx+margin-.15f,rz+margin-.15f,y+.014f),Loop(alpha,rx+margin-.15f,rz+margin-.15f,y+.014f));
            }
        }
    }
    static void Bench(CampusPropMesh mesh,float x,float z)
    {
        for(int j=0;j<3;j++)mesh.Box(x,.38f,z+j*.12f,1.58f,.077f,.112f,j==2?"AA764C":"CD9F67");
        mesh.Box(x,.67f,z+.26f,1.58f,.26f,.08f,"B98153");
        foreach(float side in new[]{-.63f,.63f}){
            mesh.Box(x+side,.19f,z+.10f,.10f,.36f,.42f,"373F48");
            mesh.Box(x+side,.50f,z+.27f,.071f,.45f,.075f,"373F48");
        }
    }
    void BuildPark()
    {
        var clearing=new CampusPropMesh();
        Ring(clearing,3.55f,3.25f,.53f,.12f,"C6A273","CDAA7B");
        for(int i=0;i<30;i++){
            var p=Loop(i*.319f,3.45f+(i%3)*.14f,3.12f+(i%3)*.14f,.126f);
            clearing.Box(p.x,p.y,p.z,.12f,.01f,.09f,i%2==0?"DDC18D":"8E694A");
        }
        Bench(clearing,-1.7f,2.38f);Bench(clearing,1.7f,2.38f);
        foreach(float side in new[]{-1f,1f}){
            clearing.Box(1.05f*side,1.22f,-2.62f,.11f,2.3f,.14f,"654C3A");
            clearing.Box(1.05f*side,.23f,-2.62f,.23f,.16f,.24f,"BDB495");
        }
        clearing.Box(0,2.21f,-2.62f,2.48f,.44f,.14f,"3C6661");
        for(int i=0;i<8;i++)clearing.Box(-.92f+i*.26f,2.24f,-2.72f,.17f,.085f,.06f,"E7C782");
        park[0]=clearing.Build(transform,"Вход в прогулочный парк",ink,Park);
        var pavilion=new CampusPropMesh();
        pavilion.Box(0,.15f,0,2.9f,.22f,2.48f,"8E694A");
        for(int row=0;row<14;row++)pavilion.Box(0,.27f,-1.12f+row*.17f,2.9f,.045f,.158f,row%3==0?"9D7352":"CAA577");
        foreach(float x in new[]{-1.28f,1.28f})foreach(float z in new[]{-1.05f,1.05f}){
            pavilion.Box(x,1.37f,z,.13f,2.45f,.13f,"5A4939");
            pavilion.Box(x,2.07f,z,.2f,.17f,.20f,"DBAE72");
        }
        for(int row=0;row<9;row++)pavilion.Box(0,2.57f+(4-Mathf.Abs(4-row))*.12f,-1.48f+row*.37f,3.36f,.17f,.39f,row%2==0?"825248":"A25C4B");
        Bench(pavilion,0,.63f);
        park[1]=pavilion.Build(transform,"Читальная беседка",ink,Park);
        var garden=new CampusPropMesh();
        for(int i=0;i<9;i++){
            float x=i*.34f-1.38f;
            garden.Box(x,.24f,0,.32f,.46f,.65f,"915F4A");
            garden.Box(x,.485f,0,.27f,.06f,.60f,"5B5038");
            for(int j=0;j<3;j++){
                garden.Box(x+(j-1)*.065f,.57f+j*.018f,(j-1)*.17f,.05f,.15f,.05f,"698457");
                garden.Box(x+(j-1)*.065f,.65f+j*.018f,(j-1)*.17f,.10f,.07f,.10f,(i+j)%2==0?"E7AB54":"BC5962");
            }
        }
        park[2]=garden.Build(transform,"Клумбы и злаки",ink,Park+new Vector3(0,0,4.0f));
        walkers=new CampusActor[7];
        for(int i=0;i<walkers.Length;i++)
           walkers[i]=CampusSprites.Student(park[0],CampusSprites.LookCount-1-i,Park,1.24f+(i%3)*.08f);
    }

    void BuildTrack()
    {
        var asphalt=new CampusPropMesh();
        Ring(asphalt,8.0f,4.64f,1.37f,.125f,"4B575D","505B61",true);
        for(int i=0;i<94;i++){
            float a=i*2.39996f,offset=(i%13-6)*.17f;
            Vector3 p=Loop(a,8+offset,4.64f+offset,.131f);
            asphalt.Box(p.x,p.y,p.z,.062f+(i%3)*.035f,.008f,.062f,i%5==0?"687174":"414C54");
        }
        for(int i=0;i<8;i++){
            float x=(i-3.5f)*.25f;
            asphalt.Box(x,.145f,-4.64f,.19f,.018f,2.04f,"EAE4BE");
            for(int j=0;j<6;j++)asphalt.Box(x,.166f,-5.62f+j*.38f,.19f,.01f,.17f,(i+j)%2==0?"303C48":"EAE4BE");
        }
        for(int i=0;i<11;i++){
            float x=i*.62f-3.1f;
            asphalt.Box(x,.28f,6.35f,.48f,.41f,.49f,i%2==0?"B4513C":"E7D7AE");
            asphalt.Box(x,.52f,6.35f,.42f,.07f,.52f,i%2==0?"D96F4B":"F3DDA7");
        }
        var path=new CampusPropMesh();
        for(int i=0;i<12;i++)
            path.Box(0,.075f,6.4f+i*.48f,1.32f,.07f,.44f,i%3==0?"C4A87C":"D5B992");
        path.Build(transform,"Дорожка к инженерному участку",ink,Circuit);
        track[0]=asphalt.Build(transform,"Испытательный полигон",ink,Circuit);
        var pits=new CampusPropMesh();
        for(int i=0;i<3;i++){
            float x=-2.2f+i*2.15f;
            pits.Box(x,.19f,0,1.83f,.24f,2.40f,"8B806E");
            pits.Box(x,.42f,.75f,1.68f,.27f,.31f,i==0?"417479":"BB7253");
            pits.Box(x,1.58f,0,1.88f,.16f,2.36f,"A56049");
            for(int j=0;j<3;j++)pits.Box(x+(.45f*j-.45f),1.69f,0,.067f,.038f,2.41f,"DBAA77");
            pits.Box(x-.76f,.91f,-.89f,.085f,1.42f,.11f,"383C47");
            pits.Box(x+.76f,.91f,-.89f,.085f,1.42f,.11f,"383C47");
        }
        track[1]=pits.Build(transform,"Пит-лейн учебной команды",ink,Circuit);
        var stand=new CampusPropMesh();
        for(int i=0;i<4;i++){
            float z=.3f*i;
            stand.Box(0,.22f+.12f*i,z,3.7f,.28f+.24f*i,.31f,"526769");
            stand.Box(0,.392f+.24f*i,z,3.81f,.057f,.27f,"C08F59");
        }
        stand.Box(0,1.48f,1.25f,3.93f,.58f,.13f,"35445F");
        for(int i=0;i<7;i++)stand.Box(-1.6f+i*.49f,1.53f,1.15f,.27f,.13f,.043f,i%2==0?"A5DB85":"FFCB71");
        track[2]=stand.Build(transform,"Трибуна и табло",ink,Circuit+new Vector3(0,0,7.0f));
        string[] colors={"D4904A","3D9395","BF5344"};
        for(int i=0;i<cars.Length;i++){
            var car=new CampusPropMesh();
            car.Box(0,.27f,0,.79f,.25f,1.54f,colors[i]);
            car.Box(0,.39f,.48f,.68f,.087f,.44f,"F5D99A");
            car.Box(0,.58f,-.19f,.54f,.41f,.70f,"313B4B");
            car.Box(0,.64f,-.03f,.42f,.12f,.44f,"5C9298");
            car.Box(0,.53f,-.66f,.81f,.08f,.30f,colors[i]);
            foreach(float x in new[]{-.42f,.42f})foreach(float z in new[]{-.48f,.46f}){
                car.Box(x,.23f,z,.21f,.31f,.33f,"29343B");
                car.Box(x*1.27f,.23f,z,.036f,.16f,.17f,"817D72");
            }
            cars[i]=car.Build(transform,new[]{"Учебный болид «Гайка»","Электрокар «Искра»","Прототип «Выдра»"}[i],ink,Circuit);
            CampusVehicleLights.Car(cars[i],.26f,.78f,.36f,2.6f);
        }
    }
    void Sync()
    {
        parkTier=state.parkLevel;circuitTier=state.engineeringLevel;
        for(int i=0;i<3;i++){
            park[i].gameObject.SetActive(i<parkTier);
            track[i].gameObject.SetActive(i<circuitTier);
            cars[i].gameObject.SetActive(i<circuitTier);
        }
        for(int i=0;i<walkers.Length;i++)walkers[i].gameObject.SetActive(i<parkTier*2+1);
    }
    void Update()
    {
        if(state==null)return;
        if(open && Input.GetKeyDown(KeyCode.Escape))Close();
        if(state.engineeringLevel!=circuitTier || state.parkLevel!=parkTier)Sync();
        bool leisure=LeisureOutside();
        recreation.Update(state,world.Cam,leisure);
        if(parkTier>0){
            for(int i=0;i<walkers.Length && i<parkTier*2+1;i++){
                float a=Time.time*(.15f+(i%2)*.018f)+i*2.3f;
                var walker=walkers[i];
                walker.gameObject.SetActive(leisure);
                if(!leisure)continue;
                if(i<2){
                    walker.transform.position=Park+new Vector3(i==0?-1.7f:1.7f,.39f,2.42f);
                    walker.SetSeated(false,(int)Time.time,Vector3.back);walker.Activity="Отдыхает в парке";
                }else{
                    var p=Park+Loop(a,3.53f+(i%2)*.19f,3.30f,.13f);
                    CampusCommute.Step(walker,p,"Гуляет в парке",world.Cam,true);
                }
            }
        }
        double due=state.trialReturn;
        bool running=due>0;
        float progress=running?1-Mathf.Clamp01((float)(due-CampusClock.OpenSeconds)/AcademicState.TrialDuration):0;
        for(int i=0;i<circuitTier;i++){
            float a=progress*Mathf.PI*4-i*.64f;
            cars[i].position=Circuit+Loop(a,8.0f-i*.40f,4.64f-i*.32f,.145f);
            cars[i].rotation=Quaternion.Euler(0,Mathf.Atan2(-8*Mathf.Sin(a),4.64f*Mathf.Cos(a))*Mathf.Rad2Deg,0);
        }
        if(running && due<=CampusClock.OpenSeconds)state.CompleteTrial();
    }
    bool LeisureOutside()
    {
        float minute=(float)(CampusClock.CampusMinutes%1440);
        if(minute<505 || minute>1260)return false;
        if(state.ClassroomCount==0)return true;
        foreach(int start in AcademicState.TimetableStarts)
            if(minute>=start && minute<start+90)return false;
        return true;
    }

    internal static void OpenMarina()
    {
        if(instance)instance.Open(CampusVenue.Marina);
    }
    internal void Open()=>Open(selection);

    static readonly Bounds[] VenuePlots={
        new(Park+Vector3.up*1.1f,new Vector3(8.7f,2.4f,8.7f)),
        new(CampusRecreation.Court+Vector3.up*1.1f,new Vector3(10.9f,2.4f,8.2f)),
        new(CampusRecreation.Fishing+new Vector3(.5f,.85f,.55f),new Vector3(7.7f,1.9f,5.1f)),
        new(new Vector3(6.6f,.60f,-12.1f),new Vector3(6.6f,2.1f,9.0f)),
        new(Circuit+new Vector3(0,1.0f,.35f),new Vector3(19.1f,2.5f,14.4f))
    };

    internal bool TryOpen(Ray ray,float obstruction)
    {
        int found=-1;
        for(int i=0;i<VenuePlots.Length;i++)
            if(VenuePlots[i].IntersectRay(ray,out float distance) && distance<obstruction){
                found=i;obstruction=distance;
            }
        if(found<0)return false;
        Open((CampusVenue)found);
        return true;
    }

    void Open(CampusVenue venue)
    {
        open=true;Select(venue);CampusSound.Play("tap");
    }

    void Select(CampusVenue venue)
    {
        selection=venue;
        var target=venue switch{
            CampusVenue.Circuit=>Circuit,CampusVenue.Court=>CampusRecreation.Court,
            CampusVenue.Fishing=>CampusRecreation.Fishing+new Vector3(0,0,-1.7f),
            CampusVenue.Marina=>new Vector3(6.6f,0,-15.0f),_=>Park
        };
        float size=venue switch{
            CampusVenue.Circuit=>Mathf.Max(8.7f,11.2f/world.Cam.aspect),
            CampusVenue.Court=>Mathf.Max(6,7.3f/world.Cam.aspect),
            CampusVenue.Fishing=>Mathf.Max(5.35f,4.75f/world.Cam.aspect),
            CampusVenue.Marina=>Mathf.Max(8,10.6f/world.Cam.aspect),
            _=>Mathf.Max(6.0f,5.25f/world.Cam.aspect)
        };
        const float elevation=47;
        // Look back toward the university so the rear wing cannot hide the field.
        float angle=venue==CampusVenue.Court?159:21;
        if(world.Cam.aspect<1.12f)
            target-=Quaternion.Euler(elevation,angle,0)*Vector3.up*(Mathf.Min(.49f,257*CampusOptions.InterfaceScale/Screen.height)*size);
        world.Frame(target+Vector3.up*.62f,size,angle,elevation);
    }

    void Close(){open=false;closed=Time.frameCount;}
    internal static string Cash(int amount)=>amount.ToString("N0",Russian)+" ₽";

    void OnGUI()
    {
        if(!open || CampusOptions.Blocked)return;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        var prev=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-60;
        float width=Mathf.Min(432,w-14),height=h>=420?256:232;
        var r=new Rect((w-width)*.5f,h-height-8,width,height);
        CampusPalette.Tile(r,CampusPalette.Paper);GUI.BeginGroup(r);
        CampusPalette.Tile(new Rect(0,0,width,43),CampusPalette.Navy);
        CampusPalette.Icon(new Rect(13,12,17,17),CampusIcon.Lab,Accents[(int)selection]);
        CampusUI.Label(new Rect(37,3,width-186,34),width>=334?"Проекты кампуса":"Проекты",18,CampusPalette.Paper,true);
        var transit=new Rect(width-141,6,98,30);
        if(CampusUI.Button(transit,"Транспорт",CampusPalette.Mint,CampusPalette.Navy,12)){
            Close();CampusTransitPanel.Open();
            GUI.EndGroup();GUI.matrix=prev;GUI.depth=depth;
            return;
        }
        if(CampusUI.Button(new Rect(width-37,6,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();

        float step=(width-12)/Tabs.Length;
        for(int i=0;i<Tabs.Length;i++){
            var rect=new Rect(6+step*i,44,step-1,42);
            if(CampusPalette.Nav(rect,Icons[i],Tabs[i],Accents[i],(int)selection==i)){
                Select((CampusVenue)i);CampusSound.Play("tap");
            }
        }
        DrawProject(width,height);
        GUI.EndGroup();GUI.matrix=prev;GUI.depth=depth;
    }

    void DrawProject(float width,float height)
    {
        int idx=(int)selection,tier=state.VenueTier(selection);
        int max=selection==CampusVenue.Marina?AcademicState.YachtMaxLevel:3;
        Color accent=Accents[idx];
        float titleY=89;
        CampusUI.Label(new Rect(13,titleY,width-119,23),Titles[idx],16,CampusPalette.Navy,true);
        var badge=new Rect(width-101,titleY+1,88,21);
        CampusUI.Fill(badge,tier==0?CampusUI.Soft:accent,4);
        CampusUI.Label(badge,tier==0?"Закрыто":tier+" из "+max,12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(selection==CampusVenue.Marina){
            if(!marina)marina=world.GetComponent<CampusMarina>();
            if(marina)marina.DrawProject(width,height,Upgrades[idx][Mathf.Clamp(tier,0,max)]);
            return;
        }

        CampusUI.Label(new Rect(13,titleY+24,width-26,21),Upgrades[idx][Mathf.Clamp(tier,0,max)],13,CampusPalette.Quiet);
        bool unlocked=state.VenueReady(selection);
        string info=unlocked?ProjectEffect(tier):selection==CampusVenue.Circuit?
            "Ур. 4, обученный педагог и оборудование 2/3":"Доступно с уровня 2";
        CampusUI.Label(new Rect(13,titleY+48,width-26,20),info,width<330?11:12,CampusPalette.Teal,true);
        if(selection==CampusVenue.Circuit && tier>0)DrawTrial(new Rect(9,height-80,width-18,32));
        else if((selection==CampusVenue.Fishing || selection==CampusVenue.Court) && tier>0 && height>=245){
            string status=CampusClock.Raining?"В дождь занятий нет":
                LeisureOutside()?"Открыто для студентов":"Студенты придут на перемене";
            CampusUI.Label(new Rect(13,titleY+70,width-26,17),status,12,CampusPalette.Quiet);
        }
        int cost=state.VenueCost(selection);
        bool buy=unlocked && cost>0 && state.CanAfford(cost) && (selection!=CampusVenue.Circuit || state.trialReturn<=0);
        string action=cost<0?"Максимальный уровень":(tier==0?"Открыть · ":"Улучшить · ")+Cash(cost);
        if(CampusUI.Button(new Rect(9,height-43,width-18,35),action,buy?CampusPalette.Sun:CampusUI.Soft,CampusPalette.Navy,14) &&
            buy && state.BuildProject(selection)){
            Sync();CampusSound.Play("upgrade");
        }
    }

    string ProjectEffect(int tier)
    {
        int comfort=selection==CampusVenue.Court?7:selection==CampusVenue.Fishing?6:5;
        if(selection==CampusVenue.Circuit)
            return "Заездов сегодня: "+state.TodayTrials+" / "+state.TrialLimit+"  ·  Всего: "+state.engineeringTrials;
        return "Довольство: +"+tier*comfort+(tier<3?"  ·  Затем +"+(tier+1)*comfort:"");
    }

    void DrawTrial(Rect rect)
    {
        string run=state.trialReturn>0?"Идёт заезд  ·  "+Mathf.CeilToInt((float)(state.trialReturn-CampusClock.OpenSeconds))+" с":
            state.TodayTrials>=state.TrialLimit?"Лимит на сегодня исчерпан":
            !state.CanRunTrial?"Заезды с 08:36 до 21:00":"Заезд −45 000 ₽  ·  Контракт +"+Cash(state.TrialAward);
        bool ready=state.CanRunTrial && state.CanAfford(45000);
        if(CampusUI.Button(rect,run,ready?CampusPalette.Teal:CampusUI.Soft,
            ready?CampusPalette.Paper:CampusPalette.Quiet,12)&&ready&&state.StartTrial())CampusSound.Play("bell");
    }
}
