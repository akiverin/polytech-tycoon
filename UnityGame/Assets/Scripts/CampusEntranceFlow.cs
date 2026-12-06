using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Stairs are narrow enough that sidestepping a stopped walker would step into the opposite flow.
internal static class CampusEntranceFlow
{
    internal const float Lane=.48f, Pace=.97f, Gap=.65f;
    static readonly CampusFootpath stairs=new CampusFootpath(new[]{CampusSite.EntryFoot}
        .Concat(CampusSite.EntrySteps).Append(CampusSite.Entry(0,2.77f,.59f)).ToArray());
    internal static float Length=>stairs.Length;
    internal static float Minutes=>Length*CampusClock.MinutesPerSecond/Pace;
    static readonly Dictionary<CampusActor,Passage> passages=new();
    static readonly List<CampusActor> expired=new();
    static int cleanedFrame=-1;

    sealed class Passage
    {
        internal readonly bool Inbound;
        internal float Distance;
        internal bool Started;
        internal int Frame;
        internal Passage(bool inbound){Inbound=inbound;Frame=Time.frameCount;}
    }

    internal static void Reset(){passages.Clear();expired.Clear();cleanedFrame=-1;}

    static void ClearExpired()
    {
        int frame=Time.frameCount;
        if(cleanedFrame==frame)return;
        cleanedFrame=frame;expired.Clear();
        foreach(var pair in passages)
            if(!pair.Key || frame-pair.Value.Frame>2)expired.Add(pair.Key);
        foreach(var actor in expired)passages.Remove(actor);
    }

    internal static bool Active(CampusActor actor,bool inbound)
        =>passages.TryGetValue(actor,out var passage) && passage.Inbound==inbound;

    internal static bool Controls(CampusActor actor)
        =>passages.TryGetValue(actor,out var passage) && passage.Frame==Time.frameCount;

    internal static Vector3 LanePoint(Vector3 centre,bool inbound)
        =>centre+CampusSite.EntryAcross*(inbound?-Lane:Lane);

    internal static Vector3 Point(bool inbound,float distance)
        =>LanePoint(stairs.At(inbound?distance:Length-distance),inbound);

    internal static bool StairTarget(Vector3 point)
    {
        var offset=point-CampusSite.EntryFoot;
        float depth=Vector3.Dot(offset,-CampusSite.EntryOutward);
        return depth>=-.18f && depth<3.12f && Mathf.Abs(Vector3.Dot(offset,CampusSite.EntryAcross))<1.46f;
    }

    internal static bool Cross(CampusActor actor,bool inbound,float delta,Camera camera,out bool completed)
    {
        completed=false;
        ClearExpired();
        string activity=inbound?"Поднимается ко входу":"Спускается по ступеням";
        float step=Pace*Mathf.Clamp(delta,0,.12f);
        if(!passages.TryGetValue(actor,out var passage) || passage.Inbound!=inbound){
            passage=new Passage(inbound);
            passages[actor]=passage;
        }
        passage.Frame=Time.frameCount;
        if(!passage.Started){
            var start=Point(inbound,0);
            actor.OnFooting=true;
            if(inbound){
                var current=actor.transform.position;
                if((current-start).sqrMagnitude>.000004f){
                    float pace=CampusCommute.EntranceSpeed(current,2.65f);
                    var next=CampusPedestrians.Move(actor,current,start,pace*Mathf.Clamp(delta,0,.12f),Gap);
                    CampusCommute.Step(actor,next,activity,camera,true);
                    return true;
                }
            }
            if(!CampusPedestrians.Admit(actor,start,Gap) || !EntryAvailable(actor,inbound)){
                if(inbound)CampusCommute.Step(actor,actor.transform.position,"Ждёт перед ступенями",camera,false);
                return inbound;
            }
            passage.Started=true;
            CampusPedestrians.Stop(actor);
            actor.transform.position=start;
        }
        float nextDistance=Mathf.Min(Length,passage.Distance+step);
        foreach(var pair in passages){
            if(pair.Key==actor || pair.Value.Inbound!=inbound || pair.Value.Distance<=passage.Distance)continue;
            nextDistance=Mathf.Min(nextDistance,pair.Value.Distance-Gap);
        }
        passage.Distance=Mathf.Max(passage.Distance,nextDistance);
        var position=Point(inbound,passage.Distance);
        CampusCommute.Step(actor,position,activity,camera,true);
        completed=passage.Distance>=Length-.0001f;
        return !inbound || !completed;
    }

    static bool EntryAvailable(CampusActor actor,bool inbound)
    {
        foreach(var pair in passages)
            if(pair.Key!=actor && pair.Value.Started && pair.Value.Inbound==inbound && pair.Value.Distance<Gap)return false;
        return true;
    }

    internal static void Leave(CampusActor actor)
    {
        if(passages.TryGetValue(actor,out var passage) && passage.Distance<Length)
            passages.Remove(actor);
    }
}
