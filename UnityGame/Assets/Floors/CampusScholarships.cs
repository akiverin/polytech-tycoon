using System;
using System.Collections.Generic;

internal enum ScholarshipIssue { None, Disabled, Pending, Unfunded }

[Serializable]
internal sealed class ScholarshipStatement
{
    public int month, plan, recipients;
    public long planned, paid, reimbursed;
}

internal sealed partial class AcademicState
{
    internal const int ScholarshipDaysPerMonth=3, ScholarshipMonthsPerYear=12;
    internal const int ScholarshipPlanCount=4;
    internal static readonly string[] ScholarshipPlanNames={"Без выплат","Адресная","Базовая","Расширенная"};

    public int scholarshipPlan, scholarshipClosedMonth, scholarshipPaidMonths, scholarshipStreak,
        scholarshipBestStreak, scholarshipWidestPayment, scholarshipReimbursedYears;
    public long scholarshipReceivable, scholarshipMaturedRefund;
    public List<ScholarshipStatement> scholarshipStatements=new();
    public List<int> scholarshipRecipients=new();

    int ScholarshipCalendarDay=>ledger!=null && ledger.Count>0?ledger[ledger.Count-1].day:Math.Max(1,CampusClock.DayIndex);
    internal static int ScholarshipMonthAt(int day)=>(Math.Max(1,day)-1)/ScholarshipDaysPerMonth+1;
    internal static int ScholarshipMonthOfYear(int month)=>(month-1)%ScholarshipMonthsPerYear+1;
    internal static int ScholarshipYearOf(int month)=>(month-1)/ScholarshipMonthsPerYear+1;
    internal int ScholarshipMonth=>ScholarshipMonthAt(ScholarshipCalendarDay);
    internal long NextScholarshipDay=>ScholarshipMonth*(long)ScholarshipDaysPerMonth+1;
    internal long NextScholarshipRefundDay=>ScholarshipYearOf(ScholarshipMonth)*(long)ScholarshipMonthsPerYear*ScholarshipDaysPerMonth+1;
    internal int ScholarshipPlan=>Math.Clamp(scholarshipPlan,0,ScholarshipPlanCount-1);
    internal long TotalScholarshipReceivable=>scholarshipReceivable+scholarshipMaturedRefund;
    internal int ScholarshipRate(int plan)=>CampusEconomy.Data.scholarshipRate[plan];
    internal int ScholarshipCoverage(int plan)=>CampusEconomy.Data.scholarshipCoverage[plan];
    internal ScholarshipStatement LastScholarship=>scholarshipStatements?.Count>0?scholarshipStatements[scholarshipStatements.Count-1]:null;
    ScholarshipStatement ActiveScholarship=>LastScholarship is { } statement && statement.month==ScholarshipMonth-1?statement:null;
    internal ScholarshipIssue ScholarshipFundingIssue=>ActiveScholarship?.paid>0?ScholarshipIssue.None:
        ScholarshipPlan==0?ScholarshipIssue.Disabled:
        ActiveScholarship?.planned>0?ScholarshipIssue.Unfunded:ScholarshipIssue.Pending;

    internal void SetScholarshipPlan(int plan)
    {
        if(plan<0 || plan>=ScholarshipPlanCount || ScholarshipPlan==plan)return;
        scholarshipPlan=plan;
        _=CurrentDay;
        Save();
    }

    internal int ScholarshipEnrolment()=>CountScholarshipRecipients(GroupSize);
    internal int ScholarshipRecipientCount(int plan)=>CountScholarshipRecipients(ScholarshipCoverage(plan));
    internal long ScholarshipQuote(int plan)=>ScholarshipRecipientCount(plan)*(long)ScholarshipRate(plan);

    int CountScholarshipRecipients(int slots)
    {
        int count=0;
        foreach(var room in rooms)
            if(room.kind=="class")count+=slots*(room.Enrolment/GroupSize);
        return count;
    }

    internal static bool StudentValuesScholarships(int profile)=>profile>=0 && (profile&7)!=7;

    internal int StudentScholarshipAmount(int profile)
        =>ActiveScholarship?.paid>0 && scholarshipRecipients?.BinarySearch(profile)>=0?ScholarshipRate(ActiveScholarship.plan):0;

