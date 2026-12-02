using System;
using UnityEngine;

internal sealed partial class AcademicState
{
    // Unlocks use the university's lifetime progress. The league separately compares this institution to rivals.
    public int bestUniversityLevel, bestLeagueRank, legacyExperienceCredit;
    static readonly int[] LevelMarks={0,46,105,185,285,420,600,820,1100,1450,1890,2440};
    static readonly string[] LevelNames={
        "Первая кафедра","Учебный кампус","Городской кампус","Инженерный университет",
        "Научная школа","Сеть факультетов","Университетский округ","Научный центр","Лидер округа",
        "Столичный ориентир","Академический флагман","Университет будущего"
    };
    static readonly string[] LevelUnlocks={
        "Первый поток и базовые сервисы",
        "Второй поток, найм, лесной парк и яхт-клуб",
        "Звуковая студия и больше штатных должностей",
        "Инженерный полигон и мастерская робототехники",
        "Кампусные гранты · +5% к наградам",
        "Научные гранты · +10% к наградам за задачи",
        "Спонсорские гранты · +15% к наградам",
        "Университетские гранты · +20% к наградам",
        "Межвузовские гранты · +25% к наградам",
        "Столичные гранты · +30% к наградам",
        "Исследовательские гранты · +35% к наградам",
        "Программа флагманских грантов · +40% к наградам"
    };

    sealed class LeagueRival
    {
        internal readonly string Name;
        readonly int baseline,growth,code;

        internal LeagueRival(string name,int baseline,int growth,int code)
        {
            Name=name;this.baseline=baseline;this.growth=growth;this.code=code;
        }

        internal int Score(int day)
        {
            int age=Math.Clamp(day-1,0,180);
            int focusWeek=age/7;
            int surge=focusWeek==0?0:((focusWeek+code)*13)%37+(code%3)*8;
            return baseline+growth*Math.Min(age,21)+growth*Math.Max(0,age-21)/5+surge;
        }
    }

    static readonly LeagueRival[] Opponents={
        new("Воробьёвская академия наук и сроков",2290,9,0),
        new("Институт городской мысли на Садовом",1810,7,1),
        new("Басманный институт болтов",1570,12,2),
        new("Таганская школа проектных искусств",1180,5,3),
        new("Хамовническая школа цифровых ремёсел",975,7,4),
        new("Заречный институт точных дел",760,6,5),
        new("Сокольническая академия практики",495,4,6),
        new("Бульварное училище прикладных наук",215,3,7),
    };

    internal readonly struct Standing
    {
        internal readonly string Name;
        internal readonly int Points;
        internal readonly bool Player;

        internal Standing(string name,int points,bool player=false)
        {
            Name=name;Points=points;Player=player;
        }
    }

    internal int Experience
    {
        get
        {
            long score=legacyExperienceCredit+Math.Min(24,lessons)*6+Math.Clamp(lessons-24,0,96)*3L+Math.Max(0,lessons-120);
            score+=UpgradedFacilities+Education+8*(StudyGroups-1)+Math.Max(0,staff.Count-1)*4;
            foreach(var teacher in staff)score+=4*teacher.grade;
            score+=parkLevel*13L+courtLevel*14L+fishingLevel*10L+yachtLevel*8L+engineeringLevel*27L+Math.Min(24,engineeringTrials)*3L;
            score+=Math.Min(400,earnedRevenue/180000)+Math.Min(1200,Math.Max(0,earnedRevenue-72000000)/900000);
            return (int)Math.Clamp(score,0,int.MaxValue);
        }
    }

    int UpgradedFacilities
    {
        get
        {
            int score=0;
            foreach(var room in rooms)
                score+=(room.kind=="wc"?9+8*room.interior:6+3*room.capacity+5*room.interior)+6*room.equipment+5*(room.service+room.menu);
            return score;
        }
    }

    static int LevelForExperience(int points)
    {
        int level=1;
        while(level<LevelMarks.Length && points>=LevelMarks[level])level++;
        return level;
    }

    public int Level=>Math.Max(LevelForExperience(Experience),Math.Clamp(bestUniversityLevel,1,LevelMarks.Length));
    internal string LevelName=>LevelNames[Level-1];
    internal int NextLevelAt=>Level<LevelMarks.Length?LevelMarks[Level]:0;
    internal string NextLevelIncludes=>Level<LevelMarks.Length?LevelUnlocks[Level]:"Новые цели и место в лиге";
    internal bool IsTopLevel=>Level>=LevelMarks.Length;
    internal float LevelProgress
    {
        get
        {
            if(IsTopLevel)return 1;
            int level=Level,start=LevelMarks[level-1],end=LevelMarks[level];
            return Mathf.InverseLerp(start,end,Experience);
        }
    }

    // Existing campuses keep access they had previously earned. Future saves record their highest tier.
    internal void RestoreUniversityLevel()
    {
        if(bestUniversityLevel>0)return;
        long previous=(long)lessons*6+UpgradedFacilities+yachtLevel*8L+Math.Max(0,staff.Count-1)*4;
        foreach(var teacher in staff)previous+=4*teacher.grade;
        previous+=(Happiness-40)/2+Education+earnedRevenue/120000+8*(StudyGroups-1);
        bestUniversityLevel=(int)Math.Clamp(1+previous/50,1,LevelMarks.Length);
        legacyExperienceCredit=Math.Max(0,LevelMarks[bestUniversityLevel-1]-Experience);
    }

