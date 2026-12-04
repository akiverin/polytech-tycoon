using System;
using System.Collections.Generic;
using UnityEngine;

internal enum StudentConcern { Commute, Seats, Lunch, Cleanliness, Restroom, Entrance, Scholarship }
internal enum StudentFollowUp { Room, Transport, Cleaning, Security, Scholarships }

internal readonly struct StudentReport
{
    internal readonly StudentConcern Concern;
    internal readonly StudentFollowUp Action;
    internal readonly string Title, Quote, Recommendation, Place, RoomId;
    internal readonly int Building, Floor;
    internal readonly Vector3 Point;

    internal StudentReport(StudentConcern concern, StudentFollowUp action, string title, string quote,
        string recommendation, string place, Vector3 point, int building=0, int floor=0, string roomId=null)
    {
        Concern=concern;Action=action;Title=title;Quote=quote;Recommendation=recommendation;
        Place=place;Point=point;Building=building;Floor=floor;RoomId=roomId;
    }

    internal CampusIcon Icon=>Concern switch {
        StudentConcern.Commute=>CampusIcon.Transit, StudentConcern.Seats=>CampusIcon.Seats,
        StudentConcern.Cleanliness=>CampusIcon.Broom, StudentConcern.Restroom=>CampusIcon.Restroom,
        StudentConcern.Entrance=>CampusIcon.Guard, StudentConcern.Scholarship=>CampusIcon.Scholarship,
        _=>CampusIcon.Dining
    };
}

[Serializable]
internal sealed class StudentLunchNote
{
    public int profile, level;
    public string room;
    public bool seats;
}

internal sealed partial class AcademicState
{
    public int studentFeedbackDay;
    public List<int> studentFirstBellGroups=new();
    public List<StudentLunchNote> studentLunchNotes=new();

    void AdvanceStudentFeedback()
    {
        if(studentFeedbackDay==CampusClock.DayIndex)return;
        studentFeedbackDay=CampusClock.DayIndex;
        studentFirstBellGroups?.Clear();studentLunchNotes?.Clear();
    }

    internal void NoteFirstCampusBell(int group,int bell)
    {
        if(bell/1440!=CampusClock.DayIndex-1 || bell%1440!=TimetableStarts[0])return;
        AdvanceStudentFeedback();studentFirstBellGroups??=new();
        if(!studentFirstBellGroups.Contains(group))studentFirstBellGroups.Add(group);
    }

    internal void NoteMealWait(int profile,RoomProgress kitchen,bool seats)
    {
        AdvanceStudentFeedback();studentLunchNotes??=new();
        var note=studentLunchNotes.Find(entry=>entry.profile==profile);
        if(note==null){note=new StudentLunchNote{profile=profile};studentLunchNotes.Add(note);}
        note.room=kitchen.id;note.seats=seats;note.level=seats?kitchen.capacity:kitchen.service;
    }

    internal bool HadFirstBell(int group)=>studentFeedbackDay==CampusClock.DayIndex &&
        studentFirstBellGroups?.Contains(group)==true;
    internal StudentLunchNote MealNote(int profile)=>studentFeedbackDay==CampusClock.DayIndex?
        studentLunchNotes?.Find(entry=>entry.profile==profile):null;
}

internal static class CampusStudentFeedback
{
    internal static void Collect(List<StudentReport> reports,AcademicState state,CampusActor person,FloorPlan plan,int seed)
    {
        reports.Clear();
        if(person.Job!=CampusJob.Student)return;
        if(person.IsEnrolled){
            AddCommute(reports,state,person.Profile);
            AddSeats(reports,state,plan,person.WaitingRoom);
            AddLunch(reports,state,person.Profile);
        }
        if(plan!=null){
            AddLitter(reports,state,plan,new CampusFloorSpace(plan).PlanPoint(person.transform.position),seed);
            AddRestroom(reports,state,plan,seed);
        }
        var point=person.transform.position-CampusCommute.Entrance;
        bool entering=plan==null?Mathf.Abs(point.x)<3f && point.z>-4f && point.z<2f:
            plan.building==1 && plan.level==1;
        if(entering && state.SecurityScore<35 && seed%4==0){
            reports.Add(new StudentReport(StudentConcern.Entrance,StudentFollowUp.Security,"Спокойствие на входе",
                "Когда в вестибюле много людей, хочется видеть дежурного.","Наймите охранника или усильте входную зону.",
                "Вестибюль · корпус 1",new Vector3(-.72f,.24f,0),1,1));
        }
        if(person.IsEnrolled && AcademicState.StudentValuesScholarships(person.Profile) && state.StudentScholarshipAmount(person.Profile)<=0){
            var issue=state.ScholarshipFundingIssue;
            bool broader=state.ScholarshipPlan>0 && state.ScholarshipCoverage(state.ScholarshipPlan)<AcademicState.GroupSize;
            string quote=issue switch {
                ScholarshipIssue.Unfunded=>"Рассчитываю на стипендию в этом месяце. Поступления пока не было.",
                ScholarshipIssue.Pending=>"Стипендии обещали. Жду первой выплаты.",
                ScholarshipIssue.None=>"В последней ведомости меня не было. Надеюсь получить стипендию в следующий раз.",
                _=>seed%2==0?"Со стипендией было бы проще оплачивать проезд и обеды.":"Мне хотелось бы получать стипендию. Материалы для учёбы дорогие."
            };
            string advice=issue switch {
                ScholarshipIssue.Unfunded=>"Проверьте резерв на ближайшую выплату.",
                ScholarshipIssue.Pending=>"Дата перечисления указана в бухгалтерии.",
                ScholarshipIssue.None=>broader?"Расширьте охват программы в бухгалтерии.":"Проверьте дату следующей ведомости.",
                _=>"Настройте программу выплат в бухгалтерии."
            };
            reports.Add(new StudentReport(StudentConcern.Scholarship,StudentFollowUp.Scholarships,
                "Стипендия",quote,advice,"Бухгалтерия",Vector3.zero));
        }
    }

