using UnityEngine;

internal sealed partial class CohortJourney
{
    enum LunchStep { Away, WalkIn, Queue, AtTill, EatRoute, Eating, ReturnTray, Out }
    readonly LunchStep[] lunchSteps=new LunchStep[AcademicState.GroupSize];
    readonly int[] queueSlot=new int[AcademicState.GroupSize], seatSlot=new int[AcademicState.GroupSize];
    readonly int[] firstQueuePoint=new int[AcademicState.GroupSize];
    readonly float[] lunchTimer=new float[AcademicState.GroupSize];
    CampusRoom cafeteria;
    RoomProgress kitchen;
    int sitting,waiting,walkingIn,visitingMask,session;
    bool fastLunch,loungeCamera;
    int loungeSeated;
    public bool CanWatchLounge=>group<0 && state.legacyRestMask!=0;
    public bool WatchingLounge=>loungeCamera;
    public void SwitchBreakView(){if(visitingMask!=0)loungeCamera=!loungeCamera;}
    public bool DiningActive=>phase==Phase.Lunch;
    public bool FastLunch=>fastLunch;
    public CampusRoom DiningHall=>cafeteria;
    public string DiningStatus=>loungeCamera?"В коворкинге: "+loungeSeated+" студ.":(walkingIn>0?"В пути "+walkingIn+"   ·   ":"")+"Очередь "+waiting+"   ·   За столом "+sitting+" / "+kitchen.DiningSeats;
    public string DiningTakings=>state.diningServed+" порц.   +"+state.diningRevenue.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    public string LastLunch {get; private set;}

