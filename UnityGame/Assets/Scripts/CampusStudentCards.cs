using UnityEngine;

public sealed partial class CampusStudentCards : MonoBehaviour
{
    static CampusStudentCards instance;
    CampusActor selected;
    bool observing;
    Material focusMaterial, previousMaterial;
    SpriteRenderer focusedRenderer;
    internal static CampusActor Observed=>instance && instance.observing?instance.selected:null;
    CampusFloors floors;
    int closedFrame=-1;
    public static bool Opened => instance && (instance.selected || instance.closedFrame==Time.frameCount);
    static readonly string[] names={"Анна","Михаил","Алина","Артём","Вера","Максим","Кира","Антон","Нина","Илья","Ася","Денис","Ира","Фёдор","Лиза","Марк",
        "Вика","Матвей","Юля","Глеб","Соня","Лев","Дарья","Тимур"};
    static readonly string[] surnames={"Орлов","Мельников","Белов","Фомин","Романов","Лавров","Серов","Корнеев","Попов","Лунин","Тихонов","Игнатов","Соколов","Никитин","Котов","Макаров"};
    static readonly string[] campus={"На перемене люблю дойти до пруда.","Люблю видеть из окон деревья у берега.","Моё любимое место в кампусе — библиотека.","Когда тепло, готовлюсь к парам на скамейке."};
    void Awake(){instance=this;}

    public static bool TryPick(Camera cam,Vector2 point)=>TryPick(cam,point,null);
    internal static bool TryPick(Camera cam,Vector2 point,CampusRoom room)
    {
        if(!instance || !cam || Opened || CampusOptions.Blocked || CampusMarina.Opened)return false;
        CampusActor best=null;float score=float.MaxValue;
        if(room!=null && !instance.floors)instance.floors=instance.GetComponent<CampusFloors>();
        var ray=cam.ScreenPointToRay(point);
        bool hasBuilding=Physics.Raycast(ray,out var wall,cam.farClipPlane,1<<8);
        foreach(var actor in FindObjectsByType<CampusActor>())
        {
            if(!actor.Selectable || ((1<<actor.gameObject.layer)&cam.cullingMask)==0)continue;
            bool outside=actor.gameObject.layer==8;
            if(room!=null && (outside || !CampusFloorMesh.Contains(room,instance.floors.FloorSpace.PlanPoint(actor.transform.position))))continue;
            var foot=cam.WorldToScreenPoint(actor.transform.position);
            float full=actor.transform.localScale.x*Screen.height/(2*cam.orthographicSize);
            float h=full*.91f;
            float dx=Mathf.Abs(point.x-foot.x),dy=point.y-foot.y;
            float pad=Mathf.Min(8*CampusOptions.PixelRatio,full*.25f);
            if(foot.z<=0 || dx>full*.24f+pad || dy< -pad || dy>h+pad)continue;
            if(outside && hasBuilding && Vector3.Dot(actor.transform.position-ray.origin,ray.direction)>wall.distance+.4f)continue;
            float candidate=(dx*dx+(dy-h*.5f)*(dy-h*.5f)*.38f)/(full*full)+foot.z*.0002f;
            if(candidate<score){score=candidate;best=actor;}
        }
        if(!best)return false;
        instance.ResetReportCard();instance.selected=best;CampusSound.Play("tap");return true;
    }
    internal static void Observe(CampusActor person)
    {
        if(!instance || !person)return;
        instance.ClearHighlight();instance.ResetReportCard();
        instance.selected=person;instance.observing=true;
        if(!instance.focusMaterial)instance.focusMaterial=new Material(Resources.Load<Shader>("Shaders/ObservedPerson"));
        instance.focusedRenderer=person.GetComponent<SpriteRenderer>();
        instance.previousMaterial=instance.focusedRenderer.sharedMaterial;
        instance.focusedRenderer.sharedMaterial=instance.focusMaterial;
    }
    void ClearHighlight(){
        if(focusedRenderer)focusedRenderer.sharedMaterial=previousMaterial;
        focusedRenderer=null;previousMaterial=null;
    }
    void Close(){ClearHighlight();selected=null;observing=false;outsidePress=false;cardBounds=default;closedFrame=Time.frameCount;}
    void OnDestroy(){ClearHighlight();if(focusMaterial)Destroy(focusMaterial);if(instance==this)instance=null;}
    Rect cardBounds;
    bool outsidePress;
    Vector2 pressPoint;
    void Update()
    {
        if(!CampusSession.BlocksGame && Input.GetKeyDown(KeyCode.Escape)){if(selected)Close();else mapReport=null;return;}
        if(!selected || Input.touchCount>1 || CampusOptions.Blocked){outsidePress=false;return;}
        var p=(Vector2)Input.mousePosition;
        if(Input.GetMouseButtonDown(0)){
            pressPoint=p;outsidePress=cardBounds.width>0 && !ContainsScreenPoint(p);
        }
        if((p-pressPoint).sqrMagnitude>100*CampusOptions.InterfaceScale*CampusOptions.InterfaceScale)outsidePress=false;
        if(Input.GetMouseButtonUp(0)){
            if(outsidePress && !ContainsScreenPoint(p))Close();
            outsidePress=false;
        }
    }

