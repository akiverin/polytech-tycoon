internal sealed partial class AcademicState
{
    public int parkLevel, engineeringLevel, engineeringTrials, commuteArrivals, commuteDepartures;
    public int transitDay, transitArrived, transitDeparted, trialDay, trialsToday;
    public double trialReturn;

    internal const int ParkUnlock=2, EngineeringUnlock=4;
    internal int ParkCost=>parkLevel switch {0=>260000,1=>480000,2=>850000,_=>-1};
    internal int CircuitCost=>engineeringLevel switch {0=>960000,1=>1480000,2=>2480000,_=>-1};
    internal int ParkComfort=>parkLevel*5;
    internal int TrialLimit=>engineeringLevel;
    internal int TrialAward=>engineeringLevel switch {1=>115000,2=>225000,3=>380000,_=>0};
    internal int TodayTrials=>trialDay==CampusClock.DayIndex?trialsToday:0;
    internal bool EngineeringReady=>Level>=EngineeringUnlock &&
        staff.Exists(t=>t.grade>=1) && rooms.Exists(r=>r.kind=="class" && r.equipment>=1);

    internal bool BuildProject(bool circuit)
    {
        int cost=circuit?CircuitCost:ParkCost;
        if((circuit?!EngineeringReady:Level<ParkUnlock) || trialReturn>0 && circuit || !Spend(CashLine.Construction,cost))return false;
        if(circuit)engineeringLevel++;else parkLevel++;
        Save();return true;
    }

    internal const int TrialDuration=22;
    internal bool CanRunTrial=>engineeringLevel>0 && trialReturn<=0 && TodayTrials<TrialLimit &&
        CampusClock.Hour>=8.6f && CampusClock.Hour<19.2f;
    internal bool StartTrial()
    {
        if(!CanRunTrial || !Spend(CashLine.Operations,45000))return false;
        trialsToday=TodayTrials;
        trialDay=CampusClock.DayIndex;trialReturn=CampusClock.OpenSeconds+TrialDuration;
        Save();return true;
    }

    internal void CompleteTrial()
    {
        if(trialReturn<=0 || trialReturn>CampusClock.OpenSeconds)return;
        trialReturn=0;engineeringTrials++;
        if(trialDay==CampusClock.DayIndex)trialsToday++;
        else {trialDay=CampusClock.DayIndex;trialsToday=0;}
        Receive(CashLine.Engineering,TrialAward);
        Save();
    }

    internal void CreditTransit(int bit,bool morning)
    {
        if(transitDay!=CampusClock.DayIndex){
            transitArrived=transitDeparted=0;
            transitDay=CampusClock.DayIndex;
        }
        ref int ledger=ref (morning?ref transitArrived:ref transitDeparted);
        if((ledger&bit)!=0)return;
        ledger|=bit;
        if(morning)commuteArrivals++;else commuteDepartures++;
        Save();
    }
}
