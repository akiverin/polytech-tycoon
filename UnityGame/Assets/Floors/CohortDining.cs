using UnityEngine;

internal sealed partial class CohortJourney
{
    enum LunchStep { Away, WalkIn, Queue, AtTill, EatRoute, Eating, ReturnTray, Out }
    readonly LunchStep[] lunchSteps;
    readonly int[] queueSlot, seatSlot, firstQueuePoint;
    readonly System.Collections.Generic.List<int> diningLine=new();
    readonly float[] lunchTimer;
    CampusRoom cafeteria;
    RoomProgress kitchen;
    int sitting,waiting,walkingIn,visitingMask,session;
    public bool DiningActive=>phase==Phase.Lunch;
    public string DiningStatus=>(walkingIn>0?"В пути "+walkingIn+"   ·   ":"")+"Очередь "+waiting+"   ·   За столом "+sitting+" / "+kitchen.DiningSeats;
    public string DiningTakings=>state.diningServed+" порц.   +"+state.diningRevenue.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    public string LastLunch {get; private set;}

    bool BeginLunch(bool restoring)
    {
        cafeteria=System.Array.Find(plan.rooms,r=>r.kind=="canteen" && r.Key==state.diningRoom);
        kitchen=cafeteria==null?null:state.Get(cafeteria.Key);
        if(kitchen==null){
            // A legacy reassignment can leave a meal reservation on another floor.
            // There is no counter here to issue the pending receipts.
            state.EndDining(state.diningSession);
            return false;
        }
        session=state.diningSession;
        visitingMask=state.diningMask;
        sitting=waiting=walkingIn=0;
        int first=0;
        int attendees=visitingMask | state.legacyRestMask;
        while(group<0 && first<students.Length && (attendees&(1<<first))==0)first++;
        if(restoring){attended=first;Settle();}
        attended=group<0?state.attended:0;
        Change(Phase.Lunch);Layers(0);
        diningLine.Clear();
        int restOrder=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];w.carrying=false;w.mealWait=0;w.actor.WaitingRoom=null;
            lunchSteps[i]=LunchStep.Away;seatSlot[i]=-1;queueSlot[i]=-1;
            if((visitingMask&(1<<i))==0){
                if(group<0 && (state.legacyRestMask&(1<<i))!=0){
                    w.Route(w.Position,(i-first)*.3f);LeaveDesk(w,i-first);
                    places[i]=BreakPlace.Lounge;loungeSlot[i]=restOrder++;ToLounge(w,loungeSlot[i]);lunchTimer[i]=4.0f;
                }
                continue;
            }
            if((state.pendingMeals&(1<<i))==0){
                w.Route(LiftDoor(i),0,false);lunchSteps[i]=LunchStep.Out;continue;
            }
            int seat=i-first;
            w.Route(w.Position,ReleaseOrder(seat)*.46f);
            LeaveDesk(w,seat);
            if(room.x>0)w.path.Add(new Vector3(0,Ground,0));
            w.path.Add(CafeteriaDoor(.36f));w.path.Add(CafeteriaDoor(-.20f));
            // Enter behind the last place in the serpentine, keeping the route out of line.
            w.path.Add(cafeteria.Local(-.16f,Ground,-.15f));
            firstQueuePoint[i]=w.path.Count;
            walkingIn++;
            w.path.Add(CampusFloorMesh.DiningQueue(cafeteria,CampusFloorMesh.LastDiningSlot));
            lunchSteps[i]=LunchStep.WalkIn;
        }
        if(group<0)StageRoomExits();
        return true;
    }

    internal void ReturnForBell()
    {
        if(!DiningActive || group>=0)return;
        // Already-issued meals have receipts. Students still waiting leave without a charge.
        LastLunch="Перемена: "+DiningTakings;
        state.EndDining(session);
        Change(Phase.Filling);
        for(int i=0;i<students.Length;i++){
            var w=students[i];
            bool returning=w.visible;
            var from=returning?w.Position:LiftLane(i,true);
            w.carrying=false;
            w.Route(from,i*.08f,i>=attended);
            if(i<attended)continue;
            if(!returning)w.path.Add(LiftHall(i,true));
            else if(lunchSteps[i]!=LunchStep.Away){
                if(CampusFloorMesh.Contains(cafeteria,from))LeaveCafeteria(w,from,seatSlot[i]);
                if(room.x>0 && from.x<0)w.path.Add(HallBend());
            }else if(places[i]==BreakPlace.Lounge)FromLounge(w,loungeSlot[i]);
            w.path.Add(HallAtDoor);ToDestination(w,i);
        }
    }

    void LeaveCafeteria(Walker walker,Vector3 position,int seat)
    {
        Vector3 local=Quaternion.Inverse(cafeteria.Rotation)*(position-cafeteria.Position);
        if(local.z>.42f){
            if(Mathf.Abs(local.x)>.15f){
                int row=seat>=0?seat:local.z>1.46f?0:4;
                float aisle=CampusFloorMesh.LunchSeat(row).y-.32f;
                float z=Mathf.Min(local.z,aisle);
                walker.path.Add(cafeteria.Local(local.x,Ground,z));
                walker.path.Add(cafeteria.Local(0,Ground,z));
            }
            walker.path.Add(cafeteria.Local(0,Ground,.24f));
        }
        walker.path.Add(CafeteriaDoor(0));
        walker.path.Add(CafeteriaDoor(.35f));
    }

    Vector3 CafeteriaDoor(float outside)=>cafeteria.Local(cafeteria.width*.5f+outside,Ground,0);
    int FreeSeat()
    {
        for(int slot=0;slot<kitchen.DiningSeats;slot++)
            if(System.Array.IndexOf(seatSlot,slot)<0)return slot;
        return -1;
    }

    void DiningExit(int i,bool fromChair)
    {
        var w=students[i];
        w.Route(w.Position,0,true,-1);
        w.carrying=fromChair;
        if(fromChair){
            var landing=CampusFloorMesh.DiningSeatApproach(cafeteria,seatSlot[i]);
            float localZ=(Quaternion.Inverse(cafeteria.Rotation)*(landing-cafeteria.Position)).z;
            w.path.Add(landing);w.path.Add(cafeteria.Local(0,Ground,localZ));
            w.path.Add(cafeteria.Local(0,Ground,.24f));
            w.path.Add(cafeteria.Local(1.70f,Ground,.34f));
            lunchSteps[i]=LunchStep.ReturnTray;
        }else{
            w.path.Add(cafeteria.Local(-.90f,Ground,0));
            lunchSteps[i]=LunchStep.Out;
        }
        w.path.Add(CafeteriaDoor(0));w.path.Add(CafeteriaDoor(.35f));
        if(group>=0){
            if(room.x>0)w.path.Add(HallBend(false));
            w.path.Add(RestNearClass(i));w.finalPose=4;
        }else{
            w.path.Add(new Vector3(0,Ground,0));w.path.Add(LiftHall(i,false));w.path.Add(LiftLane(i,false));
        }
        seatSlot[i]=-1;
    }

    void TakeTray(int i)
    {
        int price=state.ServeMeal(session,i);
        if(price<=0){DiningExit(i,false);return;}
        var w=students[i];w.carrying=true;
        var approach=CampusFloorMesh.DiningSeatApproach(cafeteria,seatSlot[i]);
        var local=Quaternion.Inverse(cafeteria.Rotation)*(approach-cafeteria.Position);
        w.Route(w.Position,0,true,6);
        w.seatFacing=cafeteria.Rotation*Vector3.forward;
        w.path.Add(cafeteria.Local(-.90f,Ground,0));w.path.Add(cafeteria.Local(0,Ground,0));
        w.path.Add(cafeteria.Local(0,Ground,local.z));w.path.Add(approach);
        w.path.Add(CampusFloorMesh.DiningSeat(cafeteria,seatSlot[i]));
        lunchSteps[i]=LunchStep.EatRoute;
    }

    void TickLunch(float dt)
    {
        bool tellerBusy=System.Array.IndexOf(lunchSteps,LunchStep.AtTill)>=0;
        bool finished=true;sitting=waiting=walkingIn=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];var task=lunchSteps[i];
            bool arrived=w.Step(dt,world.Cam,animation+i*.31f);
            if(task==LunchStep.Away){
                if(group<0 && (state.legacyRestMask&(1<<i))!=0){
                    finished=false;
                    w.actor.Activity=ActivityLabel(arrived?LoungeActivity(w,loungeSlot[i]):"Идёт в коворкинг");
                    if(arrived && (lunchTimer[i]-=dt)<=0){
                        w.Route(w.Position,0,true,-1);FromLounge(w,loungeSlot[i]);
                        w.path.Add(LiftHall(i,false));w.path.Add(LiftLane(i,false));lunchSteps[i]=LunchStep.Out;
                    }
                }
                continue;
            }
            if(task==LunchStep.ReturnTray){
                if(w.next>=4){w.carrying=false;lunchSteps[i]=LunchStep.Out;}
            }
            if(task==LunchStep.Out || task==LunchStep.ReturnTray){
                if(group>=0 && arrived){lunchSteps[i]=LunchStep.Away;continue;}
                if(w.visible)finished=false;
                w.actor.Activity=ActivityLabel(w.carrying?"Возвращает поднос":"Идёт к лифту");
                continue;
            }
            finished=false;
            if(task==LunchStep.WalkIn || task==LunchStep.Queue){
                bool approaching=task==LunchStep.WalkIn && w.next<=firstQueuePoint[i];
                w.actor.Activity=ActivityLabel(approaching?"Идёт в столовую":"Ждёт у раздачи");
                if(approaching)walkingIn++;
                else{
                    waiting++;
                    if(w.mealWait>=0 && (w.mealWait+=dt)>=3.2f){
                        bool full=FreeSeat()<0;
                        if((full?kitchen.capacity:kitchen.service)<AcademicState.MaxUpgrade)
                            state.NoteMealWait(w.actor.Profile,kitchen,full);
                        w.mealWait=-1;
                    }
                }
                if(!arrived)continue;
                if(task==LunchStep.WalkIn){
                    // The first to reach the tail is served first, regardless of seat or roster number.
                    diningLine.Add(i);queueSlot[i]=CampusFloorMesh.LastDiningSlot;
                    lunchSteps[i]=LunchStep.Queue;
                }
                int rank=diningLine.IndexOf(i);
                if(queueSlot[i]>rank){
                    var place=CampusFloorMesh.DiningQueue(cafeteria,queueSlot[i]-1);
                    if(CampusPedestrians.Admit(w.actor,place,CampusPedestrians.IndoorGap)){
                        w.Route(w.Position,0);w.path.Add(place);queueSlot[i]--;
                    }
                }else if(rank==0 && !tellerBusy && FreeSeat()>=0){
                    diningLine.RemoveAt(0);
                    seatSlot[i]=FreeSeat();
                    w.Route(w.Position,0);
                    w.path.Add(CampusFloorMesh.DiningTill(cafeteria,0));
                    lunchSteps[i]=LunchStep.AtTill;lunchTimer[i]=0;tellerBusy=true;
                    waiting--;
                }
                continue;
            }
            if(task==LunchStep.AtTill){
                w.actor.Activity=ActivityLabel("Выбирает обед на раздаче");
                if(arrived && (lunchTimer[i]+=dt/Mathf.Max(.2f,kitchen.ServeSeconds))>=1)TakeTray(i);
            }else if(task==LunchStep.EatRoute){
                w.actor.Activity=ActivityLabel("Несёт поднос к свободному столу");
                if(arrived){
                    w.carrying=false;lunchSteps[i]=LunchStep.Eating;
                    lunchTimer[i]=4.6f+(i%3)*.35f;
                }
            }else if(task==LunchStep.Eating){
                w.actor.Activity=ActivityLabel("Обедает в столовой");sitting++;
                if((lunchTimer[i]-=dt)<=0)DiningExit(i,true);
            }
        }
        if(!finished)return;
        LastLunch="Перемена: "+DiningTakings;
        state.EndDining(session);
        if(group>=0){Change(Phase.Ready);return;}
        if(attended==0){WalkFromLift();return;}
        Change(Phase.Filling);
        for(int i=attended;i<students.Length;i++){
            var w=students[i];w.Route(w.Position,(i-attended)*.18f);
            ToDestination(w,i);
        }
    }
}
