using System.Globalization;
using UnityEngine;

// The berth faces the water. Local +Z points towards the bow.
public sealed class CampusMarina : MonoBehaviour
{
    CampusFloors floors;
    sealed class Yacht
    {
        public Transform hull, pennant, wake;
        public CampusActor skipper, passenger;
    }
    readonly Yacht[] fleet=new Yacht[AcademicState.FleetLimit];
    readonly Transform[] extensions=new Transform[4];
    static readonly string[] HullNames={"Ласточка","Чайка","Стриж","Альбатрос"};
    static readonly string[] Stripes={"D9684A","258688","9465A5","E2A33D"};
    Transform pier;
    Material palette;
    int modelTier=-1, modelCount=-1;
    string notice="";
    internal const float TripDuration=20f;
    public static bool Opened=>CampusProjects.MarinaVisible;

    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    public void Init(Transform exterior,CampusFloors game,CampusWorld view){
        floors=game;palette=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var dock=new CampusPropMesh();
        dock.Box(1.43f,-.21f,0,3.22f,.30f,.84f,"4C6161");
        for(int i=0;i<14;i++){
            float x=i*.22f;
            dock.Box(x,.01f,0,.205f,.16f,.92f,i%3==0?"AC825D":"CBA279");
            dock.Box(x-.037f,.094f,(i%3-1)*.172f,.027f,.009f,.44f,"E0BB8A");
            foreach(float side in new[]{-1f,1f})
                dock.Box(x,.093f,side*.36f,.023f,.009f,.025f,"70695D");
        }
        foreach(float side in new[]{-1f,1f}){
            dock.Box(1.43f,.018f,.466f*side,3.10f,.105f,.080f,"766449");
            dock.Box(1.43f,.08f,.482f*side,3.11f,.039f,.077f,"AB8A62");
            foreach(float x in new[]{.1f,2.7f}){
                dock.Box(x,.081f,.488f*side,.143f,.61f,.139f,"536B63");
                dock.Box(x,.395f,.488f*side,.154f,.056f,.150f,"839586");
                dock.Box(x,.331f,.488f*side,.148f,.104f,.145f,"DDD0A4");
            }
        }
        pier=dock.Build(exterior,"Понтон яхт-клуба",palette,new Vector3(4.8f,0,-10.75f));
        var hut=new CampusPropMesh();
        hut.Box(0,.087f,0,1.78f,.15f,1.31f,"838B7C");
        hut.Box(0,.65f,0,1.47f,1.25f,1.03f,"407F80");
        hut.Box(0,1.38f,0,1.71f,.15f,1.27f,"587276");
        for(int i=0;i<8;i++){
            float x=-.713f+i*.204f;
            hut.Box(x,1.471f,0,.196f,.034f,1.30f,i%2==0?"8A9990":"728986");
            hut.Box(x,1.285f,-.659f,.194f,.071f,.322f,i%2==0?"4F8587":"DBD0B2");
        }
        hut.Box(0,.92f,-.525f,1.109f,.54f,.047f,"374F55");
        hut.Box(.002f,.935f,-.552f,.977f,.43f,.021f,"819C9B");
        hut.Box(.139f,.933f,-.568f,.043f,.43f,.022f,"C6C3A8");
        hut.Box(-.14f,.952f,-.567f,.46f,.047f,.018f,"ADC3B1");
        hut.Box(.06f,.64f,-.64f,1.41f,.09f,.31f,"DFC394");
        for(int i=0;i<6;i++)hut.Box(0,.18f+i*.081f,-.529f,1.45f,.021f,.020f,i%2==0?"73A19A":"608E88");
        foreach(float side in new[]{-1f,1f}){
            hut.Box(.69f*side,.714f,-.55f,.13f,1.11f,.12f,"7D9D96");
            hut.Box(.744f*side,.740f,.029f,.029f,.62f,.66f,"58787C");
            hut.Box(.764f*side,.761f,.046f,.024f,.46f,.49f,"97AAA3");
        }
        var sail=new[]{"...X..","..XX..",".XXX..","XXXX..","......","XXXXX."};
        hut.Box(.69f,1.66f,-.025f,.54f,.35f,.078f,"526B6B");
        for(int i=0;i<sail.Length;i++)for(int j=0;j<sail[i].Length;j++)
            if(sail[i][j]=='X')hut.Box(.56f+j*.050f,1.781f-i*.046f,-.069f,.049f,.042f,.012f,"E9DAB1");
        extensions[0]=hut.Build(exterior,"Касса регаты",palette,new Vector3(4.95f,.08f,-6.95f));
        var rack=new CampusPropMesh();
        for(int i=0;i<5;i++){
            float x=i*.18f;
            rack.Box(x,.52f,0,.05f,.85f,.06f,"C49158");
            rack.Box(x,.92f,0,.13f,.28f,.07f,i%2==0?"E0AB6F":"BA7766");
            rack.Box(x,.94f,-.037f,.045f,.21f,.01f,"ECD1A4");
        }
        rack.Box(.36f,.59f,.034f,1.11f,.12f,.221f,"547B73");
        rack.Box(.36f,.101f,.045f,1.08f,.152f,.40f,"658982");
        foreach(float x in new[]{-.10f,.82f})rack.Box(x,.28f,.067f,.061f,.52f,.14f,"557371");
        extensions[1]=rack.Build(pier,"Стойка вёсел",palette,new Vector3(2,.16f,.2f));
        var banner=new CampusPropMesh();
        banner.Box(0,1.1f,0,.065f,2.2f,.065f,"705847");
        banner.Box(.27f,1.94f,0,.52f,.29f,.04f,"F5D79C");
        banner.Box(.22f,1.91f,-.025f,.30f,.065f,.02f,"CF6953");
        extensions[2]=banner.Build(pier,"Флаг регаты",palette,new Vector3(.3f,.14f,.38f));
        var winch=new CampusPropMesh();
        winch.Box(0,.15f,0,.9f,.22f,.73f,"485B5C");
        winch.Box(.15f,.46f,0,.48f,.50f,.47f,"4A7B79");
        winch.Box(.15f,.73f,0,.52f,.057f,.51f,"80A091");
        winch.Box(.15f,.53f,-.243f,.32f,.24f,.025f,"304A57");
        winch.Box(.08f,.51f,-.258f,.062f,.068f,.013f,"A2DED1");
        winch.Box(.20f,.51f,-.258f,.062f,.068f,.013f,"EEC982");
        winch.Box(-.29f,1.05f,0,.085f,1.9f,.091f,"5A6569");
        winch.Box(.31f,1.99f,0,1.24f,.12f,.10f,"C6A46B");
        winch.Box(.89f,1.58f,0,.039f,.81f,.043f,"706052");
        winch.Box(.89f,1.14f,0,.15f,.138f,.095f,"916C51");
        for(int i=0;i<5;i++){
            winch.Box(-.15f+i*.234f,2.056f,0,.109f,.023f,.098f,i%2==0?"E4BC7A":"7E7863");
            winch.Box(.401f,.37f+i*.059f,0,.036f,.013f,.34f,"79968A");
        }
        extensions[3]=winch.Build(pier,"Автоматический спуск яхт",palette,new Vector3(2.56f,.085f,.39f));
        SyncFleet();
    }
    Yacht BuildYacht(int index){
        var boat=new CampusPropMesh();
        Vector3[] rim={new(-.37f,.33f,-1.23f),new(.37f,.33f,-1.23f),new(.49f,.33f,-.58f),new(.45f,.33f,.42f),new(.24f,.33f,1.0f),new(0,.33f,1.42f),new(-.24f,.33f,1.0f),new(-.45f,.33f,.42f),new(-.49f,.33f,-.58f)};
        boat.Face(Paint("E8C697"),rim);
        for(int i=0;i<rim.Length;i++){var a=rim[i];var b=rim[(i+1)%rim.Length];Vector3 A(Vector3 v,float y,float t)=>new Vector3(v.x*t,y,v.z*t);
            boat.Face(Paint(i>4?"E6DFBA":"F8F1D9"),a,b,A(b,.22f,.98f),A(a,.22f,.98f));
            boat.Face(Paint(Stripes[index]),A(a,.255f,1.002f),A(b,.255f,1.002f),A(b,.217f,.983f),A(a,.217f,.983f));
            boat.Face(Paint(i>4?"256668":"367F86"),A(a,.22f,.98f),A(b,.22f,.98f),A(b,-.05f,.69f),A(a,-.05f,.69f));}
        for(int i=0;i<13;i++){
            float z=-1.14f+i*.172f;
            float span=Mathf.Lerp(.70f,.12f,Mathf.InverseLerp(.46f,1.22f,z));
            boat.Box(0,.336f,z,span,.012f,.026f,i%3==0?"AE8A61":"D3B184");
        }
        boat.Box(0,.345f,-.52f,.54f,.03f,.71f,"443F36");
        foreach(float z in new[]{-.72f,-.35f})boat.Box(0,.385f,z,.62f,.075f,.125f,"C7935C");
        boat.Box(0,1.43f,.13f,.061f,2.22f,.061f,"735D47");boat.Box(.075f,.67f,-.29f,.07f,.067f,1.18f,"9F7652");
        Vector3 top=new(0,2.43f,.13f),aft=new(.13f,.72f,-.90f),basePt=new(0,.78f,.1f);
        Vector3 q=Vector3.Lerp(top,aft,.63f),r=Vector3.Lerp(top,basePt,.63f),q2=Vector3.Lerp(top,aft,.74f),r2=Vector3.Lerp(top,basePt,.74f);
        boat.Face(Paint("FFF0CD"),top,q,r);boat.Face(Paint(Stripes[index]),q,q2,r2,r);boat.Face(Paint("F6D7A1"),q2,aft,basePt,r2);
        boat.Face(Paint("FFF5DA"),new(.01f,2.06f,.17f),new(.03f,.71f,1.21f),new(.10f,.81f,.31f));
        boat.Face(Paint("BC9B71"),new(.01f,2.431f,.129f),new(.023f,2.421f,.104f),new(.117f,.735f,-.895f),new(.105f,.720f,-.886f));
        boat.Box(0,.372f,1.085f,.097f,.067f,.124f,"798D85");
        boat.Box(.026f,.383f,1.085f,.068f,.061f,.150f,"A2ADA0");
        foreach(float side in new[]{-1f,1f}){
            boat.Box(side*.432f,.348f,.44f,.055f,.066f,.137f,"ACB2A0");
            boat.Box(side*.408f,.303f,-.84f,.063f,.15f,.16f,"A7A595");
            boat.Box(side*.398f,.359f,-.86f,.043f,.08f,.05f,Stripes[index]);
        }
        var yacht=new Yacht();
        yacht.hull=boat.Build(pier.parent,HullNames[index],palette,Vector3.zero);
        CampusVehicleLights.Boat(yacht.hull);
        var flag=new CampusPropMesh();
        flag.Face(Paint(Stripes[index]),Vector3.zero,new Vector3(.02f,-.12f,0),new Vector3(.04f,-.064f,-.36f));
        yacht.pennant=flag.Build(yacht.hull,"Вымпел",palette,new Vector3(0,2.54f,.13f));
        var foam=new CampusPropMesh();
        foreach(float sign in new[]{-1f,1f})for(int i=0;i<4;i++)
            foam.Box(sign*(.26f+i*.12f),-.085f,-1.28f-i*.26f,.13f,.014f,.19f,"B9D7CC");
        yacht.wake=foam.Build(yacht.hull,"Кильватер",palette,Vector3.zero);
        yacht.skipper=Crew(yacht.hull,10+index,"Шкипер · "+HullNames[index],-.65f);
        yacht.passenger=Crew(yacht.hull,(13+index)%CampusSprites.LookCount,"На прогулке с яхт-клубом",-.16f);
        return yacht;
    }
    CampusActor Crew(Transform hull,int look,string activity,float z){
        var actor=CampusSprites.Student(hull,look,hull.position,.72f);
        actor.transform.localPosition=new Vector3(-.04f,.36f,z);actor.Activity=activity;actor.SetPose(5,0);
        return actor;
    }
    void SyncFleet(){
        modelTier=floors.YachtLevel;modelCount=floors.GameState.FleetSize;
        pier.gameObject.SetActive(modelTier>0);
        for(int i=0;i<extensions.Length;i++)extensions[i].gameObject.SetActive(modelTier>i);
        for(int i=0;i<modelCount;i++){
            if(fleet[i]==null)fleet[i]=BuildYacht(i);
            PoseBoat(i);
        }
    }
    public void Open()=>CampusProjects.OpenMarina();
    void Update(){
        if(!pier)return;
        var state=floors.GameState;
        if(modelTier!=floors.YachtLevel || modelCount!=state.FleetSize)SyncFleet();
        for(int i=0;i<modelCount;i++){
            double due=state.ReturnAt(i);
            if(due>0 && (CampusClock.Raining || CampusClock.OpenSeconds>=due)){
                int payout=state.SettleYacht(i);
                notice=HullNames[i]+(payout>0?" вернулась · +"+Money(payout):" вернулась из-за дождя");
            }
            if(state.DispatchYachtAutomatically(i))notice="Автоматический рейс · "+HullNames[i];
            PoseBoat(i);
        }
    }
    void PoseBoat(int index){
        var yacht=fleet[index];
        double due=floors.GameState.ReturnAt(index);
        bool sailing=due>0;
        float phase=sailing?1-Mathf.Clamp01((float)(due-CampusClock.OpenSeconds)/TripDuration):0;
        float t=phase*2*Mathf.PI;
        // Concentric, non-intersecting courses. Even simultaneous departures keep their distance.
        float radiusX=9.0f-index*1.65f,radiusZ=7.25f-index*1.50f;
        float bob=Time.time+index*1.2f;
        yacht.hull.localPosition=new Vector3(6.6f-radiusX*Mathf.Sin(t),-.21f+.043f*Mathf.Sin(bob*1.72f),
            -19.35f+radiusZ*Mathf.Cos(t));
        float heading=Mathf.Atan2(-radiusX*Mathf.Cos(t),-radiusZ*Mathf.Sin(t))*Mathf.Rad2Deg;
        yacht.hull.localRotation=Quaternion.Euler(Mathf.Sin(bob*1.84f)*1.5f,heading,Mathf.Sin(bob*1.36f)*3.2f);
        yacht.pennant.localRotation=Quaternion.Euler(0,Mathf.Sin(bob*5)*13,0);
        yacht.wake.gameObject.SetActive(sailing);
        yacht.passenger.gameObject.SetActive(sailing);
        yacht.skipper.SetPose(5,(int)(bob*1.6f));yacht.passenger.SetPose(5,(int)(bob*1.55f+1));
    }
    static string Money(int cash)=>cash.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    internal void DrawProject(float width,float height,string upgradeHint)
    {
        if(floors==null)return;
        var state=floors.GameState;
        int tier=state.yachtLevel,count=state.FleetSize;
        int outAtSea=0,next=-1;
        double wait=double.PositiveInfinity;
        for(int i=0;i<count;i++){
            if(state.ReturnAt(i)>0){outAtSea++;continue;}
            double turnaround=state.YachtWait(i);
            wait=System.Math.Min(wait,turnaround);
            if(next<0 && turnaround<=0)next=i;
        }
        bool unlock=floors.UniversityLevel>=AcademicState.YachtUnlockLevel;
        string status=CampusClock.Raining?"Дождь · плавание закрыто":count==0?
            (unlock?"Большой Садовый пруд":"Доступно с уровня 2"):
            "В рейсе  "+outAtSea+" / "+count+"    ·    "+Money(floors.YachtFare)+" за яхту";
        CampusUI.Label(new Rect(13,114,width-26,21),status,13,CampusPalette.Navy,true);
        string info=state.YachtAutomated?"Авто: бесплатно, 08:30–20:45, в сухую погоду":
            tier==3?"Следующий уровень запускает яхты автоматически":upgradeHint;
        CampusUI.Label(new Rect(13,135,width-26,18),info,width<330?11:12,CampusPalette.Teal);
        if(count>0){
            Rect route=new Rect(9,height-84,width-18,30);
            bool canGo=next>=0 && !CampusClock.Raining && !state.YachtAutomated;
            string action=CampusClock.Raining?"Рейсы приостановлены":state.YachtAutomated?
                (notice==""?"Автоматические рейсы активны":notice):
                next>=0?"В рейс · "+HullNames[next]:
                outAtSea==count?"Все яхты в рейсе":"Подготовка рейса · "+System.Math.Ceiling(wait)+" с";
            if(CampusUI.Button(route,action,canGo?CampusPalette.Teal:CampusUI.Soft,
                canGo?CampusPalette.Paper:CampusPalette.Navy,12) && canGo && state.DispatchYacht(next)){
                notice="";CampusSound.Play("bell");
            }
        }
        int cost=floors.YachtPrice;
        bool upgrade=unlock && cost>0 && floors.Treasury>=cost && outAtSea==0;
        float bw=count==0?width-18:(width-23)*.5f,y=height-49;
        string label=tier==0?"Открыть клуб":tier==3?"Автоматизация":"Улучшить клуб";
        Ticket(new Rect(9,y,bw,40),cost<0?"Максимальный уровень":label,cost,upgrade,()=>{
            if(floors.ImproveYacht()){SyncFleet();notice="";CampusSound.Play("upgrade");}
        });
        if(count>0){
            int hull=state.HullPrice;
            Ticket(new Rect(14+bw,y,bw,40),hull<0?"Флот укомплектован":"Купить ещё яхту",hull,
                hull>0 && floors.Treasury>=hull,()=>{
                    if(state.BuyHull()){SyncFleet();notice="Новая яхта · "+HullNames[modelCount-1];CampusSound.Play("buy");}
                });
        }
    }

    static void Ticket(Rect rect,string label,int cost,bool ready,System.Action click){
        CampusPalette.Tile(rect,ready?CampusPalette.Sun:CampusUI.Soft);
        float offset=cost<0?5:1;
        CampusUI.Label(new Rect(rect.x+3,rect.y+offset,rect.width-6,cost<0?27:16),label,12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(cost>0)CampusUI.Label(new Rect(rect.x+3,rect.y+16,rect.width-6,20),Money(cost),14,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(GUI.Button(rect,GUIContent.none,GUIStyle.none) && ready)click();
    }
}
