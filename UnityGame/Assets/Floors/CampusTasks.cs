using System;
using UnityEngine;

internal sealed partial class AcademicState
{
    internal static readonly string[] TaskNames={"Первая аудитория","Первый звонок","Места для группы","Обед на перемене","Вторая аудитория","Два потока","Чистый этаж","Учебная мастерская"};
    internal static readonly string[] TaskHints={"В первом корпусе откройте 1301 на третьем этаже.","Пусть группа закончит первую пару в 1301.","В карточке 1301 увеличьте вместимость до шести мест.","Откройте столовую и продайте четыре обеда.","На третьем этаже откройте аудиторию 1302.","Наймите второго преподавателя. Группы распределятся по 1301 и 1302 автоматически. Дождитесь конца пары.","Наймите уборщицу через кассу и дождитесь уборки трёх предметов.","Откройте одну из профильных мастерских корпуса II."};
    internal static readonly int[] TaskRewards={40000,50000,65000,95000,65000,115000,55000,140000};
    internal static readonly int[] TaskGoals={1,1,6,4,1,1,3,1};
    public int claimedTasks;
    internal int TaskCount(int i){
        switch(i){
            case 0:return Get(FirstRoom)!=null?1:0;
            case 1:return lessons;
            case 2:return Get(FirstRoom)?.Seats??0;
            case 3:return Get("1-3-service")?.served??0;
            case 4:return Get(SecondRoom)!=null?1:0;
            case 5:return timetableLastIncome>0?1:0;
            case 6:int total=0;if(cleaners!=null)foreach(var c in cleaners)total+=c.collected;return total;
            case 7:return rooms.Exists(r=>CampusStudios.For(r.id)!=null)?1:0;
            default:return 0;
        }
    }
    internal bool ClaimTask(int i){
        if(i!=claimedTasks || i<0 || i>=TaskGoals.Length || TaskCount(i)<TaskGoals[i])return false;
        claimedTasks++;Receive(CashLine.Grant,TaskRewards[i]);Save();return true;
    }
}

internal sealed class CampusTasks : MonoBehaviour
{
    static CampusTasks instance;
    CampusFloors floors;
    int closedFrame=-1;bool open;
    Vector2 scroll;
    static float Width=>Mathf.Clamp(Screen.width/CampusOptions.InterfaceScale-206,99,148);
    public static bool Blocked=>instance && (instance.open || instance.closedFrame==Time.frameCount);
    static Rect TaskButton
    {
        get
        {
            float ratio=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/CampusOptions.PixelRatio/500f,.9f,1.35f);
            return new Rect(10,instance && instance.floors && instance.floors.IsInside?Mathf.Max(60,54*ratio):60,Width,25);
        }
    }
    public static bool Over(Vector2 mouse){
        float s=CampusOptions.InterfaceScale;
        return TaskButton.Contains(new Vector2(mouse.x/s,(Screen.height-mouse.y)/s));
    }
    void Awake(){instance=this;floors=GetComponent<CampusFloors>();}
    void OnDestroy(){if(instance==this)instance=null;}
    void Close(){open=false;closedFrame=Time.frameCount;}
    void Update(){if(open && Input.GetKeyDown(KeyCode.Escape))Close();}
    void OnGUI(){
        if(!floors || CampusOptions.Blocked || CampusMarina.Opened || CampusProjects.Blocked || CampusServices.Blocked || CampusStudentCards.Opened || floors.RankingVisible)return;
        var state=floors.GameState;int current=state.claimedTasks;
        float s=CampusOptions.InterfaceScale,w=Screen.width/s,h=Screen.height/s;
        var previous=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));GUI.depth=-69;
        bool ready=current<AcademicState.TaskGoals.Length && state.TaskCount(current)>=AcademicState.TaskGoals[current];
        if(!open){
            if(CampusUI.Button(TaskButton,ready?"Задачи  +"+(AcademicState.TaskRewards[current]/1000)+" тыс.":"Задачи  "+current+"/8",ready?CampusPalette.Sun:CampusPalette.Navy,ready?CampusPalette.Navy:CampusPalette.Paper,12)){
                open=true;scroll=new Vector2(0,Math.Max(0,current-1)*74);
            }
        }else{
            float pw=Mathf.Min(433,w-16),ph=Mathf.Min(430,h-16);
            CampusPalette.ModalBackground(w,h);
            var modal=new Rect((w-pw)/2,(h-ph)/2,pw,ph);
            CampusUI.Fill(modal,CampusPalette.Paper,10);GUI.BeginGroup(modal);
            CampusPalette.Header(pw,"Задачи ректората","Получено наград    "+current+" / 8",CampusIcon.Guide,CampusPalette.Sun);
            if(CampusUI.Button(new Rect(pw-40,14,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();
            float rw=pw-36;
            scroll=GUI.BeginScrollView(new Rect(8,73,pw-16,ph-128),scroll,new Rect(0,0,rw,8*74),false,true);
            for(int i=0;i<8;i++){
                float y=i*74;Color color=i==current?CampusPalette.Navy:CampusUI.Soft;
                var fg=i==current?CampusPalette.Paper:CampusPalette.Navy;
                CampusUI.Fill(new Rect(0,y,rw,69),color,6);
                CampusUI.Label(new Rect(9,y+3,rw-104,22),AcademicState.TaskNames[i],14,fg,true);
                string badge=i<current?"Получено":Math.Min(state.TaskCount(i),AcademicState.TaskGoals[i])+"/"+AcademicState.TaskGoals[i];
                CampusUI.Label(new Rect(rw-88,y+3,80,22),badge,12,fg,true,TextAnchor.MiddleRight);
                GUI.Label(new Rect(9,y+26,rw-18,40),AcademicState.TaskHints[i],new GUIStyle(GUI.skin.label){font=CampusWorld.Typeface,fontSize=12,wordWrap=true,normal={textColor=fg}});
            }
            GUI.EndScrollView();
            string action=current>=8?"Все задачи выполнены":(ready?"Получить ":"Награда за задачу · ")+AcademicState.TaskRewards[current].ToString("N0")+" ₽";
            if(CampusUI.Button(new Rect(13,ph-47,pw-26,36),action,ready?CampusPalette.Sun:CampusUI.Soft,CampusPalette.Navy,14) && ready && state.ClaimTask(current)){CampusSound.Play("upgrade");scroll.y=Math.Max(0,current)*74;}
            GUI.EndGroup();
        }
        GUI.matrix=previous;GUI.depth=depth;
    }
}
