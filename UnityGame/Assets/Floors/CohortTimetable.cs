using UnityEngine;

internal sealed partial class CohortJourney
{
    enum BreakPlace { Hall, Lounge, Outside, Seat, Gallery }
    readonly int group;
    readonly BreakPlace[] places;
    readonly int[] loungeSlot;
    bool walkingToClass,leavingCampus;
    int cohortDay;

    internal int GroupLabelIndex=>Mathf.Max(0,group);
    internal string GroupName {get;}
    readonly System.Collections.Generic.Dictionary<string,string> labels=new();
    CampusRoom activityRoom;
    string goingToClass,atLesson,beforeBell,waitingForSeat,waitingForGroup;

    string ActivityLabel(string detail)
    {
        if(group<0)return detail;
        if(!labels.TryGetValue(detail,out var label))labels[detail]=label=GroupName+" · "+detail;
        return label;
    }
    internal bool MapPin(Camera camera,out Vector2 pixel,out string label)
    {
        if(leavingCampus){pixel=default;label=null;return false;}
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
        if(leavingCampus || walkingToClass || state.timetableStage==2 || capacity<=seats)return;
        int previous=seats;seats=capacity;
        for(int i=previous;i<Mathf.Min(seats,students.Length);i++){
            var w=students[i];w.Route(w.Position,(i-previous)*.35f);w.path.Add(HallAtDoor);ToDestination(w,i);
        }
        AllAtDestination=false;
    }