    internal int StudentScholarshipMood(int profile)
    {
        if(!StudentValuesScholarships(profile))return 0;
        if(StudentScholarshipAmount(profile)>0)return 5+ActiveScholarship.plan*2;
        return ScholarshipFundingIssue switch {
            ScholarshipIssue.Disabled=>-4,
            ScholarshipIssue.Unfunded=>-6,
            ScholarshipIssue.Pending=>-2,
            _=>-1
        };
    }

    internal int ScholarshipHappiness
    {
        get {
            int enrolled=ScholarshipEnrolment();
            if(enrolled==0)return 0;
            if(ActiveScholarship is {paid:>0} paid)
                return -7+Math.Min(paid.recipients,enrolled)*(15+paid.plan*6)/enrolled;
            return ScholarshipFundingIssue switch {
                ScholarshipIssue.Disabled=>-12,
                ScholarshipIssue.Unfunded=>-16,
                _=>-8
            };
        }
    }

    internal int ScholarshipLeagueScore
    {
        get {
            int enrolled=ScholarshipEnrolment();
            if(enrolled==0 || ActiveScholarship is not {paid:>0} paid)return 0;
            return Math.Min(paid.recipients,enrolled)*(65+paid.plan*65)/enrolled+Math.Min(6,scholarshipStreak)*24;
        }
    }

    // Windows of the same size as the cohort's profile blocks keep a recipient stable on every route.
    void PopulateScholarshipRecipients(int covered)
    {
        scholarshipRecipients??=new();scholarshipRecipients.Clear();
        int group=0;
        foreach(var room in rooms){
            if(room.kind!="class")continue;
            for(int i=0;i<covered;i++){
                int profile=group*GroupSize+i;
                scholarshipRecipients.Add(profile);
                if(room.lectureHall)scholarshipRecipients.Add(profile+1000);
            }
            group++;
        }
        scholarshipRecipients.Sort();
    }

    internal static long NextScholarshipBoundary(int day)=>ScholarshipMonthAt(day)*(long)ScholarshipDaysPerMonth+1;
    bool ScholarshipNeedsCatchup=>ScholarshipPlan>0 || TotalScholarshipReceivable>0;

    void AdvanceScholarships(int day)
    {
        int closed=ScholarshipMonthAt(day)-1;
        bool settlement=closed>0 && (day-1)%ScholarshipDaysPerMonth==0 && closed>scholarshipClosedMonth;
        if(settlement){
            int count=ScholarshipRecipientCount(ScholarshipPlan);
            int rate=ScholarshipRate(ScholarshipPlan);
            long quote=count*(long)rate;
            var statement=new ScholarshipStatement {month=closed,plan=ScholarshipPlan,planned=quote};
            // Scholarships are a recurring cash obligation. Sandbox purchases never invent a state refund.
            if(quote>0 && money>=quote){
                PopulateScholarshipRecipients(ScholarshipCoverage(statement.plan));
                money-=quote;
                CurrentDay.scholarships+=quote;
                scholarshipReceivable+=quote;
                statement.paid=quote;statement.recipients=count;
                scholarshipPaidMonths++;
                scholarshipStreak=scholarshipClosedMonth==closed-1?scholarshipStreak+1:1;
                scholarshipBestStreak=Math.Max(scholarshipBestStreak,scholarshipStreak);
                scholarshipWidestPayment=Math.Max(scholarshipWidestPayment,count);
            }else{
                scholarshipRecipients?.Clear();
                scholarshipStreak=0;
            }
            scholarshipClosedMonth=closed;
            if(closed%ScholarshipMonthsPerYear==0){
                scholarshipMaturedRefund+=scholarshipReceivable;
                scholarshipReceivable=0;
            }
            statement.reimbursed=ApplyScholarshipRefund();
            if(statement.plan>0 || statement.reimbursed>0 || (scholarshipStatements?.Count??0)>0){
                scholarshipStatements??=new();
                scholarshipStatements.Add(statement);
                if(scholarshipStatements.Count>ScholarshipMonthsPerYear)scholarshipStatements.RemoveAt(0);
            }
        }else ApplyScholarshipRefund();
    }

    long ApplyScholarshipRefund()
    {
        if(scholarshipMaturedRefund<=0)return 0;
        long refund=Math.Min(scholarshipMaturedRefund,long.MaxValue-money);
        scholarshipMaturedRefund-=refund;
        money+=refund;
        CurrentDay.scholarshipReimbursements+=refund;
        if(scholarshipMaturedRefund==0)scholarshipReimbursedYears++;
        return refund;
    }
}
