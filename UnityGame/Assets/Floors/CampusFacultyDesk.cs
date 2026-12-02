using UnityEngine;

public sealed partial class CampusFloors
{
    static readonly byte[] StarPixels={8,8,127,62,28,54,34};
    int facultyTab, reportBack;
    void Stars(float x,float y,int stars)
    {
        for(int i=0;i<5;i++)for(int row=0;row<7;row++)for(int col=0;col<7;col++)
            if((StarPixels[row]&(1<<col))!=0)Fill(new Rect(x+i*15+col*1.6f,y+row*1.6f,1.65f,1.65f),i<stars?Gold:Trim);
    }

    void DrawStaff(float w)
    {
        if(State.DepartmentMode)DrawDepartmentRoster(w);
        else DrawEarlyFaculty(w);
        var service=new Rect(0,414,w,32);
        if(Button(service,"Служба кампуса · уборка и охрана")){
            Desk(DeskTab.Closed);CampusServices.Show();return;
        }
    }

    void DrawEarlyFaculty(float w)
    {
        int i=Mathf.Clamp(staffPage,0,AcademicState.BaseFacultyCount-1);
        var member=State.Teacher(i);
        DrawFacultyPortrait(new Rect(0,0,w,64),i,member);
        if(StepButton(new Rect(w-74,23,31,33),"‹")){
            staffPage=(i+AcademicState.BaseFacultyCount-1)%AcademicState.BaseFacultyCount;facultyTab=0;
        }
        if(StepButton(new Rect(w-39,23,31,33),"›")){
            staffPage=(i+1)%AcademicState.BaseFacultyCount;facultyTab=0;
        }
        var registration=State.rooms.Find(r=>r.instructor==i && r.kind=="class");
        string occupied=registration==null?(member==null?"Доступен для найма":"Резерв"):RoomCode(registration);
        Label(new Rect(1,72,w-115,26),occupied,13,true);
        if(member!=null && Button(new Rect(w-111,69,111,32),"На карте",true))FocusFaculty(i);
        float half=w*.5f;
        if(Button(new Rect(0,110,half-2,33),"Досье",facultyTab==0))facultyTab=0;
        if(Button(new Rect(half+2,110,half-2,33),"Квалификация",facultyTab==1,member!=null))facultyTab=1;
        if(facultyTab==1 && member!=null){DrawCourses(w,i,member);return;}

        Fill(new Rect(0,155,w,145),new Color32(239,231,211,255),7);
        Stars(11,168,AcademicState.Stars(i));
        Label(new Rect(95,164,w-106,21),"Квалификационные звёзды",12,true);
        Label(new Rect(11,188,w-22,22),AcademicState.Degree(i),15,true);
        Label(new Rect(11,213,w-22,20),AcademicState.AcademicTitle(i)+" · "+AcademicState.Position(i),12,false,false,Slate);
        Label(new Rect(11,237,w-22,19),AcademicState.PreferredRoom(i),13,true,false,Teal);
        Label(new Rect(11,259,w-22,21),"Оклад "+Price(AcademicState.DailySalary(i))+" / день",13,true);
        if(member==null){
            int cost=AcademicState.HirePrice(i);
            bool level=State.PurchaseLevel(AcademicState.HireLevel(i));
            if(Button(new Rect(0,310,w,37),level?"Нанять · "+Price(cost):"Найм с уровня "+AcademicState.HireLevel(i),true,level && State.CanAfford(cost))
                && State.Hire(i))CampusSound.Play("buy");
        }else Label(new Rect(4,306,w-8,34),"Проведено пар · "+member.lessons,14,true);
        Label(new Rect(4,347,w-8,34),"После открытия 8 аудиторий преподаватели объединятся в кафедры.",12,false,false,Slate,true);
    }