    Vector3 Corner(float lane)=>new Vector3(0,Ground,lane);
    Vector3 RestNearClass(int index)
    {
        int perSide=room.IsHall?4:2;
        int spot=index%(2*perSide);
        float side=spot<perSide?-1:1;
        float inner=room.IsHall?1.06f:.72f;
        return AtDoor(side*(inner+(perSide-1-spot%perSide)*.50f),.28f+(index/(2*perSide))*.46f);
    }
    void LeaveDesk(Walker w,int index)
    {
        if(index<seats && CampusFloorMesh.Contains(room,w.Position)){
            int occupied=CampusInteriorNavigation.OccupiedChair(room,w.Position,seats);
            AddChairExit(w,occupied>=0?occupied:index);
            w.path.Add(CampusInteriorNavigation.ClassroomDoor(room,.13f));
        }
        w.path.Add(HallAtDoor);
        w.clearByWaypoint=w.path.Count;
        w.path.Add(HallLane(true));
    }
    void ToLounge(Walker w,int slot)
    {
        w.outingStart=w.path.Count-1;
        w.path.Add(Corner(.19f));w.path.Add(CampusStudios.LoungeEntry(plan));w.path.Add(CampusStudios.LoungeTurn(plan,slot));
        w.path.Add(CampusStudios.LoungeApproach(plan,slot));w.path.Add(CampusStudios.LoungePlace(plan,slot));
        w.finalPose=slot<state.LoungeSeats(plan)?5:4;
        w.seatFacing=CampusStudios.LoungeFacing(plan,slot);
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
            var w=students[i];w.Route(ArrivalDoor(i),(i+group%7)*.44f);w.actor.gameObject.SetActive(false);
            WalkOut(w,i);
            if(room.x<0 || stem)w.path.Add(GroundLobby?HallBend():Corner(-.19f));
            w.path.Add(HallAtDoor);
            w.clearByWaypoint=w.path.Count;
            // While a group exits one cabin, the next batch waits for it to clear
            // the merge across both elevator doors.
            if(i>=4)w.aheadAtDoor=students[i/4*4-1];
            ToDestination(w,i);
        }
    }

    internal void SetOffCampus()
    {
        leavingCampus=true;
        foreach(var w in students)w.Route(w.Position,0,false);
        AllAtDestination=true;
    }

    void StartCampusDeparture()
    {
        if(leavingCampus)return;
        leavingCampus=true;
        walkingToClass=false;AllAtDestination=false;
        ReleaseRestroom();
        LeaveForStop();
    }

    internal void StartScheduledRest(bool restoring)
    {
        if(leavingCampus)return;
        if(CampusCommute.Minute >= AcademicState.GroupEndMinute(group)){
            StartCampusDeparture();return;
        }
        ReleaseRestroom();
        walkingToClass=false;AllAtDestination=false;
        bool lunchTurn=room.Key==state.campusLunchRoom;
        bool useLounge=AcademicState.PrimaryClassrooms(room.Key);
        if(lunchTurn && state.diningMask!=0)BeginLunch(false);
        int restRank=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            // Keep the front rows seated while those nearest the corridor take a walk.
            if(room.IsHall && i>=4 && i!=5 && i!=6){
                places[i]=BreakPlace.Seat;
                w.clearByWaypoint=0;
                continue;
            }
            if(lunchTurn && (state.timetableDinersMask&(1<<i))!=0){
                places[i]=BreakPlace.Hall;
                if((state.pendingMeals&(1<<i))==0 && restoring){
                    w.carrying=false;w.Route(RestNearClass(i),0);lunchSteps[i]=LunchStep.Away;
                }
                continue;
            }
            w.carrying=false;w.Route(w.Position,ReleaseOrder(i)*.45f);
            LeaveDesk(w,i);
            int loungeShare=(state.LoungeSeats(plan)+1)/2;
            if(useLounge && restRank<loungeShare){
                places[i]=BreakPlace.Lounge;loungeSlot[i]=(room.Key==AcademicState.FirstRoom?0:loungeShare)+restRank;
                ToLounge(w,loungeSlot[i]);
            }else if(WalksGallery(i)){
                places[i]=BreakPlace.Gallery;
                ToGallery(w,i);
            }else if(useLounge){
                places[i]=BreakPlace.Outside;w.outingStart=w.path.Count-1;
                w.path.Add(Corner(-.16f));WalkDown(w,i);w.finalPose=-1;
            }else {places[i]=BreakPlace.Hall;w.path.Add(RestNearClass(room.IsHall?ReleaseOrder(i):i));}
            restRank++;
        }
        StageRoomExits();
        // A saved break with every receipt collected can still have students resting.
        if(!DiningActive)Change(Phase.Ready);
    }

    internal void ExchangeRooms(CampusRoom destination,RoomProgress progress)
    {
        if(leavingCampus){
            room=destination;doorSide=CampusFloorMesh.DoorSide(room);seats=progress.Seats;
            return;
        }
        if(room.IsHall && room==destination){
            ResumeLectureHall();
            return;
        }
        // Keep the same people while rotating the four students who get first choice of seats.
        var ordered=new Walker[students.Length];
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            int next=destination==room && seats>=students.Length?i:(i+4)%students.Length;
            ordered[next]=w;w.carrying=false;
            if(w.outingStart>=0 && w.next<w.path.Count){
                // The bell rang mid-outing. Return along the section this student actually walked.
                RetraceOuting(w,i*.20f);
            }else if(DiningActive && w.visible && cafeteria!=null && CampusFloorMesh.Contains(cafeteria,w.Position)){
                w.Route(w.Position,i*.10f);
                LeaveCafeteria(w,w.Position,seatSlot[i]);
                if(destination.x>0)w.path.Add(HallBend());
            }else if(destination!=room && w.visible && CampusFloorMesh.Contains(room,w.Position)){
                w.Route(w.Position,i*.10f);
                LeaveDesk(w,i);
                if((room.x<0)!=(destination.x<0) || stem)w.path.Add(HallBend());
            }else if(places[i]==BreakPlace.Outside){
                w.Route(ArrivalDoor(i),.48f+i*.42f);w.actor.gameObject.SetActive(false);
                WalkOut(w,i);w.path.Add(Corner(-.17f));
            }else if(places[i]==BreakPlace.Gallery){
                RetraceOuting(w,i*.43f);
            }else{
                w.Route(w.Position,i*.43f);
                if(places[i]==BreakPlace.Lounge)FromLounge(w,loungeSlot[i]);
            }
        }
        System.Array.Copy(ordered,students,students.Length);
        room=destination;doorSide=CampusFloorMesh.DoorSide(room);seats=progress.Seats;attended=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            ToDestination(w,i);
        }
        StageClassEntries();
        Change(Phase.Ready);walkingToClass=true;AllAtDestination=false;
    }

    void ResumeLectureHall()
    {
        for(int i=0;i<students.Length;i++){
            if(places[i]==BreakPlace.Seat)continue;
            var walker=students[i];
            if(places[i]==BreakPlace.Gallery){
                RetraceOuting(walker,0);
                ToDestination(walker,i);
            }else if(CampusFloorMesh.Contains(room,walker.Position)){
                var previous=walker.path.GetRange(0,walker.next);
                walker.Route(walker.Position,0,true,5);
                for(int point=previous.Count-1;point>=0;point--)walker.path.Add(previous[point]);
                walker.path.Add(Seat(i,Ground));
                walker.seatFacing=CampusFloorMesh.SeatFacing(room,i);
            }else{
                walker.Route(walker.Position,0);
                ToDestination(walker,i);
            }
        }
        StageClassEntries();
        Change(Phase.Ready);walkingToClass=true;AllAtDestination=false;
    }

    void StageClassEntries()
    {
        var entrance=HallLane(false);
        var ordered=(Walker[])students.Clone();
        System.Array.Sort(ordered,(a,b)=>(a.Position-entrance).sqrMagnitude.CompareTo((b.Position-entrance).sqrMagnitude));
        Walker leader=null;
        foreach(var walker in ordered){
            if(walker.clearByWaypoint==0 || walker.next>=walker.path.Count)continue;
            walker.aheadAtDoor=leader;
            walker.waitFrom=Mathf.Max(0,walker.clearByWaypoint-3);
            walker.delay=Mathf.Min(walker.delay,.25f);
            leader=walker;
        }
    }

    internal void TickTimetable(float dt)
    {
        animation+=dt;
        if(cohortDay!=CampusClock.DayIndex){
            if(leavingCampus){leavingCampus=false;FirstWalk(false);}
            cohortDay=CampusClock.DayIndex;
        }
        if(state.timetableEnabled && CampusCommute.Minute>=AcademicState.GroupEndMinute(group) &&
            (!state.IsRoomTeaching(room.Key) || CampusClock.CampusMinutes>=state.timetableStart+AcademicState.TimetableLessonMinutes))
            StartCampusDeparture();
        bool restingOffCamera=!root.gameObject.activeSelf && !DiningActive && restroomStudent<0;
        if(AllAtDestination && (leavingCampus || restingOffCamera))return;
        if(DiningActive)TickLunch(dt);
        if(activityRoom!=room){
            activityRoom=room;goingToClass="Идёт в "+room.code;atLesson="На паре в "+room.code;
            beforeBell="Ожидает звонка в "+room.code;waitingForSeat="Ждёт места у "+room.code;
            waitingForGroup="Пропускает группу по пути в "+room.code;
        }
        bool inClass=state.IsRoomTeaching(room.Key);
        bool done=true;
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            w.actor.WaitingRoom=null;
            if(!leavingCampus && state.timetableStage!=2 && WaitAtCampusGate(w,i,true)){
                done=false;
                continue;
            }
            bool arrived;
            if(DiningActive){
                if(lunchSteps[i]!=LunchStep.Away){done=false;continue;}
                arrived=w.next>=w.path.Count && w.delay<=0;
            }else arrived=w.Step(dt,world.Cam,animation+i*.31f);
            done &= arrived;
            string detail;
            if(!arrived && w.WaitingForGroup)
                detail=leavingCampus?"Пропускает группу на выходе":state.timetableStage==2?"Пропускает группу":waitingForGroup;
            else if(leavingCampus)detail="Выходит после последней пары";
            else if(restroomStudent==i)detail=RestroomActivity(arrived);
            else if(state.timetableStage==2){
                if(places[i]==BreakPlace.Lounge)detail=arrived?LoungeActivity(w,loungeSlot[i]):"Идёт в коворкинг";
                else if(places[i]==BreakPlace.Gallery)detail=arrived?"Осматривает учебное крыло":"Гуляет по корпусу";
                else if(places[i]==BreakPlace.Outside)detail="Выходит на прогулку";
                else if(places[i]==BreakPlace.Seat)detail="Остался в аудитории";
                else detail="Отдыхает в коридоре";
            }else if(!arrived)detail=goingToClass;
            else if(i>=seats){detail=waitingForSeat;w.actor.WaitingRoom=room.Key;}
            else detail=inClass?atLesson:beforeBell;
            w.actor.Activity=ActivityLabel(detail);
        }
        AllAtDestination=done;
        if(done && state.timetableStage!=2)walkingToClass=false;
    }

    bool WalksGallery(int index)
    {
        int pick=(GroupLabelIndex+state.timetableRound)%4;
        bool lunch=AcademicState.IsLunchMinute(state.timetableStart+AcademicState.TimetableLessonMinutes);
        return index==pick || lunch && index==pick+4;
    }

    void ToGallery(Walker walker,int index)
    {
        int seed=GroupLabelIndex*3+index+state.timetableRound;
        walker.outingStart=walker.path.Count-1;
        bool toStem=plan.building==2 && !stem && seed%3==0;
        bool towardWest=stem?seed%2==0:room.x>0;
        // The opposite half of the hall stays clear of people resting by this classroom.
        float lane=stem?(towardWest?.24f:-.23f):doorSide*.43f;
        if(stem){
            walker.path.Add(new Vector3(lane,Ground,room.z));
            walker.path.Add(CampusFloorMesh.CorridorAt(plan,0,lane));
        }else{
            walker.path.Add(CampusFloorMesh.CorridorAt(plan,HallLane(true).x,lane));
            walker.path.Add(CampusFloorMesh.CorridorAt(plan,0,lane));
        }
        float distance=7.15f+(seed%7)*.69f;
        if(towardWest && plan.building==1 && plan.level==3)distance=Mathf.Min(8.15f,distance);
        var point=toStem?new Vector3(.26f,Ground,-distance):CampusFloorMesh.CorridorAt(plan,towardWest?-distance:distance,lane);
        walker.path.Add(point);
        walker.path.Add(point+(toStem?Vector3.right:Vector3.forward)*.13f);
    }

    static void RetraceOuting(Walker walker,float wait)
    {
        int start=walker.outingStart,progress=walker.next;
        var old=walker.path.ToArray();
        walker.Route(walker.Position,wait);
        // A bell can ring before the walk has ended. Reverse the stretch already
        // walked, or finish getting out through the door before turning back.
        if(progress<=start){
            for(int i=progress;i<=start;i++)walker.path.Add(old[i]);
        }else{
            for(int i=progress-1;i>=start;i--)walker.path.Add(old[i]);
        }
    }
}
