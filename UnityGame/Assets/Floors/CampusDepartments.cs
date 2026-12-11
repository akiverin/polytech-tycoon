using System;
using System.Collections.Generic;

[Serializable]
internal sealed class DepartmentProgress
{
    public int building, floor, grade;
    public string Name=>AcademicState.DepartmentName(building,floor);
}

internal sealed partial class AcademicState
{
    public const int BaseFacultyCount=8;
    const int DepartmentThreshold=8;
    public bool departmentMode;
    public List<DepartmentProgress> departments=new();
    public bool DepartmentMode=>departmentMode;
    internal IReadOnlyList<DepartmentProgress> Departments=>departments;

    // Real departmental titles, arranged by teaching profile in the game's own floor plan.
    // Moscow Polytechnic University: https://mospolytech.ru/sveden/struct/
    static readonly string[][] FloorDepartments={
        new[]{"","Гуманитарные дисциплины","Прикладная информатика","Информатика и информационные технологии","Дизайн",
            "Техническая механика и компьютерное моделирование","Информационная безопасность","Русский язык и история литературы","СМАРТ-технологии"},
        new[]{"","Математика","Технологии и управление качеством в полиграфическом и упаковочном производстве",
            "Инфокогнитивные технологии","Автоматика и управление"}
    };

    internal static string DepartmentName(int building,int floor)=>FloorDepartments[building-1][floor];

    static string[] ExpandFaculty(string[] legacy,bool names)
    {
        // Slots are assigned once; generated surnames and sprite indices survive save/reload.
        string[] initials={"А.","Б.","В.","Г.","Д.","Е.","И.","К.","Л.","М.","Н.","О.","П.","Р.","С.","Т."};
        string[] surnames={"Денисова","Архипов","Титова","Молчанов","Белова","Миронов","Власова","Мирский",
            "Орлова","Третьяков","Игнатьева","Лукичёв","Гущина","Ершов","Захарова","Мельников"};
        const int slots=BaseFacultyCount+256;
        var expanded=new string[slots];
        Array.Copy(legacy,expanded,legacy.Length);
        for(int i=legacy.Length;i<slots;i++){
            int profile=i-legacy.Length;
            expanded[i]=names?initials[profile/surnames.Length]+" "+surnames[profile%surnames.Length]:
                legacy[profile%legacy.Length];
        }
        return expanded;
    }
    static int ProfileId(int id)=>id<BaseFacultyCount?id:(id-BaseFacultyCount)%BaseFacultyCount;

    static bool RoomLocation(string id,out int building,out int floor)
    {
        building=0;floor=0;
        if(string.IsNullOrEmpty(id))return false;
        int separator=id.IndexOf('-');
        if(separator<1)return false;
        var suffix=id.AsSpan(separator+1);
        int end=suffix.IndexOf('-');
        return int.TryParse(id.AsSpan(0,separator),out building) && int.TryParse(end<0?suffix:suffix.Slice(0,end),out floor) &&
            building>=1 && building<=FloorDepartments.Length && floor>=1 && floor<FloorDepartments[building-1].Length;
    }
    static bool BelongsTo(RoomProgress room,DepartmentProgress dept)=>room.kind=="class" &&
        RoomLocation(room.id,out int building,out int floor) && building==dept.building && floor==dept.floor;

    void UpdateDepartments()
    {
        departmentMode|=ClassroomCount>=DepartmentThreshold;
        departments??=new List<DepartmentProgress>();
        if(!DepartmentMode)return;
        foreach(var room in rooms){
            if(room.kind!="class" || !RoomLocation(room.id,out int b,out int f) || FindDepartment(b,f)!=null)continue;
            departments.Add(new DepartmentProgress{building=b,floor=f});
        }
        departments.Sort((a,b)=>(a.building*10+a.floor).CompareTo(b.building*10+b.floor));
    }

    DepartmentProgress FindDepartment(int building,int floor)
    {
        foreach(var department in departments)
            if(department.building==building && department.floor==floor)return department;
        return null;
    }

    internal List<TeacherProgress> DepartmentStaff(DepartmentProgress department)
    {
        var teachers=new List<TeacherProgress>();
        foreach(var room in rooms)
            if(BelongsTo(room,department) && Teacher(room.instructor) is TeacherProgress teacher)teachers.Add(teacher);
        return teachers;
    }

    internal int DepartmentRooms(DepartmentProgress department)
    {
        int count=0;
        foreach(var room in rooms)if(BelongsTo(room,department))count++;
        return count;
    }
    internal static int DepartmentUpgradePrice(DepartmentProgress department)=>department.grade switch
        {0=>360000,1=>790000,_=>-1};
    internal static int DepartmentStepBonus=>4000*CampusEconomy.Data.departmentBonusPercent/100;
    internal static int DepartmentBonus(DepartmentProgress department)=>(department?.grade??0)*DepartmentStepBonus;
    internal int DepartmentTuition(string id)=>!DepartmentMode || !RoomLocation(id,out int b,out int f)?0:
        DepartmentBonus(FindDepartment(b,f));

    internal bool UpgradeDepartment(DepartmentProgress department)
    {
        if(!DepartmentMode || !departments.Contains(department))return false;
        int cost=DepartmentUpgradePrice(department);
        if(cost<0 || !Spend(CashLine.Personnel,cost))return false;
        department.grade++;Save();return true;
    }

    TeacherProgress CreateTeacher(HashSet<int> occupied)
    {
        for(int i=0;i<Faculty.Length;i++){
            if(occupied.Contains(i) || Teacher(i)!=null)continue;
            var teacher=new TeacherProgress {faculty=i};
            staff.Add(teacher);
            return teacher;
        }
        throw new InvalidOperationException("The staff roster is smaller than the classroom catalog.");
    }

    internal string FacultyDiscipline(int id)
    {
        var classroom=rooms.Find(r=>r.kind=="class" && r.instructor==id);
        if(DepartmentMode && classroom!=null && RoomLocation(classroom.id,out int b,out int f))
            return DepartmentName(b,f);
        return Disciplines[id];
    }
}
