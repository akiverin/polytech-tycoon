using UnityEngine;

internal sealed partial class CohortJourney
{
    enum BreakPlace { Hall, Lounge, Outside }
    readonly int group;
    readonly BreakPlace[] places;
    readonly int[] loungeSlot;
    bool walkingToClass;
    internal int GroupLabelIndex=>Mathf.Max(0,group);
    internal string GroupName=>"Группа "+(GroupLabelIndex+1).ToString("00");
    internal bool MapPin(Camera camera,out Vector2 pixel,out string label)
    {
        bool onBreak=state.timetableStage==2;
        bool atLunch=onBreak && DiningActive;
        string place=onBreak?(atLunch?"Обед":AcademicState.PrimaryClassrooms(room.Key)?"Коворкинг":"Перемена"):room.code;
        label=GroupName+"   ·   "+place;
        if(!walkingToClass && (!onBreak || !atLunch && !AcademicState.PrimaryClassrooms(room.Key))){
            var header=camera.WorldToScreenPoint(room.Local(0,2.2f,room.depth*.43f));
            pixel=new Vector2(header.x,header.y);return header.z>0;
        }
        float x=0,top=float.MinValue;int count=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            if(!w.visible || !w.actor.gameObject.activeSelf)continue;
            if(onBreak && (atLunch?lunchSteps[i]==LunchStep.Away:places[i]!=BreakPlace.Lounge))continue;
            var point=camera.WorldToScreenPoint(w.Position+Vector3.up*1.25f);
            if(point.z<=0 || point.x<0 || point.x>Screen.width || point.y<0 || point.y>Screen.height)continue;
            x+=point.x;top=Mathf.Max(top,point.y);count++;
        }
        pixel=count>0?new Vector2(x/count,top):Vector2.zero;return count>0;
    }
    internal bool AllAtDestination {get;private set;}
    internal void UpdateScheduledSeats(int capacity)
    {
        if(walkingToClass || state.timetableStage==2 || capacity<=seats)return;
        int previous=seats;seats=capacity;
        for(int i=previous;i<Mathf.Min(seats,students.Length);i++){
            var w=students[i];w.Route(w.Position,(i-previous)*.35f);w.path.Add(HallAtDoor);ToDestination(w,i);
        }
        AllAtDestination=false;
    }

    Vector3 Corner(float lane)=>new Vector3(0,Ground,lane);
    Vector3 RestNearClass(int index)=>room.IsHall
        ?AtDoor((index%8-3.5f)*.61f,.22f+(index/8)*.39f)
        :AtDoor((index%4-1.5f)*.69f,.32f+(index/4)*.43f);
    void LeaveDesk(Walker w,int index)
    {
        if(index<seats){
            w.path.Add(BehindChair(index,false));w.path.Add(BehindChair(index,true));
            if(room.IsHall)
                for(int row=index/4-1;row>=0;row--)w.path.Add(BehindChair(row*4,true));
            w.path.Add(AtDoor(0,-.17f));
        }
        w.path.Add(HallAtDoor);
    }
    void ToLounge(Walker w,int slot)
    {
        w.path.Add(Corner(.19f));w.path.Add(CampusStudios.LoungeEntry(plan));w.path.Add(CampusStudios.LoungeTurn(plan,slot));
        w.path.Add(CampusStudios.LoungeApproach(plan,slot));w.path.Add(CampusStudios.LoungePlace(plan,slot));
        w.finalPose=slot<state.LoungeSeats(plan)?5:4;
        w.seatFacing=slot<4?Vector3.back:Vector3.forward;
    }
    string LoungeActivity(Walker walker,int slot)
    {
        bool seated=slot<state.LoungeSeats(plan);
        walker.finalPose=seated?5:4;
        return !seated?"Обсуждает проект стоя":slot<4?"Читает на диване в коридоре":"Готовится за ноутбуком";
    }
    void FromLounge(Walker w,int slot)
    {
        w.path.Add(CampusStudios.LoungeApproach(plan,slot));w.path.Add(CampusStudios.LoungeTurn(plan,slot));
        w.path.Add(CampusStudios.LoungeEntry(plan));w.path.Add(Corner(-.19f));
    }

    internal void FirstWalk(bool alreadyInRoom)
    {
        walkingToClass=true;AllAtDestination=alreadyInRoom;
        if(alreadyInRoom)return;
        for(int i=0;i<students.Length;i++){
            var w=students[i];w.Route(ArrivalDoor(i),i*.25f);w.actor.gameObject.SetActive(false);
            w.path.Add(ArrivalHall(i));
            if(room.x<0 || stem)w.path.Add(Corner(-.19f));
            w.path.Add(HallAtDoor);ToDestination(w,i);
        }
    }

    internal void StartScheduledRest(bool restoring)
    {
        walkingToClass=false;AllAtDestination=false;
        bool lunchTurn=room.Key==state.campusLunchRoom;
        bool useLounge=AcademicState.PrimaryClassrooms(room.Key);
        if(lunchTurn && state.diningMask!=0)BeginLunch(false);
        int restRank=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            if(lunchTurn && (state.timetableDinersMask&(1<<i))!=0){
                places[i]=BreakPlace.Hall;
                if((state.pendingMeals&(1<<i))==0 && restoring){
                    w.carrying=false;w.Route(RestNearClass(i),0);lunchSteps[i]=LunchStep.Away;
                }
                continue;
            }
            w.carrying=false;w.Route(w.Position,i*.27f);
            LeaveDesk(w,i);
            if(useLounge && restRank<4){
                places[i]=BreakPlace.Lounge;loungeSlot[i]=(room.Key==AcademicState.FirstRoom?0:4)+restRank;ToLounge(w,loungeSlot[i]);
            }else if(useLounge){
                places[i]=BreakPlace.Outside;w.path.Add(Corner(-.16f));w.path.Add(LiftHall(i));w.path.Add(LiftDoor(i));w.finalPose=-1;
            }else {places[i]=BreakPlace.Hall;w.path.Add(RestNearClass(i));}
            restRank++;
        }
        // A saved break with every receipt collected can still have students resting.
        if(!DiningActive)Change(Phase.Ready);
    }

    internal void ExchangeRooms(CampusRoom destination,RoomProgress progress)
    {
        // Keep the same people while rotating the four students who get first choice of seats.
        var ordered=new Walker[students.Length];
        for(int i=0;i<students.Length;i++){
            var w=students[i];int next=(i+4)%students.Length;ordered[next]=w;w.carrying=false;
            if(places[i]==BreakPlace.Outside){
                w.Route(LiftDoor(i),.48f+i*.29f);w.actor.gameObject.SetActive(false);
                w.path.Add(LiftHall(i));w.path.Add(Corner(-.17f));
            }else{
                w.Route(w.Position,i*.30f);
                if(places[i]==BreakPlace.Lounge)FromLounge(w,loungeSlot[i]);
            }
        }
        System.Array.Copy(ordered,students,students.Length);
        room=destination;doorSide=CampusFloorMesh.DoorSide(room);seats=progress.Seats;attended=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];w.path.Add(HallAtDoor);ToDestination(w,i);
        }
        Change(Phase.Ready);walkingToClass=true;AllAtDestination=false;
    }

    internal void TickTimetable(float dt)
    {
        animation+=dt;
        if(DiningActive)TickLunch(dt);
        bool done=true;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            if(state.timetableStage!=2 && WaitAtCampusGate(w,i,true))continue;
            if(w.visible && !w.actor.gameObject.activeSelf && w.delay<=0)w.actor.gameObject.SetActive(true);
            bool arrived;
            if(DiningActive){
                if(lunchSteps[i]!=LunchStep.Away){w.actor.Activity=GroupName+" · "+w.actor.Activity;done=false;continue;}
                arrived=w.next>=w.path.Count && w.delay<=0;
            }else arrived=w.Step(dt,world.Cam,animation+i*.31f);
            done &= arrived;
            string detail;
            if(state.timetableStage==2){
                if(places[i]==BreakPlace.Lounge)detail=arrived?LoungeActivity(w,loungeSlot[i]):"Идёт в коворкинг";
                else if(places[i]==BreakPlace.Outside)detail="Выходит на прогулку";
                else detail="Отдыхает после обеда";
            }else if(!arrived)detail="Идёт в "+room.code;
            else if(i>=seats)detail="Ждёт места у "+room.code;
            else detail=(state.IsRoomTeaching(room.Key)?"На паре в ":"Ожидает звонка в ")+room.code;
            w.actor.Activity=GroupName+" · "+detail;
        }
        AllAtDestination=done;
        if(done && state.timetableStage!=2)walkingToClass=false;
    }
}
