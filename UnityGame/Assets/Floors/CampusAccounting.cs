using UnityEngine;

public sealed partial class CampusFloors
{
    static readonly Color AccountingInk=new Color32(45,48,75,255),
        AccountingTeal=new Color32(20,103,103,255), AccountingMuted=new Color32(221,230,218,255),
        AccountingIssue=new Color32(140,67,48,255), AccountingIssueFill=new Color32(252,228,203,255);
    bool financeScholarships;
    int reportBack;
    GUISkin deskScrollSkin;

    float FinanceContentHeight=>financeScholarships?592+43*Mathf.Max(1,State.scholarshipStatements?.Count??0):600;
    static string Rubles(long amount)=>Money(amount)+" ₽";

    GUISkin DeskScrollSkin(GUISkin original)
    {
        if(deskScrollSkin)return deskScrollSkin;
        deskScrollSkin=Instantiate(original);
        deskScrollSkin.hideFlags=HideFlags.HideAndDontSave;
        SetScrollColor(deskScrollSkin.verticalScrollbar,AccountingMuted);
        SetScrollColor(deskScrollSkin.verticalScrollbarThumb,AccountingTeal);
        return deskScrollSkin;
    }

    static void SetScrollColor(GUIStyle style,Color color)
    {
        var pixel=new Texture2D(1,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
        pixel.SetPixel(0,0,color);pixel.Apply(false,true);
        style.fixedWidth=10;
        style.border=new RectOffset();style.margin=new RectOffset();
        style.normal.background=style.hover.background=style.active.background=style.focused.background=pixel;
    }

    void DrawFinanceTabs(Rect row)
    {
        float half=(row.width-8)*.5f;
        if(AccountingTab(new Rect(row.x,row.y,half,row.height),"Ведомость",CampusIcon.Wallet,!financeScholarships)){
            financeScholarships=false;guideScroll=Vector2.zero;
        }
        if(AccountingTab(new Rect(row.x+half+8,row.y,half,row.height),"Стипендии",CampusIcon.Scholarship,financeScholarships)){
            financeScholarships=true;guideScroll=Vector2.zero;
        }
    }

    void DrawFinances(float w)
    {
        if(financeScholarships)DrawScholarships(w);else DrawDailyLedger(w);
    }

    bool AccountingTab(Rect r,string title,CampusIcon icon,bool active)
    {
        bool over=r.Contains(Event.current.mousePosition);
        CampusPalette.Tile(r,active?AccountingTeal:over?CampusPalette.Mint:AccountingMuted);
        Color color=active?Cream:AccountingInk;
        CampusPalette.Icon(new Rect(r.x+4,r.center.y-13,26,26),icon);
        Label(new Rect(r.x+34,r.y,r.width-38,r.height),title,r.width<110?12:14,true,false,color);
        return !active && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void Amount(float w,float y,string title,long rubles,bool strong=false)
    {
        Label(new Rect(8,y,w*.55f,20),title,13,strong,false,AccountingInk);
        Color color=rubles<0?AccountingIssue:AccountingTeal;
        CampusUI.Label(new Rect(w*.49f,y,w*.51f-9,20),Rubles(rubles),13,color,strong,TextAnchor.MiddleRight);
    }

    void DrawDailyLedger(float w)
    {
        var now=State.CurrentDay;
        reportBack=Mathf.Clamp(reportBack,0,State.ledger.Count-1);
        if(Button(new Rect(0,0,40,33),"‹",false,reportBack+1<State.ledger.Count))reportBack++;
        if(Button(new Rect(w-40,0,40,33),"›",false,reportBack>0))reportBack--;
        var book=State.ledger[State.ledger.Count-1-reportBack];
        Label(new Rect(45,0,w-90,33),"День "+book.day+(book==now?" · сегодня":""),16,true,true);
        Fill(new Rect(0,41,w,31),AccountingMuted,7);
        Amount(w,47,"На начало дня",book.opening,true);
        Label(new Rect(8,78,w-16,16),"Поступления",11,true,false,AccountingTeal);
        Amount(w,97,"Оплата занятий",book.tuition);
        Amount(w,117,"Продажа обедов",book.meals);
        Amount(w,137,"Рейсы у пруда",book.marina);
        Amount(w,157,"Инженерные контракты",book.engineering);
        Amount(w,177,"Гранты за задачи",book.grants);
        Amount(w,197,book.levelSkillPoints>0?"За уровни · +"+book.levelSkillPoints+" оч.":"Премии за уровни",book.levelGrants);
        Amount(w,217,"Возмещение стипендий",book.scholarshipReimbursements);
        Fill(new Rect(0,245,w,1),Trim,0);
        Label(new Rect(8,250,w-16,16),"Расходы",11,true,false,AccountingIssue);
        Amount(w,268,"Расходы на пары",-book.teachingCosts);
        Amount(w,288,"Закупка еды",-book.food);
        Amount(w,308,"Открытия и оснащение",-book.construction);
        Amount(w,328,"Найм и курсы",-book.personnel);
        Amount(w,348,"Кампус и заезды",-book.operations);
        Amount(w,368,"Оклады",-book.wages);
        Amount(w,388,"Стипендии",-book.scholarships);
        Fill(new Rect(0,415,w,30),AccountingMuted,7);
        Amount(w,420,"Остаток бюджета",book.Closing,true);
        Label(new Rect(7,452,w-14,18),"Оклады в месяц · "+Price(State.MonthlyPayroll),11,true);
        Label(new Rect(7,471,w-14,18),"Выплата в день "+State.NextPayrollDay+"   ·   Долг "+Rubles(State.unpaidPayroll),11,true);
        string note=State.unpaidPayroll>0?"До "+CampusEconomy.Data.payrollRecoveryPercent+"% новых поступлений идёт на погашение долга.":
            "Чистота "+State.Cleanliness+" / 100 · Тариф за пару "+(100-State.TeachingPenalty)+"%";
        Label(new Rect(7,490,w-14,31),note,11,false,false,Slate,true);
        if(Button(new Rect(0,526,w,36),"Управление службой кампуса")){
            Desk(DeskTab.Closed);CampusServices.Show();
        }
    }

    void DrawScholarships(float w)
    {
        int month=State.ScholarshipMonth,plan=State.ScholarshipPlan;
        int students=State.ScholarshipEnrolment(),recipients=State.ScholarshipRecipientCount(plan);
        long quote=State.ScholarshipQuote(plan);
        var statement=State.LastScholarship;
        Fill(new Rect(0,0,w,92),AccountingInk,9);
        CampusPalette.Icon(new Rect(13,15,20,20),CampusIcon.Calendar);
        Label(new Rect(41,9,w-54,24),"Расчётный месяц "+AcademicState.ScholarshipMonthOfYear(month)+" / "+AcademicState.ScholarshipMonthsPerYear,15,true,false,Cream);
        Label(new Rect(41,32,w-53,18),"Год "+AcademicState.ScholarshipYearOf(month)+" · месяц = "+AcademicState.CampusDaysPerMonth+" учебных дня",11,false,false,Gold);
        DrawScholarshipYear(new Rect(13,58,w-26,5),month);
        Label(new Rect(13,68,w-26,16),"Выплата утром в день "+State.NextScholarshipDay,12,true,false,Cream);

        float half=(w-8)*.5f;
        FinanceMetric(new Rect(0,101,half,63),"Следующая выплата",Rubles(quote),recipients+" / "+students+" студентов");
        FinanceMetric(new Rect(half+8,101,half,63),"К возмещению",Rubles(State.TotalScholarshipReceivable),"Годовая сверка · день "+State.NextScholarshipRefundDay);
        Label(new Rect(2,175,w-4,24),"Программа выплат",16,true);
        for(int p=0;p<AcademicState.ScholarshipPlanCount;p++){
            var row=new Rect(0,205+49*p,w,43);
            if(ScholarshipPlanRow(row,p,p==plan)){
                State.SetScholarshipPlan(p);CampusSound.Play("tap");
                plan=p;quote=State.ScholarshipQuote(p);
            }
        }
        DrawScholarshipStatus(new Rect(0,406,w,77),plan,quote,students);
        int leaguePoints=State.ScholarshipLeagueScore;
        string status=leaguePoints>0?"Охват последней выплаты · "+statement.recipients+" чел.":"Баллы начисляются после выплаты";
        Fill(new Rect(0,489,w,30),leaguePoints>0?new Color32(209,235,215,255):AccountingMuted,7);
        Label(new Rect(8,489,w-106,30),status,11,true,false,AccountingInk);
        CampusUI.Label(new Rect(w-95,489,87,30),"+"+leaguePoints+" к лиге",12,AccountingTeal,true,TextAnchor.MiddleRight);
        Label(new Rect(2,527,w-4,22),"История выплат",15,true);
        var statements=State.scholarshipStatements;
        if(statements==null || statements.Count==0){
            Label(new Rect(2,552,w-4,25),"Первая ведомость появится после расчёта.",12,false,false,Slate,true);
            return;
        }
        for(int row=0;row<statements.Count;row++)
            DrawScholarshipStatement(new Rect(0,553+row*43,w,40),statements[statements.Count-1-row],row);
    }

    void DrawScholarshipYear(Rect r,int month)
    {
        int completed=AcademicState.ScholarshipMonthOfYear(month)-1;
        float segment=r.width/AcademicState.ScholarshipMonthsPerYear;
        for(int i=0;i<AcademicState.ScholarshipMonthsPerYear;i++)
            Fill(new Rect(r.x+i*segment,r.y,segment-2,r.height),i<completed?CampusPalette.Mint:i==completed?Gold:CampusPalette.Quiet,2);
    }

    void FinanceMetric(Rect r,string title,string value,string detail)
    {
        Fill(r,AccountingMuted,7);
        Label(new Rect(r.x+9,r.y+5,r.width-18,15),title,11,true,false,AccountingInk);
        Label(new Rect(r.x+9,r.y+20,r.width-18,22),value,r.width>135?17:15,true,false,AccountingTeal);
        Label(new Rect(r.x+9,r.y+43,r.width-18,15),detail,10,false,false,AccountingInk);
    }

    bool ScholarshipPlanRow(Rect r,int plan,bool selected)
    {
        bool hover=r.Contains(Event.current.mousePosition);
        Fill(r,selected?new Color32(187,231,209,255):hover?AccountingMuted:new Color32(249,239,216,255),7);
        Fill(new Rect(r.x+10,r.y+12,18,18),selected?AccountingTeal:Trim,9);
        if(selected)Fill(new Rect(r.x+15,r.y+17,8,8),Cream,4);
        var label=new Rect(r.x+37,r.y+3,r.width-117,21);
        Label(label,AcademicState.ScholarshipPlanNames[plan],14,true,false,AccountingInk);
        string condition=plan==0?"Приостановить программу":State.ScholarshipCoverage(plan)+" из "+AcademicState.GroupSize+" студентов";
        Label(new Rect(label.x,r.y+22,r.width-117,17),condition,11,false,false,Slate);
        if(plan>0){
            CampusUI.Label(new Rect(r.xMax-91,r.y+4,81,20),Rubles(State.ScholarshipRate(plan)),13,AccountingTeal,true,TextAnchor.MiddleRight);
            CampusUI.Label(new Rect(r.xMax-91,r.y+23,81,15),"на студента",10,Slate,false,TextAnchor.MiddleRight);
        }
        return !selected && GUI.Button(r,GUIContent.none,GUIStyle.none);
    }

    void DrawScholarshipStatus(Rect r,int plan,long quote,int students)
    {
        bool shortfall=plan>0 && quote>State.money;
        bool missed=State.ScholarshipFundingIssue==ScholarshipIssue.Unfunded;
        bool issue=shortfall || missed;
        Fill(r,issue?AccountingIssueFill:AccountingMuted,7);
        string title=students==0?"Сначала откройте аудиторию":shortfall?"Для выплаты не хватает "+Rubles(quote-State.money):
            missed?"Последняя выплата пропущена":plan>0?"Средств на выплату достаточно":"Стипендии приостановлены";
        Label(new Rect(r.x+9,r.y+4,r.width-18,22),title,r.width<300?12:14,true,false,issue?AccountingIssue:AccountingTeal);
        string detail=issue?"При нехватке денег месяц пропускается. Выплаченные суммы возмещаются полностью после годовой сверки.":
            "В конце года государство возвращает всё, что было выплачено студентам. Регулярность повышает довольство и рейтинг.";
        if(State.unlimitedBudget && shortfall)detail="Стипендии оплачиваются из фактического бюджета даже в песочнице.";
        Label(new Rect(r.x+9,r.y+25,r.width-18,43),detail,12,false,false,AccountingInk,true);
    }

    void DrawScholarshipStatement(Rect r,ScholarshipStatement statement,int row)
    {
        if(row%2==0)Fill(r,AccountingMuted,5);
        Label(new Rect(r.x+8,r.y+1,r.width*.49f,20),"Год "+AcademicState.ScholarshipYearOf(statement.month)+" · месяц "+AcademicState.ScholarshipMonthOfYear(statement.month),11,true,false,AccountingInk);
        Label(new Rect(r.x+8,r.y+20,r.width*.49f,17),AcademicState.ScholarshipPlanNames[statement.plan],10,false,false,Slate);
        string result=statement.paid>0?Rubles(statement.paid)+" · "+statement.recipients+" чел.":statement.planned>0?"Не оплачено":"Без выплат";
        Color color=statement.paid>0?AccountingTeal:statement.planned>0?AccountingIssue:Slate;
        var right=new Rect(r.x+r.width*.42f,r.y+(statement.reimbursed>0?1:10),r.width*.58f-8,20);
        CampusUI.Label(right,result,11,color,true,TextAnchor.MiddleRight);
        if(statement.reimbursed>0){
            right.y+=18;
            CampusUI.Label(right,"Возврат +"+Rubles(statement.reimbursed),10,AccountingTeal,true,TextAnchor.MiddleRight);
        }
    }
}