    bool BeginLunch(bool restoring)
    {
        cafeteria=System.Array.Find(plan.rooms,r=>r.kind=="canteen" && r.Key==state.diningRoom);
        kitchen=cafeteria==null?null:state.Get(cafeteria.Key);
        if(kitchen==null)return false;
        session=state.diningSession;
        visitingMask=state.diningMask;
        fastLunch=false;loungeCamera=group<0 && visitingMask==0;loungeSeated=0;sitting=waiting=walkingIn=0;
        int first=0;
        int attendees=visitingMask | state.legacyRestMask;
        while(group<0 && first<students.Length && (attendees&(1<<first))==0)first++;
        if(restoring){attended=first;Settle();}
        attended=group<0?state.attended:0;
        Change(Phase.Lunch);Layers(0);
        int order=0,restOrder=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];w.carrying=false;
            lunchSteps[i]=LunchStep.Away;seatSlot[i]=-1;queueSlot[i]=-1;
            if((visitingMask&(1<<i))==0){
                if(group<0 && (state.legacyRestMask&(1<<i))!=0){
                    w.Route(w.Position,(i-first)*.3f);LeaveDesk(w,i-first);
                    loungeSlot[i]=restOrder++;ToLounge(w,loungeSlot[i]);lunchTimer[i]=4.0f;
                }
                continue;
            }
            if((state.pendingMeals&(1<<i))==0){
                w.Route(LiftDoor(i),0,false);lunchSteps[i]=LunchStep.Out;continue;
            }
            int seat=i-first;
            w.Route(w.Position,seat*.32f);
            w.path.Add(BehindChair(seat,false));w.path.Add(BehindChair(seat,true));
            w.path.Add(AtDoor(0,-.17f));w.path.Add(HallAtDoor);
            if(room.x>0)w.path.Add(new Vector3(0,Ground,0));
            w.path.Add(CafeteriaDoor(.36f));w.path.Add(CafeteriaDoor(-.20f));
            // Enter behind the last place in the serpentine, keeping the route out of line.
            w.path.Add(cafeteria.Local(-.16f,Ground,-.15f));
            firstQueuePoint[i]=w.path.Count;
            queueSlot[i]=order++;walkingIn++;
            for(int q=7;q>=queueSlot[i];q--)w.path.Add(CampusFloorMesh.DiningQueue(cafeteria,q));
            lunchSteps[i]=LunchStep.WalkIn;
        }
        var center=Vector3.Lerp(room.Position,cafeteria.Position,.55f)+Vector3.up*.39f;
        Shot(center,Mathf.Max(4.0f,5.25f/world.Cam.aspect),0,51);
        return true;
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
            w.path.Add(RestNearClass(i));w.finalPose=4;
        }else{
            w.path.Add(new Vector3(0,Ground,0));w.path.Add(LiftHall(i));w.path.Add(LiftDoor(i));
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
        int rank=0;bool finished=true;sitting=waiting=walkingIn=0;
        Vector3 groupCenter=Vector3.zero,restCenter=Vector3.zero;int groupCount=0,restCount=0;loungeSeated=0;
        for(int i=0;i<students.Length;i++){
            var w=students[i];var task=lunchSteps[i];
            bool arrived=w.Step(dt,world.Cam,animation+i*.31f);
            if(task==LunchStep.Away){
                if(group<0 && (state.legacyRestMask&(1<<i))!=0){
                    finished=false;restCenter+=w.Position;restCount++;if(arrived)loungeSeated++;
                    w.actor.Activity=arrived?LoungeActivity(w,loungeSlot[i]):"Идёт в коворкинг";
                    if(arrived && (lunchTimer[i]-=dt)<=0){
                        w.Route(w.Position,0,true,-1);FromLounge(w,loungeSlot[i]);
                        w.path.Add(LiftHall(i));w.path.Add(LiftDoor(i));lunchSteps[i]=LunchStep.Out;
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
                w.actor.Activity=w.carrying?"Возвращает поднос":"Идёт к лифту";
                continue;
            }
            finished=false;
            groupCenter+=w.Position;groupCount++;
            if(task==LunchStep.WalkIn || task==LunchStep.Queue){
                bool approaching=task==LunchStep.WalkIn && w.next<=firstQueuePoint[i];
                w.actor.Activity=approaching?"Идёт в столовую":"Ждёт у раздачи";
                if(approaching)walkingIn++;else waiting++;
                if(arrived && queueSlot[i]>rank){
                    w.Route(w.Position,0);
                    for(int q=queueSlot[i]-1;q>=rank;q--)w.path.Add(CampusFloorMesh.DiningQueue(cafeteria,q));
                    queueSlot[i]=rank;lunchSteps[i]=LunchStep.Queue;
                }else if(arrived && rank==0 && !tellerBusy && FreeSeat()>=0){
                    seatSlot[i]=FreeSeat();
                    w.Route(w.Position,0);
                    w.path.Add(CampusFloorMesh.DiningTill(cafeteria,0));
                    lunchSteps[i]=LunchStep.AtTill;lunchTimer[i]=0;tellerBusy=true;
                    waiting--;
                    continue;
                }else if(arrived)lunchSteps[i]=LunchStep.Queue;
                rank++;continue;
            }
            if(task==LunchStep.AtTill){
                w.actor.Activity="Выбирает обед на раздаче";
                if(arrived && (lunchTimer[i]+=dt/Mathf.Max(.2f,kitchen.ServeSeconds))>=1)TakeTray(i);
            }else if(task==LunchStep.EatRoute){
                w.actor.Activity="Несёт поднос к свободному столу";
                if(arrived){
                    w.carrying=false;lunchSteps[i]=LunchStep.Eating;
                    lunchTimer[i]=4.6f+(i%3)*.35f;
                }
            }else if(task==LunchStep.Eating){
                w.actor.Activity="Обедает в столовой";sitting++;
                if((lunchTimer[i]-=dt)<=0)DiningExit(i,true);
            }
        }
        if(presented && group<0 && !finished){
            var target=cafeteria.Position+Vector3.up*.36f;
            float size=3.90f;
            if(loungeCamera){
                target=CampusStudios.LoungePlace(plan,1)+Vector3.up*.40f;
                if(restCount>0)target=restCenter/restCount+Vector3.up*.42f;
            }else if(walkingIn>0 && groupCount>0){target=Vector3.Lerp(groupCenter/groupCount,target,.4f);size=4.25f;}
            Shot(Vector3.Lerp(focus,target,1-Mathf.Exp(-dt*2)),Mathf.Max(size,3.8f/world.Cam.aspect),0,51);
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
        if(presented)ClassroomShot();
    }
}
