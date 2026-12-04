using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed partial class CampusFloors : MonoBehaviour
{
    enum Flyout { None, Floors, Rooms, RoomBlock }
    GameObject roomMarker;
    readonly List<Rect> occupied = new List<Rect>();
    readonly int[] lastViewed={3,0};
    CohortJourney journey;
    AcademicState state;
    CampusPlans catalog;
    FloorPlan plan;
    CampusRoom chosen;
    CampusWorld world;
    GameObject stage, departingStage;
    MeshFilter geometry;
    Material material;
    Flyout menu;
    Vector2 scroll, press;
    float scale, panelWidth, panelTop, reqHoldTill, noticeUntil;
    bool seenFirstArrival;
    string notice="";
    RoomProgress lesson;
    int commuteInDay,commuteOutDay;
    GUIStyle text, bold;
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public bool IsInside => plan!=null;
    internal bool FloorControlsOpen=>IsInside && (menu!=Flyout.None || chosen!=null || loungeCard);
    internal CampusFloorSpace FloorSpace {get;private set;}
    float FloorYaw=>plan.building==1?18:-148;
    public long Balance => State.money;
    public bool InTransit => journey!=null && journey.OnPlan(plan) && !journey.Settled;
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
    AcademicState State => state;
    internal void Initialize(AcademicState saved)
    {
        state=saved??new AcademicState {money=CampusEconomy.Data.startingCash};
        saved?.Restore();
    }
    float Width => Screen.width / scale;
    float Height => Screen.height / scale;
    static string Money(long n) => n.ToString("N0",Russian);
    string BudgetText => State.unlimitedBudget?"∞ ₽":Money(State.money)+" ₽";

    internal void DrawTreasuryAmount(Rect funds)
    {
        bool recent=Time.unscaledTime<State.receiptUntil && State.receiptSum>0;
        var body=new Rect(funds.x,funds.y+1,funds.width,recent?funds.height*.55f:funds.height-2);
        string balance=BudgetText;
        CampusUI.Label(body,balance,balance.Length>12?11:13,CampusUI.Ink,true,TextAnchor.MiddleCenter);
        if(!recent)return;
        string source=State.receiptSource switch {
            CashLine.Tuition=>"пары",CashLine.Meals=>"обед",CashLine.Marina=>"рейс",CashLine.Engineering=>"заезд",_=>"грант"
        };
        var receipt=new Rect(funds.x+5,body.yMax-1,funds.width-9,funds.yMax-body.yMax-1);
        CampusUI.Label(receipt,"+"+Money(State.receiptSum)+" ₽ · "+source,10,CampusUI.Ink,true,TextAnchor.MiddleRight);
    }

    void PrepareFloorResources()
    {
        if(!world)world=GetComponent<CampusWorld>();
        catalog??=CampusPlans.Load();
        if(!material)material=CampusFloorMesh.CreateMaterial();
    }

    public void Enter(int building)
    {
        if(building!=1 && building!=2)return;
        PrepareFloorResources();
        if(plan?.building==building){CloseRoomCard();menu=Flyout.None;FrameFloor();return;}
        int level=lastViewed[building-1];
        SetFloor(building,level!=0?level:State.FloorOpen(2,3)?3:1);
    }

    void SetFloor(int building,int level)
    {
        var target=System.Array.Find(catalog.floors,p=>p.building==building && p.level==level);
        if(target==null)return;
        if(plan!=null && plan.building!=building)RetireStage();
        plan=target;chosen=null;
        lastViewed[building-1]=level;
        FloorSpace=new CampusFloorSpace(plan);
        world.SetSection(building,level,FloorSpace.Height+.021f);
        menu=Flyout.None;scroll=Vector2.zero;notice="";loungeCard=false;
        Rebuild();
        FrameFloor();
    }

    void FrameFloor()
    {
        scale=FloorGuiScale;
        const float pitch=55;
        var rotation=Quaternion.Euler(pitch,FloorYaw,0);
        Vector3 right=rotation*Vector3.right,up=rotation*Vector3.up;
        Vector3 focus=geometry.sharedMesh.bounds.center;
        focus.y=FloorSpace.Height+.56f;
        float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minY=minX,maxY=maxX;
        foreach(var slab in plan.slabs)
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)for(int y=0;y<=1;y++){
                Vector3 p=FloorSpace.WorldPoint(slab.Local(x*slab.width*.5f,y*1.65f,z*slab.depth*.5f))-focus;
                float px=Vector3.Dot(p,right),py=Vector3.Dot(p,up);
                minX=Mathf.Min(minX,px);maxX=Mathf.Max(maxX,px);minY=Mathf.Min(minY,py);maxY=Mathf.Max(maxY,py);
            }
        bool wide=VerticalFloorRail;
        float top=wide?72:FloorRailRect().yMax+8;
        var clear=new Rect(wide?65:10,top,Width-(wide?85:20),Mathf.Max(80,Height-top-77));
        FrameClearArea(clear,focus,right,up,minX,maxX,minY,maxY,FloorYaw,pitch,.83f);
    }

    internal void RefitFloor()
    {
        if(IsInside && !FloorControlsOpen)FrameFloor();
    }

    public void Exit(bool returnToMap=true)
    {
        if(!IsInside)return;
        if(journey!=null)journey.Show(false);
        RetireStage();plan=null;loungeCard=false;ShowScheduledGroups();chosen=null;menu=Flyout.None;
        world.SetSection(0,0,0);
        if(returnToMap)world.Home();
    }

    void DropStage()
    {
        RemoveRoomMarker();
        ReleaseStage(stage);
        stage=null;geometry=null;
    }

    void RetireStage()
    {
        RemoveRoomMarker();
        ReleaseStage(departingStage);
        departingStage=stage;stage=null;geometry=null;
    }

    static void ReleaseStage(GameObject floor)
    {
        if(!floor)return;
        floor.SetActive(false);
        Destroy(floor.GetComponent<MeshFilter>().sharedMesh);
        Destroy(floor);
    }

    void RemoveRoomMarker()
    {
        if(!roomMarker)return;
        Destroy(roomMarker.GetComponent<MeshFilter>().sharedMesh);
        roomMarker.SetActive(false);Destroy(roomMarker);roomMarker=null;
    }

    void RefreshRoomMarker()
    {
        RemoveRoomMarker();
        if(!stage || chosen?.kind!="class")return;
        var mesh=new CampusFloorMesh().BuildRoomMarker(chosen,FloorSpace);
        mesh.UploadMeshData(true);
        roomMarker=new GameObject(mesh.name);
        roomMarker.transform.SetParent(stage.transform,false);
        roomMarker.AddComponent<MeshFilter>().sharedMesh=mesh;
        roomMarker.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    void Rebuild()
    {
        DropStage();
        stage=new GameObject("Этаж "+plan.level+" • корпус "+plan.building);
        stage.transform.position=Vector3.up*FloorSpace.Height;
        stage.transform.localScale=new Vector3(1,CampusFloorSpace.VerticalScale,1);
        geometry=stage.AddComponent<MeshFilter>();
        var mesh=new CampusFloorMesh().Build(plan,State,FloorSpace);
        mesh.UploadMeshData(true);
        geometry.sharedMesh=mesh;
        stage.AddComponent<MeshRenderer>().sharedMaterial=material;
        stage.AddComponent<CampusFloorLife>().Populate(plan,State);
        RefreshRoomMarker();
        var classroom=System.Array.Find(plan.rooms,r=>r.Key==State.assigned && r.kind=="class");
        if(journey!=null)journey.Show(journey.OnPlan(plan));
        if(State.timetableEnabled){
            SetUpTimetable(true);
            return;
        }
        if(State.StudyGroups>1)SetUpTimetable(true);
        if(classroom==null)return;
        var progress=State.Get(classroom.Key);
        if(progress==null || progress.instructor<0)return;
        if(journey==null || journey.RoomId!=classroom.Key)
        {
            bool first=!seenFirstArrival && classroom.Key==AcademicState.FirstRoom;
            if(first)seenFirstArrival=true;
            bool arriving=journey!=null || first;
            if(journey!=null)journey.Dispose();
            journey=new CohortJourney(world,material,plan,classroom,progress,State,first,arriving);
            journey.Show(true);
        }
        else journey.Capacity(progress.Seats);
    }

    void Select(CampusRoom room)
    {
        loungeCard=false;
        if(room.kind=="lift"){ menu=Flyout.Floors;return; }
        chosen=room;menu=Flyout.None;RefreshRoomMarker();
        if(room.kind=="class"){FrameClassroomCard();return;}
        FrameFloorPoint(room.Position+Vector3.up*.42f,Mathf.Max(3.2f,(room.width*.35f+2.3f)/world.Cam.aspect));
    }

    void FrameFloorPoint(Vector3 point,float size)=>world.Frame(FloorSpace.WorldPoint(point),size,FloorYaw,54);

    void LateUpdate()
    {
        if(IsInside && CampusStudentCards.Observed && StaffSightlines(CampusStudentCards.Observed))return;
        if(IsInside && loungeCard)ShowLoungeSightlines();
        else if(IsInside && State.timetableEnabled && teachingGroups.Find(group=>group.OnPlan(plan)) is CohortJourney group)
            group.ShowSightlines(world.Cam,teachingGroups);
        else if(journey!=null && journey.OnPlan(plan))journey.ShowSightlines(world.Cam);
        else CampusFloorMesh.ApplyCutaways();
    }

    void OnDestroy()
    {
        if(journey!=null)journey.Dispose();
        foreach(var cohort in teachingGroups)cohort.Dispose();
        DropStage();
        ReleaseStage(departingStage);
        if(material){Destroy(material.mainTexture);Destroy(material);}
    }

    void ResumeUnattendedCampus()
    {
        if(string.IsNullOrEmpty(State.assigned) || journey!=null && journey.RoomId==State.assigned)return;
        // A reassignment in the rectory also takes effect while looking at the pond or another floor.
        if(journey!=null){journey.Dispose();journey=null;}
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
        if(!State.timetableEnabled && lesson==null && State.StartTimetable()){
            if(journey!=null){journey.Dispose();journey=null;}
            if(IsInside)Rebuild();
        }
        if(State.timetableEnabled){TickTimetableWorld();return;}
        ResumeUnattendedCampus();
        if(State.StudyGroups>1)ShowWaitingGroups();
        State.PrepareSoloBell();
        if(lesson==null && !string.IsNullOrEmpty(State.manualRoom))lesson=State.Get(State.manualRoom);
        if(journey!=null){
            bool lunchWasOpen=journey.DiningActive;
            float pace=lunchWasOpen?(AcademicState.IsLunchMinute(State.manualEnd)?2.9f:4.2f):1f;
            journey.Tick(Time.deltaTime*pace);
            if(journey.DiningActive && State.soloNextBell>0 && CampusClock.CampusMinutes>=State.soloNextBell)
                journey.ReturnForBell();
            if(lunchWasOpen && !journey.DiningActive && IsInside && journey.OnPlan(plan)){
                notice=journey.LastLunch;noticeUntil=Time.unscaledTime+4f;
            }
        }
        if(lesson!=null && CampusClock.CampusMinutes>=State.manualEnd){
            var finished=lesson;lesson=null;State.manualRoom="";
            notice=State.Teach(finished);
            if(journey!=null && journey.RoomId==finished.id){
                if(State.manualEnd%1440>=AcademicState.GroupEndMinute(0))journey.LeaveForStop();
                else journey.Dismiss(State.attended);
            }
            if(IsInside && journey!=null && journey.OnPlan(plan))CampusSound.Play("bell");
            noticeUntil=Time.unscaledTime+4.5f;
        }
        if(lesson!=null || journey==null)return;
        var active=State.Get(journey.RoomId);
        if(!State.CanAutoTeach(active))return;
        BeginManualLesson(active);
    }

    void Update()
    {
        if(!CampusSession.Running)return;
        if(departingStage && !world.SectionMoving){ReleaseStage(departingStage);departingStage=null;}
        TickAcademicDay();
        TickFaculty();
        TickCommuteHandoffs();
        if(State.StudyGroups>1)ShowScheduledGroups();
        if(!State.timetableEnabled && journey!=null)journey.Show(journey.OnPlan(plan));
        if(CampusOptions.Blocked || CampusStudentCards.Opened || CampusProjects.Blocked)return;
        if(CampusMarina.Opened || CampusTasks.Blocked || CampusServices.Blocked || CampusTransitPanel.Blocked)return;
        if(RankingVisible){
            if(Input.GetKeyDown(KeyCode.Escape))ToggleRanking();
            return;
        }
        if(!IsInside)return;
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(menu!=Flyout.None)menu=Flyout.None;
            else if(chosen!=null || loungeCard)CloseRoomCard();
            return;
        }
        if(Input.GetMouseButtonDown(0))press=Input.mousePosition;
    }

    internal bool TryPickFloor(Vector2 cursor,Ray ray,int obstruction,float wallDistance)
    {
        if(!IsInside || AboveControls(cursor))return false;
        if(!new Plane(Vector3.up,-(FloorSpace.Height+.17f*CampusFloorSpace.VerticalScale)).Raycast(ray,out float distance)
            || obstruction!=0 && obstruction!=plan.building && wallDistance<distance)return false;
        Vector3 hit=FloorSpace.PlanPoint(ray.GetPoint(distance));
        if(chosen!=null && CampusStudentCards.TryPick(world.Cam,cursor,chosen))return true;
        if(loungeCard && CampusStudentCards.TryPick(world.Cam,cursor))return true;
        if(PickLounge(hit))return true;
        foreach(var room in plan.rooms)
        {
            if(!room.Accessible)continue;
            if(CampusFloorMesh.Contains(room,hit))
            {Select(room);return true;}
        }
        return false;
    }

    void TickCommuteHandoffs()
    {
        float minute=CampusCommute.Minute;
        int day=CampusClock.DayIndex;
        if(minute>=525 && minute<537 && commuteInDay!=day){
            commuteInDay=day;
            if(State.timetableEnabled && State.timetableStage==0)
                foreach(var group in teachingGroups)group.ArriveForDay();
            else if(lesson==null && journey?.Settled==true)journey.ArriveForDay();
        }
        if(minute>=AcademicState.GroupEndMinute(0) && commuteOutDay!=day && !State.timetableEnabled && lesson==null){
            commuteOutDay=day;
            journey?.LeaveForStop();
        }
    }

    public bool AboveControls(Vector2 pos)
    {
        if(CampusStudentCards.Opened || CampusTasks.Blocked || CampusServices.Blocked || CampusTransitPanel.Blocked || scale<=0 || menu!=Flyout.None || RankingVisible || CampusOptions.Blocked)return true;
        float x=pos.x/scale,y=(Screen.height-pos.y)/scale;
        if(CampusClock.Over(pos) || CampusTasks.Over(pos) || CampusStudentCards.OverReport(pos) || FloorRailRect().Contains(new Vector2(x,y)) || y<55 || y>Height-47 || IsTeachingFloor && State.timetableEnabled && State.timetableStage==2 && y>Height-77 && Mathf.Abs(x-Width*.5f)<111)return true;
        if(chosen?.kind=="class")return ClassroomCardRect().Contains(new Vector2(x,y));
        if(loungeCard)return LoungeCardRect().Contains(new Vector2(x,y));
        return chosen!=null && x<panelWidth+12 && y>panelTop && y<Height-47;
    }

    public int UniversityLevel => State.Level;
    public int UniversityRank => State.Rank;
    public long Treasury => State.money;
    enum DeskTab { Closed, Guide, Staff, League, Finance }
    DeskTab desk;
    Vector2 guideScroll;
    int staffPage, roomTarget, orderRecipe, guidePage;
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
    internal void OpenScholarships()
    {
        Desk(DeskTab.Finance);
        if(desk==DeskTab.Finance)financeScholarships=true;
    }
    public void OpenStaff() => Desk(DeskTab.Staff);
    public int YachtUpgradePrice => YachtPrice;
    public int YachtIncome => YachtFare;
    public bool UpgradeYacht() => ImproveYacht();
    public int CompleteSailing() => PayYachtTrip();

    void Desk(DeskTab next)
    {
        if(CampusOptions.Blocked)return;
        desk=next;menu=Flyout.None;guidePage=0;facultyTab=0;reportBack=0;financeScholarships=false;guideScroll=Vector2.zero;
        if(next==DeskTab.Staff){
            var rooms=State.rooms.FindAll(r=>r.kind=="class");
            roomTarget=Mathf.Max(0,rooms.FindIndex(r=>r.id==chosen?.Key));
            var owner=rooms.Count>0?rooms[roomTarget].instructor:-1;
            staffPage=owner>=0?owner:0;
            FocusDepartmentForCurrentFloor();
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
        if(CampusOptions.Blocked || CampusServices.Blocked || CampusTasks.Blocked || CampusTransitPanel.Blocked || CampusStudentCards.Opened || CampusMarina.Opened || CampusProjects.Blocked || (!IsInside && !RankingVisible))return;
        Skin();
        scale=RankingVisible?Mathf.Min(FloorGuiScale,CampusOptions.InterfaceScale*1.14f):FloorGuiScale;
        var matrix=GUI.matrix;var tint=GUI.color;var depth=GUI.depth;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        GUI.color=Color.white;
        try
        {
            if(RankingVisible){GUI.depth=-10;DrawDesk();return;}
            if(CampusOptions.ShowLabels){DrawLabels();DrawLoungeMarker();DrawTimetablePins();}
            float available=Width-52;
            float fundWidth=Mathf.Min(156,Mathf.Max(78,available*.39f));
            var card=new Rect(9,9,Mathf.Min(214,available-fundWidth-23),43);
            Plate(card,Navy);
            Label(new Rect(card.x+10,card.y+3,card.width-19,19),"Корпус "+plan.building+"  /  Этаж "+plan.level,14,true,false,Cream);
            string detail=State.Available(plan)?"Ур. "+State.Level+"   ·   "+State.Rank+" место":"Осмотр · этаж закрыт";
            Label(new Rect(card.x+10,card.y+22,card.width-20,15),detail,11,false,false,new Color32(236,212,169,255));
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){ToggleRanking();return;}
            var funds=new Rect(available-fundWidth-2,9,fundWidth,34);Plate(funds,CampusPalette.Sun);CampusPalette.Icon(new Rect(funds.x+3,funds.y+3,26,26),CampusIcon.Wallet);
            DrawTreasuryAmount(new Rect(funds.x+29,funds.y,funds.width-32,funds.height));
            if(GUI.Button(funds,GUIContent.none,GUIStyle.none)){OpenFinances();return;}
            if(DrawFloorRail())return;
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil)
            {
                float width=Mathf.Min(Width-24,308);
                var toast=new Rect((Width-width)*.5f,71,width,26);Plate(toast,Teal,7);
                Label(toast,notice,11,false,true,Cream);
            }
            if(loungeCard && menu==Flyout.None)DrawLoungeCard();
            else if(chosen!=null && menu==Flyout.None)DrawCard();
            if(menu==Flyout.RoomBlock)DrawRoomBlock();
            else if(menu!=Flyout.None)DrawMenu();
            DrawNavigation();
        }
        finally {GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;}
    }

    void DrawDesk()
    {
        CampusPalette.ModalBackground(Width,Height);
        float contentHeight=desk==DeskTab.Guide?GuideHeight(Mathf.Min(470,Width-16)-36):desk==DeskTab.Staff?FacultyDeskHeight:desk==DeskTab.Finance?FinanceContentHeight:LeaguePanelHeight;
        float w=Mathf.Min(470,Width-16),h=Mathf.Min(desk==DeskTab.Finance?644:contentHeight+136,Height-16);
        var sheet=new Rect((Width-w)/2,(Height-h)/2,w,h);
        GUI.BeginGroup(sheet);
        var page=new Rect(0,0,w,h);Plate(page,Cream,12);
        CampusPalette.Header(w,desk==DeskTab.Finance?"Бухгалтерия":"Ректорат","Ур. "+State.Level+" · "+BudgetText,desk==DeskTab.Finance?CampusIcon.Wallet:CampusIcon.Staff,CampusPalette.Sun);
        if(Button(new Rect(w-43,16,31,34),"×")){Desk(DeskTab.Closed);GUI.EndGroup();return;}
        float tw=(w-18)/4;
        DeskSection(new Rect(9,72,tw-2,43),DeskTab.Staff,State.DepartmentMode?"Кафедры":"Кадры",CampusIcon.Staff,CampusPalette.Violet);
        DeskSection(new Rect(9+tw,72,tw-2,43),DeskTab.Guide,"Справка",CampusIcon.Guide,CampusPalette.Mint);
        DeskSection(new Rect(9+tw*2,72,tw-2,43),DeskTab.League,"Лига",CampusIcon.Trophy,CampusPalette.Peach);
        DeskSection(new Rect(9+tw*3,72,tw-2,43),DeskTab.Finance,"Бухгалтерия",CampusIcon.Wallet,CampusPalette.Sun);
        var view=new Rect(11,121,w-22,h-130);
        float ch=contentHeight;
        if(desk==DeskTab.Finance){
            DrawFinanceTabs(new Rect(view.x,view.y,view.width,39));
            view.y+=48;view.height-=48;ch=FinanceContentHeight-48;
        }
        float cw=view.width-(ch>view.height?14:0);
        var original=GUI.skin;
        GUI.skin=DeskScrollSkin(original);
        guideScroll=GUI.BeginScrollView(view,guideScroll,new Rect(0,0,cw,ch),false,false);
        if(desk==DeskTab.League)DrawLeague(cw);
        else if(desk==DeskTab.Guide)DrawGuide(cw);
        else if(desk==DeskTab.Finance)DrawFinances(cw);
        else DrawStaff(cw);
        GUI.EndScrollView();GUI.skin=original;GUI.EndGroup();
    }

    void DeskSection(Rect r,DeskTab tab,string title,CampusIcon icon,Color accent)
    {
        bool active=desk==tab;
        bool hover=r.Contains(Event.current.mousePosition);
        CampusPalette.Tile(r,active?Gold:hover?Teal:Navy);
        Color ink=active?Navy:CampusPalette.Paper;
        CampusPalette.Icon(new Rect(r.center.x-12,r.y+1,24,24),icon);
        Label(new Rect(r.x+2,r.y+23,r.width-4,16),title,r.width<81?11:12,true,true,ink);
        if(!active && GUI.Button(r,GUIContent.none,GUIStyle.none))Desk(tab);
    }

    static readonly string[] GuideTopics={"Учёба","Бюджет","Службы","Проекты","Мастерские","Карта"};
    static readonly CampusIcon[] GuideIcons={CampusIcon.Graduate,CampusIcon.Wallet,CampusIcon.Guard,
        CampusIcon.Projects,CampusIcon.Design,CampusIcon.Map};

    static readonly (string title,string body)[][] GuideNotes={
        new[]{("Как начать первую пару","В первом корпусе откройте аудиторию 1301. Вместе с ней появится своя группа. В карточке комнаты можно назначить преподавателя."),
            ("Куда уходят студенты","Пары длятся 90 минут. Большой обед идёт с 13:50 до 14:30. Группы заканчивают день после четырёх, пяти или шести пар."),
            ("Когда открываются кафедры","После открытия восьми аудиторий ищите преподавателей по этажам в Ректорате. Можно улучшать кафедру и её преподавателей.")},
        new[]{("Когда приходят деньги","Учебную выручку начисляют после завершения пары. Доходы от контрактов, проектов и расходы по статьям видны в Бухгалтерии."),
            ("Как назначить стипендию","Откройте «Бухгалтерия → Стипендии», выберите план и оставьте в бюджете сумму из ведомости. Один расчётный месяц длится три игровых дня."),
            ("Как работает возврат","В конце двенадцатого расчётного месяца государство возмещает выплаченные стипендии. История ведомостей показывает, какие месяцы оплачены.")},
        new[]{("К кому обратиться","На карте откройте «Службы». Там можно нанять уборщиков, охранников и фельдшера. Кнопка в карточке сотрудника покажет его на карте."),
            ("Где медпункт","На первом этаже первого корпуса, рядом с охраной. Наймите фельдшера, затем улучшайте кабинет и квалификацию специалиста."),
            ("Как разобраться с жалобой","Нажмите на студента, откройте «Ситуации» и выберите «Показать на карте». На месте появится подсказка о нужном улучшении.")},
        new[]{("Что открыть у пруда","В меню «Проекты» доступны яхт-клуб, рыбалка, спорт и парк. Нажатие на площадку на карте тоже открывает её карточку."),
            ("Когда яхты выходят сами","Последнее улучшение яхт-клуба включает бесплатный автоматический спуск. Рейсы идут в сухую погоду с 08:30 до 20:45."),
            ("Как автоматизировать полигон","Развейте полигон до уровня 3 и купите автозаезды. До трёх контрактов в день стартуют с 09:00, 13:00 и 17:00. Автозаезд бесплатен.")},
        new[]{("Где искать мастерские","Во втором корпусе у каждой мастерской свои требования. Начните с макетной 1307, затем откройте типографию 1207."),
            ("Звук, кино и роботы","Студии звука нужен уровень 3. Кинопавильону нужна студия звука. Робототехнике нужны уровень 4 и обученный преподаватель."),
            ("Как открыть этаж","Внутри корпуса откройте «Этажи». У закрытых этажей указаны цена и число проведённых пар. Выберите доступный этаж, чтобы осмотреть его.")},
        new[]{("Как вернуться на улицу","На любом этаже нажмите «На улицу» в нижнем меню. Эта же команда есть над списком этажей."),
            ("Как изучать кампус","Пальцем двигайте карту, двумя пальцами меняйте масштаб. Нажмите на корпус, чтобы войти, или на студента, чтобы увидеть его цель."),
            ("Как закрыть карточку студента","Коснитесь карты за пределами карточки. Это также завершает наблюдение за сотрудником. На клавиатуре работает Esc.")}
    };

    void DrawGuide(float w)
    {
        const int cols=3;
        float slot=w/cols;
        for(int i=0;i<GuideTopics.Length;i++){
            var tab=new Rect(i%cols*slot,i/cols*43,slot-2,41);
            if(CampusPalette.Nav(tab,GuideIcons[i],GuideTopics[i],CampusPalette.Mint,guidePage==i))guidePage=i;
        }
        float y=93;
        foreach(var note in GuideNotes[guidePage]){
            float body=GuideBodyHeight(w,note.body);
            Fill(new Rect(0,y,w,body+32),CampusUI.Soft,5);
            Fill(new Rect(0,y+7,3,17),Teal,1);
            Label(new Rect(10,y+3,w-20,22),note.title,14,true);
            Label(new Rect(10,y+25,w-20,body),note.body,13,false,false,Slate,true);
            y+=body+38;
        }
    }

    GUIStyle guideBody;
    float GuideBodyHeight(float width,string text)
    {
        guideBody??=new GUIStyle(GUI.skin.label){font=CampusWorld.Typeface,fontSize=13,wordWrap=true};
        return Mathf.Ceil(guideBody.CalcHeight(new GUIContent(text),Mathf.Max(40,width-24)))+4;
    }

    float GuideHeight(float w)
    {
        float height=93;
        foreach(var note in GuideNotes[guidePage])height+=GuideBodyHeight(w,note.body)+38;
        return height;
    }

    string RoomCode(RoomProgress room)
    {
        if(room==null)return "Без аудитории";
        catalog??=CampusPlans.Load();
        foreach(var floor in catalog.floors)foreach(var entry in floor.rooms)if(entry.Key==room.id)return entry.name;
        return room.id;
    }

    bool StepButton(Rect r,string value){if(!Button(r,value))return false;CampusSound.Play("tap");return true;}

    bool VerticalFloorRail=>Width>=620 && Height>=414;
    int FloorCount=>plan.building==1?8:4;

    Rect FloorRailRect()
    {
        if(VerticalFloorRail){
            float height=49+FloorCount*29;
            return new Rect(9,Mathf.Max(82,(Height-height)*.5f),54,height);
        }
        float width=Mathf.Min(Width-16,96+FloorCount*31);
        return new Rect((Width-width)*.5f,98*CampusOptions.InterfaceScale/scale,width,34);
    }

    bool DrawFloorRail()
    {
        if(menu!=Flyout.None)return false;
        var rail=FloorRailRect();
        Plate(rail,Navy);
        bool vertical=VerticalFloorRail;
        float first=vertical?rail.y+44:rail.x+70;
        float step=vertical?29:(rail.xMax-first-4)/FloorCount;
        if(vertical)Label(new Rect(rail.x,rail.y+3,rail.width,12),"КОРПУС",9,true,true,CampusPalette.Mint);
        for(int i=1;i<=2;i++){
            Rect chip=vertical?new Rect(rail.x+4+(i-1)*23,rail.y+17,21,21):new Rect(rail.x+4+(i-1)*31,rail.y+4,29,26);
            bool selected=i==plan.building;
            if(CampusUI.Button(chip,i==1?"I":"II",selected?CampusPalette.Mint:CampusPalette.Teal,
                selected?Navy:Cream,12)){CampusSound.Play("tap");Enter(i);return true;}
        }
        for(int i=0;i<FloorCount;i++){
            int level=vertical?FloorCount-i:i+1;
            bool open=State.FloorOpen(plan.building,level),selected=level==plan.level;
            Rect chip=vertical?new Rect(rail.x+7,first+i*step,rail.width-14,25):
                new Rect(first+i*step,rail.y+4,step-2,26);
            Color body=selected?Gold:open?CampusPalette.Teal:new Color32(45,64,78,255);
            Color ink=selected?Navy:open?Cream:new Color32(166,181,184,255);
            if(CampusUI.Button(chip,level.ToString(),body,ink,13)){
                if(selected){CampusSound.Play("tap");Enter(plan.building);}
                else {CampusSound.Play("elevator");SetFloor(plan.building,level);}
                return true;
            }
        }
        return false;
    }

    void DrawNavigation()
    {
        float width=Mathf.Min(504,Width-12);
        var bar=new Rect((Width-width)/2,Height-47,width,43);
        Plate(bar,CampusPalette.Navy,8);
        float bw=bar.width/5;
        string[] labels={"Кампус","Комнаты","Этажи · "+plan.level,"Ректорат","Проекты"};
        CampusIcon[] icons={CampusIcon.College,CampusIcon.Room,CampusIcon.Floors,CampusIcon.Staff,CampusIcon.Projects};
        Color32[] colors={CampusPalette.Peach,CampusPalette.Mint,CampusPalette.Violet,CampusPalette.Mint,CampusPalette.Sun};
        for(int i=0;i<labels.Length;i++){
            Rect target=new Rect(bar.x+bw*i,bar.y,bw,bar.height);
            bool selected=i==1 && menu==Flyout.Rooms || i==2 && menu==Flyout.Floors;
            if(selected)Fill(new Rect(target.x+2,target.y+2,target.width-4,target.height-4),CampusPalette.Teal,6);
            if(!CampusPalette.Nav(target,icons[i],labels[i],colors[i],selected || i==1 && chosen!=null))continue;
            CampusSound.Play("tap");
            if(i==0){Exit();return;}
            if(i==3){OpenStaff();return;}
            if(i==4){Exit();world.OpenProjects();return;}
            Toggle(i==1?Flyout.Rooms:Flyout.Floors);
        }
    }

    void DrawLabels()
    {
        occupied.Clear();
        foreach(var r in plan.rooms)
        {
            bool liveClass=DrawGroupLabels && chosen==null && menu==Flyout.None && State.Get(r.Key)?.kind=="class";
            if(!r.Accessible || liveClass || (r==chosen && world.Cam.orthographicSize<=9.5f))continue;
            var p=world.Cam.WorldToScreenPoint(FloorSpace.WorldPoint(r.Local(0,.84f,r.depth*.30f)));
            float w=r.kind=="class"?32:Mathf.Max(22,r.Label.Length*5.7f+9);
            Rect tag=new Rect(p.x/scale-w/2,(Screen.height-p.y)/scale-7,w,14);
            if(p.z<=0 || tag.y<54 || tag.yMax>Height-43 || tag.xMax<0 || tag.xMin>Width || FloorRailRect().Overlaps(tag))continue;
            if(r!=chosen && occupied.Exists(rect=>rect.Overlaps(tag)))continue;
            occupied.Add(tag);
            bool firstRoom=r.Key==AcademicState.FirstRoom && State.Get(r.Key)==null;
            Fill(tag,r==chosen?Teal:firstRoom?Gold:new Color32(250,247,237,222),4);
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
        CampusIcon icon=kind switch {RoomUpgrade.Seats=>CampusIcon.Seats,RoomUpgrade.Interior=>CampusIcon.Paint,
            RoomUpgrade.Service=>CampusIcon.Dining,RoomUpgrade.Menu=>CampusIcon.Soup,_=>CampusIcon.Lab};
        CampusPalette.Icon(new Rect(r.x,r.y+1,27,27),icon);
        Label(new Rect(r.x+30,r.y,r.width-right-34,17),title+"   "+(tier+1)+"/3",12,true);
        Label(new Rect(r.x+30,r.y+15,r.width-right-34,17),effect,12,false,false,Slate);
        if(Button(new Rect(r.xMax-right,r.y+2,right,28),cost<0?"Максимум":Price(cost),false,enabled && State.CanAfford(cost))){
            if(State.Upgrade(rec,kind)){CampusSound.Play("upgrade");Rebuild();}
        }
    }

    void DrawCard()
    {
        var r=chosen;var rec=State.Get(r.Key);
        if(r.kind=="class"){DrawClassroomCard(r,rec);return;}
        if(r.kind=="cloak" || r.kind=="security" || r.kind=="clinic"){DrawEntryServiceCard(r,rec);return;}
        if(showingRoom!=r.Key){showingRoom=r.Key;orderRecipe=rec==null?0:rec.menu;}
        bool allowed=State.Available(plan),canteen=r.kind=="canteen";
        int cost=State.OpenPrice(plan,r);
        int rows=rec==null?(cost>=0?1:0):canteen?5:2;
        float h=85+Row*rows;
        panelWidth=Mathf.Min(304,Width-18);panelTop=Height-48-h;
        var panel=new Rect(9,panelTop,panelWidth,h);Plate(panel,Cream,10);
        float x=panel.x+11,y=panel.y+6,w=panel.width-22;
        string type=canteen?"ПИТАНИЕ":"ИНФРАСТРУКТУРА";
        Color accent=canteen?CampusPalette.Peach:CampusPalette.Mint;
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,42),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(x-3,y+1,29,29),accent);
        CampusPalette.Icon(new Rect(x-3,y+1,29,29),canteen?CampusIcon.Dining:r.kind=="library"?CampusIcon.Guide:r.kind=="wc"?CampusIcon.Restroom:CampusIcon.Room);
        Label(new Rect(x+33,y,w-64,13),type.ToUpper(Russian),10,true,false,accent);
        Label(new Rect(x+32,y+12,w-61,21),r.name,17,true,false,CampusPalette.Paper);
        if(Button(new Rect(panel.xMax-37,panel.y+8,26,25),"×")){
            CloseRoomCard();
            return;
        }
        string status,detail;
        if(!allowed){
            status=State.FloorCanExpand(plan.building,plan.level)?"Этаж доступен к покупке":"Для открытия нужно пар: "+AcademicState.Threshold(plan.building,plan.level);
            detail="В меню «Этажи» · "+Price(AcademicState.FloorPrice(plan.building,plan.level));
        }else if(rec==null){
            status=r.kind=="wc"?"Требуется строительство":"Помещение закрыто";
            detail=cost<0?"Сначала откройте аудиторию 1301":canteen?"2 места и 16 порций входят в открытие":r.Key==AcademicState.FirstRoom?"Группа 01  ·  8 студентов  ·  Е. Волкова":"Бюджет   "+BudgetText;
        }else if(canteen){
            status=rec.food>0?AcademicState.MealNames[rec.NextDish]+"   ·   "+Price(rec.MealPrice)+" / обед":"Кухня ждёт поставку";
            string receipts=rec.receipts>=1000000?(rec.receipts/1000000d).ToString("0.##",Russian)+" млн":Money(rec.receipts);
            detail="Запас "+rec.food+"   ·   Выдано "+rec.Served+"   ·   Касса "+receipts+" ₽";
        }else{
            status="Интерьер "+(rec.interior+1)+"/3     ·     Оснащение "+(rec.equipment+1)+"/3";
            detail=r.kind=="wc"?"Удобства повышают рейтинг кампуса":"Развитие помещения приносит баллы университету";
        }
        Label(new Rect(x,y+38,w,16),status,12,true);
        Label(new Rect(x,y+56,w,17),detail,12,false,false,Slate);
        y=panel.y+79;
        if(rec==null){
            if(cost>=0 && Button(new Rect(x,y,w,28),(r.kind=="wc"?"Построить":"Открыть")+"   ·   "+Price(cost),true,State.CanAfford(cost) && (!InTransit || State.unlimitedBudget)))
            {if(State.Open(plan,r)){CampusSound.Play("buy");Rebuild();Select(r);}}
            return;
        }
        bool manage=allowed && (State.unlimitedBudget || lesson==null && (!InTransit || canteen && journey!=null && journey.DiningActive));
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
            if(Button(new Rect(x,y+4*Row+2,w,27),"Закупить 16 порций   ·   "+Price(price),true,manage && State.CanAfford(price)))
                if(State.Restock(rec,orderRecipe))CampusSound.Play("buy");
            return;
        }
            UpgradeRow(new Rect(x,y,w,Row),rec,RoomUpgrade.Interior,"Интерьер",r.kind=="wc"?"+8 баллов комфорта":"+5 баллов за улучшение",manage);
            string fixtures=r.kind=="library"?"Медиатека":r.kind=="wc"?"Сантехника":r.kind=="cloak"?"Секции хранения":"Оборудование";
            UpgradeRow(new Rect(x,y+Row,w,Row),rec,RoomUpgrade.Equipment,fixtures,"+6 баллов за оснащение",manage);
    }

    void DrawMenu()
    {
        bool floors=menu==Flyout.Floors;
        bool listLounge=!floors && HasCorridor;
        int count=floors?(plan.building==1?8:4):listLounge?1:0;
        if(!floors)foreach(var entry in plan.rooms)if(entry.Accessible)count++;
        float w=Mathf.Min(floors?315:310,Width-18);
        int cols=floors?1:2;
        float contentH=Mathf.Ceil(count/(float)cols)*32;
        float h=Mathf.Min(Height*.57f,contentH+39);
        var sheet=new Rect(Width-w-9,Height-h-48,w,h);Plate(sheet,Cream);
        if(floors && Button(new Rect(sheet.xMax-89,sheet.y+3,84,25),"Свернуть")){menu=Flyout.None;return;}
        Label(new Rect(sheet.x+11,sheet.y+4,w-(floors?103:18),23),floors?"Этажи корпуса "+plan.building:"Помещения · этаж "+plan.level,15,true);
        var view=new Rect(sheet.x+7,sheet.y+31,w-14,h-35);
        float contentW=view.width-(contentH>view.height?18:0);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,contentW,contentH),false,false);
        int dest=0;bool reveal=false;CampusRoom room=null;bool pickLounge=false;
        if(floors)
        {
            for(int i=0;i<count;i++)
            {
                int f=count-i;int threshold=AcademicState.Threshold(plan.building,f);
                string name=plan.building==1?AcademicState.FloorNames[f]:f==1?"Вестибюль":"Учебный блок";
                bool open=State.FloorOpen(plan.building,f);
                int price=AcademicState.FloorPrice(plan.building,f);
                bool ready=State.FloorCanExpand(plan.building,f);
                float split=open?contentW-2:contentW*.52f;
                if(Button(new Rect(0,i*32,split,28),open?f+"   "+name:f+" этаж · осмотр",f==plan.level))dest=f;
                if(!open && Button(new Rect(split+4,i*32,contentW-split-6,28),ready?Price(price):threshold+" пар",
                    ready,ready && State.CanAfford(price))){dest=f;reveal=true;}
            }
        }
        else
        {
            int i=0;
            if(listLounge){pickLounge=Button(new Rect(0,0,contentW*.5f-3,28),"Коворкинг · коридор",loungeCard);i++;}
            foreach(var r in plan.rooms)
            {
                if(!r.Accessible)continue;
                string title=r.name;
                if(Button(new Rect((i%2)*contentW*.5f,i/2*32,contentW*.5f-3,28),title,r==chosen))room=r;
                i++;
            }
        }
        GUI.EndScrollView();
        if(pickLounge)SelectLounge();
        else if(dest>0 && (!reveal || State.BuyFloor(plan.building,dest))){CampusSound.Play("elevator");SetFloor(plan.building,dest);}
        else if(room!=null){CampusSound.Play("tap");Select(room);}
    }
}
