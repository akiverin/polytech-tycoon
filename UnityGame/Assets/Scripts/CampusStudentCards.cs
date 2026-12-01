using UnityEngine;

public sealed class CampusStudentCards : MonoBehaviour
{
    static CampusStudentCards instance;
    CampusActor selected;
    CampusFloors floors;
    int closedFrame=-1;
    public static bool Opened => instance && (instance.selected || instance.closedFrame==Time.frameCount);
    static readonly string[] names={"Анна","Михаил","Алина","Артём","Вера","Максим","Кира","Антон","Нина","Илья","Ася","Денис","Ира","Фёдор","Лиза","Марк"};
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
            if(!actor.IsStudent || ((1<<actor.gameObject.layer)&cam.cullingMask)==0)continue;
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
        instance.selected=best;CampusSound.Play("tap");return true;
    }
    void Close(){selected=null;closedFrame=Time.frameCount;}
    void Update(){if(selected && Input.GetKeyDown(KeyCode.Escape))Close();}
    void OnGUI()
    {
        if(!selected || CampusOptions.Blocked)return;
        if(!floors)floors=GetComponent<CampusFloors>();
        var s=CampusOptions.InterfaceScale;float w=Screen.width/s,h=Screen.height/s;
        var matrix=GUI.matrix;var depth=GUI.depth;
        GUI.depth=-75;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        CampusUI.Fill(new Rect(0,0,w,h),new Color(.045f,.12f,.14f,.39f),0);
        float width=Mathf.Min(380,w-22),height=224;
        var r=new Rect((w-width)/2,h-height-17,width,height);
        CampusUI.Fill(r,CampusUI.Cream,13);GUI.BeginGroup(r);
        int look=selected.Look;int n=selected.transform.GetSiblingIndex();
        string name=names[look%names.Length]+" "+surnames[(n+look*3)%surnames.Length]+(look%2==0?"а":"");
        var spr=CampusSprites.Frame(look,4,0);var tex=spr.texture;var source=spr.rect;
        CampusUI.Fill(new Rect(13,13,51,60),CampusUI.Green,8);
        GUI.DrawTextureWithTexCoords(new Rect(15,13,47,59),tex,new Rect(source.x/tex.width,source.y/tex.height,source.width/tex.width,source.height/tex.height));
        CampusUI.Label(new Rect(77,13,width-131,16),"СТУДЕНЧЕСКИЙ БИЛЕТ",10,CampusUI.Green,true);
        CampusUI.Label(new Rect(76,29,width-120,28),name,19,CampusUI.Ink,true);
        string activity=string.IsNullOrEmpty(selected.Activity)?"В кампусе":selected.Activity;
        CampusUI.Label(new Rect(77,56,width-93,20),activity,12,CampusUI.Green);
        if(CampusUI.Button(new Rect(width-44,10,33,30),"×",CampusUI.Soft,CampusUI.Ink,19))Close();
        if(selected){
            string lowered=activity.ToLowerInvariant();
            bool waiting=lowered.Contains("очеред") || lowered.Contains("жд") || lowered.Contains("двер") || lowered.Contains("ожида");
            bool lunch=lowered.Contains("обед") || lowered.Contains("поднос") || lowered.Contains("столов");
            var state=floors.GameState;
            var room=state.timetableEnabled && activity.StartsWith("Группа 0")
                ?state.TimetableClass(activity.StartsWith("Группа 02")?1:0):state.Get(state.assigned);
            string mood=waiting?"Нетерпение":lunch?"Довольное":(room!=null && room.interior>0)?"Воодушевление":"Спокойное";
            CampusUI.Fill(new Rect(13,86,width-26,28),CampusUI.Soft,5);
            CampusUI.Label(new Rect(22,87,width-47,25),"Настроение  ·  "+mood,13,CampusUI.Ink,true);
            string lesson=waiting && lowered.Contains("раздач")?"Мы пришли на обед сразу после звонка.":waiting?"Жду своей очереди. Хорошо бы добавить мест.":room!=null && room.interior>0?"С новым оборудованием стало легче учиться.":study[(look+n)%study.Length];
            CampusUI.Label(new Rect(15,124,width-29,16),"О ЗАНЯТИЯХ",10,CampusUI.Green,true);
            CampusUI.Label(new Rect(15,140,width-30,22),lesson,13,CampusUI.Ink);
            CampusUI.Label(new Rect(15,171,width-29,16),"О КАМПУСЕ",10,CampusUI.Green,true);
            CampusUI.Label(new Rect(15,187,width-30,22),waiting && lowered.Contains("раздач")?"У раздачи тесновато. Пригодилась бы быстрая касса.":lunch?"После обеда в столовой легче слушать вторую пару.":campus[(n+look/2)%campus.Length],13,CampusUI.Ink);
        }
        GUI.EndGroup();GUI.matrix=matrix;GUI.depth=depth;
    }
}
