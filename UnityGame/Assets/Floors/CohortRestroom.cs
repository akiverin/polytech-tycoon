using UnityEngine;

internal sealed partial class CohortJourney
{
    int restroomStudent=-1,restroomTriedBell=-1;
    CampusRoom reservedRestroom;
    FloorTraffic restroomTraffic;
    float restroomWaitUntil;
    bool restroomReturning;

    internal void TryRestroomVisit()
    {
        int bell=state.timetableStart;
        if(leavingCampus || walkingToClass || !state.IsRoomTeaching(room.Key) ||
            restroomStudent>=0 || restroomTriedBell==bell || SeatCount==0)return;
        // A stable seed gives each cohort one chance during the middle of a class.
        uint seed=unchecked((uint)(bell ^ (group+13)*19349663));
        seed^=seed>>16;seed*=2246822519u;seed^=seed>>13;
        float start=bell+24+(seed>>8)%30;
        if(CampusClock.CampusMinutes<start)return;
        restroomTriedBell=bell;
        if(seed%91!=0 || CampusClock.CampusMinutes>start+4)return;

        int seat=(int)((seed>>16)%(uint)SeatCount);
        var walker=students[seat];
        if(!walker.actor.gameObject.activeInHierarchy || walker.next<walker.path.Count || walker.traffic==null)return;
        CampusRoom washroom=null;
        float closest=float.PositiveInfinity;
        foreach(var wc in plan.rooms){
            if(wc.kind!="wc" || state.Get(wc.Key)==null || walker.traffic.Restrooms.Contains(wc))continue;
            float distance=(wc.Position-room.Position).sqrMagnitude;
            if(distance<closest){washroom=wc;closest=distance;}
        }
        if(washroom==null)return;

        restroomStudent=seat;reservedRestroom=washroom;restroomTraffic=walker.traffic;
        restroomTraffic.Restrooms.Add(washroom);
        restroomWaitUntil=0;restroomReturning=false;
        walker.Route(walker.Position,0);
        LeaveDesk(walker,seat);
        AddRestroomApproach(walker);
        walker.path.Add(RestroomDoor(-.32f));
    }

    Vector3 RestroomDoor(float distance)
    {
        int side=CampusFloorMesh.DoorSide(reservedRestroom);
        if(CampusFloorMesh.SideDoor(reservedRestroom))
            return reservedRestroom.Local(side*(reservedRestroom.width*.5f+distance),Ground,0);
        return reservedRestroom.Local(0,Ground,side*(reservedRestroom.depth*.5f+distance));
    }

    void AddRestroomApproach(Walker walker)
    {
        if(stem || CampusFloorMesh.SideDoor(reservedRestroom))walker.path.Add(Corner(.04f));
        walker.path.Add(RestroomDoor(.58f));
        walker.path.Add(RestroomDoor(.12f));
    }

    string RestroomActivity(bool arrived)
    {
        if(restroomReturning){
            if(arrived)ReleaseRestroom();
            return arrived?"Вернулся на пару":"Возвращается на пару";
        }
        if(!arrived)return "Идёт в санузел";
        if(restroomWaitUntil==0)restroomWaitUntil=CampusCommute.Minute+3;
        if(CampusCommute.Minute<restroomWaitUntil)return "В санузле";

        var walker=students[restroomStudent];
        walker.Route(walker.Position,0);
        walker.path.Add(RestroomDoor(.12f));
        walker.path.Add(RestroomDoor(.58f));
        if(stem || CampusFloorMesh.SideDoor(reservedRestroom))walker.path.Add(Corner(.04f));
        walker.path.Add(HallAtDoor);ToDestination(walker,restroomStudent);
        restroomReturning=true;
        return "Возвращается на пару";
    }

    void ReleaseRestroom()
    {
        if(reservedRestroom!=null)restroomTraffic?.Restrooms.Remove(reservedRestroom);
        reservedRestroom=null;
        restroomTraffic=null;
        restroomStudent=-1;
    }
}
