using System;
using System.Collections.Generic;

internal enum CashLine { Tuition, Meals, Marina, Food, Construction, Personnel, Operations, Wages, Grant, Engineering, LevelGrant }

[Serializable] internal sealed class CampusDay
{
    public int day;
    public long opening, tuition, meals, marina, engineering, food, construction, personnel, operations, teachingCosts, wages, grants;
    public long scholarships, scholarshipReimbursements, levelGrants;
    public int levelSkillPoints;
    public long Income => tuition+meals+marina+engineering+grants+levelGrants+scholarshipReimbursements;
    public long Expenses => food+construction+personnel+operations+teachingCosts+wages+scholarships;
    public long Closing => opening+Income-Expenses;
}

internal sealed partial class AcademicState
{
    public List<CampusDay> ledger = new List<CampusDay>();
    public long unpaidPayroll;
    public bool unlimitedBudget;
    [NonSerialized] internal int receiptFrame=-1;
    [NonSerialized] internal long receiptSum;
    [NonSerialized] internal CashLine receiptSource;
    [NonSerialized] internal float receiptUntil;
    public int FacultyPayroll {
        get { int total=0;foreach(var teacher in staff)total+=MonthlySalary(teacher.faculty);return total; }
    }
    public int MonthlyPayroll => Get(FirstRoom)==null ? 0 : FacultyPayroll+CleanerPayroll+GuardPayroll+MedicSalary;
    internal long NextPayrollDay => NextMonthBoundary(CurrentDay.day);

    public CampusDay CurrentDay {
        get {
            if(ledger==null)ledger=new List<CampusDay>();
            if(ledger.Count==0)ledger.Add(new CampusDay {day=Math.Max(1,CampusClock.DayIndex),opening=money});
            return ledger[ledger.Count-1];
        }
    }

    // Only the simulated campus calendar incurs wages. Previous saves start accounting on the day of migration.
    public void AdvanceFinancialDay(int day)
    {
        if(day<1)return;
        if(ledger==null || ledger.Count==0){
            ledger=new List<CampusDay>{new CampusDay{day=day,opening=money}};
            Save();return;
        }
        int prior=CurrentDay.day;
        if(day<=prior)return;
        // Keep recent daily reports and settle the obligations in calendar order.
        int archiveThrough=day-7;
        if(archiveThrough>prior)AdvanceArchivedDays(archiveThrough);
        while(CurrentDay.day<day){
            int previous=CurrentDay.day;
            BeginFinanceDay(previous+1,previous);
        }
        Save();
    }

    void AdvanceArchivedDays(int through)
    {
        int cursor=CurrentDay.day;
        while(ScholarshipNeedsCatchup && NextMonthBoundary(cursor)<=through){
            int next=(int)NextMonthBoundary(cursor);
            ledger.Clear();
            BeginFinanceDay(next,cursor);
            cursor=next;
            long quote=ScholarshipQuote(ScholarshipPlan);
            if((quote==0 || money<quote) && TotalScholarshipReceivable==0){
                // No revenue enters during catch-up, so an uncovered plan cannot recover
                // before the most recent year's worth of statements.
                int resume=through-ScholarshipMonthsPerYear*CampusDaysPerMonth;
                if(resume>cursor){
                    ledger.Clear();
                    BeginFinanceDay(resume,cursor);
                    cursor=resume;
                }
            }
        }
        if(through>cursor){
            ledger.Clear();
            BeginFinanceDay(through,cursor);
        }
    }

    void BeginFinanceDay(int day,int previousDay)
    {
        ledger.Add(new CampusDay{day=day,opening=money});
        if(ledger.Count>7)ledger.RemoveAt(0);
        int months=CampusMonthAt(day)-CampusMonthAt(previousDay);
        if(months>0)AccruePayroll((long)MonthlyPayroll*months);
        AdvanceScholarships(day);
    }

    void AccruePayroll(long wages)
    {
        if(unlimitedBudget || wages<=0)return;
        unpaidPayroll+=Math.Min(wages,long.MaxValue-unpaidPayroll);
        PayOwedWages(wages);
    }
    long PayOwedWages(long limit)
    {
        if(unlimitedBudget || unpaidPayroll<=0 || money<=0 || limit<=0)return 0;
        long payment=Math.Min(limit,Math.Min(unpaidPayroll,money));
        CurrentDay.wages+=payment;money-=payment;unpaidPayroll-=payment;
        return payment;
    }
    public void Receive(CashLine line,int rubles) => RecordIncome(line,rubles,0);
    internal void ReceiveTuition(int revenue,int deliveryCost) => RecordIncome(CashLine.Tuition,revenue,deliveryCost);

    void RecordIncomeStreams(CampusDay day)
    {
        int sources=(day.tuition>0?1:0)+(day.meals>0?1:0)+(day.marina>0?1:0)+(day.engineering>0?1:0);
        bestDailyIncomeStreams=Math.Max(bestDailyIncomeStreams,sources);
    }

    void RecordIncome(CashLine line,int rubles,int teachingCost)
    {
        long accepted=Math.Min(rubles,long.MaxValue-money);
        if(accepted<=0)return;
        var book=CurrentDay;
        switch(line){
            case CashLine.Grant:book.grants+=accepted;break;
            case CashLine.LevelGrant:book.levelGrants+=accepted;break;
            case CashLine.Tuition:book.tuition+=accepted;break;
            case CashLine.Meals:book.meals+=accepted;break;
            case CashLine.Marina:book.marina+=accepted;break;
            case CashLine.Engineering:book.engineering+=accepted;break;
            default:throw new ArgumentOutOfRangeException(nameof(line));
        }
        if(line is not (CashLine.Grant or CashLine.LevelGrant)){
            earnedRevenue+=Math.Min(accepted,long.MaxValue-earnedRevenue);
            RecordIncomeStreams(book);
        }
        long expense=Math.Min(accepted,teachingCost);
        book.teachingCosts+=expense;
        long net=accepted-expense;
        money+=net;
        // Rebuild working capital while the previous payroll debt is recovered from new receipts.
        long lateWages=PayOwedWages(net*CampusEconomy.Data.payrollRecoveryPercent/100);
        if(receiptFrame!=UnityEngine.Time.frameCount || receiptSource!=line)receiptSum=0;
        receiptSum+=net-lateWages;
        receiptFrame=UnityEngine.Time.frameCount;receiptSource=line;receiptUntil=UnityEngine.Time.unscaledTime+4f;
    }
    bool Spend(CashLine line,int cost)
    {
        if(!CanAfford(cost))return false;
        if(unlimitedBudget)return true;
        var book=CurrentDay;
        switch(line){
            case CashLine.Food:book.food+=cost;break;
            case CashLine.Construction:book.construction+=cost;break;
            case CashLine.Personnel:book.personnel+=cost;break;
            case CashLine.Operations:book.operations+=cost;break;
            default:throw new ArgumentOutOfRangeException(nameof(line));
        }
        money-=cost;return true;
    }
    internal bool CanAfford(int cost) => cost>=0 && (unlimitedBudget || money>=cost);
    internal bool PurchaseLevel(int level)=>unlimitedBudget || Level>=level;
    internal bool CampusPurchasesReady=>unlimitedBudget || Get(FirstRoom)!=null;

    internal void SetUnlimitedBudget(bool unlimited)
    {
        unlimitedBudget=unlimited;
        Save();
    }

    public bool ChargeOperations(int cost) => Spend(CashLine.Operations,cost);
}
