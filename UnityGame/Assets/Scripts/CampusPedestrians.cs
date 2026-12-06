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

    internal static float Clearance(CampusActor actor,Vector3 start,Vector3 direction,float distance,float gap,bool visual=false)
    {
        if(!actor.gameObject.activeInHierarchy)return distance;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            distance=Clearance(start,direction,distance,visual?other.RoadFeet:other.transform.position,Gap(other,gap));
            if(distance<.0001f)break;
        }
        return distance;
    }

    internal static float Clearance(Vector3 start,Vector3 direction,float distance,Vector3 other,float gap)
    {
        var offset=other-start;
        float finalHeight=offset.y-direction.y*distance;
        if(offset.y>.28f && finalHeight>.28f || offset.y<-.28f && finalHeight<-.28f)return distance;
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

    internal static Vector3 Move(CampusActor actor,Vector3 start,Vector3 target,float travel,float gap,bool visual=false)
    {
        var movement=target-start;
        float distance=movement.magnitude;
        if(distance<.0001f)return target;
        float allowed=Clearance(actor,start,movement/distance,Mathf.Min(travel,distance),gap,visual);
        return start+movement*(allowed/distance);
    }

    internal static bool Sidestep(CampusActor actor,Vector3 start,Vector3 origin,Vector3 end,float travel,out Vector3 next)
    {
        next=start;
        var route=end-origin;route.y=0;
        float length=route.magnitude;
        if(length<.7f || travel<.006f)return false;
        var tangent=route/length;
        var side=Vector3.Cross(Vector3.up,tangent);
        float lateral=Vector3.Dot(start-origin,side);
        float forward=Vector3.Dot(start-origin,tangent);
        if(forward<.12f || forward>length-.25f)return false;
        var lobby=actor.Building==1 && actor.Floor==1?GroundLobby():null;
        bool lobbyAisle=lobby!=null && InLobbyAisle(lobby,start);
        float preferred=1,closest=1.2f;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            var offset=other.transform.position-start;
            if(Mathf.Abs(offset.y)>.28f)continue;
            float ahead=Vector3.Dot(offset,tangent),across=Vector3.Dot(offset,side);
            if(ahead<0 || ahead>=closest || Mathf.Abs(across)>=IndoorGap)continue;
            closest=ahead;
            preferred=across>.12f?-1:1;
        }
        if(lobbyAisle && !InLobbyAisle(lobby,start+side*(IndoorGap*preferred)) &&
            InLobbyAisle(lobby,start-side*(IndoorGap*preferred)))preferred=-preferred;
        for(int i=0;i<2;i++){
            float sign=i==0?preferred:-preferred;
            float limit=Mathf.Min(.285f-lateral*sign,travel*.72f);
            if(lobbyAisle){
                limit=travel*.72f;
                if(!InLobbyAisle(lobby,start+side*(limit*sign)))continue;
            }
            if(limit<=.004f || Clearance(actor,start,side*sign,limit,IndoorGap)<limit-.001f)continue;
            next=start+side*(limit*sign);
            return true;
        }
        return false;
    }

    static CampusRoom GroundLobby()
        =>CampusLobby.Room(System.Array.Find(CampusPlans.Load().floors,plan=>plan.building==1 && plan.level==1));

    static bool InLobbyAisle(CampusRoom lobby,Vector3 point)
        =>point.x>.56f && point.x<13.90f && Mathf.Abs(point.z)<.53f ||
            Mathf.Abs(point.x-lobby.x)<.53f && point.z>lobby.z-lobby.depth*.5f+.09f && point.z<.35f;
}
