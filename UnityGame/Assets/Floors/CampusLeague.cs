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
        "Найм педагогов, спорт и клубы у пруда",
        "Звуковая студия и больше штатных должностей",
        "Инженерный полигон и мастерская робототехники",
        "Скорость ×3 · гранты +5%",
        "Научные гранты · +10% к наградам за задачи",
        "Спонсорские гранты · +15% к наградам",
        "Университетские гранты · +20% к наградам",
        "Межвузовские гранты · +25% к наградам",
        "Скорость ×4 · гранты +30%",
        "Исследовательские гранты",
        "Программа флагманских грантов · +40% к наградам"
    };

    public int nationalLeagueBest, leagueScoreDay, leaguePreviousScore, leagueLastScore;

    internal readonly struct Standing
    {
        internal readonly string Name, Profile;
        internal readonly int Points, Change;
        internal readonly bool Player;

        internal Standing(string name,string profile,int points,int change,bool player=false)
        {
            Name=name;Profile=profile;Points=points;Change=change;Player=player;
        }
    }

    internal readonly struct LeagueBreakdown
    {
        internal readonly int Teaching, Research, Facilities, Satisfaction, Sustainability, Campus, StudentSupport;
        internal int Total=>Teaching+Research+Facilities+Satisfaction+Sustainability+Campus+StudentSupport;

        internal LeagueBreakdown(AcademicState state)
        {
            int specialists=0,departmentQuality=0;
            foreach(var room in state.rooms)
                if(CampusStudios.For(room.id)!=null)specialists++;
            if(state.departments!=null)
                foreach(var dept in state.departments)departmentQuality+=dept.grade;
            int lessons=state.lessons;
            Teaching=Math.Min(2050,state.Education*18+Math.Min(120,lessons)*4+
                Math.Clamp(lessons-120,0,180)+departmentQuality*21);
            Research=state.engineeringLevel*90+Math.Min(33,state.engineeringTrials)*14+specialists*65;
            Facilities=Math.Min(1660,state.ClassroomCount*20+state.UpgradedFacilities*2);
            Satisfaction=Math.Max(0,state.Happiness-33)*7;
            StudentSupport=state.ScholarshipLeagueScore;
            long revenue=state.earnedRevenue;
            Sustainability=(int)Math.Max(0,
                Math.Min(650,revenue/225000)+Math.Min(600,Math.Max(0,revenue-146250000)/1400000)
                -Math.Min(260,state.unpaidPayroll/30000));
            Campus=state.parkLevel*24+state.courtLevel*26+state.fishingLevel*21+state.yachtLevel*32+
                state.TransitStage*46+Math.Max(0,state.SecurityScore-BaseSecurity)*3+state.CorridorHappiness*4;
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
        previous+=(Math.Clamp(BaseHappiness,0,100)-40)/2+Education+earnedRevenue/120000+8*(StudyGroups-1);
        bestUniversityLevel=(int)Math.Clamp(1+previous/50,1,LevelMarks.Length);
        legacyExperienceCredit=Math.Max(0,LevelMarks[bestUniversityLevel-1]-Experience);
    }

    internal void RecordUniversityProgress()
    {
        bestUniversityLevel=Level;
        AwardLevelProgress(bestUniversityLevel);
        int day=CampusClock.DayIndex,score=LeagueScore;
        if(leagueScoreDay!=day){
            leaguePreviousScore=leagueScoreDay>0?leagueLastScore:score;
            leagueScoreDay=day;
        }
        leagueLastScore=score;
        int place=CampusLeagueRivals.ForDay(day).Rank(score);
        nationalLeagueBest=nationalLeagueBest>0?Math.Min(nationalLeagueBest,place):place;
    }

    internal int LeagueBest=>nationalLeagueBest>0?Math.Min(nationalLeagueBest,Rank):Rank;
    // The points table previously had nine entries. Keep its two earned grants
    // intact without counting those places toward the new top-100 milestones.
    internal bool OldLeagueGrantReached(int rank)=>bestLeagueRank>0 && bestLeagueRank<=rank;

    internal int GoalAward(CampusGoal task)
    {
        int reward=task.Id switch {
            "league-top5" when OldLeagueGrantReached(5) && LeagueBest>5=>300000,
            "league-medal" when OldLeagueGrantReached(3) && LeagueBest>3=>680000,
            _=>task.Reward
        };
        int basePercent=task.Id=="room-1301" || task.Id=="first-bell"?100:CampusEconomy.Data.milestoneGrantPercent;
        int levelBonus=Math.Clamp(Level-4,0,8)*5;
        return (int)((long)reward*basePercent*(100+levelBonus)/10000);
    }

    internal int CountRooms(Predicate<RoomProgress> included)
    {
        int count=0;
        foreach(var room in rooms)if(included(room))count++;
        return count;
    }

    internal int ClassroomCount=>CountRooms(room=>room.kind=="class");

    internal LeagueBreakdown LeaguePoints=>new LeagueBreakdown(this);
    internal int LeagueScore=>LeaguePoints.Total;
    public int Rank=>CampusLeagueRivals.ForDay(CampusClock.DayIndex).Rank(LeagueScore);

    internal int PreviousLeaguePoints(int current,int day)
        =>leagueScoreDay==day?leaguePreviousScore:leagueScoreDay>0?leagueLastScore:current;

    internal Standing LeagueStanding(CampusLeagueRivals rivals,int place,int playerPlace,int score,int previousScore)
    {
        bool trackMovement=rivals.Day>1;
        if(place==playerPlace){
            int change=trackMovement?rivals.YesterdaysRank(previousScore)-place:0;
            return new Standing("Ваш Политех","Инженерия",score,change,true);
        }
        var rival=rivals.At(place<playerPlace?place-1:place-2);
        int delta=trackMovement?rivals.PreviousRivalPlace(rival.Id,previousScore)-place:0;
        return new Standing(rival.University.name,rival.University.profile,rival.Points,delta);
    }

    internal Standing[] LeagueTable()
    {
        var rivals=CampusLeagueRivals.ForDay(CampusClock.DayIndex);
        int score=LeagueScore,placement=rivals.Rank(score),previous=PreviousLeaguePoints(score,rivals.Day);
        var list=new Standing[CampusLeagueRivals.LeagueSize];
        for(int i=0;i<list.Length;i++)list[i]=LeagueStanding(rivals,i+1,placement,score,previous);
        return list;
    }

}

