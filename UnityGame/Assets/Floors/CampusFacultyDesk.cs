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
        if(Button(new Rect(0,301,w,30),"Служба уборки")){
            Desk(DeskTab.Closed);CampusServices.Show();return;
        }
        int i=staffPage;
        var member=State.Teacher(i);
        CampusPalette.Tile(new Rect(0,7,48,55),CampusPalette.Mint);
        CampusStudentCards.DrawPortrait(new Rect(1,9,46,51),CampusSprites.Portrait(FacultyLook(i)));
        Label(new Rect(56,0,w-140,16),"ПЕДАГОГИ    "+State.Teachers+" / "+AcademicState.Faculty.Length,11,true,false,Slate);
        Label(new Rect(55,16,w-136,26),AcademicState.Faculty[i],19,true);
        Label(new Rect(55,43,w-60,20),AcademicState.Disciplines[i],13,false,false,Slate);
        if(StepButton(new Rect(w-77,16,34,32),"‹")){staffPage=(i+AcademicState.Faculty.Length-1)%AcademicState.Faculty.Length;facultyTab=0;}
        if(StepButton(new Rect(w-36,16,34,32),"›")){staffPage=(i+1)%AcademicState.Faculty.Length;facultyTab=0;}
        string[] tabs={"Досье","Нагрузка","Курсы"};
        for(int j=0;j<tabs.Length;j++)
            if(Button(new Rect(j*w/3,70,w/3-2,27),tabs[j],facultyTab==j,j==0 || member!=null && State.Level>=AcademicState.StaffLevel))facultyTab=j;
        if(facultyTab==1 && member!=null){DrawTeachingLoad(w,i,member);return;}
        if(facultyTab==2 && member!=null){DrawCourses(w,i,member);return;}
        Stars(3,108,AcademicState.Stars(i));
        Label(new Rect(83,103,w-84,22),"Игровой рейтинг   "+AcademicState.Stars(i)+" / 5",12,true);
        Label(new Rect(2,126,w-3,19),"Степень   ·   "+AcademicState.Degree(i),14,true);
        Label(new Rect(2,145,w-35,19),"Звание   ·   "+AcademicState.AcademicTitle(i),13);
        if(Button(new Rect(w-28,141,27,24),"?")){Desk(DeskTab.Guide);guidePage=3;return;}
        Label(new Rect(2,164,w-3,17),"Должность   ·   "+AcademicState.Position(i),13);
        Fill(new Rect(0,185,w,66),Mint,7);
        Label(new Rect(8,187,w-15,19),"Оклад   "+Price(AcademicState.DailySalary(i))+" / день",14,true);
        Label(new Rect(8,206,w-15,17),AcademicState.PreferredRoom(i),13);
        Label(new Rect(8,226,w-15,17),"В профильной аудитории    +"+Price(AcademicState.ProfilePremium(i))+" / студент",12,false,false,Slate);
        if(member==null){
            int cost=AcademicState.HirePrice(i);
            bool level=State.Level>=AcademicState.HireLevel(i);
            if(Button(new Rect(0,256,w,32),level?"Нанять за "+Price(cost):"Найм с уровня "+AcademicState.HireLevel(i),true,level && State.money>=cost))
                if(State.Hire(i))CampusSound.Play("buy");
        }else{
            Label(new Rect(2,255,w-116,33),"Стаж · "+member.lessons+" пар",13,true);
            if(Button(new Rect(w-114,254,114,34),"На карте",true))FindEmployee(facultyWalks[i]?.actor);
        }
    }
    void DrawTeachingLoad(float w,int id,TeacherProgress teacher)
    {
        var rooms=State.rooms.FindAll(r=>r.kind=="class");
        var owner=rooms.Find(r=>r.instructor==id);
        Label(new Rect(1,108,w-2,23),"Назначение    "+RoomCode(owner),15,true);
        Label(new Rect(1,136,w-2,19),"Оклад    "+Price(AcademicState.DailySalary(id))+" / день",13);
        if(rooms.Count==0)return;
        roomTarget=Mathf.Clamp(roomTarget,0,rooms.Count-1);
        var dest=rooms[roomTarget];
        if(StepButton(new Rect(0,168,33,32),"‹"))roomTarget=(roomTarget+rooms.Count-1)%rooms.Count;
        if(StepButton(new Rect(w-33,168,33,32),"›"))roomTarget=(roomTarget+1)%rooms.Count;
        Label(new Rect(37,168,w-74,32),RoomCode(dest),16,true,true);
        bool match=AcademicState.Fits(id,dest.id);
        Label(new Rect(1,208,w-2,19),(match?"По специальности":"Общий курс")+"   ·   "+Price(State.TuitionFor(dest,id))+" / студент",13,true,false,match?Teal:Slate);
        string action=dest==owner?"Уже назначен":dest.instructor<0?"Назначить на аудиторию":"Заменить "+AcademicState.Faculty[dest.instructor];
        string hold=State.AssignmentHold(dest,id);
        if(Button(new Rect(0,244,w,32),action,true,dest!=owner && lesson==null && !InTransit && hold.Length==0)){
            State.Assign(dest,id);CampusSound.Play("tap");if(IsInside)Rebuild();
        }
        if(dest!=owner && hold.Length>0)Label(new Rect(2,277,w-4,22),hold,12,false,false,Slate,true);
    }
    void DrawCourses(float w,int i,TeacherProgress t)
    {
        Label(new Rect(1,107,w-2,20),"Стаж   "+t.lessons+" пар    ·    +"+Price(AcademicState.PracticeBonus(t))+" / студент",13,true);
        Label(new Rect(1,130,w-2,20),"Надбавка за практику растёт после 6 и 18 пар.",12,false,false,Slate);
        int training=AcademicState.TrainPrice(t);
        if(training>=0){
            string course=t.grade==0?"Методика   ·   +6 500 ₽ за студента":"Планирование   ·   +6 500 ₽ за студента";
            Label(new Rect(1,156,w-2,20),course,13,true,false,Teal);
            if(Button(new Rect(0,182,w,30),"Обучить за "+Price(training),true,State.money>=training))
                if(State.Train(i))CampusSound.Play("upgrade");
        }else{
            Label(new Rect(0,162,w,31),"Планирование освоено · занятия автоматические",13,true);
        }
        if(t.grade==0)return;
        if(t.elective!=0){
            Label(new Rect(1,227,w-2,36),t.elective==1?"Наставничество   ·   +3 000 ₽ на любом курсе":"Практикум   ·   +8 500 ₽ в профильной аудитории",13,true,false,Teal,true);
            return;
        }
        Label(new Rect(1,218,w-2,19),"Один факультатив   ·   "+Price(AcademicState.ElectivePrice),13,true);
        float half=w*.5f;
        if(Button(new Rect(0,242,half-2,28),"Наставничество",false,State.money>=AcademicState.ElectivePrice))
            if(State.TakeElective(i,1))CampusSound.Play("upgrade");
        if(Button(new Rect(half+2,242,half-2,28),"Практикум",false,State.money>=AcademicState.ElectivePrice))
            if(State.TakeElective(i,2))CampusSound.Play("upgrade");
        Label(new Rect(0,273,half,20),"+3 000 ₽ всегда",12,false,true,Slate);
        Label(new Rect(half,273,half,20),"+8 500 ₽ по профилю",12,false,true,Slate);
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
        Amount(w,55,"Учебные занятия",book.tuition);
        Amount(w,76,"Продажа обедов",book.meals);
        Amount(w,97,"Рейсы у пруда",book.marina);
        Amount(w,116,"Инженерные контракты",book.engineering);
        Amount(w,135,"Гранты за задачи",book.grants);
        Amount(w,154,"Закупка еды",-book.food);
        Amount(w,173,"Открытия и оснащение",-book.construction);
        Amount(w,192,"Найм и курсы",-book.personnel);
        Amount(w,211,"Обслуживание и заезды",-book.operations);
        Amount(w,230,"Выплачено зарплат",-book.wages);
        Fill(new Rect(0,251,w,25),Mint,5);
        Amount(w,254,"Итого в кассе",book.Closing,true);
        Label(new Rect(2,280,w-4,17),"Оклад за сутки    "+Price(State.DailyPayroll)+"   ·   Долг "+Money(State.unpaidPayroll)+" ₽",12,true);
        Label(new Rect(2,301,w-4,16),"Чистота "+State.Cleanliness+" / 100    ·    Тариф за пару "+(State.TeachingPenalty==0?"100%":"−"+State.TeachingPenalty+"%"),12,false,false,Slate);
        if(Button(new Rect(0,327,w,29),"Управление службой кампуса")){Desk(DeskTab.Closed);CampusServices.Show();}
    }
}
