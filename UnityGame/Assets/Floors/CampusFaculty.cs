using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class AcademicState
{
    public const string DegreesUrl="https://www.mcb.nsc.ru/sites/mcb.nsc.ru/files/fck/file/disunion/Postanovlenie_prav_RF_N842_24.09.2013.pdf";
    public const string TitlesUrl="https://minobrnauki.gov.ru/upload/2025/01/Положение%20о%20присвоении%20ученых%20званий.pdf";
    enum DegreeRank { None, Candidate, Doctor }
    enum TitleRank { None, Docent, Professor }
    sealed class Dossier
    {
        public readonly DegreeRank degree;
        public readonly TitleRank title;
        public readonly string degreeText, position;
        public Dossier(DegreeRank degree,string degreeText,TitleRank title,string position)
        {this.degree=degree;this.degreeText=degreeText;this.title=title;this.position=position;}
    }
    static readonly Dossier[] Bios={
        new(DegreeRank.Candidate,"Кандидат педагогических наук",TitleRank.None,"Старший преподаватель"),
        new(DegreeRank.Candidate,"Кандидат технических наук",TitleRank.Docent,"Доцент"),
        new(DegreeRank.None,"Без учёной степени",TitleRank.None,"Ассистент"),
        new(DegreeRank.Doctor,"Доктор технических наук",TitleRank.Professor,"Профессор"),
        new(DegreeRank.Candidate,"Кандидат филологических наук",TitleRank.Docent,"Доцент"),
        new(DegreeRank.Candidate,"Кандидат искусствоведения",TitleRank.None,"Доцент"),
        new(DegreeRank.Candidate,"Кандидат архитектуры",TitleRank.Docent,"Доцент"),
        new(DegreeRank.Doctor,"Доктор технических наук",TitleRank.Docent,"Профессор")
    };
    static readonly int[] Salaries={42000,54000,44000,78000,52000,62000,58000,86000};
    static readonly string[] Preferred={"Семинарная аудитория","Компьютерный класс","Студия дизайна","Инженерная лаборатория","Мастерская печати","Медиастудия","Студия дизайна","Инженерная лаборатория"};
    static readonly int[] ProfileRates={4500,6500,6000,9500,6500,7500,8500,11000};
    static Dictionary<string,string> profiles;
    public static string Degree(int id)=>Bios[ProfileId(id)].degreeText;
    public static string Position(int id)=>Bios[ProfileId(id)].position;
    public static string AcademicTitle(int id)=>Bios[ProfileId(id)].title==TitleRank.Professor?"Профессор":Bios[ProfileId(id)].title==TitleRank.Docent?"Доцент":"Без учёного звания";
    public static int MonthlySalary(int id)=>Salaries[ProfileId(id)];
    public static string PreferredRoom(int id)=>Preferred[ProfileId(id)];
    public static int ProfilePremium(int id)=>ProfileRates[ProfileId(id)];
    public static int Stars(int faculty)=>1+(int)Bios[ProfileId(faculty)].degree+(int)Bios[ProfileId(faculty)].title;
    public static int PracticeBonus(TeacherProgress t)=>t==null?0:
        (t.lessons>=18?3500:t.lessons>=6?1500:0)*CampusEconomy.Data.experienceBonusPercent/100;

    public static string RoomProfile(string id)
    {
        if(profiles==null){
            profiles=new Dictionary<string,string>();
            var plans=CampusPlans.Load();
            foreach(var p in plans.floors)foreach(var room in p.rooms)
                if(room.kind=="class")profiles[room.Key]=CampusFloorMesh.RoomType(room,p.level);
        }
        return profiles.TryGetValue(id,out var profile)?profile:"";
    }
    public int TeachingPenalty => Cleanliness>=85?0:Cleanliness>=65?5:12;
    public const int ElectivePrice=210000;
    public bool TakeElective(int id,int kind)
    {
        var t=Teacher(id);
        if(t==null || t.grade<1 || t.elective!=0 || kind<1 || kind>2 || !Spend(CashLine.Personnel,ElectivePrice))return false;
        t.elective=kind;Save();return true;
    }

    public static bool Fits(int faculty,string room)
    {
        faculty=ProfileId(faculty);
        var studio=CampusStudios.For(room);
        if(studio==null)return RoomProfile(room)==PreferredRoom(faculty);
        switch(studio.Craft){
            case StudioCraft.Models:return faculty==2 || faculty==6;
            case StudioCraft.Print:return faculty==4;
            case StudioCraft.Sound:case StudioCraft.Cinema:return faculty==5;
            default:return faculty==3 || faculty==7;
        }
    }
    public int TuitionFor(RoomProgress room,int instructor)=>TuitionFor(room,instructor,room.interior,room.equipment);
    int TuitionFor(RoomProgress room,int instructor,int interior,int equipment)
    {
        var balance=CampusEconomy.Data;
        var t=Teacher(instructor);
        int rate=balance.baseTuition+balance.interiorTuition*interior+balance.equipmentTuition*equipment;
        if(lessons<balance.earlyTuitionLessons && PrimaryClassrooms(room.id))rate+=balance.earlyTuitionBonus;
        rate+=(CampusStudios.For(room.id)?.Premium??0)*balance.studioBonusPercent/100;
        rate+=DepartmentTuition(room.id);
        if(t!=null){
            bool match=Fits(instructor,room.id);
            rate+=balance.trainingTuition*t.grade+PracticeBonus(t);
            if(match)rate+=ProfilePremium(instructor)*balance.profileBonusPercent/100;
            rate+=t.elective==1?balance.mentoringTuition:t.elective==2 && match?balance.practiceTuition:0;
        }
        return rate*(100-TeachingPenalty)/100;
    }
    public int Tuition(RoomProgress room)=>TuitionFor(room,room.instructor);

    internal static int LessonOperatingCost(int attendance,int equipment)
    {
        var balance=CampusEconomy.Data;
        return attendance<=0?0:balance.baseTeachingCost+balance.teachingCostPerStudent*attendance+
            balance.equipmentCost*equipment;
    }

    internal int ClassroomMargin(RoomProgress room)=>Math.Max(0,room.Seats*Tuition(room)-LessonOperatingCost(room.Seats,room.equipment));
    public (int seats,int lesson) ClassroomUpgradeGain(RoomProgress room,RoomUpgrade upgrade)
    {
        if(UpgradePrice(room,upgrade)<0)return (0,0);
        int addedSeats=upgrade==RoomUpgrade.Seats?2:0;
        int nextEquipment=room.equipment+(upgrade==RoomUpgrade.Equipment?1:0);
        int nextTuition=TuitionFor(room,room.instructor,room.interior+(upgrade==RoomUpgrade.Interior?1:0),nextEquipment);
        int nextAttendance=room.Seats+addedSeats;
        int nextMargin=Math.Max(0,nextAttendance*nextTuition-LessonOperatingCost(nextAttendance,nextEquipment));
        return (addedSeats,nextMargin-ClassroomMargin(room));
    }
    public void RecordTeaching(RoomProgress room)
    {
        var teacher=Teacher(room.instructor);
        if(teacher==null)return;
        lessons++;teacher.lessons++;
        string[] location=room.id.Split('-');
        if(location.Length>=2 && int.TryParse(location[0],out int building) && int.TryParse(location[1],out int floor))
            DropLitter(building,floor,1);
    }
}
