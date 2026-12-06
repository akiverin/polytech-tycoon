using System;
using UnityEngine;

internal enum CampusSkill
{
    Canteen, Transit, Park, CanteenService, CanteenMenu, Clinic, Bus, Tram,
    Parking, Security, Sport, Fishing, Marina, Engineering
}

internal readonly struct CampusSkillNode
{
    internal readonly CampusSkill Id, Branch;
    internal readonly CampusSkill? Prerequisite;
    internal readonly string Title, Description;

    internal CampusSkillNode(CampusSkill id,CampusSkill branch,CampusSkill? prerequisite,string title,string description)
    {
        Id=id;Branch=branch;Prerequisite=prerequisite;Title=title;Description=description;
    }
}

internal static class CampusSkillTree
{
    // The positions match the persisted enum values. Append future nodes without renumbering existing ones.
    internal static readonly CampusSkillNode[] Nodes={
        new(CampusSkill.Canteen,CampusSkill.Canteen,null,"Столовая","Открытие столовой в корпусе I и закупка первых порций."),
        new(CampusSkill.Transit,CampusSkill.Transit,null,"Остановки","Строительство остановок сокращает утренние опоздания."),
        new(CampusSkill.Park,CampusSkill.Park,null,"Лесной парк","Открытие парка повышает довольство кампуса."),
        new(CampusSkill.CanteenService,CampusSkill.Canteen,CampusSkill.Canteen,"Раздача и места","Ускорение выдачи обедов и расширение зала."),
        new(CampusSkill.CanteenMenu,CampusSkill.Canteen,CampusSkill.Canteen,"Меню столовой","Горячие обеды и десерты для продажи."),
        new(CampusSkill.Clinic,CampusSkill.Canteen,CampusSkill.Canteen,"Медпункт","Найм фельдшера и оснащение кабинета."),
        new(CampusSkill.Bus,CampusSkill.Transit,CampusSkill.Transit,"Автобусы","Запуск двух автобусных маршрутов."),
        new(CampusSkill.Tram,CampusSkill.Transit,CampusSkill.Bus,"Трамваи","Два трамвайных направления дополняют автобусы."),
        new(CampusSkill.Parking,CampusSkill.Transit,CampusSkill.Transit,"Парковка","Три места у корпуса I, когда основной парковки уже мало."),
        new(CampusSkill.Security,CampusSkill.Transit,CampusSkill.Parking,"Охрана въезда","Строительство ограды и поста охраны на въезде."),
        new(CampusSkill.Sport,CampusSkill.Park,CampusSkill.Park,"Спортплощадка","Строительство и развитие открытой спортплощадки."),
        new(CampusSkill.Fishing,CampusSkill.Park,CampusSkill.Park,"Рыболовный клуб","Открытие места для рыбалки у пруда."),
        new(CampusSkill.Marina,CampusSkill.Park,CampusSkill.Fishing,"Яхт-клуб","Открытие клуба, развитие флота и рейсы по пруду."),
        new(CampusSkill.Engineering,CampusSkill.Park,CampusSkill.Sport,"Инженерный полигон","Полигон и оплачиваемые контракты на испытания.")
    };

    internal static bool Valid(CampusSkill skill)=>(uint)skill<Nodes.Length;
    internal static int LevelSkillReward(int level)=>level==5 || level==10?2:1;
    internal static int LevelCashReward(int level)=>level<=1?0:20000+15000*(level-1);
}

internal sealed partial class AcademicState
{
    public int skillVersion, skillFlags, skillPoints=1, skillRewardedLevel=1;
    internal int SkillPoints=>skillPoints;
    [NonSerialized] internal int rewardFirstLevel,rewardLastLevel,rewardSkillPoints;
    [NonSerialized] internal long rewardLevelCash;
    [NonSerialized] internal float rewardLevelUntil;

    internal bool HasSkill(CampusSkill skill)=>CampusSkillTree.Valid(skill) && (skillFlags&(1<<(int)skill))!=0;

