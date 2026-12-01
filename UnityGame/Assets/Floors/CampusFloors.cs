using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed partial class CampusFloors : MonoBehaviour
{
    enum Flyout { None, Floors, Rooms }
    readonly List<Rect> occupied = new List<Rect>();
    CohortJourney journey;
    CampusActor instructor;
    AcademicState state;
    CampusPlans catalog;
    FloorPlan plan;
    CampusRoom chosen;
    CampusWorld world;
    GameObject stage;
    MeshFilter geometry;
    Material material;
    Flyout menu;
    Vector2 scroll, press;
    float scale, panelWidth, panelTop, reqHoldTill, noticeUntil;
    bool possibleTap, seenFirstArrival;
    string notice="";
    RoomProgress lesson;
    float nextAutoLesson;
    GUIStyle text, bold;
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public bool IsInside => plan!=null;
    public long Balance => State.money;
    public bool InTransit => journey!=null && journey.OnPlan(plan) && !journey.Settled;
    bool JourneyCinematic => InTransit;
    string MotionStatus => State.timetableEnabled ? ScheduleCaption : journey==null ? "Ожидает назначения" : journey.Status;
    bool IsReadyFor(RoomProgress record) => record!=null && record.instructor>=0 &&
        journey!=null && journey.RoomId==record.id && journey.Settled && journey.OnPlan(plan);

    void SendGroup(RoomProgress record)
    {
        if(State.timetableEnabled || record==null || record.instructor<0 || lesson!=null || InTransit)return;
        State.Assign(record,record.instructor);
        Rebuild();
    }

    public string Role => State.Role;
    AcademicState State => state ?? (state=AcademicState.Load());
    float Width => Screen.width / scale;
    float Height => Screen.height / scale;
    static string Money(long n) => n.ToString("N0",Russian);

    void PrepareFloorResources()
    {
        if(!world)world=GetComponent<CampusWorld>();
        if(catalog==null)catalog=JsonUtility.FromJson<CampusPlans>(Resources.Load<TextAsset>("Plans/CampusFloors").text);
        if(!material)material=CampusFloorMesh.CreateMaterial();
    }

    public void Enter(int building)
    {
        if(building!=1 && building!=2)return;
        PrepareFloorResources();
        world.ShowExterior(false);
        SetFloor(building,building==2 && !State.FloorOpen(2,3)?1:3);
    }

    void SetFloor(int building,int level)
    {
        plan=System.Array.Find(catalog.floors,p=>p.building==building && p.level==level);
        chosen=building==1 && level==3 && (State.Get(AcademicState.FirstRoom)==null || string.IsNullOrEmpty(State.assigned))
            ? System.Array.Find(plan.rooms,r=>r.id==AcademicState.FirstRoom) : null;
        menu=Flyout.None;scroll=Vector2.zero;notice="";loungeCard=false;
        Rebuild();
        if(!State.Available(plan))menu=Flyout.Floors;
        if(InTransit)return;
        if(chosen!=null && world.Cam.aspect<.94f){
            // A first-time phone player should see the classroom, its corridor and the first action together.
            world.Frame(chosen.Position+new Vector3(1,.38f,-.5f),Mathf.Max(6.6f,3.8f/world.Cam.aspect),0,56);
            return;
        }
        float halfWidth=building==1?15.7f:18.3f;
        world.Frame(new Vector3(0,.35f,building==1?-1.8f:-6),Mathf.Max(building==1?6.2f:10.4f,halfWidth/world.Cam.aspect),0,59);
    }

    public void Exit()
    {
        if(!IsInside)return;
        if(journey!=null)journey.Show(false);
        DropStage();plan=null;loungeCard=false;ShowScheduledGroups();chosen=null;menu=Flyout.None;possibleTap=false;
        world.ShowExterior(true);
    }

    void DropStage()
    {
        if(stage) { stage.SetActive(false);Destroy(stage); }
        if(geometry && geometry.sharedMesh)Destroy(geometry.sharedMesh);
        instructor=null;instructors.Clear();
    }

    void Rebuild()
    {
        DropStage();
        stage=new GameObject("Этаж "+plan.level+" • корпус "+plan.building);
        geometry=stage.AddComponent<MeshFilter>();
        geometry.sharedMesh=new CampusFloorMesh().Build(plan,State,chosen);
        stage.AddComponent<MeshRenderer>().sharedMaterial=material;
        stage.AddComponent<CampusFloorLife>().Populate(plan,State);
        var classroom=System.Array.Find(plan.rooms,r=>r.Key==State.assigned && r.kind=="class");
        if(journey!=null)journey.Show(journey.OnPlan(plan));
        foreach(var room in plan.rooms)
        {
            if(room.kind!="class")continue;
            var record=State.Get(room.Key);
            if(record==null || record.instructor<0)continue;
            var teacher=CampusSprites.Student(stage.transform,record.instructor+6,
                room.Local(-room.width*.34f,.17f,room.depth*.35f),1.08f);
            teacher.IsStudent=false;
            teacher.name=AcademicState.Faculty[record.instructor];instructors.Add(teacher);
            teacher.SetPose(4,0);
            if(room==classroom)instructor=teacher;
        }
        if(State.timetableEnabled){
            SetUpTimetable();ShowScheduledGroups();
            if(teachingGroups!=null)for(int i=0;i<teachingGroups.Length;i++)teachingGroups[i].UpdateScheduledSeats(State.TimetableClass(i).Seats);
            return;
        }
        if(classroom==null)return;
        var progress=State.Get(classroom.Key);
        if(progress==null || progress.instructor<0)return;
        if(journey==null || journey.RoomId!=classroom.Key)
        {
            bool first=!seenFirstArrival && classroom.Key==AcademicState.FirstRoom;
            if(first)seenFirstArrival=true;
            bool cinematic=journey!=null || first;
            if(journey!=null)journey.Dispose();
            journey=new CohortJourney(world,material,plan,classroom,progress,State,first,cinematic);
            journey.Show(true);
            if(cinematic){chosen=classroom;menu=Flyout.None;possibleTap=false;}
        }
        else journey.Capacity(progress.Seats);
    }

    void DrawJourneyGUI()
    {
        bool dining=journey.DiningActive;
        float w=Mathf.Max(205,Mathf.Min(Width-67,dining?395:328));
        var bar=new Rect(10,12,w,dining?58:36);
        Plate(bar,Navy);
        if(dining){
            Label(new Rect(bar.x+10,bar.y+3,w-94,17),journey.WatchingLounge?"ПЕРЕМЕНА  /  КОВОРКИНГ":"ПЕРЕМЕНА  /  СТОЛОВАЯ",10,true,false,new Color32(246,205,127,255));
            Label(new Rect(bar.x+10,bar.y+18,w-88,17),journey.DiningStatus,12,true,false,Cream);
            Label(new Rect(bar.x+10,bar.y+35,w-84,18),journey.DiningTakings,12,false,false,Cream);
            if(Button(new Rect(bar.xMax-77,bar.y+5,70,23),journey.FastLunch?"Скорость ×3":"Скорость ×1"))journey.Finish();
            if(Button(new Rect(bar.xMax-77,bar.y+31,70,22),"Столовая")){
                chosen=chosen==journey.DiningHall?null:journey.DiningHall;
                CampusSound.Play("tap");
            }
            if(journey.CanWatchLounge && State.diningMask!=0 && Button(new Rect(bar.x,bar.yMax+3,122,23),journey.WatchingLounge?"К раздаче  ›":"В коворкинг  ›"))journey.SwitchBreakView();
            if(chosen==journey.DiningHall)DrawCard();
        }else{
            Label(new Rect(bar.x+10,bar.y+2,w-87,31),MotionStatus,12,true,false,Cream);
            if(Button(new Rect(bar.xMax-77,bar.y+5,71,26),"Пропустить")){
                journey.Finish();possibleTap=false;
            }
        }
    }

    void Select(CampusRoom room)
    {
        loungeCard=false;
        if(room.kind=="lift"){ menu=Flyout.Floors;return; }
        chosen=room;menu=Flyout.None;Rebuild();
        bool studio=plan.building==2 && room.kind=="class";
        world.Frame(room.Position+Vector3.up*.42f,Mathf.Max(studio?3.05f:4f,Mathf.Min(9.4f,(room.width*.5f+(studio?1.4f:2.5f))/world.Cam.aspect)),studio?-19:0,studio?45:51);
    }

    void LateUpdate()
    {
        if(IsInside && loungeCard)ShowLoungeSightlines();
        else if(IsTeachingFloor && teachingGroups!=null)teachingGroups[0].ShowSightlines(world.Cam,teachingGroups[1]);
        else if(journey!=null && journey.OnPlan(plan))journey.ShowSightlines(world.Cam);
        else Shader.SetGlobalInt("_CampusCutaways",0);
    }

    void OnDestroy()
    {
        if(journey!=null)journey.Dispose();
        if(teachingGroups!=null)foreach(var cohort in teachingGroups)cohort.Dispose();
        DropStage();
        if(material){Destroy(material.mainTexture);Destroy(material);}
    }

    void ResumeUnattendedCampus()
    {
        if(string.IsNullOrEmpty(State.assigned) || journey!=null && journey.RoomId==State.assigned)return;
        // A reassignment in the rectory also takes effect while looking at the pond or another floor.
        if(journey!=null){journey.Dispose();journey=null;nextAutoLesson=0;}
        var record=State.Get(State.assigned);
        if(record==null || (!State.CanAutoTeach(record) && State.diningMask==0 && State.legacyRestMask==0 && string.IsNullOrEmpty(State.manualRoom)))return;
        PrepareFloorResources();
        foreach(var floor in catalog.floors){
            var room=System.Array.Find(floor.rooms,r=>r.id==record.id);
            if(room==null)continue;
            journey=new CohortJourney(world,material,floor,room,record,State,false,false);
            journey.Show(false);break;
        }
    }

    void TickAcademicDay()
    {
        if(!State.timetableEnabled && !State.timetableEverStarted && lesson==null && State.TimetableRequirement.Length==0 && State.StartTimetable()){
            if(journey!=null){journey.Dispose();journey=null;}
            if(IsInside)Rebuild();
        }
        if(State.timetableEnabled){TickTimetableWorld();return;}
        ResumeUnattendedCampus();
        if(lesson==null && !string.IsNullOrEmpty(State.manualRoom))lesson=State.Get(State.manualRoom);
        if(journey!=null){
            bool lunchWasOpen=journey.DiningActive;
            journey.Tick(Time.deltaTime);
            if(lunchWasOpen && !journey.DiningActive && IsInside && journey.OnPlan(plan)){
                chosen=System.Array.Find(plan.rooms,r=>r.Key==journey.RoomId);
                notice=journey.LastLunch;noticeUntil=Time.unscaledTime+4f;
            }
        }
        if(lesson!=null && CampusClock.CampusMinutes>=State.manualEnd){
            var finished=lesson;lesson=null;State.manualRoom="";
            notice=State.Teach(finished);
            if(journey!=null && journey.RoomId==finished.id)
                journey.Dismiss(State.attended);
            if(IsInside && journey!=null && journey.OnPlan(plan))CampusSound.Play("bell");
            if(plan!=null && plan.building==1 && plan.level==3 && State.Get("1-3-service")==null)
                notice+="   ·   Откройте столовую к перемене";
            noticeUntil=Time.unscaledTime+4.5f;
            if(IsInside)Rebuild();
            nextAutoLesson=Time.unscaledTime+2;
        }
        if(lesson!=null || journey==null || !journey.Settled)return;
        var active=State.Get(journey.RoomId);
        if(active==null || active.id!=State.assigned || !State.CanAutoTeach(active)){
            nextAutoLesson=0;return;
        }
        if(nextAutoLesson==0)nextAutoLesson=Time.unscaledTime+2;
        if(Time.unscaledTime<nextAutoLesson)return;
        BeginManualLesson(active);
    }

    void Update()
    {
        TickAcademicDay();
        if(CampusOptions.Blocked || CampusStudentCards.Opened){possibleTap=false;return;}
        if(CampusMarina.Opened || CampusTasks.Blocked || CampusAgenda.Blocked || CampusServices.Blocked){possibleTap=false;return;}
        if(RankingVisible){
            possibleTap=false;
            if(Input.GetKeyDown(KeyCode.Escape))ToggleRanking();
            return;
        }
        if(!IsInside)return;
        for(int i=0;i<instructors.Count;i++)instructors[i].SetPose(4,(int)(Time.time*1.65f)+i);
        if(InTransit)
        {
            if(Input.GetMouseButtonDown(0)){
                press=Input.mousePosition;
                float guiY=(Screen.height-press.y)/Mathf.Max(.1f,scale);
                possibleTap=Input.touchCount<2 && guiY>(journey.DiningActive && journey.CanWatchLounge?99:76) &&
                    !(journey.DiningActive && chosen==journey.DiningHall && guiY>panelTop && press.x/Mathf.Max(.1f,scale)<panelWidth+14);
            }
            if(possibleTap && Input.GetMouseButtonUp(0)){
                possibleTap=false;Vector2 end=Input.mousePosition;
                if((end-press).sqrMagnitude<100*scale*scale)CampusStudentCards.TryPick(world.Cam,end);
            }
            if(Input.GetKeyDown(KeyCode.Escape))journey.Finish();
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(menu!=Flyout.None)menu=Flyout.None;
            else if(chosen!=null || loungeCard)SetFloor(plan.building,plan.level);
            else Exit();
            return;
        }
        if(Input.touchCount>1){possibleTap=false;return;}
        if(Input.GetMouseButtonDown(0)){press=Input.mousePosition;possibleTap=menu==Flyout.None && !AboveControls(press);}
        if(!possibleTap)return;
        Vector2 cursor=Input.mousePosition;
        if((cursor-press).sqrMagnitude>100*scale*scale)possibleTap=false;
        if(!possibleTap||!Input.GetMouseButtonUp(0))return;
        possibleTap=false;
        if(AboveControls(cursor))return;
        if(chosen!=null && CampusStudentCards.TryPick(world.Cam,cursor,chosen))return;
        if(loungeCard && CampusStudentCards.TryPick(world.Cam,cursor))return;
        var ray=world.Cam.ScreenPointToRay(cursor);
        if(!new Plane(Vector3.up,-.17f).Raycast(ray,out var distance))return;
        var hit=ray.GetPoint(distance);
        if(PickLounge(hit))return;
        foreach(var room in plan.rooms)
        {
            if(!room.Accessible)continue;
            var local=Quaternion.Inverse(room.Rotation)*(hit-room.Position);
            if(Mathf.Abs(local.x)<=room.width*.5f && Mathf.Abs(local.z)<=room.depth*.5f)
            {Select(room);return;}
        }
        CampusStudentCards.TryPick(world.Cam,cursor);
    }

    public bool AboveControls(Vector2 pos)
    {
        if(CampusStudentCards.Opened || CampusTasks.Blocked || CampusAgenda.Blocked || CampusServices.Blocked || scale<=0 || menu!=Flyout.None || JourneyCinematic || RankingVisible || CampusOptions.Blocked)return true;
        float x=pos.x/scale,y=(Screen.height-pos.y)/scale;
        if(CampusTasks.Over(pos) || y<55 || y>Height-47 || IsTeachingFloor && State.timetableEnabled && State.timetableStage==2 && y>Height-77 && Mathf.Abs(x-Width*.5f)<111)return true;
        return (chosen!=null || loungeCard) && x<panelWidth+12 && y>panelTop && y<Height-47;
    }

    public int UniversityLevel => State.Level;
    public int UniversityRank => State.Rank;
    public long Treasury => State.money;
    enum DeskTab { Closed, Guide, Staff, League, Finance }
    DeskTab desk;
    Vector2 guideScroll;
    int staffPage, roomTarget, orderRecipe, guidePage;
    bool upgradesExpanded;
    string showingRoom;
    public bool RankingVisible => desk!=DeskTab.Closed;
    public bool ManagementVisible => RankingVisible;
    internal AcademicState GameState => State;
    public int YachtLevel => State.yachtLevel;
    public int YachtPrice => State.YachtUpgradePrice;
    public int YachtFare => State.YachtIncome;
    public bool ImproveYacht() => State.UpgradeYacht();
    public int PayYachtTrip() => State.CompleteSailing();
    public void ToggleRanking() => Desk(RankingVisible?DeskTab.Closed:DeskTab.League);
    public void ToggleGuide() => Desk(desk==DeskTab.Guide?DeskTab.Closed:DeskTab.Guide);
    public void ToggleStaff() => Desk(desk==DeskTab.Staff?DeskTab.Closed:DeskTab.Staff);
    public void OpenHandbook() => Desk(DeskTab.Guide);
    public void OpenFinances() => Desk(DeskTab.Finance);
    public void OpenStaff() => Desk(DeskTab.Staff);
    public int YachtUpgradePrice => YachtPrice;
    public int YachtIncome => YachtFare;
    public bool UpgradeYacht() => ImproveYacht();
    public int CompleteSailing() => PayYachtTrip();

    void Desk(DeskTab next)
    {
        if(CampusOptions.Blocked)return;
        desk=next;menu=Flyout.None;guidePage=0;facultyTab=0;reportBack=0;guideScroll=Vector2.zero;
        if(next==DeskTab.Staff){
            var rooms=State.rooms.FindAll(r=>r.kind=="class");
            roomTarget=Mathf.Max(0,rooms.FindIndex(r=>r.id==chosen?.Key));
            var owner=rooms.Count>0?rooms[roomTarget].instructor:-1;
            staffPage=owner>=0?owner:0;
        }
        CampusSound.Play("tap");
    }

    static readonly Color Navy = CampusPalette.Navy, Teal = CampusPalette.Teal,
        Cream = CampusPalette.Paper, Gold = CampusPalette.Sun,
        Mint = new Color32(226,237,226,255), Trim = new Color32(199,207,192,255),
        Slate = new Color32(77,98,94,255), Shadow = new Color32(18,39,42,45);

    void Skin()
    {
        if(text!=null)return;
        text=new GUIStyle(GUI.skin.label) {font=CampusWorld.Typeface,alignment=TextAnchor.MiddleLeft,wordWrap=false,
            clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        bold=new GUIStyle(text) {fontStyle=FontStyle.Bold};
    }

    static void Fill(Rect area,Color color,float radius=0)
    {
        GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    void Plate(Rect r,Color body,float radius=9)
    {
        Fill(new Rect(r.x,r.y+2,r.width,r.height+1),Shadow,radius);
        CampusPalette.Tile(r,body);
    }

    void Label(Rect r,string value,int size,bool strong=false,bool center=false,Color? color=null,bool wrap=false)
    {
        var st=strong?bold:text;
        st.fontSize=size;st.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        st.wordWrap=wrap;st.normal.textColor=color??Navy;
        GUI.Label(r,value,st);
    }

    bool Button(Rect r,string title,bool primary=false,bool enabled=true)
    {
        Color color=!enabled?new Color32(221,220,218,255):primary?CampusPalette.Sun:new Color32(181,229,216,255);
        if(enabled && r.Contains(Event.current.mousePosition))color=Color.Lerp(color,primary?Navy:Trim,.18f);
        CampusPalette.Tile(r,color);
        Label(r,title,r.width<140 && title.Length>16?12:13,primary,true,enabled?Navy:Slate);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    static string Price(int rubles) => rubles.ToString("N0",Russian)+" ₽";

    void OnGUI()
    {
        if(CampusOptions.Blocked || CampusServices.Blocked || CampusTasks.Blocked || CampusAgenda.Blocked || CampusStudentCards.Opened || CampusMarina.Opened || (!IsInside && !RankingVisible))return;
        Skin();
        scale=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/CampusOptions.PixelRatio/500f,.9f,1.35f)*CampusOptions.InterfaceScale;
        var matrix=GUI.matrix;var tint=GUI.color;var depth=GUI.depth;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        GUI.color=Color.white;
        try
        {
            if(RankingVisible){GUI.depth=-10;DrawDesk();return;}
            if(JourneyCinematic){DrawJourneyGUI();return;}
            if(CampusOptions.ShowLabels){DrawLabels();DrawLoungeMarker();DrawTimetablePins();}
            float available=Width-52;
            float fundWidth=Mathf.Min(156,Mathf.Max(78,available*.39f));
            var card=new Rect(9,9,Mathf.Min(214,available-fundWidth-23),43);
            Plate(card,Navy);
            Label(new Rect(card.x+10,card.y+3,card.width-19,19),"Корпус "+plan.building+"  /  Этаж "+plan.level,14,true,false,Cream);
            Label(new Rect(card.x+10,card.y+22,card.width-20,15),"Ур. "+State.Level+"   ·   "+State.Rank+" место",11,false,false,new Color32(236,212,169,255));
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){ToggleRanking();return;}
            var funds=new Rect(available-fundWidth-2,9,fundWidth,34);Plate(funds,CampusPalette.Sun);CampusPalette.Coin(new Rect(funds.x-3,funds.y+6,21,21));
            string amount=Money(Balance)+" ₽";
            Label(new Rect(funds.x+16,funds.y,funds.width-17,funds.height),amount,amount.Length>12?11:13,true,true);
            if(GUI.Button(funds,GUIContent.none,GUIStyle.none)){OpenFinances();return;}
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil)
            {
                float width=Mathf.Min(Width-24,308);
                var toast=new Rect((Width-width)*.5f,57,width,26);Plate(toast,Teal,7);
                Label(toast,notice,11,false,true,Cream);
            }
            if(loungeCard && menu==Flyout.None)DrawLoungeCard();
            else if(chosen!=null && menu==Flyout.None)DrawCard();
            if(menu!=Flyout.None)DrawMenu();
            DrawNavigation();
        }
        finally {GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;}
    }

    void DrawDesk()
    {
        Fill(new Rect(0,0,Width,Height),new Color32(10,30,34,168));
        float contentHeight=desk==DeskTab.Guide?276:desk==DeskTab.Staff?304:desk==DeskTab.Finance?339:337;
        float w=Mathf.Min(412,Width-18),h=Mathf.Min(contentHeight+114,Height-20);
        var sheet=new Rect((Width-w)/2,(Height-h)/2,w,h);
        GUI.BeginGroup(sheet);
        var page=new Rect(0,0,w,h);Plate(page,Cream,12);
        // Keep the university identity and treasury in view during hiring and purchasing.
        Fill(new Rect(1,1,w-2,53),Navy,11);
        Label(new Rect(14,3,w-112,28),"Ректорат",20,true,false,Cream);
        Label(new Rect(14,29,w-65,17),"Уровень "+State.Level+"   ·   "+Money(State.money)+" ₽",12,false,false,new Color32(255,215,154,255));
        if(Button(new Rect(w-40,12,29,28),"×")){Desk(DeskTab.Closed);GUI.EndGroup();return;}
        string[] labels={"Справочник","Сотрудники","Лига","Финансы"};float tw=(w-20)/labels.Length;
        for(int i=0;i<labels.Length;i++){
            var tab=(DeskTab)(i+1);
            if(Button(new Rect(9+tw*i,62,tw-3,29),labels[i],desk==tab) && desk!=tab)Desk(tab);
        }
        var view=new Rect(10,102,w-20,h-113);
        float ch=contentHeight;
        float cw=view.width-(ch>view.height?18:0);
        guideScroll=GUI.BeginScrollView(view,guideScroll,new Rect(0,0,cw,ch),false,false);
        if(desk==DeskTab.League)DrawLeague(cw);
        else if(desk==DeskTab.Guide)DrawGuide(cw);
        else if(desk==DeskTab.Finance)DrawFinances(cw);
        else DrawStaff(cw);
        GUI.EndScrollView();GUI.EndGroup();
    }

    void GuideItem(float w,int index,string gate,string title,string text,bool ready)
    {
        float y=index*59;
        Fill(new Rect(0,y+3,47,19),ready?Teal:Mint,5);
        Label(new Rect(0,y+3,47,19),gate,10,true,true,ready?Cream:Slate);
        Label(new Rect(56,y,w-56,20),title,15,true);
        Label(new Rect(56,y+19,w-58,35),text,13,false,false,Slate,true);
        Fill(new Rect(0,y+56,w,1),Trim);
    }

    void DrawGuide(float w)
    {
        if(guidePage==0){
            GuideItem(w,0,"Старт","Первый поток","Откройте 1301. Волкова встретит группу автоматически.",true);
            GuideItem(w,1,"Ур. 1","Столовая и очередь","Откройте зал, запасите порции и проведите пару.",true);
            GuideItem(w,2,"Ур. 2","Отдел кадров и яхт-клуб","Нанимайте педагогов и отправляйте яхты в рейс.",State.Level>=2);
            GuideItem(w,3,"Ур. 2","Занятия по расписанию","Два педагога и открытые 1301 и 1302 запускают расписание.",State.Level>=2);
        }else if(guidePage==1){
            GuideItem(w,0,"Ур. 3–4","Новые специалисты","Медиатехнологии, архитектура и робототехника.",State.Level>=3);
            GuideItem(w,1,"Пары","Этажи корпуса I","Этажи 1 и 2 — за 2 и 3 пары. Этажи 4–8 — за 4–8 пар.",State.lessons>=2);
            GuideItem(w,2,"10 пар","Полномочия ректора","Можно выкупить первый этаж корпуса II.",State.lessons>=10);
            GuideItem(w,3,"Цикл","Уровень и время","50 баллов дают уровень. Игровые сутки длятся 6 минут.",true);
        }else if(guidePage==2){
            GuideItem(w,0,"Пары","Два потока","Откройте 1302 и наймите второго педагога. Группы распределятся автоматически.",State.Level>=2);
            GuideItem(w,1,"Касса","Ведомость за семь дней","В конце суток бюджет оплачивает оклады. При нехватке денег долг покроют будущие доходы.",true);
            GuideItem(w,2,"Уход","Служба кампуса","После пар и обедов остаётся мусор. Служба нанимает уборщиков.",true);
            GuideItem(w,3,"Тариф","Чистота и доход","При чистоте ниже 85 ставка падает на 5%. Ниже 65 потери достигают 12%.",true);
        }else if(guidePage==3){
            GuideItem(w,0,"Досье","Как считаются 1–5 звёзд","У каждого одна стартовая звезда. Степень и звание добавляют ещё до четырёх.",true);
            GuideItem(w,1,"Степень","Кандидат и доктор наук","Кандидат наук добавляет одну звезду, доктор наук — две.",true);
            GuideItem(w,2,"Звание","Доцент и профессор","Звание доцента даёт одну звезду, профессора — две. Должность указывается отдельно.",true);
            if(Button(new Rect(0,189,w*.5f-3,36),"Степени · № 842"))Application.OpenURL(AcademicState.DegreesUrl);
            if(Button(new Rect(w*.5f+2,189,w*.5f-2,36),"Звания · № 1746"))Application.OpenURL(AcademicState.TitlesUrl);
        }else{
            GuideItem(w,0,"II · 2","1207 · Типография","Для печатной линии сначала откройте макетную 1307.",State.Get("2-3-1307")!=null);
            GuideItem(w,1,"II · 3","1307 · Макеты   /   1313 · Звук","Макетная открывается за 10 пар, студия звука требует 3-й уровень.",State.lessons>=10);
            GuideItem(w,2,"II · 4","1407 · Кино   /   1417 · Роботы","Кинопавильону нужна студия звука. Роботам — 4-й уровень и обученный педагог.",State.lessons>=10);
            GuideItem(w,3,"Пары","Практика в мастерской","Приостановите расписание и направьте группу 01 на отдельную пару.",State.timetableEnabled || State.lessons>=10);
        }
        if(Button(new Rect(0,241,50,32),"‹",false,guidePage>0)){guidePage--;guideScroll=Vector2.zero;}
        Label(new Rect(55,241,w-110,32),"Страница "+(guidePage+1)+" / 5",13,true,true);
        if(Button(new Rect(w-50,241,50,32),"›",false,guidePage<4)){guidePage++;guideScroll=Vector2.zero;}

    }

    string RoomCode(RoomProgress room)
    {
        if(room==null)return "Без аудитории";
        if(catalog==null)catalog=JsonUtility.FromJson<CampusPlans>(Resources.Load<TextAsset>("Plans/CampusFloors").text);
        foreach(var floor in catalog.floors)foreach(var entry in floor.rooms)if(entry.Key==room.id)return entry.name;
        return room.id;
    }

    bool StepButton(Rect r,string value){if(!Button(r,value))return false;CampusSound.Play("tap");return true;}

    void DrawLeague(float w)
    {
        int rival=0;
        for(int i=1;i<=AcademicState.Rivals.Length+1;i++){
            bool self=i==State.Rank;var line=new Rect(0,(i-1)*29,w,27);
            if(self)Fill(line,Teal,5);
            Label(new Rect(7,line.y,24,27),i.ToString(),12,true,false,self?Cream:Slate);
            Label(new Rect(33,line.y,w-98,27),self?"Ваш Политех":AcademicState.Rivals[rival],13,self,false,self?Cream:Navy);
            Label(new Rect(w-58,line.y,53,27),(self?State.Reputation:AcademicState.RivalPoints[rival]).ToString(),12,true,true,self?Cream:Navy);
            if(!self)rival++;
        }
        Label(new Rect(4,276,w-8,20),"Довольство "+State.Happiness+"/100    ·    Образование "+State.Education+" б.",12,true,false,Slate);
        Label(new Rect(4,298,w-8,20),"Групп "+State.StudyGroups+"    ·    Аудиторий "+State.rooms.FindAll(room=>room.kind=="class").Count+"    ·    Выручка "+(State.earnedRevenue/1000)+" тыс. ₽",12,false,false,Slate);
        Label(new Rect(4,239,w-8,20),(50-State.Reputation%50)+" баллов до следующего уровня",12,true,false,Slate);
        Fill(new Rect(4,263,w-8,4),Trim,2);
        if(State.Reputation%50>0)Fill(new Rect(4,263,(w-8)*(State.Reputation%50)/50f,4),Gold,2);
    }

    void DrawNavigation()
    {
        var bar=new Rect(8,Height-46,Width-16,40);
        Plate(bar,CampusPalette.Navy,8);
        float bw=bar.width/5;
        string[] labels={"Кампус","Комнаты","Этажи · "+plan.level,"Расписание","Ректорат"};
        CampusIcon[] icons={CampusIcon.College,CampusIcon.Room,CampusIcon.Floors,CampusIcon.Calendar,CampusIcon.Staff};
        Color32[] colors={CampusPalette.Peach,CampusPalette.Mint,CampusPalette.Violet,CampusPalette.Sun,CampusPalette.Mint};
        for(int i=0;i<labels.Length;i++){
            Rect target=new Rect(bar.x+bw*i,bar.y,bw,bar.height);
            bool selected=i==1 && menu==Flyout.Rooms || i==2 && menu==Flyout.Floors;
            if(selected)Fill(new Rect(target.x+2,target.y+2,target.width-4,target.height-4),CampusPalette.Teal,6);
            if(!CampusPalette.Nav(target,icons[i],labels[i],colors[i],selected || i==1 && chosen!=null))continue;
            CampusSound.Play("tap");
            if(i==0){Exit();return;}
            if(i==3){CampusAgenda.Show();return;}
            if(i==4){OpenHandbook();return;}
            Toggle(i==1?Flyout.Rooms:Flyout.Floors);
        }
    }

    void DrawLabels()
    {
        occupied.Clear();
        foreach(var r in plan.rooms)
        {
            bool liveClass=State.TimetableRunning && plan.building==1 && plan.level==3 && chosen==null &&
                menu==Flyout.None && (r.Key==AcademicState.FirstRoom || r.Key==AcademicState.SecondRoom);
            if(!r.Accessible || liveClass || (r==chosen && world.Cam.orthographicSize<=9.5f))continue;
            var p=world.Cam.WorldToScreenPoint(r.Local(0,.84f,r.depth*.30f));
            float w=r.kind=="class"?32:Mathf.Max(22,r.Label.Length*5.7f+9);
            Rect tag=new Rect(p.x/scale-w/2,(Screen.height-p.y)/scale-7,w,14);
            if(p.z<=0 || tag.y<54 || tag.yMax>Height-43 || tag.xMax<0 || tag.xMin>Width)continue;
            if(r!=chosen && occupied.Exists(rect=>rect.Overlaps(tag)))continue;
            occupied.Add(tag);
            Fill(tag,r==chosen?Teal:new Color32(250,247,237,222),4);
            Label(tag,r.Label,10,true,true,r==chosen?Cream:Navy);
        }
    }

    void Toggle(Flyout flyout)
    {
        menu=menu==flyout?Flyout.None:flyout;scroll=Vector2.zero;
    }

    const float Row=32;

    void UpgradeRow(Rect r,RoomProgress rec,RoomUpgrade kind,string title,string effect,bool enabled)
    {
        int cost=AcademicState.UpgradePrice(rec,kind),tier=AcademicState.Tier(rec,kind);
        int right=cost>=1000000?94:83;
        Fill(new Rect(r.x,r.yMax-1,r.width,1),Trim);
        Label(new Rect(r.x,r.y,r.width-right-5,17),title+"   "+(tier+1)+"/3",12,true);
        Label(new Rect(r.x,r.y+15,r.width-right-5,17),effect,12,false,false,Slate);
        if(Button(new Rect(r.xMax-right,r.y+2,right,28),cost<0?"Максимум":Price(cost),false,enabled && cost>=0 && State.money>=cost)){
            if(State.Upgrade(rec,kind)){CampusSound.Play("upgrade");Rebuild();}
        }
    }

    void DrawCard()
    {
        var r=chosen;var rec=State.Get(r.Key);
        if(showingRoom!=r.Key){showingRoom=r.Key;upgradesExpanded=false;orderRecipe=rec==null?0:rec.menu;}
        bool allowed=State.Available(plan), classroom=r.kind=="class", canteen=r.kind=="canteen";
        var studio=CampusStudios.For(r.Key);
        int cost=State.OpenPrice(plan,r);
        int rows=rec==null?(cost>=0?1:0):canteen?5:classroom?(upgradesExpanded?4:3):2;
        float h=85+Row*rows;
        panelWidth=Mathf.Min(304,Width-18);panelTop=Height-48-h;
        var panel=new Rect(9,panelTop,panelWidth,h);Plate(panel,Cream,10);
        float x=panel.x+11,y=panel.y+6,w=panel.width-22;
        string type=studio!=null?"МАСТЕРСКАЯ  ·  КОРПУС II":classroom?CampusFloorMesh.RoomType(r,plan.level):canteen?"ПИТАНИЕ":"ИНФРАСТРУКТУРА";
        Color accent=canteen?CampusPalette.Peach:studio!=null?CampusPalette.Violet:CampusPalette.Mint;
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,42),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(x-3,y+1,29,29),accent);
        CampusPalette.Icon(new Rect(x+3,y+6,17,17),classroom?CampusIcon.College:CampusIcon.Room,CampusPalette.Navy);
        Label(new Rect(x+33,y,w-64,13),type.ToUpper(Russian),10,true,false,accent);
        Label(new Rect(x+32,y+12,w-61,21),studio==null?r.name:r.code+" · "+studio.Name,17,true,false,CampusPalette.Paper);
        if(Button(new Rect(panel.xMax-37,panel.y+8,26,25),"×")){
            if(journey!=null && journey.DiningActive)chosen=null;else SetFloor(plan.building,plan.level);
            return;
        }
        string status,detail;
        if(!allowed){
            status="Для открытия нужно пар: "+AcademicState.Threshold(plan.building,plan.level);detail="В меню «Этажи» · "+Price(AcademicState.FloorPrice(plan.building,plan.level));
        }else if(rec==null){
            status=r.kind=="wc"?"Требуется строительство":"Помещение закрыто";
            detail=cost<0?"Сначала откройте аудиторию 1301":canteen?"2 места и 16 порций входят в открытие":r.Key==AcademicState.FirstRoom?"Группа 01  ·  8 студентов  ·  Е. Волкова":"Бюджет   "+Money(State.money)+" ₽";
        }else if(canteen){
            status=rec.food>0?AcademicState.MealNames[rec.NextDish]+"   ·   "+Price(rec.MealPrice)+" / обед":"Кухня ждёт поставку";
            string receipts=rec.receipts>=1000000?(rec.receipts/1000000d).ToString("0.##",Russian)+" млн":Money(rec.receipts);
            detail="Запас "+rec.food+"   ·   Выдано "+rec.Served+"   ·   Касса "+receipts+" ₽";
        }else if(classroom){
            status="Мест "+rec.Seats+"     ·     "+Price(State.Tuition(rec))+" за студента";
            detail=State.timetableEnabled?(AcademicState.ScheduledRoom(rec)?State.TimetableSummary:"Для отдельной пары приостановите расписание"):
                rec.id==State.assigned?MotionStatus:"За ближайшую пару   +"+Price(State.NextPayout(rec));
        }else{
            status="Интерьер "+(rec.interior+1)+"/3     ·     Оснащение "+(rec.equipment+1)+"/3";
            detail=r.kind=="wc"?"Удобства повышают рейтинг кампуса":"Развитие помещения приносит баллы университету";
        }
        if(studio!=null && rec==null && allowed){
            status=allowed?studio.Requirement:"Корпус II после 10 пар";
            detail="Открытие "+Price(studio.Price)+"  ·  +"+Price(studio.Premium)+" / студент";
        }
        Label(new Rect(x,y+38,w,16),status,12,true);
        Label(new Rect(x,y+56,w,17),detail,12,false,false,Slate);
        y=panel.y+79;
        if(rec==null){
            if(cost>=0 && Button(new Rect(x,y,w,28),(r.kind=="wc"?"Построить":"Открыть")+"   ·   "+Price(cost),true,State.money>=cost && !InTransit))
            {if(State.Open(plan,r)){CampusSound.Play("buy");Select(r);}}
            return;
        }
        bool manage=allowed && lesson==null && (!InTransit || canteen && journey!=null && journey.DiningActive);
        if(canteen){
            string serviceTime=rec.ServeSeconds.ToString("0.##",Russian)+" с";
            if(rec.service<2)serviceTime="С "+serviceTime+" до "+(rec.service==0?"1,65":"0,85")+" с";
            UpgradeRow(new Rect(x,y,w,Row),rec,RoomUpgrade.Service,"Раздача",serviceTime+" на гостя",manage);
            UpgradeRow(new Rect(x,y+Row,w,Row),rec,RoomUpgrade.Menu,"Меню",rec.menu<2?(rec.menu==0?"Обед":"Десерт")+" · "+Price(rec.DishPrice(rec.menu+1))+" / гость":"Полное меню",manage);
            UpgradeRow(new Rect(x,y+2*Row,w,Row),rec,RoomUpgrade.Seats,"Обеденный зал",(rec.capacity<2?"С "+rec.DiningSeats+" до "+(rec.capacity==0?4:8):rec.DiningSeats.ToString())+" мест",manage);
            float shelfY=y+3*Row+3;
            string[] staples={"Суп","Горячее","Десерт"};float slot=w/3;
            for(int i=0;i<staples.Length;i++){
                string caption=staples[i]+(i<=rec.menu?" · "+rec.Portions(i):"");
                if(Button(new Rect(x+i*slot,shelfY,slot-2,24),caption,orderRecipe==i,i<=rec.menu))orderRecipe=i;
            }
            int price=RoomProgress.SupplyPrice(orderRecipe);
            if(Button(new Rect(x,y+4*Row+2,w,27),"Закупить 16 порций   ·   "+Price(price),true,manage && State.money>=price))
                if(State.Restock(rec,orderRecipe))CampusSound.Play("buy");
            return;
        }
        if(!classroom){
            UpgradeRow(new Rect(x,y,w,Row),rec,RoomUpgrade.Interior,"Интерьер",r.kind=="wc"?"+8 баллов комфорта":"+5 баллов за улучшение",manage);
            string fixtures=r.kind=="library"?"Медиатека":r.kind=="wc"?"Сантехника":r.kind=="cloak"?"Секции хранения":"Оборудование";
            UpgradeRow(new Rect(x,y+Row,w,Row),rec,RoomUpgrade.Equipment,fixtures,"+6 баллов за оснащение",manage);
            return;
        }
        if(upgradesExpanded){
            UpgradeRow(new Rect(x,y,w,Row),rec,RoomUpgrade.Seats,"Вместимость",(rec.capacity<2?"С "+rec.Seats+" до "+(rec.Seats+2):rec.Seats.ToString())+" мест",manage);
            UpgradeRow(new Rect(x,y+Row,w,Row),rec,RoomUpgrade.Interior,studio?.InteriorName??"Интерьер","+5 000 ₽ за студента",manage);
            UpgradeRow(new Rect(x,y+2*Row,w,Row),rec,RoomUpgrade.Equipment,studio?.EquipmentName??"Учебная техника","+8 500 ₽ за студента",manage);
            if(Button(new Rect(x,y+3*Row+2,w,27),"К занятию"))upgradesExpanded=false;
            return;
        }
        string teacher=rec.instructor<0?"Назначить преподавателя":AcademicState.Faculty[rec.instructor];
        if(State.Teachers==1 && rec.instructor<0)teacher="Назначить Е. Волкову";
        if(Button(new Rect(x,y,w,27),teacher,false,manage)){
            if(State.Teachers==1 && rec.instructor<0){State.Assign(rec,0);CampusSound.Play("tap");Rebuild();}
            else OpenStaff();
        }
        if(Button(new Rect(x,y+Row,w,27),"Оснащение и места    ›",false,manage))upgradesExpanded=true;
        if(State.timetableEnabled){
            string actionLabel=AcademicState.ScheduledRoom(rec)?"Расписание потоков":"К управлению расписанием";
            if(Button(new Rect(x,y+2*Row,w,28),actionLabel,true))CampusAgenda.Show();
            return;
        }
        bool redirect=rec.instructor>=0 && rec.id!=State.assigned;
        string action=lesson!=null?ManualLessonCaption:InTransit?"Группа в пути":redirect?"Направить группу":State.CanAutoTeach(rec)?"Пара начнётся автоматически":"Ожидание преподавателя";
        if(Button(new Rect(x,y+2*Row,w,28),action,true,manage && rec.instructor>=0 && redirect && lesson==null)){
            SendGroup(rec);CampusSound.Play("tap");
        }
    }

    void DrawMenu()
    {
        bool floors=menu==Flyout.Floors;
        bool listLounge=!floors && HasCorridor;
        int count=floors?(plan.building==1?8:4):System.Array.FindAll(plan.rooms,r=>r.Accessible).Length+(listLounge?1:0);
        float w=Mathf.Min(floors?315:310,Width-18);
        int cols=floors?1:2;
        float contentH=Mathf.Ceil(count/(float)cols)*32;
        float h=Mathf.Min(Height*.57f,contentH+39);
        var sheet=new Rect(Width-w-9,Height-h-48,w,h);Plate(sheet,Cream);
        Label(new Rect(sheet.x+11,sheet.y+4,w-18,23),floors?"Этажи корпуса "+plan.building:"Помещения · этаж "+plan.level,15,true);
        var view=new Rect(sheet.x+7,sheet.y+31,w-14,h-35);
        float contentW=view.width-(contentH>view.height?18:0);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,contentW,contentH),false,false);
        FloorPlan dest=null;CampusRoom room=null;bool pickLounge=false;
        if(floors)
        {
            for(int i=0;i<count;i++)
            {
                int f=count-i;int threshold=AcademicState.Threshold(plan.building,f);
                string name=plan.building==1?AcademicState.FloorNames[f]:f==1?"Вестибюль":"Учебный блок";
                bool open=State.FloorOpen(plan.building,f);
                int price=AcademicState.FloorPrice(plan.building,f);
                string title=open?f+"   "+name:f+" этаж · "+(State.lessons<threshold?threshold+" пар · ":"Открыть · ")+Price(price);
                if(Button(new Rect(0,i*32,contentW-2,28),title,open && f==plan.level,open || (State.lessons>=threshold && State.money>=price))
                    && (open || State.BuyFloor(plan.building,f)))
                    dest=System.Array.Find(catalog.floors,p=>p.building==plan.building && p.level==f);
            }
        }
        else
        {
            int i=0;
            if(listLounge){pickLounge=Button(new Rect(0,0,contentW*.5f-3,28),"Коворкинг · коридор",loungeCard);i++;}
            foreach(var r in plan.rooms)
            {
                if(!r.Accessible)continue;
                var studio=CampusStudios.For(r.Key);
                string title=studio==null?r.name:r.code+" · "+studio.Name;
                if(Button(new Rect((i%2)*contentW*.5f,i/2*32,contentW*.5f-3,28),title,r==chosen))room=r;
                i++;
            }
        }
        GUI.EndScrollView();
        if(pickLounge)SelectLounge();
        else if(dest!=null){CampusSound.Play("elevator");SetFloor(dest.building,dest.level);}
        else if(room!=null){CampusSound.Play("tap");Select(room);}
    }
}
