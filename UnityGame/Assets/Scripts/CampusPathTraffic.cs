using System;
using UnityEngine;

// Main paths have two walking lanes in the middle and a through lane on each outer edge.
internal static class CampusPathTraffic
{
    internal const float RollingLane=.94f;
    internal static float WalkerLane(bool forward,int person)
        =>(forward?1:-1)*(.35f+(person%3-1)*.17f);

    internal static bool Blocks(Vector2 occupant,Vector2 start,Vector2 end,float gap,bool joining,bool rolling)
    {
        var motion=end-start;
        if(!rolling || motion.sqrMagnitude<.000001f){
            float next=(occupant-end).sqrMagnitude;
            return next<gap*gap && (joining || next<(occupant-start).sqrMagnitude-.00001f);
        }
        // A bicycle needs room lengthwise and fits neatly beside someone on foot.
        Vector2 forward=motion.normalized,right=new Vector2(forward.y,-forward.x);
        float Distance(Vector2 delta)
        {
            float along=Vector2.Dot(delta,forward)/gap,side=Vector2.Dot(delta,right)/.52f;
            return along*along+side*side;
        }
        float nextDistance=Distance(occupant-end);
        return nextDistance<1 && (joining || nextDistance<Distance(occupant-start)-.00001f);
    }

    internal static bool TryPass(Vector3 current,Vector3 desired,Vector2 movement,bool rolling,
        Func<Vector3,bool> clear,out Vector3 next)
    {
        next=current;
        float step=movement.magnitude;
        if(step<.0001f)return false;
        var forward=new Vector3(movement.x,0,movement.y)/step;
        var right=new Vector3(forward.z,0,-forward.x);
        var shore=CampusOutdoorRoutes.Shore;
        float shoreDistance=shore.Nearest(current);
        var shoreCenter=shore.At(shoreDistance);
        bool onShore=(new Vector2(shoreCenter.x-current.x,shoreCenter.z-current.z)).sqrMagnitude<1.17f*1.17f;
        if(!onShore && (Mathf.Abs(current.x+.72f)>.96f || current.z<-5.4f || current.z>-.6f))return false;
        for(int i=0;i<4;i++){
            float side=(i%2==0?1:-1),advance=i<2?.36f:0f;
            var candidate=current+step*(forward*advance+right*(side*(i<2?.92f:1f)));
            candidate.y=desired.y;
            if(onShore){
                float nearest=shore.Nearest(candidate);
                Vector3 center=shore.At(nearest);
                float radius=rolling?1.06f:1.01f;
                if((new Vector2(center.x-candidate.x,center.z-candidate.z)).sqrMagnitude>radius*radius)continue;
            }else if(Mathf.Abs(candidate.x+.72f)>.88f)continue;
            if(clear(candidate)){next=candidate;return true;}
        }
        return false;
    }
}