public sealed partial class CampusFloors
{
    const int LeagueRows=8;
    const int LeaguePages=(CampusLeagueRivals.LeagueSize+LeagueRows-1)/LeagueRows;
    const float LeaguePanelHeight=540;
    int leaguePage=-1;

    void DrawLeague(float w)
    {
        var breakdown=State.LeaguePoints;
        int current=breakdown.Total,level=State.Level;
        var rivals=CampusLeagueRivals.ForDay(CampusClock.DayIndex);
        int place=rivals.Rank(current),before=State.PreviousLeaguePoints(current,rivals.Day);
        int best=State.nationalLeagueBest>0?Math.Min(State.nationalLeagueBest,place):place;
        int points=place>1?rivals.At(place-2).Points-current+1:0;
        if(leaguePage<0)leaguePage=(place-1)/LeagueRows;

        Fill(new Rect(0,0,w,72),CampusPalette.Navy,7);
        Label(new Rect(10,4,w-20,21),"Ур. "+level+" · "+State.LevelName,15,true,false,Cream);
        string progress=State.IsTopLevel?"Высший уровень кампуса":State.Experience+" / "+State.NextLevelAt+" очков развития";
        Label(new Rect(10,25,w-20,16),progress,11,true,false,Gold);
        Fill(new Rect(10,44,w-20,4),CampusPalette.Quiet,2);
        if(State.LevelProgress>0)Fill(new Rect(10,44,(w-20)*State.LevelProgress,4),Gold,2);
        Label(new Rect(10,51,w-20,17),State.IsTopLevel?State.NextLevelIncludes:"Далее · "+State.NextLevelIncludes,10,false,false,Cream);

        Label(new Rect(4,77,w-90,24),"Лига вузов России",18,true);
        Label(new Rect(w-89,77,85,24),"ТОП-100",14,true,true,Teal);
        string lead=points>0?"До следующего места "+points+" б.":"Первое место";
        Label(new Rect(4,102,w-8,20),"Ваше место "+place+"   ·   Рекорд "+best+"   ·   "+lead,w<340?10:12,true,false,Slate);

        DrawLeaguePaging(w,123,place);
        Label(new Rect(34,151,w-120,18),"День "+rivals.Day+"  ·  Вуз",9,true,false,Slate);
        Label(new Rect(w-80,151,35,18),"Места",9,false,true,Slate);
        Label(new Rect(w-45,151,42,18),"Баллы",9,false,true,Slate);
        int start=leaguePage*LeagueRows+1;
        int end=Math.Min(start+LeagueRows,CampusLeagueRivals.LeagueSize+1);
        for(int p=start;p<end;p++){
            var entry=State.LeagueStanding(rivals,p,place,current,before);
            DrawLeagueRow(new Rect(0,167+(p-start)*32,w,29),entry,p,rivals.Day>1);
        }
        bool shortPage=end-start<LeagueRows;
        if(shortPage)Label(new Rect(4,303,w-8,23),"Следующее обновление утром",11,false,true,Slate);
        DrawLeagueFactors(w,shortPage?335:428,breakdown);
    }

