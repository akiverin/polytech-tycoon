using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed class CampusFloors : MonoBehaviour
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
    GUIStyle text, bold;
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public bool IsInside => plan!=null;
    public long Balance => State.money;
    public bool InTransit => journey!=null && journey.OnPlan(plan) && !journey.Settled;
    bool JourneyCinematic => InTransit;
    string MotionStatus => journey==null ? "Ожидает назначения" : journey.Status;
    bool IsReadyFor(RoomProgress record) => record!=null && record.instructor>=0 &&
        journey!=null && journey.RoomId==record.id && journey.Settled && journey.OnPlan(plan);

    void SendGroup(RoomProgress record)
    {
        if(record==null || record.instructor<0 || lesson!=null || InTransit)return;
        State.Assign(record,record.instructor);
        Rebuild();
    }

    public string Role => State.Role;
    AcademicState State => state ?? (state=AcademicState.Load());
    float Width => Screen.width / scale;
    float Height => Screen.height / scale;
    static string Money(long n) => n.ToString("N0",Russian);

    public void Enter(int building)
    {
        if(building!=1 && building!=2) return;
        if(!world)world=GetComponent<CampusWorld>();
        if(catalog==null)catalog=JsonUtility.FromJson<CampusPlans>(Resources.Load<TextAsset>("Plans/CampusFloors").text);
        if(!material)material=CampusFloorMesh.CreateMaterial();
        world.ShowExterior(false);
        SetFloor(building,3);
    }

    void SetFloor(int building,int level)
    {
        plan=System.Array.Find(catalog.floors,p=>p.building==building && p.level==level);
        chosen=building==1 && level==3 && (State.Get(AcademicState.FirstRoom)==null || string.IsNullOrEmpty(State.assigned))
            ? System.Array.Find(plan.rooms,r=>r.id==AcademicState.FirstRoom) : null;
        menu=Flyout.None;scroll=Vector2.zero;notice="";
        Rebuild();
        if(InTransit)return;
        float halfWidth=building==1?15.7f:18.3f;
        world.Frame(new Vector3(0,.35f,building==1?-1.8f:-6),Mathf.Max(building==1?6.2f:10.4f,halfWidth/world.Cam.aspect),0,59);
    }

    public void Exit()
    {
        if(!IsInside)return;
        if(journey!=null)journey.Show(false);
        DropStage();plan=null;chosen=null;menu=Flyout.None;possibleTap=false;
        world.ShowExterior(true);
    }

    void DropStage()
    {
        if(stage) { stage.SetActive(false);Destroy(stage); }
        if(geometry && geometry.sharedMesh)Destroy(geometry.sharedMesh);
        instructor=null;
    }

    void Rebuild()
    {
        DropStage();
        stage=new GameObject("Этаж "+plan.level+" • корпус "+plan.building);
        geometry=stage.AddComponent<MeshFilter>();
        geometry.sharedMesh=new CampusFloorMesh().Build(plan,State,chosen);
        stage.AddComponent<MeshRenderer>().sharedMaterial=material;
        var classroom=System.Array.Find(plan.rooms,r=>r.Key==State.assigned && r.kind=="class");
        if(journey!=null)journey.Show(journey.OnPlan(plan));
        foreach(var room in plan.rooms)
        {
            if(room.kind!="class")continue;
            var record=State.Get(room.Key);
            if(record==null || record.instructor<0)continue;
            var teacher=CampusSprites.Student(stage.transform,record.instructor+6,
                room.Local(-room.width*.34f,.17f,room.depth*.35f),1.08f);
            teacher.name=AcademicState.Faculty[record.instructor];
            teacher.SetPose(4,0);
            if(room==classroom)instructor=teacher;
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
            journey=new CohortJourney(world,material,plan,classroom,progress,State.attended,first,cinematic);
            journey.Show(true);
            if(cinematic){chosen=classroom;menu=Flyout.None;possibleTap=false;}
        }
        else journey.Capacity(progress.Seats);
    }

    void DrawJourneyGUI()
    {
        float w=Mathf.Min(Width-64,328);
        var bar=new Rect((Width-44-w)*.5f,14,w,36);
        Plate(bar,Navy);
        Label(new Rect(bar.x+10,bar.y+2,w-87,31),MotionStatus,12,true,false,Cream);
        if(Button(new Rect(bar.xMax-77,bar.y+5,71,26),"Пропустить"))
        {
            journey.Finish();
            possibleTap=false;
        }
    }

    void Select(CampusRoom room)
    {
        if(room.kind=="lift"){ menu=Flyout.Floors;return; }
        chosen=room;menu=Flyout.None;Rebuild();
        world.Frame(room.Position+Vector3.up*.42f,Mathf.Max(4.0f,Mathf.Min(9.4f,(room.width*.5f+2.5f)/world.Cam.aspect)),0,51);
    }

    void LateUpdate()
    {
        if(journey!=null && journey.OnPlan(plan))journey.ShowSightlines(world.Cam);
        else Shader.SetGlobalInt("_CampusCutaways",0);
    }

    void OnDestroy()
    {
        if(journey!=null)journey.Dispose();
        DropStage();
        if(material){Destroy(material.mainTexture);Destroy(material);}
    }

    void Update()
    {
        if(CampusOptions.Blocked){possibleTap=false;return;}
        if(RankingVisible){
            possibleTap=false;
            if(Input.GetKeyDown(KeyCode.Escape))ToggleRanking();
            return;
        }
        if(journey!=null)journey.Tick(Time.deltaTime);
        if(lesson!=null && Time.unscaledTime>=reqHoldTill)
        {
            var finished=lesson;lesson=null;
            notice=State.Teach(finished);
            if(journey!=null && journey.RoomId==finished.id)
                journey.Dismiss(State.attended);
            CampusSound.Play("bell");
            noticeUntil=Time.unscaledTime+3.4f;
            if(IsInside)Rebuild();
        }
        if(!IsInside)return;
        if(instructor)instructor.SetPose(4,(int)(Time.time*1.65f));
        if(InTransit)
        {
            possibleTap=false;
            if(Input.GetKeyDown(KeyCode.Escape))journey.Finish();
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(menu!=Flyout.None)menu=Flyout.None;
            else if(chosen!=null)SetFloor(plan.building,plan.level);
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
        var ray=world.Cam.ScreenPointToRay(cursor);
        if(!new Plane(Vector3.up,-.17f).Raycast(ray,out var distance))return;
        var hit=ray.GetPoint(distance);
        foreach(var room in plan.rooms)
        {
            if(!room.Accessible)continue;
            var local=Quaternion.Inverse(room.Rotation)*(hit-room.Position);
            if(Mathf.Abs(local.x)<=room.width*.5f && Mathf.Abs(local.z)<=room.depth*.5f)
            {Select(room);break;}
        }
    }

    public bool AboveControls(Vector2 pos)
    {
        if(scale<=0 || menu!=Flyout.None || JourneyCinematic || RankingVisible || CampusOptions.Blocked)return true;
        float x=pos.x/scale,y=(Screen.height-pos.y)/scale;
        if(y<55 || y>Height-47)return true;
        return chosen!=null && x<panelWidth+12 && y>panelTop && y<Height-47;
    }

    public int UniversityLevel => State.Level;
    public int UniversityRank => State.Rank;
    public long Treasury => State.money;
    public bool RankingVisible { get; private set; }

    public void ToggleRanking()
    {
        if(CampusOptions.Blocked)return;
        RankingVisible=!RankingVisible;
        menu=Flyout.None;
        CampusSound.Play("tap");
    }

    static readonly Color Navy = new Color32(24,52,58,255), Teal = new Color32(40,93,89,255),
        Cream = new Color32(250,247,237,255), Gold = new Color32(199,145,77,255),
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
        Fill(r,Trim,radius);
        Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),body,Mathf.Max(0,radius-1));
    }

    void Label(Rect r,string value,int size,bool strong=false,bool center=false,Color? color=null)
    {
        var st=strong?bold:text;
        st.fontSize=size;st.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        st.normal.textColor=color??Navy;
        GUI.Label(r,value,st);
    }

    bool Button(Rect r,string title,bool primary=false,bool enabled=true)
    {
        Color color=!enabled?new Color32(229,230,218,255):primary?Teal:Mint;
        if(enabled && r.Contains(Event.current.mousePosition))color=Color.Lerp(color,primary?Navy:Trim,.18f);
        Fill(r,color,6);
        Label(r,title,12,primary,true,enabled?(primary?Cream:Navy):Slate);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    static string Price(int rubles) => rubles.ToString("N0",Russian)+" ₽";

    void OnGUI()
    {
        if(CampusOptions.Blocked || (!IsInside && !RankingVisible))return;
        Skin();
        scale=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/CampusOptions.PixelRatio/500f,.9f,1.35f)*CampusOptions.InterfaceScale;
        var matrix=GUI.matrix;var tint=GUI.color;var depth=GUI.depth;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        GUI.color=Color.white;
        try
        {
            if(RankingVisible){GUI.depth=-10;DrawRanking();return;}
            if(JourneyCinematic){DrawJourneyGUI();return;}
            if(CampusOptions.ShowLabels)DrawLabels();
            float available=Width-52;
            float fundWidth=Mathf.Min(156,Mathf.Max(78,available*.39f));
            var card=new Rect(9,9,Mathf.Min(214,available-fundWidth-23),43);
            Plate(card,Navy);
            Label(new Rect(card.x+10,card.y+3,card.width-19,19),"Корпус "+plan.building+"  /  Этаж "+plan.level,14,true,false,Cream);
            Label(new Rect(card.x+10,card.y+22,card.width-20,15),"Ур. "+State.Level+"   ·   "+State.Rank+" место",11,false,false,new Color32(236,212,169,255));
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){ToggleRanking();return;}
            var funds=new Rect(available-fundWidth-2,9,fundWidth,34);Plate(funds,Cream);
            string amount=Money(Balance)+" ₽";
            Label(funds,amount,amount.Length>12?11:13,true,true);
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil)
            {
                float width=Mathf.Min(Width-24,308);
                var toast=new Rect((Width-width)*.5f,57,width,26);Plate(toast,Teal,7);
                Label(toast,notice,11,false,true,Cream);
            }
            if(chosen!=null && menu==Flyout.None)DrawCard();
            if(menu!=Flyout.None)DrawMenu();
            DrawNavigation();
        }
        finally {GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;}
    }

    void DrawRanking()
    {
        Fill(new Rect(0,0,Width,Height),new Color32(13,36,37,115));
        float w=Mathf.Min(348,Width-18);
        float row=Mathf.Min(30,(Height-110)/8f);
        float h=83+row*(AcademicState.Rivals.Length+1);
        var r=new Rect((Width-w)/2,(Height-h)/2,w,h);Plate(r,Cream,12);
        Label(new Rect(r.x+14,r.y+9,w-54,24),"Университетская лига",19,true);
        Label(new Rect(r.x+14,r.y+34,w-26,20),"Игровой рейтинг   ·   Уровень "+State.Level,12,false,false,Slate);
        if(Button(new Rect(r.xMax-37,r.y+10,26,26),"×")){ToggleRanking();return;}
        int rank=State.Rank;int rival=0;
        for(int i=1;i<=AcademicState.Rivals.Length+1;i++){
            bool self=i==rank;
            var line=new Rect(r.x+10,r.y+59+(i-1)*row,w-20,row-2);
            if(self)Fill(line,Teal,5);
            Color fg=self?Cream:Navy;
            Label(new Rect(line.x+9,line.y,22,line.height),i.ToString(),12,true,false,self?Cream:Slate);
            Label(new Rect(line.x+37,line.y,line.width-98,line.height),self?"Ваш Политех":AcademicState.Rivals[rival],13,self,false,fg);
            Label(new Rect(line.xMax-53,line.y,49,line.height),(self?State.Reputation:AcademicState.RivalPoints[rival]).ToString(),12,true,true,fg);
            if(!self)rival++;
        }
        Label(new Rect(r.x+14,r.yMax-23,w-110,18),(50-State.Reputation%50)+" баллов до следующего уровня",11,false,false,Slate);
        var track=new Rect(r.xMax-87,r.yMax-14,73,4);
        Fill(track,Trim,2);
        if(State.Reputation%50>0)Fill(new Rect(track.x,track.y,track.width*(State.Reputation%50)/50f,4),Gold,2);
    }

    void DrawNavigation()
    {
        var bar=new Rect(9,Height-40,Width-18,32);
        Plate(bar,Navy,8);
        float bw=bar.width/3;
        string[] labels={"Кампус","Помещения","Лифт · "+plan.level};
        for(int i=0;i<3;i++){
            Rect target=new Rect(bar.x+bw*i,bar.y,bw,bar.height);
            bool selected=i==1 && menu==Flyout.Rooms || i==2 && menu==Flyout.Floors;
            if(selected)Fill(new Rect(target.x+3,target.y+3,target.width-6,target.height-6),Teal,5);
            if(i>0)Fill(new Rect(target.x,target.y+8,1,target.height-16),Teal);
            Label(target,labels[i],13,selected,true,Cream);
            if(!GUI.Button(target,GUIContent.none,GUIStyle.none))continue;
            CampusSound.Play("tap");
            if(i==0){Exit();return;}
            Toggle(i==1?Flyout.Rooms:Flyout.Floors);
        }
    }

    void DrawLabels()
    {
        occupied.Clear();
        foreach(var r in plan.rooms)
        {
            if(!r.Accessible)continue;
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
    void DrawCard()
    {
        var r=chosen;var rec=State.Get(r.Key);
        bool allowed=State.Available(plan), classroom=r.kind=="class" && rec!=null;
        int cost=State.OpenPrice(plan,r);
        bool more=rec!=null && (rec.interior<AcademicState.MaxUpgrade || classroom && rec.capacity<AcademicState.MaxUpgrade);
        int rows=rec==null?(cost>=0?1:0):(classroom?2:0)+(more?1:0);
        float h=86+Row*rows;
        panelWidth=Mathf.Min(302,Width-18);panelTop=Height-48-h;
        var panel=new Rect(9,panelTop,panelWidth,h);Plate(panel,Cream,9);
        float x=panel.x+11,y=panel.y+6,w=panel.width-22;
        string type=r.kind=="class"?CampusFloorMesh.RoomType(r,plan.level):"Инфраструктура";
        Label(new Rect(x,y,w-28,15),type.ToUpper(Russian),10,true,false,Slate);
        Label(new Rect(x,y+14,w-30,22),r.name,18,true);
        if(Button(new Rect(panel.xMax-35,panel.y+8,25,24),"×")){SetFloor(plan.building,plan.level);return;}
        string status,detail;
        if(!allowed){
            status="Этаж доступен после "+AcademicState.Threshold(plan.building,plan.level)+" пар";detail="Проведено пар · "+State.lessons;
        }else if(rec==null){
            status=r.kind=="wc"?"Требуется строительство":"Помещение закрыто";
            detail=cost<0?"Сначала откройте аудиторию 1301":r.Key==AcademicState.FirstRoom?"Группа 01  ·  8 студентов  ·  Е. Волкова":"В бюджете "+Money(Balance)+" ₽";
        }else if(classroom){
            status="Места  "+rec.Seats+"     ·     Интерьер  "+(rec.interior+1)+" / 3";
            detail=!string.IsNullOrEmpty(MotionStatus) && rec.id==State.assigned?MotionStatus:"За ближайшую пару   +"+Price(State.NextPayout(rec));
        }else{
            status="Уровень оснащения "+(rec.interior+1)+" / 3";
            detail=r.kind=="canteen"?"Питание за студента   +"+Price(AcademicState.CanteenRate(rec.interior)):r.kind=="wc"?"Комфорт кампуса   +"+(9+8*rec.interior)+" баллов":"Вклад в рейтинг   +"+(6+5*rec.interior)+" баллов";
        }
        Label(new Rect(x,y+41,w,17),status,12,true);
        Label(new Rect(x,y+59,w,17),detail,12,false,false,Slate);
        y=panel.y+81;
        if(rec==null){
            if(cost>=0 && Button(new Rect(x,y,w,27),(r.kind=="wc"?"Построить":"Открыть")+"  ·  "+Price(cost),true,State.money>=cost && !InTransit))
            {if(State.Open(plan,r)){CampusSound.Play("buy");Select(r);}}
            return;
        }
        bool manage=allowed && lesson==null && !InTransit;
        if(classroom){
            for(int i=0;i<State.Teachers;i++)
            {
                float cell=(w+4)/State.Teachers;bool assigned=rec.instructor==i;
                string prefix=assigned?"Назначена · ":State.rooms.Exists(item=>item.instructor==i)?"Перевести ":"Назначить ";
                if(assigned && i>0)prefix="Назначен · ";
                if(Button(new Rect(x+i*cell,y,cell-4,27),prefix+AcademicState.Faculty[i],false,manage&&!assigned))
                {State.Assign(rec,i);CampusSound.Play("tap");Rebuild();}
            }
            y+=Row;
        }
        if(more){
            int interior=AcademicState.UpgradePrice(rec,false),capacity=AcademicState.UpgradePrice(rec,true);
            float half=(w-4)*.5f;
            if(classroom && Button(new Rect(x,y,half,27),capacity<0?"Места · максимум":"+2 места · "+Price(capacity),false,manage && capacity>=0 && State.money>=capacity))
            {if(State.Upgrade(rec,true)){CampusSound.Play("upgrade");Rebuild();}}
            string service=r.kind=="canteen"?"Линия раздачи":r.kind=="wc"?"Оснастить":"Улучшить";
            string title=interior<0?"Максимум":(classroom?"Интерьер":service)+" · "+Price(interior);
            if(Button(new Rect(classroom?x+half+4:x,y,classroom?half:w,27),title,false,manage && interior>=0 && State.money>=interior))
            {if(State.Upgrade(rec,false)){CampusSound.Play("upgrade");Rebuild();}}
            y+=Row;
        }
        if(!classroom)return;
        bool redirect=rec.instructor>=0 && rec.id!=State.assigned;
        string action=lesson!=null?"Идёт занятие…":InTransit?"Группа в пути":redirect?"Направить группу":"Провести пару";
        if(Button(new Rect(x,y,w,27),action,true,manage && rec.instructor>=0 && (redirect || IsReadyFor(rec))))
        {
            if(redirect){SendGroup(rec);CampusSound.Play("tap");}
            else {lesson=rec;reqHoldTill=Time.unscaledTime+1.5f;CampusSound.Play("bell");}
        }
    }

    void DrawMenu()
    {
        bool floors=menu==Flyout.Floors;
        int count=floors?(plan.building==1?8:4):System.Array.FindAll(plan.rooms,r=>r.Accessible).Length;
        float w=Mathf.Min(floors?248:310,Width-18);
        int cols=floors?1:2;
        float contentH=Mathf.Ceil(count/(float)cols)*32;
        float h=Mathf.Min(Height*.57f,contentH+39);
        var sheet=new Rect(Width-w-9,Height-h-48,w,h);Plate(sheet,Cream);
        Label(new Rect(sheet.x+11,sheet.y+4,w-18,23),floors?"Этажи корпуса "+plan.building:"Помещения · этаж "+plan.level,15,true);
        var view=new Rect(sheet.x+7,sheet.y+31,w-14,h-35);
        float contentW=view.width-(contentH>view.height?18:0);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,contentW,contentH),false,false);
        FloorPlan dest=null;CampusRoom room=null;
        if(floors)
        {
            for(int i=0;i<count;i++)
            {
                int f=count-i;int threshold=AcademicState.Threshold(plan.building,f);
                string name=plan.building==1?AcademicState.FloorNames[f]:f==1?"Вестибюль":"Учебный блок";
                if(Button(new Rect(0,i*32,contentW-2,28),f+"   "+name+(State.lessons<threshold?" · "+threshold+" пар":""),f==plan.level))
                    dest=System.Array.Find(catalog.floors,p=>p.building==plan.building && p.level==f);
            }
        }
        else
        {
            int i=0;
            foreach(var r in plan.rooms)
            {
                if(!r.Accessible)continue;
                if(Button(new Rect((i%2)*contentW*.5f,i/2*32,contentW*.5f-3,28),r.name,r==chosen))room=r;
                i++;
            }
        }
        GUI.EndScrollView();
        if(dest!=null){CampusSound.Play("elevator");SetFloor(dest.building,dest.level);}
        else if(room!=null){CampusSound.Play("tap");Select(room);}
    }
}