    void DrawCourses(float w,int id,TeacherProgress teacher)
    {
        Fill(new Rect(0,155,w,92),new Color32(229,234,216,255),7);
        Label(new Rect(11,158,w-22,24),"Квалификация · "+(teacher.grade+1)+" / 3",17,true);
        Label(new Rect(11,184,w-22,20),"Стаж "+teacher.lessons+" пар · надбавка "+Price(AcademicState.PracticeBonus(teacher)),12,true,false,Slate);
        int training=AcademicState.TrainPrice(teacher);
        Label(new Rect(11,211,w-22,21),training<0?"Все курсы пройдены":
            "Следующий курс · +"+Price(CampusEconomy.Data.trainingTuition)+" за студента",12,true,false,Teal);
        if(Button(new Rect(0,254,w,35),training<0?"Квалификация максимальная":"Повысить квалификацию · "+Price(training),true,
            State.CanAfford(training) && State.PurchaseLevel(AcademicState.StaffLevel))
            && State.Train(id))CampusSound.Play("upgrade");
        if(teacher.grade==0){
            Label(new Rect(4,305,w-8,30),"Дополнительные занятия открываются после первого курса.",12,false,false,Slate,true);
            return;
        }
        if(teacher.elective!=0){
            Label(new Rect(4,305,w-8,38),teacher.elective==1?
                "Наставничество · +"+Price(CampusEconomy.Data.mentoringTuition)+" за студента.":
                "Практикум · +"+Price(CampusEconomy.Data.practiceTuition)+" в профильной аудитории.",13,true,false,Teal,true);
            return;
        }
        Label(new Rect(4,301,w-8,21),"Дополнительный курс · "+Price(AcademicState.ElectivePrice),12,true);
        float half=w*.5f;
        if(Button(new Rect(0,328,half-2,34),"Наставничество",false,State.CanAfford(AcademicState.ElectivePrice))
            && State.TakeElective(id,1))CampusSound.Play("upgrade");
        if(Button(new Rect(half+2,328,half-2,34),"Практикум",false,State.CanAfford(AcademicState.ElectivePrice))
            && State.TakeElective(id,2))CampusSound.Play("upgrade");
    }
    void Amount(float w,float y,string title,long rubles,bool strong=false)
    {
        Label(new Rect(4,y,w*.55f,19),title,13,strong);
        var style=strong?bold:text;
        string amount=Money(rubles)+" ₽";
        style.fontSize=13;
        float width=style.CalcSize(new GUIContent(amount)).x+2;
        Label(new Rect(w-width-4,y,width,19),amount,13,strong);
    }
    void DrawFinances(float w)
    {
        var now=State.CurrentDay;
        reportBack=Mathf.Clamp(reportBack,0,State.ledger.Count-1);
        var book=State.ledger[State.ledger.Count-1-reportBack];
        if(Button(new Rect(0,0,32,28),"‹",false,reportBack+1<State.ledger.Count))reportBack++;
        if(Button(new Rect(w-32,0,32,28),"›",false,reportBack>0))reportBack--;
        Label(new Rect(36,0,w-72,28),"День "+book.day+(book==now?"   ·   сегодня":""),17,true,true);
        Amount(w,34,"На начало дня",book.opening);
        Amount(w,52,"Оплата занятий",book.tuition);
        Amount(w,70,"Продажа обедов",book.meals);
        Amount(w,88,"Рейсы у пруда",book.marina);
        Amount(w,106,"Инженерные контракты",book.engineering);
        Amount(w,124,"Гранты за задачи",book.grants);
        Amount(w,142,"Расходы на пары",-book.teachingCosts);
        Amount(w,160,"Закупка еды",-book.food);
        Amount(w,178,"Открытия и оснащение",-book.construction);
        Amount(w,196,"Найм и курсы",-book.personnel);
        Amount(w,214,"Кампус и заезды",-book.operations);
        Amount(w,232,"Выплачено окладов",-book.wages);
        Fill(new Rect(0,251,w,25),Mint,5);
        Amount(w,254,"Итого в кассе",book.Closing,true);
        Label(new Rect(2,280,w-4,19),"Оклады в сутки · "+Price(State.DailyPayroll)+"   Долг · "+Money(State.unpaidPayroll)+" ₽",12,true);
        string note=State.unpaidPayroll>0?"На выплату долга идёт до "+CampusEconomy.Data.payrollRecoveryPercent+"% новых поступлений.":
            "Чистота "+State.Cleanliness+" / 100 · Тариф за пару "+(100-State.TeachingPenalty)+"%";
        Label(new Rect(2,301,w-4,19),note,11,false,false,Slate,true);
        if(Button(new Rect(0,327,w,29),"Управление службой кампуса")){Desk(DeskTab.Closed);CampusServices.Show();}
    }
}
