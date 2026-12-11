using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Stairs are narrow enough that sidestepping a stopped walker would step into the opposite flow.
internal static class CampusEntranceFlow
{
    internal const float Lane=.48f, Pace=.97f, Gap=.65f;
    const float QueueRange=6.7f, FirstWaitingPlace=1.70f, QueueInterval=.79f, AdmissionRadius=.115f;
    static readonly CampusFootpath stairs=new CampusFootpath(new[]{CampusSite.EntryFoot}
        .Concat(CampusSite.EntrySteps).Append(CampusSite.Entry(0,2.77f,.59f)).ToArray());
    static readonly CampusFootpath forecourt=new CampusFootpath(CampusSite.Approach.Reverse().ToArray());
    internal static float Length=>stairs.Length;
    internal static float Minutes=>Length*CampusClock.MinutesPerSecond/Pace;
    static readonly Dictionary<CampusActor,Passage> passages=new();
    static readonly List<CampusActor> expired=new();
    static readonly List<CampusActor> inlet=new(),newWaiters=new();
    static readonly HashSet<CampusActor> controlled=new();
    static int cleanedFrame=-1,tick;

    sealed class Passage
    {
        internal readonly bool Inbound;
        internal float Distance;
        internal Vector3 StartOffset;
        internal bool Started,Queued,Aligning,Aligned;
        internal int Tick;
        internal Passage(bool inbound){Inbound=inbound;Tick=tick;}
    }

    internal static void Reset()
    {
        passages.Clear();expired.Clear();inlet.Clear();newWaiters.Clear();controlled.Clear();cleanedFrame=-1;tick=0;
    }

    static void ClearExpired()
    {
        int frame=Time.frameCount;
        if(cleanedFrame==frame)return;
        cleanedFrame=frame;tick++;expired.Clear();controlled.Clear();
        foreach(var pair in passages)
            if(!pair.Key || tick-pair.Value.Tick>2)expired.Add(pair.Key);
        foreach(var actor in expired)Leave(actor);

        // Reserve the inlet before anyone enters the last metre. Keep the reservation until they step onto it.
        var start=Point(true,0);
        newWaiters.Clear();
        foreach(var pair in passages)
            if(pair.Value.Inbound && !pair.Value.Queued && !pair.Value.Started &&
                CampusSite.GroundDistanceSquared(pair.Key.transform.position,start)<QueueRange*QueueRange)
                newWaiters.Add(pair.Key);
        newWaiters.Sort((a,b)=>CampusSite.GroundDistanceSquared(a.transform.position,start)
            .CompareTo(CampusSite.GroundDistanceSquared(b.transform.position,start)));
        foreach(var actor in newWaiters){
            passages[actor].Queued=true;
            inlet.Add(actor);
        }
        PreferOccupiedInlet(start);
    }

    static void PreferOccupiedInlet(Vector3 start)
    {
        if(inlet.Count<2)return;
        // Let the walker already at the bottom step finish crossing before the reserved leader advances.
        float nearest=Mathf.Min(.89f,
            Mathf.Sqrt(CampusSite.GroundDistanceSquared(inlet[0].transform.position,start))-.18f);
        int next=0;
        for(int i=1;i<inlet.Count;i++){
            var offset=inlet[i].transform.position-start;
            if(Mathf.Abs(Vector3.Dot(offset,CampusSite.EntryAcross))>.36f)continue;
            float distance=new Vector2(offset.x,offset.z).magnitude;
            if(distance>=nearest)continue;
            nearest=distance;next=i;
        }
        if(next==0)return;
        var waiting=inlet[next];
        inlet.RemoveAt(next);
        inlet.Insert(0,waiting);
    }

