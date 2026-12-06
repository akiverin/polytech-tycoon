using UnityEngine;

// Walking space is sampled from the same road geometry as the ground and vehicles.
internal static class CampusPathTraffic
{
    internal const float RollingLane=.94f;
    // Signed against the route tangent, including on road segments shared by different itineraries.
    internal static float WalkerLane(bool forward,int person)
        =>(forward?1:-1)*(.59f+(person%3)*.25f);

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

    internal static Vector3 Refuge(Vector3 feet,Vector3 original,int profile)
    {
        if(original.sqrMagnitude<.000001f || !RoadAt(feet,3.8f,out var road))return original;
        float lane=Vector3.Dot(feet-road.center,road.right);
        float side=Mathf.Abs(lane)>.18f?Mathf.Sign(lane):Mathf.Sign(Vector3.Dot(original,road.right));
        float gate=GateProximity(feet);
        float width=road.width+Mathf.Lerp(.59f,.92f,(WalkingSlot(profile)+2)*.25f);
        // Keep to the same side of traffic, narrowing the refuge between the checkpoint posts.
        width=Mathf.Lerp(width,road.width-.29f+(WalkingSlot(profile)+2)*.045f,gate);
        // Preserve spacing when a whole row steps onto the same verge.
        Vector3 stagger=new Vector3(-road.right.z,0,road.right.x)*(WalkingSlot(profile)*.56f);
        var shoulder=road.center+road.right*(side*width)+stagger;
        if(!UsableRefuge(shoulder))shoulder=road.center-road.right*(side*width)+stagger;
        if(!UsableRefuge(shoulder))return Vector3.zero;
        shoulder.y=feet.y;
        return shoulder-feet;
    }

    static bool UsableRefuge(Vector3 point)
    {
        var map=new Vector2(point.x,point.z);
        return CampusSite.DryLand(point,.32f) && !CampusSite.Parking.Contains(map) && !CampusSite.ExtraParking.Contains(map);
    }

    static bool OnTerrace(Vector3 point,float width)
    {
        var terrace=CampusSite.Terrace;
        return Mathf.Abs(point.x-terrace.x)<width && point.z>terrace.z-2f && point.z<terrace.z+3.1f;
    }

    internal static bool CanAnticipate(Vector3 point)
    {
        if(point.y>.23f)return false;
        if(OnTerrace(point,.96f))return true;
        if(!RoadAt(point,2.7f,out var road))return false;
        float width=road.width+.15f;
        return CampusSite.GroundDistanceSquared(point,road.center)<width*width;
    }

    internal static bool ClearSteering(Vector3 point)
    {
        if(!CampusSite.DryLand(point,.25f))return false;
        if(OnTerrace(point,.88f))return true;
        if(!RoadAt(point,2.6f,out var road))return false;
        float width=road.width-Mathf.Lerp(.16f,.43f,GateProximity(point));
        return CampusSite.GroundDistanceSquared(point,road.center)<=width*width;
    }
}
