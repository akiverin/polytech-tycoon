internal enum CampusVenue { Park, Court, Fishing, Marina, Circuit }

internal sealed partial class AcademicState
{
    public int parkLevel, engineeringLevel, engineeringTrials, commuteArrivals, commuteDepartures;
    public int courtLevel, fishingLevel;
    public int transitDay, transitArrived, transitDeparted, trialDay, trialsToday;
    public double trialReturn;
    public bool circuitDispatchBought, circuitDispatchPaused;
    internal const int DispatchPrice=8400000;
    internal bool AutomaticTrials=>engineeringLevel>=3 && circuitDispatchBought && !circuitDispatchPaused;

    internal bool ConfigureDispatch()
    {
        if(engineeringLevel<3)return false;
        if(circuitDispatchBought)circuitDispatchPaused=!circuitDispatchPaused;
        else{
            if(!Spend(CashLine.Construction,DispatchPrice))return false;
            circuitDispatchBought=true;
        }
        Save();
        return true;
    }

    internal void DispatchDueTrial()
    {
        // Spread the three contracts across the day; a manual start uses the same quota.
        if(AutomaticTrials && CanRunTrial && CampusClock.Hour>=9+TodayTrials*4)StartTrial();
    }

    internal const int RecreationUnlock=2, EngineeringUnlock=4;
    internal int ParkCost=>parkLevel switch {0=>260000,1=>480000,2=>850000,_=>-1};
    internal int CircuitCost=>engineeringLevel switch {0=>960000,1=>1480000,2=>2480000,_=>-1};
    internal int ParkComfort=>parkLevel*5;
    internal int TrialLimit=>engineeringLevel;
    internal int TrialAward=>engineeringLevel switch {1=>115000,2=>225000,3=>380000,_=>0};
    internal int TodayTrials=>trialDay==CampusClock.DayIndex?trialsToday:0;
    internal bool EngineeringReady=>Level>=EngineeringUnlock &&
        staff.Exists(t=>t.grade>=1) && rooms.Exists(r=>r.kind=="class" && r.equipment>=1);

    internal int RecreationComfort=>courtLevel*7+fishingLevel*6;
    internal int VenueTier(CampusVenue venue)=>venue switch {
        CampusVenue.Circuit=>engineeringLevel,CampusVenue.Court=>courtLevel,CampusVenue.Fishing=>fishingLevel,
        CampusVenue.Marina=>yachtLevel,_=>parkLevel
    };
    internal int VenueCost(CampusVenue venue)=>venue switch {
        CampusVenue.Circuit=>CircuitCost, CampusVenue.Marina=>YachtUpgradePrice,
        CampusVenue.Court=>courtLevel switch {0=>520000,1=>940000,2=>2240000,_=>-1},
        CampusVenue.Fishing=>fishingLevel switch {0=>430000,1=>790000,2=>1540000,_=>-1},
        _=>ParkCost
    };

    internal string VenueRequirement(CampusVenue venue)
    {
        if(VenueTier(venue)>0)return null;
        if(!CampusPurchasesReady)return "Сначала откройте 1301";
        var skill=venue switch {
            CampusVenue.Circuit=>CampusSkill.Engineering,CampusVenue.Court=>CampusSkill.Sport,
            CampusVenue.Fishing=>CampusSkill.Fishing,CampusVenue.Marina=>CampusSkill.Marina,
            _=>CampusSkill.Park
        };
        string locked=ActivitySkillRequirement(skill);
        if(locked!=null || unlimitedBudget)return locked;
        if(venue==CampusVenue.Circuit)return EngineeringReady?null:"Ур. 4, обученный педагог и оборудование 2/3";
        if(venue==CampusVenue.Park)return null;
        return Level>=RecreationUnlock?null:"Доступно с уровня "+RecreationUnlock;
    }

    internal bool VenueReady(CampusVenue venue)=>VenueRequirement(venue)==null;

    internal bool BuildProject(CampusVenue venue)
    {
        if(venue==CampusVenue.Marina)return UpgradeYacht();
        int cost=VenueCost(venue);
        if(!VenueReady(venue) || venue==CampusVenue.Circuit && trialReturn>0 || !Spend(CashLine.Construction,cost))return false;
        switch(venue){
            case CampusVenue.Circuit:engineeringLevel++;break;
            case CampusVenue.Court:courtLevel++;break;
            case CampusVenue.Fishing:fishingLevel++;break;
            default:parkLevel++;break;
        }
        Save();
        return true;
    }

    internal const int TrialDuration=22;
    internal bool CanRunTrial=>engineeringLevel>0 && trialReturn<=0 && TodayTrials<TrialLimit &&
        CampusClock.Hour>=8.6f && CampusClock.Hour<21f;
    internal bool StartTrial()
    {
        if(!CanRunTrial || (!AutomaticTrials && !Spend(CashLine.Operations,45000)))return false;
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
