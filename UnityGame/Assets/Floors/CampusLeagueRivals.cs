using System;
using UnityEngine;

// A daily snapshot advances only with the campus clock. Reloading the league never rerolls rivals.
internal sealed class CampusLeagueRivals
{
    internal const int LeagueSize=100;

    [Serializable] sealed class Roster
    {
        public Rival[] rivals;
    }

    [Serializable] internal sealed class Rival
    {
        public string name, profile;

        internal static int Score(int day,int index)
        {
            int strength=LeagueSize-2-index;
            int age=Math.Max(0,day-1);
            int baseline=128+20*strength+strength*strength/3;
            int trend=Math.Min(age,300)*(4+index%7)/5+Math.Min(age,90)*strength/240;
            int season=Cycle(day,17+index%11,index*11,45+strength);
            int project=Cycle(day,7+index%5,index*17,20+strength/3);
            // Consecutive days can register gains or losses even as long-term resources grow.
            return Math.Max(35,baseline+trend+season+project);
        }

        static int Cycle(int day,int period,int offset,int amplitude)
        {
            int phase=(day%period+offset)%period;
            int rise=Math.Min(phase,period-phase);
            return 4*amplitude*rise/period-amplitude;
        }
    }

    internal readonly struct Row
    {
        internal readonly int Id, Points;
        internal readonly Rival University;
        internal Row(int id,int points,Rival university){Id=id;Points=points;University=university;}
    }

    static Roster roster;
    static CampusLeagueRivals latest;
    internal readonly int Day;
    readonly Row[] today;
    readonly int[] previousPosition, previousScore;
    readonly Row[] previous;

    CampusLeagueRivals(int day)
    {
        Day=day;
        roster??=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Balance/CampusLeague").text);
        today=new Row[roster.rivals.Length];
        previous=new Row[today.Length];
        previousPosition=new int[today.Length];
        previousScore=new int[today.Length];
        for(int i=0;i<today.Length;i++){
            var rival=roster.rivals[i];
            today[i]=new Row(i,Rival.Score(day,i),rival);
            int score=Rival.Score(Math.Max(1,day-1),i);
            previous[i]=new Row(i,score,rival);
            previousScore[i]=score;
        }
        Array.Sort(today,Compare);
        Array.Sort(previous,Compare);
        for(int i=0;i<previous.Length;i++)previousPosition[previous[i].Id]=i+1;
    }

    static int Compare(Row a,Row b)
    {
        int points=b.Points.CompareTo(a.Points);
        return points!=0?points:a.Id.CompareTo(b.Id);
    }

    internal static CampusLeagueRivals ForDay(int day)
        =>latest?.Day==day?latest:latest=new CampusLeagueRivals(day);

    internal Row At(int index)=>today[index];
    internal int Rank(int score)=>Position(today,score);
    internal int YesterdaysRank(int score)=>Position(previous,score);
    internal int PreviousRivalPlace(int id,int playerScore)=>previousPosition[id]+(playerScore>previousScore[id]?1:0);

    // Rivals win score ties, so a one-point improvement can make the next place.
    static int Position(Row[] ordered,int score)
    {
        int low=0,high=ordered.Length;
        while(low<high){
            int middle=(low+high)/2;
            if(ordered[middle].Points>=score)low=middle+1;
            else high=middle;
        }
        return low+1;
    }
}