    internal void RecordUniversityProgress()
    {
        bestUniversityLevel=Level;
        bestLeagueRank=LeagueBest;
    }

    internal int LeagueBest=>bestLeagueRank>0?Math.Min(bestLeagueRank,Rank):Rank;
    internal int GoalAward(CampusGoal task)=>task.Reward*
        (task.Id=="room-1301" || task.Id=="first-bell"?100:CampusEconomy.Data.milestoneGrantPercent)/100;

    internal int CountRooms(Predicate<RoomProgress> included)
    {
        int count=0;
        foreach(var room in rooms)if(included(room))count++;
        return count;
    }

    internal int ClassroomCount=>CountRooms(room=>room.kind=="class");

    internal int LeagueScore
    {
        get
        {
            int curriculum=Education*11+Math.Min(120,lessons)*2;
            int comfort=Math.Max(0,Happiness-30)*5;
            int finances=(int)Math.Min(700,earnedRevenue/180000);
            int space=ClassroomCount*23+UpgradedFacilities*2+Math.Max(0,StudyGroups-1)*30;
            int projects=engineeringLevel*42+Math.Min(24,engineeringTrials)*13+parkLevel*11+courtLevel*16+fishingLevel*12+yachtLevel*14;
            int security=Math.Max(0,SecurityScore-BaseSecurity)*3;
            return curriculum+comfort+finances+space+projects+security;
        }
    }

    public int Rank
    {
        get
        {
            int score=LeagueScore,rank=1,day=CampusClock.DayIndex;
            foreach(var rival in Opponents)if(rival.Score(day)>=score)rank++;
            return rank;
        }
    }

    internal int PointsToOvertake
    {
        get
        {
            int score=LeagueScore,best=int.MaxValue,day=CampusClock.DayIndex;
            foreach(var rival in Opponents){
                int rivalPoints=rival.Score(day);
                if(rivalPoints>=score)best=Math.Min(best,rivalPoints);
            }
            return best==int.MaxValue?0:best-score+1;
        }
    }

    internal Standing[] LeagueTable()
    {
        var list=new Standing[Opponents.Length+1];
        int day=CampusClock.DayIndex;
        for(int i=0;i<Opponents.Length;i++)list[i]=new Standing(Opponents[i].Name,Opponents[i].Score(day));
        list[Opponents.Length]=new Standing("Ваш Политех",LeagueScore,true);
        Array.Sort(list,(a,b)=>{
            int points=b.Points.CompareTo(a.Points);
            if(points!=0)return points;
            if(a.Player!=b.Player)return a.Player?1:-1;
            return string.CompareOrdinal(a.Name,b.Name);
        });
        return list;
    }
}

public sealed partial class CampusFloors
{
    const float LeaguePanelHeight=561;
    void DrawLeague(float w)
    {
        int level=State.Level,points=State.PointsToOvertake;
        Fill(new Rect(0,0,w,88),CampusPalette.Navy,7);
        Label(new Rect(10,4,w-20,21),"Ур. "+level+" · "+State.LevelName,16,true,false,Cream);
        string progress=State.IsTopLevel?"Высший уровень кампуса":State.Experience+" / "+State.NextLevelAt+" очков развития";
        Label(new Rect(10,25,w-20,17),progress,12,true,false,Gold);
        Fill(new Rect(10,47,w-20,5),CampusPalette.Quiet,2);
        if(State.LevelProgress>0)Fill(new Rect(10,47,(w-20)*State.LevelProgress,5),Gold,2);
        Label(new Rect(10,57,w-20,25),(State.IsTopLevel?"":"Далее · ")+State.NextLevelIncludes,11,false,false,Cream,true);

        Label(new Rect(4,96,w-8,20),"Московская лига вузов",17,true);
        Label(new Rect(4,119,w-8,19),points>0?"До следующего места · "+points+" б.":"Первое место в лиге",12,true,false,Slate);
        var standings=State.LeagueTable();
        for(int i=0;i<standings.Length;i++){
            var entry=standings[i];var r=new Rect(0,144+i*29,w,26);
            Fill(r,entry.Player?Teal:i%2==0?Mint:Cream,4);
            var fg=entry.Player?Cream:Navy;
            Label(new Rect(7,r.y,20,r.height),(i+1).ToString(),12,true,false,fg);
            Label(new Rect(29,r.y,w-77,r.height),entry.Name,w<340?11:13,entry.Player,false,fg);
            Label(new Rect(w-47,r.y,39,r.height),entry.Points.ToString(),12,true,true,fg);
        }

        Fill(new Rect(0,416,w,120),Mint,7);
        Label(new Rect(9,420,w-18,22),"Что влияет на баллы",14,true);
        Label(new Rect(9,444,w-18,18),"Довольство "+State.Happiness+"/100    ·    Квалификация "+State.Education,12,false,false,Slate);
        Label(new Rect(9,464,w-18,18),"Аудитории "+State.ClassroomCount+"     ·     Группы "+State.StudyGroups+"     ·     Испытания "+State.engineeringTrials,12,false,false,Slate);
        Label(new Rect(9,484,w-18,18),"Выручка за игру · "+Money(State.earnedRevenue)+" ₽",12,false,false,Slate);
        Label(new Rect(9,506,w-18,18),"Безопасность "+State.SecurityScore+" / 100",12,false,false,Slate);
        Label(new Rect(4,538,w-8,20),"Соперники тоже развиваются с каждым учебным днём.",11,false,false,Slate);
    }
}