    internal string SkillRequirement(CampusSkill skill)
    {
        if(!CampusSkillTree.Valid(skill))return "Навык недоступен";
        if(HasSkill(skill))return "Навык изучен";
        var prerequisite=CampusSkillTree.Nodes[(int)skill].Prerequisite;
        if(prerequisite.HasValue && !HasSkill(prerequisite.Value))return "Сначала изучите «"+CampusSkillTree.Nodes[(int)prerequisite.Value].Title+"»";
        return SkillPoints>0?null:"Нет свободных очков навыков";
    }

    internal string ActivitySkillRequirement(CampusSkill skill)
        =>!CampusSkillTree.Valid(skill)?"Навык недоступен":HasSkill(skill)?null:"Нужен навык «"+CampusSkillTree.Nodes[(int)skill].Title+"»";

    internal bool BuySkill(CampusSkill skill)
    {
        if(SkillRequirement(skill)!=null)return false;
        skillFlags|=1<<(int)skill;
        skillPoints--;
        Save();
        return true;
    }

    void AwardLevelProgress(int level)
    {
        skillVersion=1;
        if(skillRewardedLevel>=level)return;
        int first=skillRewardedLevel+1,points=0,cash=0;
        for(int reached=first;reached<=level;reached++){
            points+=CampusSkillTree.LevelSkillReward(reached);
            cash+=CampusSkillTree.LevelCashReward(reached);
        }
        skillRewardedLevel=level;
        skillPoints+=points;
        var today=CurrentDay;
        today.levelSkillPoints+=points;
        long before=today.levelGrants;
        Receive(CashLine.LevelGrant,cash);
        if(Time.unscaledTime>=rewardLevelUntil){
            rewardFirstLevel=first;
            rewardLevelCash=0;
            rewardSkillPoints=0;
        }
        rewardLastLevel=level;
        rewardLevelCash+=today.levelGrants-before;
        rewardSkillPoints+=points;
        rewardLevelUntil=Time.unscaledTime+5.5f;
    }

    void RestoreSkills()
    {
        if(skillVersion>0)return;
        skillVersion=1;
        skillRewardedLevel=Level;
        int earned=0;
        for(int reached=1;reached<=skillRewardedLevel;reached++)earned+=CampusSkillTree.LevelSkillReward(reached);

        foreach(var room in rooms){
            if(room.kind!="canteen")continue;
            GrantOwnedSkill(CampusSkill.Canteen);
            if(room.service>0 || room.capacity>0)GrantOwnedSkill(CampusSkill.CanteenService);
            if(room.menu>0)GrantOwnedSkill(CampusSkill.CanteenMenu);
        }
        if(ClinicOnDuty || clinicEquipment>0)GrantOwnedSkill(CampusSkill.Clinic);
        if(TransitStage>0)GrantOwnedSkill(TransitStage==3?CampusSkill.Tram:TransitStage==2?CampusSkill.Bus:CampusSkill.Transit);
        if(extraParkingOwned)GrantOwnedSkill(CampusSkill.Parking);
        if(HasSecurity(SecurityUpgrade.Perimeter) || HasSecurity(SecurityUpgrade.Checkpoint))GrantOwnedSkill(CampusSkill.Security);
        if(parkLevel>0)GrantOwnedSkill(CampusSkill.Park);
        if(courtLevel>0)GrantOwnedSkill(CampusSkill.Sport);
        if(fishingLevel>0)GrantOwnedSkill(CampusSkill.Fishing);
        if(yachtLevel>0)GrantOwnedSkill(CampusSkill.Marina);
        if(engineeringLevel>0 || circuitDispatchBought)GrantOwnedSkill(CampusSkill.Engineering);

        int unlocked=0;
        foreach(var node in CampusSkillTree.Nodes)if(HasSkill(node.Id))unlocked++;
        skillPoints=Math.Max(0,earned-unlocked);
    }

    void GrantOwnedSkill(CampusSkill skill)
    {
        for(CampusSkill? id=skill;id.HasValue && !HasSkill(id.Value);id=CampusSkillTree.Nodes[(int)id.Value].Prerequisite)
            skillFlags|=1<<(int)id.Value;
    }
}
