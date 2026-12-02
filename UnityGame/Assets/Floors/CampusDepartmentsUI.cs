using UnityEngine;

public sealed partial class CampusFloors
{
    int departmentPage, departmentPerson;
    internal const float FacultyDeskHeight=450;

    void FocusDepartmentForCurrentFloor()
    {
        departmentPage=departmentPerson=0;
        if(plan==null || !State.DepartmentMode || State.Departments.Count==0)return;
        for(int i=0;i<State.Departments.Count;i++){
            var department=State.Departments[i];
            if(department.building!=plan.building || department.floor!=plan.level)continue;
            departmentPage=i;break;
        }
        if(chosen==null)return;
        var records=State.DepartmentStaff(State.Departments[departmentPage]);
        var person=State.Get(chosen.Key)?.instructor??-1;
        departmentPerson=Mathf.Max(0,records.FindIndex(t=>t.faculty==person));
    }

    void DrawDepartmentRoster(float w)
    {
        var list=State.Departments;
        if(list.Count==0){
            Label(new Rect(6,0,w-12,65),"Кафедры появятся на этажах с открытыми аудиториями.",15,true,false,Slate,true);
            return;
        }
        departmentPage=Mathf.Clamp(departmentPage,0,list.Count-1);
        var dept=list[departmentPage];
        CampusPalette.Tile(new Rect(0,0,w,151),new Color32(56,53,92,255));
        CampusPalette.Icon(new Rect(12,13,16,16),CampusIcon.Floors,CampusPalette.Violet);
        Label(new Rect(35,9,w-121,24),"Корпус "+dept.building+" · этаж "+dept.floor,12,true,false,CampusPalette.Violet);
        if(StepButton(new Rect(w-74,8,31,31),"‹")){
            departmentPage=(departmentPage+list.Count-1)%list.Count;departmentPerson=0;facultyTab=0;
        }
        if(StepButton(new Rect(w-39,8,31,31),"›")){
            departmentPage=(departmentPage+1)%list.Count;departmentPerson=0;facultyTab=0;
        }
        int titleSize=w<330?16:18;
        if(dept.Name.Length>58)titleSize=w<330?14:16;
        Label(new Rect(13,38,w-26,52),dept.Name,titleSize,true,false,CampusPalette.Paper,true);
        Label(new Rect(13,98,w-26,19),"Уровень "+(dept.grade+1)+"/3 · "+State.DepartmentRooms(dept)+" ауд. · "+(departmentPage+1)+"/"+list.Count,12,true,false,CampusPalette.Paper);
        int cost=AcademicState.DepartmentUpgradePrice(dept);
        int bonus=AcademicState.DepartmentBonus(dept);
        Label(new Rect(13,122,w-117,17),bonus>0?"+"+Price(bonus)+" / студент":"Без надбавки",11,true,false,CampusPalette.Mint);
        for(int i=0;i<3;i++)Fill(new Rect(w-103+i*30,129,24,5),i<=dept.grade?Gold:new Color32(96,90,132,255));
        bool can=cost>=0 && State.money>=cost;
        string improve=cost<0?"Кафедра полностью развита":"Улучшить · "+Price(cost);
        if(Button(new Rect(0,158,w,38),improve,true,can) && State.UpgradeDepartment(dept))CampusSound.Play("upgrade");
        if(cost>=0)Label(new Rect(3,200,w-6,17),"Далее: +4 000 ₽ к базовому тарифу за студента",11,true,false,Teal);

        var staff=State.DepartmentStaff(dept);
        if(staff.Count==0){
            Label(new Rect(3,231,w-6,32),"Назначение готовится",15,true);
            return;
        }
        departmentPerson=Mathf.Clamp(departmentPerson,0,staff.Count-1);
        var teacher=staff[departmentPerson];
        DrawFacultyPortrait(new Rect(0,230,w,64),teacher.faculty,teacher);
        if(staff.Count>1){
            if(StepButton(new Rect(w-74,249,31,33),"‹"))departmentPerson=(departmentPerson+staff.Count-1)%staff.Count;
            if(StepButton(new Rect(w-39,249,31,33),"›"))departmentPerson=(departmentPerson+1)%staff.Count;
        }
        var teachingRoom=State.rooms.Find(r=>r.instructor==teacher.faculty);
        string room=teachingRoom==null?"Резерв кафедры":RoomCode(teachingRoom);
        Label(new Rect(3,301,w-117,25),room+" · курс "+(teacher.grade+1)+"/3",13,true);
        if(Button(new Rect(w-109,299,109,33),"На карте",true))FocusFaculty(teacher.faculty);
        int training=AcademicState.TrainPrice(teacher);
        bool ready=training>=0 && State.money>=training;
        if(Button(new Rect(0,341,w,37),training<0?"Квалификация максимальная":"Повысить квалификацию · "+Price(training),false,ready)
            && State.Train(teacher.faculty))CampusSound.Play("upgrade");
        Label(new Rect(3,383,w-6,20),training<0?teacher.lessons+" проведённых пар":
            "+"+Price(CampusEconomy.Data.trainingTuition)+" за студента после курса",12,false,false,Slate);
    }

    void DrawFacultyPortrait(Rect area,int id,TeacherProgress contract)
    {
        var bg=contract==null?new Color32(237,224,199,255):new Color32(225,234,222,255);
        Fill(area,bg,7);
        CampusPalette.Tile(new Rect(area.x+6,area.y+6,47,51),contract==null?CampusPalette.Peach:CampusPalette.Mint);
        CampusStudentCards.DrawPortrait(new Rect(area.x+7,area.y+8,45,46),CampusSprites.Portrait(FacultyLook(id)));
        Label(new Rect(area.x+60,area.y+4,area.width-138,16),contract==null?"КАНДИДАТ":"ПРЕПОДАВАТЕЛЬ",10,true,false,Slate);
        Label(new Rect(area.x+60,area.y+20,area.width-137,22),AcademicState.Faculty[id],area.width<300?16:18,true);
        string detail=State.DepartmentMode?AcademicState.Position(id):AcademicState.Disciplines[id];
        Label(new Rect(area.x+60,area.y+42,area.width-139,17),detail,10,false,false,Slate);
    }
}