    bool ContainsScreenPoint(Vector2 p)=>cardBounds.Contains(new Vector2(p.x,Screen.height-p.y)/CampusOptions.InterfaceScale);
    void LateUpdate(){
        if(!Observed)return;
        if(!floors)floors=GetComponent<CampusFloors>();
        if(floors)floors.FollowEmployee(selected);
    }

    internal static void DrawPortrait(Rect area,Sprite sprite)
    {
        if(!sprite)return;
        var source=sprite.rect;var tex=sprite.texture;
        float width=area.height*source.width/source.height;
        var frame=new Rect(area.center.x-width*.5f,area.y,width,area.height);
        GUI.DrawTextureWithTexCoords(frame,tex,new Rect(source.x/tex.width,source.y/tex.height,source.width/tex.width,source.height/tex.height));
    }

    enum Mood { Upset, Tired, Calm, Happy }
    static readonly string[] moodNames={"Огорчение","Усталость","Спокойствие","Радость"};
    static readonly CampusIcon[] moodIcons={CampusIcon.Upset,CampusIcon.Tired,CampusIcon.Calm,CampusIcon.Happy};

    Mood Sentiment(AcademicState state,int building,int floor,int seed,string activity,CampusActor person,out string opinion)
    {
        bool lunch=activity.Contains("Обедает") || activity.Contains("столом");
        int score=lunch?2:seed%3-1;
        opinion=lunch?"После обеда легче сосредоточиться.":campus[seed%campus.Length];
        foreach(var report in reports){
            if(report.Concern==StudentConcern.Scholarship)continue;
            score-=report.Concern==StudentConcern.Cleanliness || report.Concern==StudentConcern.Entrance?2:3;
        }
        if(building==0 && CampusClock.Raining && seed%2==1){
            score-=2;opinion="Дождь. Скорее бы добраться до корпуса.";
        }else if(person.IsEnrolled && building==1 && floor==1 && state.Get(AcademicState.CloakroomId)!=null){
            score++;opinion="Хорошо, что можно оставить куртку внизу.";
        }
        if(person.IsEnrolled)score+=state.StudentScholarshipMood(person.Profile);
        return score<=-3?Mood.Upset:score<0?Mood.Tired:score>=1?Mood.Happy:Mood.Calm;
    }
    void OnGUI()
    {
        if(CampusOptions.Blocked)return;
        if(!floors)floors=GetComponent<CampusFloors>();
        if(!floors)return;
        if(!selected){DrawReportMap();return;}
        var person=selected;
        int look=person.Look,number=person.Profile>=0?person.Profile:person.transform.GetSiblingIndex();
        string title,name,experience;
        switch(person.Job){
            case CampusJob.Faculty:
                title="ПРЕПОДАВАТЕЛЬ";name=AcademicState.Faculty[person.EmployeeId];
                experience=AcademicState.Disciplines[person.EmployeeId];break;
            case CampusJob.Cleaner:
                title="СЛУЖБА КАМПУСА";name=AcademicState.CleanerNames[person.EmployeeId];
                experience="Уборка учебных этажей";break;
            case CampusJob.Medic:
                title="МЕДПУНКТ";name=AcademicState.MedicName;experience="Дежурный фельдшер кампуса";break;
            case CampusJob.Guard:
                title="ОХРАНА КАМПУСА";name=AcademicState.GuardNames[person.EmployeeId];
                experience="Дежурный корпуса 1";break;
            case CampusJob.Cook:
                title="СТОЛОВАЯ";name="Повар смены";experience="Готовит для студентов и преподавателей";break;
            default:
                title="СТУДЕНЧЕСКИЙ БИЛЕТ";
                name=names[look%names.Length]+" "+surnames[(number+look*3)%surnames.Length]+(look%2==0?"а":"");
                experience="";break;
        }
        bool student=person.Job==CampusJob.Student;
        bool employee=person.Job==CampusJob.Faculty || person.Job==CampusJob.Cleaner || person.Job==CampusJob.Guard || person.Job==CampusJob.Medic;
        bool outside=person.gameObject.layer==8;
        var plan=outside?null:floors.ViewedFloor;
        int building=outside?0:employee?person.Building:plan?.building??0;
        int floor=outside?0:employee?person.Floor:plan?.level??0;
        string activity=string.IsNullOrEmpty(person.Activity)?"В кампусе":person.Activity;
        int seed=employee?person.EmployeeId+2+(person.Job==CampusJob.Cleaner?8:0):look+number;
        UpdateReports(person,plan,seed);
        var state=floors.GameState;
        var mood=Sentiment(state,building,floor,seed,activity,person,out var opinion);
        if(person.Job==CampusJob.Medic)opinion="Если устали после пар, заходите. Здесь можно отдохнуть и поговорить.";
        bool hasReports=student && reports.Count>0;
        float scale=CampusOptions.InterfaceScale;
        var safe=StudentSafeRect(scale);
        bool compact=safe.height<335;
        float width=Mathf.Min(414,safe.width-16);
        float wanted=observing?(compact?100:111)+SentenceStyle(13).CalcHeight(new GUIContent(opinion),width-26):student?(hasReports?(compact?260:ReportCardHeight(width)):260):employee?195:161;
        float height=Mathf.Min(wanted,safe.height-14);
        var rect=Docked(safe,width,height,9);cardBounds=rect;
        var matrix=GUI.matrix;var depth=GUI.depth;
        GUI.depth=-75;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        CampusPalette.Tile(rect,CampusUI.Cream);GUI.BeginGroup(rect);
        float header=compact?53:64;
        float left=compact?59:67,portrait=compact?42:47;
        CampusPalette.Tile(new Rect(2,2,width-4,header),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(10,7,portrait,header-12),CampusPalette.Mint);
        DrawPortrait(new Rect(10,7,portrait,header-14),person.Job==CampusJob.Guard?CampusServices.GuardPortrait(person.EmployeeId):person.Portrait);
        CampusPalette.Icon(new Rect(portrait-4,header-22,21,21),moodIcons[(int)mood]);
        CampusUI.Label(new Rect(left,5,width-left-52,14),observing?"НАБЛЮДЕНИЕ":title,10,CampusPalette.Mint,true);
        CampusUI.Label(new Rect(left,compact?17:21,width-left-44,compact?20:25),name,compact || width<270?16:21,CampusUI.Cream,true);
        string place=building==0?"На улице":"Корпус "+building+" · этаж "+floor;
        CampusUI.Label(new Rect(left,header-17,width-left-44,16),place+"  ·  "+moodNames[(int)mood],width<270?10:12,CampusUI.Cream);
        if(CampusUI.Button(new Rect(width-44,11,34,32),"×",CampusPalette.Teal,CampusPalette.Paper,19))Close();
        bool showActivity=!compact;
        float next=showActivity?103:header+7;
        if(showActivity){
            CampusUI.Fill(new Rect(10,74,width-20,24),CampusUI.Soft,5);
            CampusUI.Label(new Rect(17,74,width-31,23),activity,12,CampusUI.Ink,true);
        }
        if(hasReports){
            bool tabs=height>=151;
            if(tabs){DrawReportTabs(width,next);next+=37;}
            if(!profilePage || !tabs)DrawStudentReport(width,next,height-8,compact);
            else DrawStudentProfile(width,next,height-8,person,state,number);
        }else if(student)DrawStudentProfile(width,next,height-7,person,state,number);
        else{
            Wrap(new Rect(13,next,width-26,33),opinion,13,CampusUI.Ink);
            if(!observing){
                if(height>=179)CampusUI.Label(new Rect(13,next+29,width-26,23),experience,12,CampusUI.Green,true);
                if(employee && CampusUI.Button(new Rect(10,height-39,width-20,32),"Наблюдать на карте",CampusPalette.Mint,CampusPalette.Navy,13))
                    floors.FindEmployee(person);
            }
        }
        GUI.EndGroup();GUI.matrix=matrix;GUI.depth=depth;
    }