    static Vector3 ForecourtPlace(float metres,Vector3 start)
    {
        var along=forecourt.At(metres,Lane);
        var straight=forecourt.At(metres)+(start-CampusSite.EntryFoot);
        return Vector3.Lerp(straight,along,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,1.35f,metres)));
    }

    static Vector3 ApproachTarget(Passage passage,Vector3 current,Vector3 start,int rank)
    {
        if(rank>0)return ForecourtPlace(FirstWaitingPlace+(rank-1)*QueueInterval,start);
        if(rank<0)return ForecourtPlace(Mathf.Max(QueueRange-1.6f,forecourt.Nearest(current)-.94f),start);

        // The leader crosses to the inbound side on the forecourt, out of the descending lane.
        var offset=current-start;
        if(!passage.Aligned && Vector3.Dot(offset,CampusSite.EntryAcross)>.40f &&
            Vector3.Dot(offset,CampusSite.EntryOutward)<.78f)passage.Aligning=true;
        var outer=start+CampusSite.EntryOutward*.94f;
        if(passage.Aligning && (current-outer).sqrMagnitude<.0081f){
            passage.Aligning=false;
            passage.Aligned=true;
        }
        return passage.Aligning?outer:start;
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
                int rank=inlet.IndexOf(actor);
                if(rank!=0 || (current-start).sqrMagnitude>AdmissionRadius*AdmissionRadius){
                    var target=ApproachTarget(passage,current,start,rank);
                    float distanceSquared=CampusSite.GroundDistanceSquared(current,start);
                    bool atInlet=rank==0 && distanceSquared<1.32f*1.32f;
                    float travel=CampusCommute.EntranceSpeed(current,2.65f)*Mathf.Clamp(delta,0,.12f);
                    float gap=atInlet?.39f:CampusPedestrians.OutdoorGap;
                    bool clearStairs=rank==0 && distanceSquared<2.1f*2.1f && EntryAvailable(actor,true);
                    var next=clearStairs?
                        CampusPedestrians.Advance(actor,current,target,travel,gap,Point(true,Gap+.17f),
                            steer:false,recoveryWait:2.7f,transit:true):
                        CampusPedestrians.Advance(actor,current,target,travel,gap,start,!atInlet && !StairTarget(current));
                    if(!actor.gameObject.activeSelf && !CampusPedestrians.Admit(actor,next,Gap))return false;
                    CampusCommute.Step(actor,next,rank==0?activity:"Ждёт перед ступенями",camera,
                        (next-current).sqrMagnitude>.000001f);
                    return true;
                }
            }
            bool joining=!inbound || !actor.gameObject.activeSelf;
            if(joining && !CampusPedestrians.Admit(actor,start,Gap) || !EntryAvailable(actor,inbound)){
                if(inbound)CampusCommute.Step(actor,actor.transform.position,"Ждёт перед ступенями",camera,false);
                return inbound && (actor.gameObject.activeSelf ||
                    CampusPedestrians.Admit(actor,actor.transform.position,Gap));
            }
            passage.Started=true;
            if(inbound){
                inlet.Remove(actor);
                passage.StartOffset=actor.transform.position-start;
            }else actor.transform.position=start;
            CampusPedestrians.Stop(actor);
        }
        float nextDistance=Mathf.Min(Length,passage.Distance+step);
        foreach(var pair in passages){
            if(pair.Key==actor || pair.Value.Inbound!=inbound || pair.Value.Distance<=passage.Distance)continue;
            nextDistance=Mathf.Min(nextDistance,pair.Value.Distance-Gap);
        }
        nextDistance=Mathf.Max(passage.Distance,nextDistance);
        var position=Point(inbound,nextDistance)+passage.StartOffset*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.45f,nextDistance)));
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
        float headway=inbound?Gap+AdmissionRadius:Gap;
        foreach(var pair in passages)
            if(pair.Key!=actor && pair.Value.Started && pair.Value.Inbound==inbound && pair.Value.Distance<headway)return false;
        return true;
    }

    internal static void Leave(CampusActor actor)
    {
        passages.Remove(actor);
        inlet.Remove(actor);
    }
}
