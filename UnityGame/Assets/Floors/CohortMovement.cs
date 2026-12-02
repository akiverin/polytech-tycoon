using System.Collections.Generic;
using UnityEngine;

internal sealed partial class CohortJourney
{
    internal sealed class FloorTraffic
    {
        const float Gap=.38f;
        readonly Dictionary<Vector2Int,List<Walker>> grid=new();
        internal readonly HashSet<CampusRoom> Restrooms=new();

        static Vector2Int Cell(Vector3 point)=>new(Mathf.FloorToInt(point.x),Mathf.FloorToInt(point.z));

        internal void Begin()
        {
            foreach(var cell in grid.Values)cell.Clear();
        }

        internal void Add(CohortJourney group)
        {
            foreach(var walker in group.students){
                walker.traffic=this;
                if(!walker.visible || !walker.actor.gameObject.activeInHierarchy ||
                    walker.seatedWhileWaiting || (walker.finalPose==5 || walker.finalPose==6) && walker.next>=walker.path.Count)
                    continue;
                Track(walker);
            }
        }

        void Track(Walker walker)
        {
            var cell=Cell(walker.Position);
            if(!grid.TryGetValue(cell,out var occupants))
                grid.Add(cell,occupants=new List<Walker>(5));
            occupants.Add(walker);
        }

        internal bool Admit(Walker walker)
        {
            var cell=Cell(walker.Position);
            for(int z=-1;z<=1;z++)
                for(int x=-1;x<=1;x++){
                    if(!grid.TryGetValue(cell+new Vector2Int(x,z),out var occupants))continue;
                    foreach(var other in occupants)
                        if(other!=walker && other.actor.gameObject.activeInHierarchy &&
                            (other.Position-walker.Position).sqrMagnitude<Gap*Gap)return false;
                }
            Track(walker);
            return true;
        }

        internal bool Yield(Walker walker,Vector3 start,Vector3 segmentStart,Vector3 end,float travel,out Vector3 next)
        {
            next=start;
            var route=end-segmentStart;route.y=0;
            float length=route.magnitude;
            if(length<.7f || travel<.01f)return false;
            var side=Vector3.Cross(Vector3.up,route/length);
            float lateral=Vector3.Dot(start-segmentStart,side);
            float forward=Vector3.Dot(start-segmentStart,route/length);
            if(forward<.15f || forward>length-.25f)return false;
            float limit=Mathf.Min(.265f-lateral,travel*.65f);
            if(limit<=.01f || Clearance(walker,start,side,limit)<limit-.004f)return false;
            next=start+side*limit;
            return true;
        }

        internal float Clearance(Walker walker,Vector3 start,Vector3 direction,float distance)
        {
            var cell=Cell(start);
            for(int z=-1;z<=1;z++)
                for(int x=-1;x<=1;x++){
                    if(!grid.TryGetValue(cell+new Vector2Int(x,z),out var occupants))continue;
                    foreach(var other in occupants){
                        if(other==walker || !other.visible || !other.actor.gameObject.activeInHierarchy)continue;
                        var offset=other.Position-start;
                        if(Mathf.Abs(offset.y)>.21f)continue;
                        offset.y=0;
                        float ahead=Vector3.Dot(offset,direction);
                        if(ahead<=0 || ahead>distance+Gap)continue;
                        float sideways=offset.sqrMagnitude-ahead*ahead;
                        if(sideways>=Gap*Gap)continue;
                        distance=Mathf.Min(distance,Mathf.Max(0,ahead-Mathf.Sqrt(Gap*Gap-sideways)));
                    }
                }
            return distance;
        }
    }

    internal void RegisterTraffic(FloorTraffic traffic)
    {
        if(traffic!=null){traffic.Add(this);return;}
        foreach(var walker in students)walker.traffic=null;
    }
}
