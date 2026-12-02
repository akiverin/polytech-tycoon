using System.Globalization;
using UnityEngine;

internal sealed class CampusServices : MonoBehaviour
{
    static CampusServices instance;
    CampusFloors floors;
    CampusWorld world;
    CampusCaretakers team;
    bool opened;
    int page,closed=-1;
    public static bool Blocked=>instance && (instance.opened || instance.closed==Time.frameCount);
    void Awake(){instance=this;world=GetComponent<CampusWorld>();floors=GetComponent<CampusFloors>();team=new CampusCaretakers(transform);}
    void OnDestroy(){team?.Dispose();if(instance==this)instance=null;}
    public static void Show(){if(instance){instance.opened=true;instance.page=0;CampusSound.Play("tap");}}
    void Close(){opened=false;closed=Time.frameCount;}
    void Update(){
        if(!floors)return;
        if(opened && Input.GetKeyDown(KeyCode.Escape))Close();
        if(!CampusOptions.Blocked)team.Tick(Time.deltaTime,floors.GameState,floors.ViewedFloor,world.Cam);
    }
    static string Cash(int value)=>value.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    void OnGUI(){
        if(!opened || CampusOptions.Blocked)return;
        float s=CampusOptions.InterfaceScale,w=Screen.width/s,h=Screen.height/s,pw=Mathf.Min(414,w-18),ph=333;
        var m=GUI.matrix;int depth=GUI.depth;GUI.depth=-72;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        CampusPalette.ModalBackground(w,h);
        var r=new Rect((w-pw)/2,Mathf.Max(4,(h-ph)/2),pw,ph);CampusUI.Fill(r,CampusPalette.Paper,12);GUI.BeginGroup(r);
        var state=floors.GameState;
        CampusPalette.Header(pw,"Служба кампуса","Уборка учебных этажей",CampusIcon.Broom,CampusPalette.Mint);
        if(CampusUI.Button(new Rect(pw-40,13,29,30),"×",CampusUI.Green,CampusUI.Cream,19))Close();
        CampusUI.Label(new Rect(15,77,pw-95,24),"Чистота кампуса",16,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(pw-90,76,73,24),state.Cleanliness+" / 100",15,CampusPalette.Teal,true,TextAnchor.MiddleRight);
        CampusUI.Fill(new Rect(15,107,pw-30,7),CampusPalette.Line,3);
        CampusUI.Fill(new Rect(15,107,(pw-30)*state.Cleanliness/100f,7),state.TeachingPenalty==0?CampusPalette.Teal:CampusPalette.Peach,3);
        CampusUI.Label(new Rect(15,119,pw-28,19),"Мусор на этажах · "+state.LitterCount+"     Снижение тарифа · "+state.TeachingPenalty+" %",12,CampusPalette.Quiet);
        int count=state.cleaners?.Count??0;int cards=Mathf.Min(3,count+1);page=Mathf.Clamp(page,0,cards-1);
        for(int i=0;i<cards;i++){
            float step=(pw-28)/cards;
            if(CampusUI.Button(new Rect(14+step*i,150,step-4,31),i<count?"Смена 0"+(i+1):"+ Нанять",page==i?CampusPalette.Teal:CampusUI.Soft,page==i?CampusPalette.Paper:CampusPalette.Navy,13))page=i;
        }
        bool hired=page<count;var c=hired?state.cleaners[page]:null;int grade=c?.grade??0;
        CampusUI.Label(new Rect(16,190,pw-(hired?124:30),25),AcademicState.CleanerNames[page],18,CampusPalette.Navy,true);
        if(hired && CampusUI.Button(new Rect(pw-105,184,90,34),"На карте",CampusPalette.Mint,CampusPalette.Navy,13)){
            var employee=team.Employee(page);
            if(employee){Close();floors.FindEmployee(employee);}
        }
        CampusUI.Label(new Rect(16,219,pw-26,21),hired?"Квалификация "+(grade+1)+"/3   ·   Убрано "+c.collected:"Вакансия   ·   Уборка коридоров",13,CampusPalette.Quiet);
        string pace=CampusCaretakers.SweepSeconds(grade).ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"));
        CampusUI.Label(new Rect(16,245,pw-30,21),Cash(AcademicState.CleanerSalary(grade))+" / день     ·     "+pace+" с на уборку",14,CampusPalette.Teal,true);
        int price=hired?AcademicState.CleanerTrainingPrice(grade):state.CleanerHirePrice;
        bool max=hired && grade==2,locked=state.Get(AcademicState.FirstRoom)==null,can=!max && !locked && state.money>=price;
        string label=locked?"Сначала откройте 1301":max?"Высшая квалификация":(hired?"Обучить":"Нанять")+"  ·  "+Cash(price);
        if(CampusUI.Button(new Rect(14,282,pw-28,38),label,can?CampusPalette.Navy:CampusUI.Soft,can?CampusPalette.Paper:CampusPalette.Quiet,15) && can){
            if(hired?state.TrainCleaner(page):state.HireCleaner())CampusSound.Play("upgrade");
        }
        GUI.EndGroup();GUI.matrix=m;GUI.depth=depth;
    }
}
