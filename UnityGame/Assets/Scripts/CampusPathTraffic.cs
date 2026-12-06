using System;
using UnityEngine;

// Walking space is sampled from the same road geometry as the ground and vehicles.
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

    readonly struct RoadSample
    {
        internal readonly Vector3 center,right;
        internal readonly float width;
        internal RoadSample(Vector3 center,Vector3 direction,float width)
        {
            this.center=center;
            right=new Vector3(direction.z,0,-direction.x).normalized;
            this.width=width;
        }
    }

    static bool RoadAt(Vector3 position,float reach,out RoadSample road)
    {
        float closest=reach*reach;
        RoadSample nearest=default;
        Sample(CampusSite.Drives,CampusSite.DriveHalfWidth);
        Sample(CampusSite.AccessRoads,CampusSite.AccessHalfWidth);
        road=nearest;
        return closest<reach*reach;

        void Sample(Vector3[][] roads,float width)
        {
            foreach(var path in roads)
                for(int i=1;i<path.Length;i++){
                    var a=path[i-1];var b=path[i];
                    if(position.x<Mathf.Min(a.x,b.x)-reach || position.x>Mathf.Max(a.x,b.x)+reach ||
                        position.z<Mathf.Min(a.z,b.z)-reach || position.z>Mathf.Max(a.z,b.z)+reach)continue;
                    CampusSite.Project(position,a,b,out var center);
                    float distance=CampusSite.GroundDistanceSquared(position,center);
                    if(distance>=closest)continue;
                    closest=distance;
                    nearest=new RoadSample(center,b-a,width);
                }
        }
    }

    static int WalkingSlot(int profile)
        =>((profile+profile/5)%5+5)%5-2;

    static float GateProximity(Vector3 position)
        =>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.0f,4.0f,
            Mathf.Max(Mathf.Abs(position.x-CampusSite.GateX),Mathf.Abs(position.z-CampusSite.GateZ))));

    internal static Vector3 Spread(Vector3 position,int profile)
    {
        if(position.y>.24f || !RoadAt(position,1.65f,out var road))return position;
        float cross=Vector3.Dot(position-road.center,road.right);
        float gate=GateProximity(position);
        float spacing=Mathf.Min(Mathf.Lerp(.75f,.69f,gate),road.width*.34f);
        float access=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.1f,6f,Vector3.Distance(position,CampusSite.EntryFoot)));
        float pavement=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1.65f,Mathf.Sqrt(CampusSite.GroundDistanceSquared(position,road.center))));
        var next=position+road.right*((WalkingSlot(profile)*spacing-cross)*access*pavement);
        return CampusSite.DryLand(next,.22f)?next:position;
    }

    internal static Vector3 Refuge(Vector3 feet,Vector3 original,int profile)
    {
        if(original.sqrMagnitude<.000001f || !RoadAt(feet,3.8f,out var road))return original;
        float side=Mathf.Sign(Vector3.Dot(original,road.right));
        float gate=GateProximity(feet);
        float width=road.width+Mathf.Lerp(.59f,.92f,(WalkingSlot(profile)+2)*.25f);
        // Keep to the same side of traffic, narrowing the refuge between the checkpoint posts.
        width=Mathf.Lerp(width,road.width-.29f+(WalkingSlot(profile)+2)*.045f,gate);
        var shoulder=road.center+road.right*(side*width);
        if(!UsableRefuge(shoulder))shoulder=road.center-road.right*(side*width);
        if(!UsableRefuge(shoulder))return Vector3.zero;
        shoulder.y=feet.y;
        return shoulder-feet;
    }

    static bool UsableRefuge(Vector3 point)
    {
        var map=new Vector2(point.x,point.z);
        return CampusSite.DryLand(point,.32f) && !CampusSite.Parking.Contains(map) && !CampusSite.ExtraParking.Contains(map);
    }

    internal static bool TryPass(Vector3 current,Vector3 desired,Vector2 movement,bool rolling,int profile,
        Func<Vector3,bool> clear,out Vector3 next)
    {
        next=current;
        float step=movement.magnitude;
        if(step<.0001f)return false;
        var forward=new Vector3(movement.x,0,movement.y)/step;
        var right=new Vector3(forward.z,0,-forward.x);
        bool onRoad=RoadAt(current,2.7f,out var road) &&
            CampusSite.GroundDistanceSquared(current,road.center)<(road.width+.15f)*(road.width+.15f);
        var terrace=CampusSite.Terrace;
        bool onTerrace=Mathf.Abs(current.x-terrace.x)<.96f && current.z>terrace.z-2.0f && current.z<terrace.z+3.1f;
        if(!onRoad && !onTerrace)return false;
        // Move off an occupied lane toward the wider space at the centre of the road.
        float preferred=WalkingSlot(profile)>0?-1:1;
        if(onRoad && Vector3.Dot(right,road.right)<0)preferred=-preferred;
        for(int i=0;i<4;i++){
            float side=(i%2==0?1:-1)*preferred,advance=i<2?.36f:0f;
            var candidate=current+step*(forward*advance+right*(side*(i<2?.92f:1f)));
            candidate.y=desired.y;
            if(onRoad){
                if(!RoadAt(candidate,2.5f,out var nearby))continue;
                float limit=nearby.width-Mathf.Lerp(.19f,.43f,GateProximity(candidate));
                if(CampusSite.GroundDistanceSquared(candidate,nearby.center)>limit*limit || !CampusSite.DryLand(candidate,.22f))continue;
            }else if(Mathf.Abs(candidate.x-terrace.x)>.88f)continue;
            if(clear(candidate)){next=candidate;return true;}
        }
        return false;
    }
}
