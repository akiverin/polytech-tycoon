using System.Collections.Generic;
using UnityEngine;

// A single occupancy check for actors animated by independent schedules and path followers.
internal static class CampusPedestrians
{
    internal const float IndoorGap=.43f, OutdoorGap=.55f;
    static readonly HashSet<CampusActor> active=new();

    internal static void Add(CampusActor actor)=>active.Add(actor);
    internal static void Remove(CampusActor actor)=>active.Remove(actor);

    static bool Neighbors(CampusActor actor,CampusActor other)
        =>other!=actor && other && other.gameObject.layer==actor.gameObject.layer &&
            other.gameObject.activeInHierarchy && other.OnFooting &&
            (actor.Building==0 || other.Building==0 || actor.Building==other.Building && actor.Floor==other.Floor);

    static float Gap(CampusActor other,float gap)=>other.IsSitting?Mathf.Min(.32f,gap):gap;

    internal static bool Admit(CampusActor actor,Vector3 position,float gap)
    {
        if(actor.transform.parent && !actor.transform.parent.gameObject.activeInHierarchy)return true;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            var offset=other.transform.position-position;
            if(Mathf.Abs(offset.y)>.28f)continue;
            offset.y=0;
            float required=Gap(other,gap);
            if(offset.sqrMagnitude<required*required)return false;
        }
        return true;
    }

    internal static float Clearance(CampusActor actor,Vector3 start,Vector3 direction,float distance,float gap)
    {
        if(!actor.gameObject.activeInHierarchy)return distance;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            distance=Clearance(start,direction,distance,other.transform.position,Gap(other,gap));
            if(distance<.0001f)break;
        }
        return distance;
    }

    internal static float Clearance(Vector3 start,Vector3 direction,float distance,Vector3 other,float gap)
    {
        var offset=other-start;
        if(Mathf.Abs(offset.y)>.28f)return distance;
        offset.y=0;
        direction.y=0;
        float groundSpeed=direction.magnitude;
        if(groundSpeed<.0001f)return distance;
        float ahead=Vector3.Dot(offset,direction)/groundSpeed;
        // If a room swap or a formation already put actors close, let them move apart.
        if(ahead<=0 || ahead>distance*groundSpeed+gap)return distance;
        float sideways=Mathf.Max(0,offset.sqrMagnitude-ahead*ahead);
        if(sideways>=gap*gap)return distance;
        return Mathf.Clamp((ahead-Mathf.Sqrt(gap*gap-sideways))/groundSpeed,0,distance);
    }

    internal static bool Clear(CampusActor actor,Vector3 start,Vector3 next,float gap,bool joining=false)
    {
        if(joining)return Admit(actor,next,gap);
        var movement=next-start;
        float distance=movement.magnitude;
        return distance<.0001f || Clearance(actor,start,movement/distance,distance,gap)>=distance-.0002f;
    }

    internal static Vector3 Move(CampusActor actor,Vector3 start,Vector3 target,float travel,float gap)
    {
        var movement=target-start;
        float distance=movement.magnitude;
        if(distance<.0001f)return target;
        float allowed=Clearance(actor,start,movement/distance,Mathf.Min(travel,distance),gap);
        return start+movement*(allowed/distance);
    }

    internal static bool Sidestep(CampusActor actor,Vector3 start,Vector3 origin,Vector3 end,float travel,out Vector3 next)
    {
        next=start;
        var route=end-origin;route.y=0;
        float length=route.magnitude;
        if(length<.7f || travel<.01f)return false;
        var tangent=route/length;
        var side=Vector3.Cross(Vector3.up,tangent);
        float lateral=Vector3.Dot(start-origin,side);
        float forward=Vector3.Dot(start-origin,tangent);
        if(forward<.12f || forward>length-.25f)return false;
        float limit=Mathf.Min(.285f-lateral,travel*.72f);
        if(limit<=.006f || Clearance(actor,start,side,limit,IndoorGap)<limit-.002f)return false;
        next=start+side*limit;
        return true;
    }
}
