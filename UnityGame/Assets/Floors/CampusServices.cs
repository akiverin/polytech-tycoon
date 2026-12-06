using System.Globalization;
using UnityEngine;

internal sealed class CampusServices : MonoBehaviour
{
    static CampusServices instance;
    CampusFloors floors;
    CampusWorld world;
    CampusCaretakers team;
    CampusSecurityTeam guards;
    Vector2 scroll;
    CampusMedic medic;
    static Texture2D clinicKit;
    enum ServicePage { Cleaning, Security, Clinic }
    static readonly string[] ServiceNames={"Уборка","Охрана","Медпункт"};
    ServicePage servicePage;
    int securityView,guardPage;
    bool opened;
    int page,closed=-1;
    public static bool Blocked=>instance && (instance.opened || instance.closed==Time.frameCount);
    void Awake(){
        instance=this;
        world=GetComponent<CampusWorld>();
        floors=GetComponent<CampusFloors>();
        team=new CampusCaretakers(transform);
        guards=new CampusSecurityTeam(transform);
        medic=new CampusMedic(transform);
    }
    void OnDestroy(){team?.Dispose();guards?.Dispose();medic?.Dispose();if(instance==this)instance=null;}
    public static void Show()=>Open(ServicePage.Cleaning);
    public static void ShowSecurity()=>Open(ServicePage.Security);
    public static void ShowClinic()=>Open(ServicePage.Clinic);
    internal static Sprite MedicPortrait=>instance?instance.medic.Portrait:null;
    internal static void DrawClinicKit(Rect area){
        if(Event.current.type!=EventType.Repaint)return;
        if(!clinicKit)clinicKit=Resources.Load<Texture2D>("CampusArt/clinic-kit");
        if(clinicKit)GUI.DrawTexture(area,clinicKit,ScaleMode.ScaleToFit,true);
    }
    internal static Sprite GuardPortrait(int index)=>instance?instance.guards.Portrait(index):null;
    static void Open(ServicePage page){
        if(!instance)return;
        instance.opened=true;
        instance.servicePage=page;
        instance.page=instance.guardPage=instance.securityView=0;
        instance.scroll=Vector2.zero;
        CampusSound.Play("tap");
    }
    void Close(){opened=false;closed=Time.frameCount;}
    void Update(){
        if(!floors || !CampusSession.Running)return;
        if(opened && !CampusSession.BlocksGame && Input.GetKeyDown(KeyCode.Escape))Close();
        if(CampusOptions.Blocked || !world.Cam)return;
        team.Tick(Time.deltaTime,floors.GameState,floors.ViewedFloor,world.Cam);
        guards.Tick(floors.GameState,floors.ViewedFloor,world.Cam);
        medic.Tick(floors.GameState,floors.ViewedFloor,world.Cam);
    }
    static string Cash(int value)=>value.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    void OnGUI(){
        if(!opened || CampusOptions.Blocked)return;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        float pw=Mathf.Min(456,w-18),content=servicePage switch {
            ServicePage.Security=>securityView==0?308:126+51*AcademicState.SecurityUpgrades.Length,
            ServicePage.Clinic=>335,_=>266
        };
        float ph=Mathf.Min(118+content,h-12);
        var m=GUI.matrix;int depth=GUI.depth;
        GUI.depth=-72;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        CampusPalette.ModalBackground(w,h);
        var panel=new Rect((w-pw)*.5f,(h-ph)*.5f,pw,ph);
        CampusPalette.Tile(panel,CampusPalette.Paper);
        GUI.BeginGroup(panel);
        var state=floors.GameState;
        CampusPalette.Header(pw,"Службы кампуса","Сотрудники и оснащение",CampusIcon.Staff,CampusPalette.Mint);
        if(CampusUI.Button(new Rect(pw-40,13,29,30),"×",CampusUI.Green,CampusUI.Cream,19))Close();
        float tabWidth=(pw-28)/ServiceNames.Length;
        for(int i=0;i<ServiceNames.Length;i++){
            var tab=(ServicePage)i;
            if(ServiceTab(new Rect(13+tabWidth*i,73,tabWidth-3,32),ServiceNames[i],tab==servicePage) && servicePage!=tab){
                servicePage=tab;scroll=Vector2.zero;
            }
        }
        var viewport=new Rect(7,111,pw-14,ph-118);
        float contentWidth=viewport.width-(content>viewport.height?16:0);
        scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,contentWidth,content),false,false);
        if(servicePage==ServicePage.Clinic)DrawClinic(state,contentWidth);
        else if(servicePage==ServicePage.Security)DrawSecurity(state,contentWidth);
        else DrawCleaning(state,contentWidth);
        GUI.EndScrollView();
        GUI.EndGroup();GUI.matrix=m;GUI.depth=depth;
    }

    static bool ServiceTab(Rect area,string label,bool active)
        =>CampusUI.Button(area,label,active?CampusPalette.Teal:CampusPalette.Line,active?CampusPalette.Paper:CampusPalette.Navy,13);

    void DrawCleaning(AcademicState state,float pw){
        CampusUI.Label(new Rect(15,10,pw-95,24),"Чистота кампуса",16,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(pw-90,9,73,24),state.Cleanliness+" / 100",15,CampusPalette.Teal,true,TextAnchor.MiddleRight);
        CampusUI.Fill(new Rect(15,40,pw-30,7),CampusPalette.Line,3);
        CampusUI.Fill(new Rect(15,40,(pw-30)*state.Cleanliness/100f,7),state.TeachingPenalty==0?CampusPalette.Teal:CampusPalette.Peach,3);
        CampusUI.Label(new Rect(15,52,pw-28,19),"Мусор на этажах · "+state.LitterCount+"     Снижение тарифа · "+state.TeachingPenalty+" %",12,CampusPalette.Quiet);
        int count=state.cleaners?.Count??0;int cards=Mathf.Min(3,count+1);page=Mathf.Clamp(page,0,cards-1);
        for(int i=0;i<cards;i++){
            float step=(pw-28)/cards;
            if(CampusUI.Button(new Rect(14+step*i,83,step-4,31),i<count?"Смена 0"+(i+1):"+ Нанять",page==i?CampusPalette.Teal:CampusUI.Soft,page==i?CampusPalette.Paper:CampusPalette.Navy,13))page=i;
        }
        bool hired=page<count;var c=hired?state.cleaners[page]:null;int grade=c?.grade??0;
        CampusUI.Label(new Rect(16,123,pw-(hired?124:30),25),AcademicState.CleanerNames[page],18,CampusPalette.Navy,true);
        if(hired && CampusUI.Button(new Rect(pw-105,117,90,34),"На карте",CampusPalette.Mint,CampusPalette.Navy,13)){
            var employee=team.Employee(page);
            if(employee){Close();floors.FindEmployee(employee);}
        }
        CampusUI.Label(new Rect(16,152,pw-26,21),hired?"Квалификация "+(grade+1)+"/3   ·   Убрано "+c.collected:"Вакансия   ·   Уборка коридоров",13,CampusPalette.Quiet);
        string pace=CampusCaretakers.SweepSeconds(grade).ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"));
        CampusUI.Label(new Rect(16,178,pw-30,21),Cash(AcademicState.CleanerSalary(grade))+" / месяц     ·     "+pace+" с на уборку",14,CampusPalette.Teal,true);
        int price=hired?AcademicState.CleanerTrainingPrice(grade):state.CleanerHirePrice;
        string requirement=state.CleaningRequirement;
        bool max=hired && grade==2,can=!max && requirement==null && state.CanAfford(price);
        string label=requirement ?? (max?"Высшая квалификация":(hired?"Обучить":"Нанять")+"  ·  "+Cash(price));
        if(CampusUI.Button(new Rect(14,215,pw-28,38),label,can?CampusPalette.Navy:CampusUI.Soft,can?CampusPalette.Paper:CampusPalette.Quiet,15) && can){
            if(hired?state.TrainCleaner(page):state.HireCleaner())CampusSound.Play("upgrade");
        }
    }

    void DrawClinic(AcademicState state,float w)
    {
        DrawClinicKit(new Rect(10,4,43,43));
        CampusUI.Label(new Rect(61,5,w-72,22),"Медпункт",18,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(61,29,w-72,18),"Корпус I · этаж 1 · рядом с охраной",12,CampusPalette.Quiet);
        CampusUI.Fill(new Rect(10,56,w-20,79),CampusUI.Soft,7);
        CampusStudentCards.DrawPortrait(new Rect(12,65,41,57),medic.Portrait);
        float textWidth=w-(state.ClinicOnDuty?143:73);
        CampusUI.Label(new Rect(57,61,textWidth,23),AcademicState.MedicName,w<292?13:16,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(57,86,w-75,17),state.ClinicOnDuty?"Фельдшер · квалификация "+state.clinicStaffLevel+" / 3":"Фельдшер · вакансия",12,CampusPalette.Quiet);
        CampusUI.Label(new Rect(57,107,w-75,16),"Оклад "+Cash(state.ClinicOnDuty?state.MedicSalary:8500)+" / месяц",12,CampusPalette.Teal,true);
        if(state.ClinicOnDuty && medic.Employee && CampusUI.Button(new Rect(w-83,61,65,28),"На карте",CampusPalette.Mint,CampusPalette.Navy,11)){
            Close();floors.FindEmployee(medic.Employee);
        }
        string requirement=state.ClinicRequirement;
        bool canHire=requirement==null && state.CanAfford(state.MedicPrice);
        string staffAction=requirement ?? (state.MedicPrice<0?"Высшая квалификация":
            (state.ClinicOnDuty?"Обучить  ·  ":"Нанять  ·  ")+Cash(state.MedicPrice));
        if(ServiceAction(new Rect(10,141,w-20,34),staffAction,canHire) && state.RaiseMedic())
            CampusSound.Play("upgrade");
        string staffBenefit=state.clinicStaffLevel==3?"Все курсы пройдены":state.ClinicOnDuty?"Обучение · +2 к довольству":"Найм · +3 к довольству";
        CampusUI.Label(new Rect(12,178,w-24,18),staffBenefit,12,CampusPalette.Quiet);

        CampusUI.Label(new Rect(11,207,w-22,22),"Оснащение кабинета",16,CampusPalette.Navy,true);
        CampusPalette.Progress(new Rect(11,235,w-22,7),state.clinicEquipment/2f,2);
        string gear=state.clinicEquipment==2?"Кабинет полностью оснащён":state.NextClinicEquipment+"  ·  +1 к довольству";
        CampusUI.Label(new Rect(11,248,w-22,20),gear,12,CampusPalette.Quiet);
        string fit=!state.ClinicOnDuty?"Сначала наймите фельдшера":state.clinicEquipment>=2?"Всё установлено":"Оснастить  ·  "+Cash(state.ClinicEquipmentPrice);
        if(ServiceAction(new Rect(10,273,w-20,32),fit,requirement==null && state.ClinicOnDuty && state.CanAfford(state.ClinicEquipmentPrice)) && state.EquipClinic()){
            CampusSound.Play("upgrade");floors.RefreshEntryService();
        }
        CampusUI.Label(new Rect(11,312,w-22,18),"Довольство кампуса от медпункта  +"+state.ClinicComfort,12,CampusPalette.Teal,true);
    }

    void DrawSecurity(AcademicState state,float w)
    {
        CampusUI.Label(new Rect(10,4,w-100,24),"Безопасность кампуса",16,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(w-85,4,73,24),state.SecurityScore+" / 100",15,CampusPalette.Teal,true,TextAnchor.MiddleRight);
        CampusPalette.Progress(new Rect(10,32,w-23,9),state.SecurityScore/100f);
        CampusUI.Label(new Rect(10,48,w-24,18),"Довольство студентов и баллы в лиге",12,CampusPalette.Quiet);
        float half=(w-25)*.5f;
        if(ServiceTab(new Rect(10,72,half,32),"Смена",securityView==0) && securityView!=0){securityView=0;scroll=Vector2.zero;}
        if(ServiceTab(new Rect(15+half,72,half,32),"Оснащение",securityView==1) && securityView!=1){securityView=1;scroll=Vector2.zero;}
        if(securityView==0)DrawGuardRoster(state,w);
        else DrawSecurityUpgrades(state,w);
    }

    void DrawGuardRoster(AcademicState state,float w)
    {
        int count=state.Guards,cards=Mathf.Min(AcademicState.GuardNames.Length,count+1);
        guardPage=Mathf.Clamp(guardPage,0,cards-1);
        float slot=(w-22)/cards;
        for(int i=0;i<cards;i++){
            var rect=new Rect(10+i*slot,116,slot-4,29);
            if(ServiceTab(rect,i<count?"Охранник "+(i+1):"+ Нанять",guardPage==i))guardPage=i;
        }

        bool hired=guardPage<count;
        var employee=guards.Employee(guardPage);
        var person=AcademicState.GuardNames[guardPage];
        int grade=hired?state.guardRoster[guardPage].grade:0;
        CampusUI.Fill(new Rect(10,154,w-24,80),CampusUI.Soft,7);
        if(employee)
            CampusStudentCards.DrawPortrait(new Rect(13,158,43,52),guards.Portrait(guardPage));
        float left=employee?60:19;
        CampusUI.Label(new Rect(left,158,w-left-(employee?90:18),23),person,17,CampusPalette.Navy,true);
        CampusUI.Label(new Rect(left,183,w-left-14,19),hired?"Квалификация "+(grade+1)+" / 3":"Вакансия в корпусе 1",12,CampusPalette.Quiet);
        CampusUI.Label(new Rect(left,205,w-left-14,18),"Оклад "+Cash(AcademicState.GuardSalary(grade))+" / месяц",12,CampusPalette.Teal,true);
        if(employee && CampusUI.Button(new Rect(w-86,159,68,31),"На карте",CampusPalette.Mint,CampusPalette.Navy,11)){
            Close();floors.FindEmployee(employee);
        }
        int price=hired?AcademicState.GuardTrainingPrice(grade):state.GuardHirePrice;
        string requirement=state.GuardRequirement;
        string label=requirement ?? (price<0?"Высшая квалификация":(hired?"Обучить":"Нанять")+" · "+Cash(price));
        bool enabled=state.CanAfford(price) && requirement==null;
        if(ServiceAction(new Rect(10,242,w-23,36),label,enabled) && (hired?state.TrainGuard(guardPage):state.HireGuard())){
            CampusSound.Play(hired?"upgrade":"buy");
            floors.RefreshEntryService();
        }
        CampusUI.Label(new Rect(10,284,w-23,18),hired?"Обучение · +2 к безопасности":"Найм · +6 к безопасности",12,CampusPalette.Quiet);
    }

    void DrawSecurityUpgrades(AcademicState state,float w)
    {
        float ticket=w<310?91:110;
        foreach(var upgrade in AcademicState.SecurityUpgrades){
            float y=114+(int)upgrade*51;
            bool installed=state.HasSecurity(upgrade);
            int price=AcademicState.SecurityPrice(upgrade);
            string requirement=state.SecurityRequirement(upgrade);
            CampusUI.Fill(new Rect(9,y,w-19,46),CampusUI.Soft,6);
            CampusPalette.Tile(new Rect(13,y+8,28,30),installed?CampusPalette.Mint:CampusPalette.Sun);
            var icon=upgrade switch {
                SecurityUpgrade.Turnstiles=>CampusIcon.Turnstile,
                SecurityUpgrade.DetectorGate=>CampusIcon.Detector,
                SecurityUpgrade.Sirens=>CampusIcon.Siren,
                SecurityUpgrade.FireSafety=>CampusIcon.Fire,
                SecurityUpgrade.Perimeter=>CampusIcon.Fence,
                SecurityUpgrade.Checkpoint=>CampusIcon.Staff,
                SecurityUpgrade.Cameras=>CampusIcon.Camera,
                _=>CampusIcon.Scanner
            };
            CampusPalette.Icon(new Rect(14,y+9,26,26),icon);
            string name=AcademicState.SecurityNames[(int)upgrade];
            CampusUI.Label(new Rect(46,y+3,w-ticket-61,19),name,w<310?11:13,CampusPalette.Navy,true);
            string effect=installed?"Введено в работу":requirement??"+"+AcademicState.SecurityGain(upgrade)+" к безопасности";
            CampusUI.Label(new Rect(46,y+23,w-ticket-60,18),effect,w<310?10:12,CampusPalette.Teal);
            if(ServiceAction(new Rect(w-ticket-12,y+7,ticket,33),installed?"Готово":Cash(price),
                !installed && requirement==null && state.CanAfford(price)) && state.InstallSecurity(upgrade)){
                CampusSound.Play("upgrade");
                if(upgrade is SecurityUpgrade.Perimeter or SecurityUpgrade.Checkpoint)world.RefreshFence();
                else floors.RefreshEntryService();
            }
        }
    }

    static bool ServiceAction(Rect area,string label,bool enabled)
        =>CampusUI.Button(area,label,enabled?CampusPalette.Sun:CampusPalette.Line,
            enabled?CampusPalette.Navy:CampusPalette.Quiet,12) && enabled;
}
