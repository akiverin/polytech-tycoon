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
    static readonly HashSet<CampusActor> controlled=new();
    static int cleanedFrame=-1,tick;

    sealed class Passage
    {
        internal readonly bool Inbound;
        internal float Distance;
        internal bool Started,Aligning,Aligned;
        internal int Tick;
        internal Passage(bool inbound){Inbound=inbound;Tick=tick;}
    }

    internal static void Reset(){passages.Clear();expired.Clear();controlled.Clear();cleanedFrame=-1;tick=0;}

    static void ClearExpired()
    {
        int frame=Time.frameCount;
        if(cleanedFrame==frame)return;
        cleanedFrame=frame;tick++;expired.Clear();controlled.Clear();
        foreach(var pair in passages)
            if(!pair.Key || tick-pair.Value.Tick>2)expired.Add(pair.Key);
        foreach(var actor in expired)passages.Remove(actor);
    }

    internal static bool Active(CampusActor actor,bool inbound)
        =>passages.TryGetValue(actor,out var passage) && passage.Inbound==inbound;

    internal static bool Controls(CampusActor actor)
        =>cleanedFrame==Time.frameCount && controlled.Contains(actor);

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
        controlled.Add(actor);
        string activity=inbound?"Поднимается ко входу":"Спускается по ступеням";
        float step=Pace*Mathf.Clamp(delta,0,.12f);
        if(!passages.TryGetValue(actor,out var passage) || passage.Inbound!=inbound){
            passage=new Passage(inbound);
            passages[actor]=passage;
        }
        passage.Tick=tick;
        if(!passage.Started){
            var start=Point(inbound,0);
            actor.OnFooting=true;
            if(inbound){
                var current=actor.transform.position;
                if((current-start).sqrMagnitude>.000004f){
                    // Cross to the inbound side on the forecourt, before meeting people at the bottom step.
                    var offset=current-start;
                    if(!passage.Aligned && current.y<.12f && Vector3.Dot(offset,CampusSite.EntryAcross)>.40f &&
                        Vector3.Dot(offset,CampusSite.EntryOutward)<.78f)passage.Aligning=true;
                    var outer=start+CampusSite.EntryOutward*.94f;
                    if(passage.Aligning && (current-outer).sqrMagnitude<.0081f){
                        passage.Aligning=false;
                        passage.Aligned=true;
                    }
                    var target=passage.Aligning?outer:start;
                    float travel=CampusCommute.EntranceSpeed(current,2.65f)*Mathf.Clamp(delta,0,.12f);
                    float gap=CampusPedestrians.OutdoorGap;
                    var next=CampusPedestrians.Advance(actor,current,target,travel,gap,start);
                    if((next-current).sqrMagnitude<travel*travel*.15f && !StairTarget(current)){
                        var stepPoint=Vector3.MoveTowards(current,target,travel);
                        var bearing=stepPoint-current;
                        if(CampusPathTraffic.TryPass(current,stepPoint,new Vector2(bearing.x,bearing.z),false,actor.Profile,
                            point=>CampusPedestrians.Clear(actor,current,point,gap),out var around))next=around;
                    }
                    if(!actor.gameObject.activeSelf && !CampusPedestrians.Admit(actor,next,Gap))return false;
                    CampusCommute.Step(actor,next,activity,camera,true);
                    return true;
                }
            }
            if(!CampusPedestrians.Admit(actor,start,Gap) || !EntryAvailable(actor,inbound)){
                if(inbound)CampusCommute.Step(actor,actor.transform.position,"Ждёт перед ступенями",camera,false);
                return inbound && (actor.gameObject.activeSelf ||
                    CampusPedestrians.Admit(actor,actor.transform.position,Gap));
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
        nextDistance=Mathf.Max(passage.Distance,nextDistance);
        var position=Point(inbound,nextDistance);
        if(!inbound && nextDistance>Length-.64f && !CampusPedestrians.Clear(actor,actor.transform.position,position,
                CampusPedestrians.OutdoorGap)){
            CampusCommute.Step(actor,actor.transform.position,"Ждёт на ступенях",camera,false);
            return true;
        }
        passage.Distance=nextDistance;
        CampusCommute.Step(actor,position,activity,camera,true);
        completed=passage.Distance>=Length-.0001f;
        if(completed)passages.Remove(actor);
        return !inbound || !completed;
    }

    static bool EntryAvailable(CampusActor actor,bool inbound)
    {
        foreach(var pair in passages)
            if(pair.Key!=actor && pair.Value.Started && pair.Value.Inbound==inbound && pair.Value.Distance<Gap)return false;
        return true;
    }

    internal static void Leave(CampusActor actor)=>passages.Remove(actor);
}
