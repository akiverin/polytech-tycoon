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
    static readonly string[] study={"Хочу больше практики на следующей паре.","С идеей всё понятно, а формулу ещё разбираю.","После семинара хочется обсудить проект с группой.","Больше всего запоминаются примеры преподавателя."};
    static readonly string[] campus={"На перемене люблю дойти до пруда.","Люблю видеть из окон деревья у берега.","Моё любимое место в кампусе — библиотека.","Когда тепло, готовлюсь к парам на скамейке."};
    void Awake(){instance=this;}

    public static bool TryPick(Camera cam,Vector2 point)=>TryPick(cam,point,null);
    internal static bool TryPick(Camera cam,Vector2 point,CampusRoom room)
    {
        if(!instance || !cam || Opened || CampusOptions.Blocked || CampusMarina.Opened)return false;
        CampusActor best=null;float score=float.MaxValue;
        bool outside=(cam.cullingMask & (1<<8))!=0;
        var ray=cam.ScreenPointToRay(point);
        bool hasBuilding=Physics.Raycast(ray,out var wall,cam.farClipPlane,1<<8);
        foreach(var actor in FindObjectsByType<CampusActor>())
        {
            if(!actor.Selectable || ((1<<actor.gameObject.layer)&cam.cullingMask)==0)continue;
            if(room!=null){var local=Quaternion.Inverse(room.Rotation)*(actor.transform.position-room.Position);if(Mathf.Abs(local.x)>room.width*.5f || Mathf.Abs(local.z)>room.depth*.5f)continue;}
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
    void Close(){ClearHighlight();selected=null;observing=false;closedFrame=Time.frameCount;}
    void OnDestroy(){ClearHighlight();if(focusMaterial)Destroy(focusMaterial);if(instance==this)instance=null;}
    void Update(){if(!Input.GetKeyDown(KeyCode.Escape))return;if(selected)Close();else mapReport=null;}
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
    static readonly Texture2D[] faces=new Texture2D[4];
    static Texture2D Face(Mood mood)
    {
        if(faces[(int)mood])return faces[(int)mood];
        var tex=new Texture2D(14,14,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[196];
        Color32 ink=new(59,49,71,255),shade=new(201,129,76,255),light=new(255,235,170,255);
        Color32 skin=mood==Mood.Upset?new Color32(246,153,119,255):mood==Mood.Tired?new Color32(235,178,132,255):new Color32(255,208,108,255);
        int[] edge={4,2,1,1,0,0,0,0,0,0,1,1,2,4};
        void Dot(int x,int y,Color32 color)=>pixels[(13-y)*14+x]=color;
        for(int y=0;y<14;y++)for(int x=edge[y];x<14-edge[y];x++){
            bool rim=y==0||y==13||x==edge[y]||x==13-edge[y]||x<edge[Mathf.Max(0,y-1)]||x>=14-edge[Mathf.Max(0,y-1)]||x<edge[Mathf.Min(13,y+1)]||x>=14-edge[Mathf.Min(13,y+1)];
            Dot(x,y,rim?ink:y>=10?shade:skin);
        }
        Dot(4,2,light);Dot(5,2,light);Dot(3,3,light);
        for(int eye=0;eye<2;eye++){
            int x=4+eye*5;Dot(x,6,ink);
            if(mood!=Mood.Tired)Dot(x,5,ink);else Dot(x+1,6,ink);
        }
        if(mood==Mood.Happy){Dot(4,8,ink);Dot(9,8,ink);for(int x=5;x<=8;x++)Dot(x,9,ink);}
        else if(mood==Mood.Upset){Dot(4,10,ink);Dot(9,10,ink);for(int x=5;x<=8;x++)Dot(x,9,ink);}
        else for(int x=5;x<=8;x++)Dot(x,9,ink);
        tex.SetPixels32(pixels);tex.Apply(false,true);faces[(int)mood]=tex;return tex;
    }

    static Mood Sentiment(AcademicState state,int building,int floor,int seed,string activity,CampusActor person,out string opinion)
    {
        string lower=activity.ToLowerInvariant();
        bool waiting=lower.Contains("очеред") || lower.Contains("жд") || lower.Contains("двер");
        bool lunch=lower.Contains("обедает") || lower.Contains("за столом") || lower.Contains("обедаю");
        int score=waiting?-2:lunch?2:seed%3-1;
        opinion=campus[seed%campus.Length];
        if(lunch)opinion="После обеда легче сосредоточиться.";
        bool campusSafety=building>0 && person.Job==CampusJob.Student;
        bool nervous=campusSafety && state.SecurityScore<35 && seed%4==0;
        bool reassured=campusSafety && state.SecurityScore>=64;
        if(nervous)score-=2;
        if(reassured)score+=2;
        int rubbish=state.ZoneAt(building,floor)?.Count??0;
        if(building>0 && seed%3!=1 && rubbish>0){
            score-=rubbish>2?4:2;
            opinion="В коридоре мусор. Здесь нужна уборка.";
        }else if(building>0 && seed%3!=0 && state.Get(building+"-"+floor+"-wc")==null){
            score-=3;opinion="На этом этаже нужен открытый туалет.";
        }else if(building==0 && CampusClock.Raining && seed%2==1){
            score-=2;opinion="Дождь. Скорее бы добраться до корпуса.";
        }else if(waiting)opinion="Хотелось бы меньше ждать у двери.";
        else if(nervous)opinion="На входе хочется видеть дежурного.";
        else if(reassured && seed%3==0)opinion="На входе спокойно. Можно не волноваться.";
        else if(campusSafety && building==1 && floor==1 && state.Get(AcademicState.CloakroomId)!=null)
            opinion="Хорошо, что можно оставить куртку внизу.";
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
            case CampusJob.Guard:
                title="ОХРАНА КАМПУСА";name=AcademicState.GuardNames[person.EmployeeId];
                experience="Дежурный корпуса 1";break;
            case CampusJob.Cook:
                title="СТОЛОВАЯ";name="Повар смены";experience="Готовит для студентов и преподавателей";break;
            default:
                title="СТУДЕНЧЕСКИЙ БИЛЕТ";
                name=names[look%names.Length]+" "+surnames[(number+look*3)%surnames.Length]+(look%2==0?"а":"");
                experience=study[(look+number)%study.Length];break;
        }
        bool student=person.Job==CampusJob.Student;
        bool employee=person.Job==CampusJob.Faculty || person.Job==CampusJob.Cleaner || person.Job==CampusJob.Guard;
        bool outside=person.gameObject.layer==8;
        var plan=outside?null:floors.ViewedFloor;
        int building=outside?0:employee?person.Building:plan?.building??0;
        int floor=outside?0:employee?person.Floor:plan?.level??0;
        string activity=string.IsNullOrEmpty(person.Activity)?"В кампусе":person.Activity;
        int seed=employee?person.EmployeeId+2+(person.Job==CampusJob.Cleaner?8:0):look+number;
        UpdateReports(person,plan,seed);
        var state=floors.GameState;
        var mood=Sentiment(state,building,floor,seed,activity,person,out var opinion);
        bool hasReports=student && reports.Count>0;
        float scale=CampusOptions.InterfaceScale;
        var safe=StudentSafeRect(scale);
        bool compact=safe.height<335;
        float width=Mathf.Min(414,safe.width-16);
        float wanted=observing?132:student?(hasReports?302:196):employee?195:161;
        float height=Mathf.Min(wanted,safe.height-14);
        var rect=Docked(safe,width,height,9);
        var matrix=GUI.matrix;var depth=GUI.depth;
        GUI.depth=-75;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        CampusPalette.Tile(rect,CampusUI.Cream);GUI.BeginGroup(rect);
        float header=compact?53:64;
        float left=compact?59:67,portrait=compact?42:47;
        CampusUI.Fill(new Rect(3,3,width-6,header),CampusPalette.Navy,5);
        CampusPalette.Tile(new Rect(10,7,portrait,header-12),CampusPalette.Mint);
        DrawPortrait(new Rect(10,7,portrait,header-14),person.Job==CampusJob.Guard?CampusServices.GuardPortrait(person.EmployeeId):person.Portrait);
        GUI.DrawTexture(new Rect(portrait-4,header-21,20,20),Face(mood),ScaleMode.ScaleToFit);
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
            bool tabs=height>=225;
            if(tabs){DrawReportTabs(width,next);next+=37;}
            if(!profilePage || !tabs)DrawStudentReport(width,next,height-8,compact);
            else DrawStudentProfile(width,next,height-8,experience,opinion,person,state);
        }else if(student)DrawStudentProfile(width,next,height-7,experience,opinion,person,state);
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

    void DrawStudentProfile(float width,float y,float bottom,string experience,string opinion,CampusActor person,AcademicState state)
    {
        bool compact=bottom-y<80;
        CampusUI.Label(new Rect(13,y,width-26,17),"О ЗАНЯТИЯХ",10,CampusUI.Green,true);
        Wrap(new Rect(13,y+18,width-26,33),experience,13,CampusUI.Ink);
        var award=person.IsEnrolled?state.StudentScholarshipAmount(person.Profile):0;
        if(bottom-y<58)return;
        if(award>0)CampusUI.Label(new Rect(13,bottom-27,width-26,23),"Стипендия · "+award.ToString("N0")+" ₽",13,CampusUI.Green,true);
        else Wrap(new Rect(13,y+(compact?46:50),width-26,bottom-y-45),opinion,12,CampusUI.Ink);
    }
}
