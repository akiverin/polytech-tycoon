using System;
using System.Collections.Generic;

internal enum SecurityUpgrade { Turnstiles, HandheldDetectors, DetectorGate, Sirens, FireSafety, Cameras, Perimeter, Checkpoint }

[Serializable] internal sealed class GuardContract
{
    public int grade;
}

internal sealed partial class AcademicState
{
    internal const string CloakroomId="1-1-service", SecurityOfficeId="1-1-security";
    internal const int BaseSecurity=28;
    internal static readonly string[] GuardNames={"А. Савельев","И. Миронова","С. Руднев"};
    internal static readonly SecurityUpgrade[] SecurityUpgrades=(SecurityUpgrade[])Enum.GetValues(typeof(SecurityUpgrade));
    static readonly int[] SecurityPrices={390000,290000,870000,720000,1600000,1180000};
    static readonly int[] SecurityGains={7,5,9,5,12,4,16,7};
    internal static readonly string[] SecurityNames={"Турникеты","Ручные металлодетекторы","Рамка металлодетектора","Сирены оповещения","Пожарная безопасность","Камеры в вестибюле","Ограда кампуса","Пост на въезде"};

    public List<GuardContract> guardRoster=new();
    public int securityEquipment;

    internal int Guards=>guardRoster?.Count??0;
    internal int GuardHirePrice=>95000+55000*Guards;
    internal static int GuardSalary(int grade)=>8000+2000*grade;
    internal static int GuardTrainingPrice(int grade)=>grade switch {0=>130000,1=>270000,_=>-1};
    internal int GuardPayroll
    {
        get
        {
            int amount=0;
            if(guardRoster!=null)
                foreach(var guard in guardRoster)amount+=GuardSalary(guard.grade);
            return amount;
        }
    }

    internal int SecurityScore
    {
        get
        {
            int score=BaseSecurity;
            if(guardRoster!=null)
                foreach(var guard in guardRoster)score+=6+2*Math.Clamp(guard.grade,0,2);
            foreach(var upgrade in SecurityUpgrades)
                if(HasSecurity(upgrade))score+=SecurityGain(upgrade);
            return Math.Min(100,score);
        }
    }

    internal int SecurityComfort=>
        Math.Clamp((SecurityScore-42)/3,-4,12)+CloakroomComfort(Get(CloakroomId));

    internal static int CloakroomComfort(RoomProgress room)=>room==null?0:3+2*room.interior+room.equipment;
    internal static int CoatCapacity(int equipmentTier)=>18+12*equipmentTier;
    internal bool HasSecurity(SecurityUpgrade upgrade)=>(securityEquipment & (1<<(int)upgrade))!=0;
    internal static int SecurityPrice(SecurityUpgrade upgrade)=>upgrade switch {
        SecurityUpgrade.Perimeter=>CampusEconomy.Data.perimeterPrice,
        SecurityUpgrade.Checkpoint=>CampusEconomy.Data.checkpointPrice,
        _=>SecurityPrices[(int)upgrade]
    };
    internal static int SecurityGain(SecurityUpgrade upgrade)=>SecurityGains[(int)upgrade];

    internal string GuardRequirement=>!CampusPurchasesReady?"Сначала откройте 1301":ActivitySkillRequirement(CampusSkill.Guards);

    internal string SecurityRequirement(SecurityUpgrade upgrade)
    {
        if(!CampusPurchasesReady)return "Сначала откройте 1301";
        bool outside=upgrade is SecurityUpgrade.Perimeter or SecurityUpgrade.Checkpoint;
        string locked=ActivitySkillRequirement(outside?CampusSkill.Security:CampusSkill.Guards);
        if(locked!=null)return locked;
        if(upgrade==SecurityUpgrade.Checkpoint && !HasSecurity(SecurityUpgrade.Perimeter))return "Сначала нужна ограда";
        if(unlimitedBudget)return null;
        if(Guards==0)return "Нужен охранник";
        return upgrade switch {
            SecurityUpgrade.DetectorGate when !HasSecurity(SecurityUpgrade.Turnstiles) => "Нужны турникеты",
            SecurityUpgrade.FireSafety when !HasSecurity(SecurityUpgrade.Sirens) => "Нужны сирены",
            _=>null
        };
    }

    internal bool HireGuard()
    {
        if(GuardRequirement!=null || Guards>=GuardNames.Length || !Spend(CashLine.Personnel,GuardHirePrice))return false;
        guardRoster??=new();
        guardRoster.Add(new GuardContract());
        Save();
        return true;
    }

    internal bool TrainGuard(int index)
    {
        if(GuardRequirement!=null || index<0 || index>=Guards)return false;
        var guard=guardRoster[index];
        if(!Spend(CashLine.Personnel,GuardTrainingPrice(guard.grade)))return false;
        guard.grade++;
        Save();
        return true;
    }

    internal bool InstallSecurity(SecurityUpgrade upgrade)
    {
        if(HasSecurity(upgrade) || SecurityRequirement(upgrade)!=null ||
           !Spend(CashLine.Construction,SecurityPrice(upgrade)))return false;
        securityEquipment|=1<<(int)upgrade;
        Save();
        return true;
    }
}
