using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed class CampusFloors : MonoBehaviour
{
    enum Flyout { None, Floors, Rooms }
    readonly List<Rect> occupied = new List<Rect>();
    readonly List<CampusActor> people = new List<CampusActor>();
    readonly List<int> poses = new List<int>();
    AcademicState state;
    CampusPlans catalog;
    FloorPlan plan;
    CampusRoom chosen;
    CampusWorld world;
    GameObject stage, crowd;
    MeshFilter geometry;
    Material material;
    Flyout menu;
    Vector2 scroll, press;
    float scale, panelWidth, panelTop, reqHoldTill, noticeUntil;
    bool possibleTap;
    string notice="";
    RoomProgress lesson;
    GUIStyle text, bold;
    readonly Color paper=new Color32(255,244,218,255), ink=new Color32(46,66,59,255),
        edge=new Color32(106,111,85,255), muted=new Color32(114,112,89,255),
        active=new Color32(52,88,72,255), straw=new Color32(243,212,141,255);
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public bool IsInside => plan!=null;
    public int Balance => State.money;
    public string Role => State.Role;
    AcademicState State => state ?? (state=AcademicState.Load());
    float Width => Screen.width / scale;
    float Height => Screen.height / scale;
    static string Money(int n) => n.ToString("N0",Russian);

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
        chosen=building==1 && level==3 && State.Get(AcademicState.FirstRoom)==null
            ? System.Array.Find(plan.rooms,r=>r.id==AcademicState.FirstRoom) : null;
        menu=Flyout.None;scroll=Vector2.zero;notice="";
        Rebuild();
        float halfWidth=building==1?15.7f:18.3f;
        world.Frame(new Vector3(0,.35f,building==1?-1.8f:-6),Mathf.Max(building==1?6.2f:10.4f,halfWidth/world.Cam.aspect),0,59);
    }

    public void Exit()
    {
        if(!IsInside)return;
        DropStage();plan=null;chosen=null;menu=Flyout.None;possibleTap=false;
        world.ShowExterior(true);
    }

    void DropStage()
    {
        if(stage) { stage.SetActive(false);Destroy(stage); }
        if(geometry && geometry.sharedMesh)Destroy(geometry.sharedMesh);
        people.Clear();poses.Clear();
    }

    void Rebuild()
    {
        DropStage();
        stage=new GameObject("Этаж "+plan.level+" • корпус "+plan.building);
        geometry=stage.AddComponent<MeshFilter>();
        geometry.sharedMesh=new CampusFloorMesh().Build(plan,State,chosen);
        stage.AddComponent<MeshRenderer>().sharedMaterial=material;
        crowd=new GameObject("Группа 01");crowd.transform.SetParent(stage.transform,false);
        var classroom=System.Array.Find(plan.rooms,r=>r.id==State.assigned && r.kind=="class");
        var office=classroom==null?null:State.Get(classroom.Key);
        bool awaitFirstClass=string.IsNullOrEmpty(State.assigned) && plan.building==1 && plan.level==3;
        if(office==null && !awaitFirstClass)return;
        int available=AcademicState.GroupSize-State.attended;
        int seated=office==null?0:Mathf.Min(available,office.Seats);
        for(int i=0;i<available;i++)
        {
            if(i<seated)
            {
                var chair=CampusFloorMesh.Seat(classroom,i);
                AddPerson(i,classroom.Local(chair.x,.34f,chair.z),5);
            }
            else
            {
                AddPerson(i,new Vector3(1.0f+(i-seated)*.74f,.065f,((i&1)==0?.12f:-.12f)),4);
            }
        }
        AddPerson(office==null?6:office.instructor+6,office==null?new Vector3(.35f,.065f,0):
            classroom.Local(-classroom.width*.34f,.17f,classroom.depth*.35f),4);
    }

    void AddPerson(int look,Vector3 position,int pose)
    {
        var actor=CampusSprites.Student(crowd.transform,look,position,pose==5?.89f:1.04f);
        actor.SetPose(pose,0);people.Add(actor);poses.Add(pose);
    }

    void Select(CampusRoom room)
    {
        if(room.kind=="lift"){ menu=Flyout.Floors;return; }
        chosen=room;menu=Flyout.None;Rebuild();
        world.Frame(room.Position+Vector3.up*.42f,Mathf.Max(4.0f,Mathf.Min(9.4f,(room.width*.5f+2.5f)/world.Cam.aspect)),0,51);
    }

    void OnDestroy()
    {
        DropStage();
        if(material){Destroy(material.mainTexture);Destroy(material);}
    }

    void Update()
    {
        if(lesson!=null && Time.unscaledTime>=reqHoldTill)
        {
            notice=State.Teach(lesson);lesson=null;
            noticeUntil=Time.unscaledTime+3.4f;
            if(IsInside)Rebuild();
        }
        if(!IsInside)return;
        for(int i=0;i<people.Count;i++)people[i].SetPose(poses[i],(int)(Time.time*2.7f+i*.71f)%4);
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

    bool AboveControls(Vector2 pos)
    {
        if(scale<=0)return true;
        float x=pos.x/scale,y=(Screen.height-pos.y)/scale;
        if(y<55 || y>Height-47)return true;
        return chosen!=null && x<panelWidth+12 && y>panelTop && y<Height-47;
    }

    void Skin()
    {
        if(text!=null)return;
        text=new GUIStyle(GUI.skin.label) {font=CampusWorld.Typeface,fontSize=12,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        bold=new GUIStyle(text) {fontStyle=FontStyle.Bold};
    }

    static void Fill(Rect area,Color color)
    {
        Color old=GUI.color;GUI.color=color;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=old;
    }
    void Plate(Rect r,Color body)
    {
        Fill(new Rect(r.x+2,r.y+2,r.width,r.height),ink);
        Fill(r,edge);
        Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),body);
    }

    void Label(Rect r,string value,int size,bool strong=false,bool center=false,Color? color=null)
    {
        var st=strong?bold:text;
        st.fontSize=size;st.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        st.normal.textColor=color??ink;
        GUI.Label(r,value,st);
    }

    bool Button(Rect r,string title,bool primary=false,bool enabled=true)
    {
        Plate(r,!enabled?new Color32(220,215,191,255):primary?active:paper);
        Label(r,title,12,primary,true,primary&&enabled?(Color?)paper:!enabled?muted:ink);
        return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void OnGUI()
    {
        if(!IsInside)return;
        Skin();scale=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/500f,.9f,1.65f);
        var matrix=GUI.matrix;var tint=GUI.color;GUI.color=Color.white;
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        try
        {
            DrawLabels();
            var card=new Rect(9,9,180,40);Plate(card,paper);
            Label(new Rect(17,10,160,20),"Корпус "+plan.building+"   /   Этаж "+plan.level,14,true);
            Label(new Rect(17,28,164,18),Role,11);
            var funds=new Rect(Width-101,9,91,25);Plate(funds,paper);
            Label(funds,Money(Balance)+" ₽",13,true,true);
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil)
            {
                var toast=new Rect((Width-224)*.5f,57,224,25);Plate(toast,active);Label(toast,notice,11,false,true,paper);
            }
            if(chosen!=null && menu==Flyout.None)DrawCard();
            if(menu!=Flyout.None)DrawMenu();
            if(Button(new Rect(9,Height-40,83,30),"К кампусу")){Exit();return;}
            if(Button(new Rect(Width-191,Height-40,98,30),"Помещения"))Toggle(Flyout.Rooms);
            if(Button(new Rect(Width-86,Height-40,76,30),"Лифт · "+plan.level))Toggle(Flyout.Floors);
        }
        finally {GUI.matrix=matrix;GUI.color=tint;}
    }

    void DrawLabels()
    {
        occupied.Clear();
        foreach(var r in plan.rooms)
        {
            if(!r.Accessible)continue;
            var p=world.Cam.WorldToScreenPoint(r.Position+Vector3.up*.27f);
            float w=r.kind=="class"?31:Mathf.Max(22,r.Label.Length*5.5f+9);
            Rect tag=new Rect(p.x/scale-w/2,(Screen.height-p.y)/scale-7,w,14);
            if(p.z<=0 || tag.y<54 || tag.yMax>Height-43 || tag.xMax<0 || tag.xMin>Width)continue;
            if(r!=chosen && occupied.Exists(rect=>rect.Overlaps(tag)))continue;
            occupied.Add(tag);
            Fill(tag,r==chosen?straw:paper);
            Fill(new Rect(tag.x,tag.yMax-1,w,1),edge);
            Label(tag,r.Label,10,true,true);
        }
    }

    void Toggle(Flyout flyout)
    {
        menu=menu==flyout?Flyout.None:flyout;scroll=Vector2.zero;
    }

    const float Row=29;
    void DrawCard()
    {
        var r=chosen;
        var rec=State.Get(r.Key);
        bool allowed=State.Available(plan);
        int cost=State.OpenPrice(plan,r);
        bool classroom=r.kind=="class" && rec!=null;
        float h=75;
        if(cost>=0)h+=Row;
        if(classroom)h+=Row*(2+(rec.capacity<2||rec.interior<2?1:0));
        panelWidth=Mathf.Min(266,Width-18);
        panelTop=Height-51-h;
        var panel=new Rect(9,panelTop,panelWidth,h);Plate(panel,paper);
        float x=17,y=panelTop+4,w=panelWidth-16;
        Label(new Rect(x,y,w-36,22),r.name,16,true);
        if(Button(new Rect(x+w-24,y+1,24,21),"×")){SetFloor(plan.building,plan.level);return;}
        y+=25;
        string status;
        if(!allowed)status="Управление после "+AcademicState.Threshold(plan.building,plan.level)+" пар";
        else if(rec==null)status=cost<0?"Сначала откройте аудиторию 1301":"Помещение закрыто";
        else if(classroom)status=rec.Seats+" мест   ·   интерьер "+(rec.interior+1)+"/3";
        else status="Открыто для студентов";
        Label(new Rect(x,y,w,18),status,12);
        y+=19;
        string secondary=classroom?(rec.instructor<0?"Свободная кафедра":AcademicState.Faculty[rec.instructor]+"   ·   Группа 01")
            : r.Key==AcademicState.FirstRoom && rec==null?"Группа 01 · 8 студентов · Е. Волкова":"Завершено пар   "+State.lessons;
        Label(new Rect(x,y,w,17),secondary,11,false,false,muted);
        y+=21;
        if(cost>=0 && Button(new Rect(x,y,w,25),"Открыть · "+Money(cost)+" ₽",true,State.money>=cost))
        {if(State.Open(plan,r))Rebuild();return;}
        if(!classroom)return;
        int teacherCount=State.Teachers;
        for(int i=0;i<teacherCount;i++)
        {
            float cell=(w+4)/teacherCount;
            bool assigned=rec.instructor==i;
            string action=assigned?"✓ ":State.rooms.Exists(item=>item.instructor==i)?"Перевести ":"Назначить ";
            if(Button(new Rect(x+i*cell,y,cell-4,25),action+AcademicState.Faculty[i],false,allowed&&!assigned&&lesson==null))
            {State.Assign(rec,i); Rebuild();}
        }
        y+=Row;
        if(rec.capacity<2 || rec.interior<2)
        {
            foreach(bool seats in new[]{true,false})
            {
                int price=AcademicState.UpgradePrice(rec,seats);
                string title=seats?"+2 места":"Интерьер +1";
                if(Button(new Rect(x+(seats?0:(w+4)/2),y,(w-4)/2,25),price<0?"Максимум":title+" · "+Money(price),false,allowed && price>=0 && State.money>=price && lesson==null))
                {if(State.Upgrade(rec,seats))Rebuild();}
            }
            y+=Row;
        }
        if(Button(new Rect(x,y,w,25),lesson==null?"Провести пару":"Идёт занятие…",true,allowed && rec.instructor>=0 && lesson==null))
        {
            lesson=rec;reqHoldTill=Time.unscaledTime+1.5f;
        }
    }

    void DrawMenu()
    {
        bool floors=menu==Flyout.Floors;
        int count=floors?(plan.building==1?8:4):System.Array.FindAll(plan.rooms,r=>r.Accessible).Length;
        float w=Mathf.Min(floors?228:286,Width-18);
        int cols=floors?1:2;
        float contentH=Mathf.Ceil(count/(float)cols)*31;
        float height=Mathf.Min(Height*.54f,contentH+30);
        var sheet=new Rect(Width-w-9,Height-height-51,w,height);Plate(sheet,paper);
        Label(new Rect(sheet.x+9,sheet.y+2,w-18,23),floors?"Лифт · корпус "+plan.building:"Помещения · этаж "+plan.level,12,true);
        var view=new Rect(sheet.x+4,sheet.y+26,w-8,height-29);
        float contentW=view.width-(contentH>view.height?18:0);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,contentW,contentH),false,false);
        FloorPlan dest=null;CampusRoom room=null;
        if(floors)
        {
            for(int i=0;i<count;i++)
            {
                int f=count-i;int threshold=AcademicState.Threshold(plan.building,f);
                string name=plan.building==1?AcademicState.FloorNames[f]:f==1?"Вестибюль":"Учебный блок";
                if(Button(new Rect(1,i*31,contentW-5,26),f+"   "+name+(State.lessons<threshold?" · "+threshold+" пар":""),f==plan.level))
                    dest=System.Array.Find(catalog.floors,p=>p.building==plan.building && p.level==f);
            }
        }
        else
        {
            int i=0;
            foreach(var r in plan.rooms)
            {
                if(!r.Accessible)continue;
                if(Button(new Rect(1+(i%2)*contentW*.5f,i/2*31,contentW*.5f-5,26),r.name,r==chosen))room=r;
                i++;
            }
        }
        GUI.EndScrollView();
        if(dest!=null)SetFloor(dest.building,dest.level);
        else if(room!=null)Select(room);
    }
}