    static void AddCommute(List<StudentReport> reports,AcademicState state,int profile)
    {
        int arrivalProfile=profile%1000;
        int group=arrivalProfile/AcademicState.GroupSize;
        int person=arrivalProfile%AcademicState.GroupSize;
        if(!state.HadFirstBell(group) || !CampusCommute.TryLateArrival(state,arrivalProfile,out int delay,out var stop))return;
        int tier=state.TransitToday;
        bool stillComing=CampusCommute.Minute<AcademicState.CampusEntryMinute(tier,group,person);
        string amount=delay+" мин.";
        string why=tier==0?"До остановки далеко, пришлось идти пешком.":tier==1?
            "У кампуса есть остановки, но нет автобуса. Дорога пешком заняла больше времени.":
            "С моей стороны нет прямого рейса. Часть пути пришлось идти пешком.";
        string advice=tier==0?"Обустройте остановки рядом с кампусом.":tier==1?
            "Запустите автобусный маршрут.":"Запустите трамвай с этой стороны кампуса.";
        reports.Add(new StudentReport(StudentConcern.Commute,StudentFollowUp.Transport,"Опоздание к 09:00",
            (stillComing?"К звонку не успеваю. ":"Начало первой пары прошло без меня. ")+why,
            advice,(stillComing?"Задержка около ":"Задержка ")+amount+" · остановка",stop));
    }

    static void AddSeats(List<StudentReport> reports,AcademicState state,FloorPlan plan,string roomId)
    {
        if(plan==null || string.IsNullOrEmpty(roomId))return;
        var room=Array.Find(plan.rooms,candidate=>candidate.Key==roomId);
        var progress=state.Get(roomId);
        if(room==null || progress==null || progress.Seats>=progress.Enrolment)return;
        reports.Add(new StudentReport(StudentConcern.Seats,StudentFollowUp.Room,"Не хватило места",
            "В аудитории все места заняты. Пока жду у двери.","Добавьте места в аудитории.",
            room.code+" · "+progress.Seats+" мест на "+progress.Enrolment,room.Position,plan.building,plan.level,roomId));
    }

    static void AddLunch(List<StudentReport> reports,AcademicState state,int profile)
    {
        var note=state.MealNote(profile);
        if(note==null)return;
        var progress=state.Get(note.room);
        if(progress==null || note.level!=(note.seats?progress.capacity:progress.service))return;
        foreach(var floor in CampusPlans.Load().floors){
            var room=Array.Find(floor.rooms,candidate=>candidate.Key==note.room);
            if(room==null)continue;
            reports.Add(new StudentReport(StudentConcern.Lunch,StudentFollowUp.Room,"Очередь в столовой",
                note.seats?"На обеде пришлось подождать, пока освободится стол.":"На перемене пришлось долго ждать у раздачи.",
                note.seats?"Увеличьте число мест за столами.":"Ускорьте раздачу в столовой.","Столовая · этаж "+floor.level,
                CampusFloorMesh.DiningTill(room,0),floor.building,floor.level,room.Key));
            return;
        }
    }

    static void AddLitter(List<StudentReport> reports,AcademicState state,FloorPlan plan,Vector3 position,int seed)
    {
        var zone=state.ZoneAt(plan.building,plan.level);
        if(zone==null || zone.debris==0 || seed%3==1)return;
        float closest=5.5f*5.5f;Vector3 location=Vector3.zero;
        for(int slot=0;slot<12;slot++){
            if((zone.debris&(1<<slot))==0)continue;
            var point=CampusCaretakers.Trash(zone,slot);
            float distance=(point-position).sqrMagnitude;
            if(distance>=closest)continue;
            closest=distance;location=point;
        }
        if(location==Vector3.zero)return;
        reports.Add(new StudentReport(StudentConcern.Cleanliness,StudentFollowUp.Cleaning,"Мусор в коридоре",
            "На этом этаже у прохода валяется мусор.","Добавьте сотрудника уборки или повысьте его квалификацию.",
            "Корпус "+plan.building+" · этаж "+plan.level,location,plan.building,plan.level));
    }

    static void AddRestroom(List<StudentReport> reports,AcademicState state,FloorPlan plan,int seed)
    {
        if(seed%3==0)return;
        var wc=Array.Find(plan.rooms,room=>room.kind=="wc");
        if(wc==null || state.Get(wc.Key)!=null)return;
        reports.Add(new StudentReport(StudentConcern.Restroom,StudentFollowUp.Room,"Санузел закрыт",
            "На перемене нужен санузел. На этом этаже он закрыт.","Откройте санузел на этом этаже.",
            "Санузел · этаж "+plan.level,wc.Position,plan.building,plan.level,wc.Key));
    }
}