    void DrawLeaguePaging(float w,float y,int place)
    {
        bool earlier=leaguePage>0,later=leaguePage<LeaguePages-1;
        if(Button(new Rect(0,y,32,28),"‹",false,earlier))leaguePage--;
        if(Button(new Rect(35,y,57,28),"Лидеры"))leaguePage=0;
        int first=leaguePage*LeagueRows+1,last=Math.Min(first+LeagueRows-1,CampusLeagueRivals.LeagueSize);
        Label(new Rect(94,y,w-219,28),first+"–"+last,12,true,true,Slate);
        if(Button(new Rect(w-124,y,88,28),"Моё место"))leaguePage=(place-1)/LeagueRows;
        if(Button(new Rect(w-32,y,32,28),"›",false,later))leaguePage++;
    }

    void DrawLeagueRow(Rect r,AcademicState.Standing entry,int place,bool changes)
    {
        Fill(r,entry.Player?Teal:place%2==0?new Color32(236,232,212,255):CampusPalette.Paper,4);
        var ink=entry.Player?Cream:Navy;
        Label(new Rect(5,r.y,25,r.height),place.ToString(),11,true,true,ink);
        int size=r.width<337?10:r.width<400 && entry.Name.Length>39?11:12;
        Label(new Rect(34,r.y+1,r.width-113,16),entry.Name,size,entry.Player,false,ink);
        Label(new Rect(34,r.y+16,r.width-111,12),entry.Profile,9,false,false,entry.Player?Cream:Slate);
        if(changes){
            int delta=entry.Change;
            string badge=delta==0?"—":delta>0?"+"+delta:delta.ToString();
            Color color=entry.Player?Cream:delta>0?CampusUI.Green:delta<0?new Color32(151,54,46,255):Slate;
            Label(new Rect(r.xMax-80,r.y,34,r.height),badge,11,true,true,color);
        }
        Label(new Rect(r.xMax-45,r.y,42,r.height),entry.Points.ToString(),11,true,true,ink);
    }

    void DrawLeagueFactors(float w,float y,AcademicState.LeagueBreakdown points)
    {
        Fill(new Rect(0,y,w,104),Mint,7);
        Label(new Rect(8,y+2,w-16,19),"Из чего складывается рейтинг",13,true);
        float column=(w-21)*.5f;
        void Value(int row,int side,string title,int score)=>
            Label(new Rect(8+column*side,y+23+row*18,column,17),title+"  "+score,11,true,false,Slate);
        Value(0,0,"Преподавание",points.Teaching);
        Value(0,1,"Исследования",points.Research);
        Value(1,0,"Учебные места",points.Facilities);
        Value(1,1,"Довольство",points.Satisfaction);
        Value(2,0,"Доходы",points.Sustainability);
        Value(2,1,"Среда кампуса",points.Campus);
        Value(3,0,"Стипендии",points.StudentSupport);
    }
}