    static readonly string[] Traits={"Наблюдатель","Изобретатель","Душа компании","Непоседа"};
    static readonly string[] TraitVoices={
        "У пруда замечаю столько деталей, что опаздываю на собственные зарисовки.",
        "В пенале у меня отвёртка. У ручки тоже однажды пришлось менять пружину.",
        "Если кто-то обедает в одиночку, у нашего стола всегда найдётся стул.",
        "Пока все ждут лифт, я успеваю посчитать ступени до аудитории."
    };
    static readonly string[] Goals={"Испытать прототип","Выйти под парусом","Собрать портфолио","Получить стипендию"};
    static readonly string[] GoalVoices={
        "Хочу услышать, как наш электрокар впервые пройдёт поворот на полигоне.",
        "Уже умею вязать беседочный узел. Осталось попасть в команду яхты.",
        "В папке пока одни наброски. Хочу напечатать первый авторский тираж.",
        "Откладываю на планшет для учёбы. Первая выплата очень бы помогла."
    };
    static Texture2D profileIcons;
    Vector2 profileScroll;

    void DrawStudentProfile(float width,float y,float bottom,CampusActor person,AcademicState state,int identity)
    {
        // Base everything on the student's persistent profile, including during indoor/outdoor handoffs.
        uint hash=unchecked((uint)(identity+1)*2654435761u);
        int trait=(int)(hash>>30),goal=(int)((hash>>18)&3);
        int award=person.IsEnrolled?state.StudentScholarshipAmount(person.Profile):0;
        string ambition=goal==3 && award>0?"Стипендия пришла! Уже выбираю планшет для конспектов.":GoalVoices[goal];
        float viewHeight=Mathf.Max(1,bottom-y);
        float inner=width-24;
        float Content(float w)=>ProfileRowHeight(w,TraitVoices[trait])+ProfileRowHeight(w,ambition)+(award>0?27:0);
        bool scroll=Content(inner)>viewHeight;
        if(scroll)inner-=17;
        profileScroll=GUI.BeginScrollView(new Rect(10,y,width-20,viewHeight),profileScroll,new Rect(0,0,inner,Content(inner)),false,false);
        float line=ProfileRow(inner,0,trait,"Характер",Traits[trait],TraitVoices[trait]);
        line+=ProfileRow(inner,line,4+goal,"Цель",Goals[goal],ambition);
        if(award>0)CampusUI.Label(new Rect(4,line,inner-8,25),"Стипендия · "+award.ToString("N0")+" ₽",13,CampusUI.Green,true);
        GUI.EndScrollView();
    }

    float ProfileRowHeight(float width,string voice)=>30+SentenceStyle(13).CalcHeight(new GUIContent(voice),Mathf.Max(15,width-54));

    float ProfileRow(float w,float y,int cell,string label,string title,string voice)
    {
        float h=ProfileRowHeight(w,voice);
        if(!profileIcons)profileIcons=Resources.Load<Texture2D>("CampusArt/student-profile-icons");
        if(profileIcons)GUI.DrawTextureWithTexCoords(new Rect(4,y+4,35,35),profileIcons,
            new Rect((cell%4)*.25f,cell<4?.5f:0,.25f,.5f));
        CampusUI.Label(new Rect(47,y+1,w-49,22),label+" · "+title,13,CampusPalette.Teal,true);
        Wrap(new Rect(47,y+23,w-54,h-22),voice,13,CampusUI.Ink);
        return h;
    }
}
