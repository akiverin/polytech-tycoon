using UnityEngine;

internal static class CampusStairs
{
    internal const float Level=.17f, Rise=.108f, Start=.65f, Tread=.185f, Lane=.68f;
    internal const int Steps=9;
    internal static CampusRoom Room(FloorPlan plan)=>System.Array.Find(plan.rooms,r=>r.kind=="stairs");
    internal static Vector3 Landing(CampusRoom stair)=>stair.Local(0,Level,.99f);
    internal static Vector3 Near(CampusRoom stair,bool up)=>stair.Local(up?-Lane:Lane,Level,Start+.10f);
    internal static Vector3 Step(CampusRoom stair,bool up,int index)
        =>stair.Local(up?-Lane:Lane,Level+Rise*(index+1)*(up?1:-1),Start-(index+.5f)*Tread);
    internal static Vector3 Far(CampusRoom stair,bool up)=>stair.Local(up?-Lane:Lane,Level+Rise*Steps*(up?1:-1),Start-Steps*Tread+.035f);
}
