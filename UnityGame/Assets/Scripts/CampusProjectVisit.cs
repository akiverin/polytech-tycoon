using UnityEngine;

// A club member has one actor for the entire outing, including the walk home.
internal sealed class CampusProjectVisit
{
    enum Phase { Inside, Approach, Activity, Return }
    readonly CampusActor actor;
    readonly CampusLife crowd;
    readonly CampusFootpath campusPath, entrancePath, lap;
    readonly CampusVenue venue;
    readonly int slot, seed;
    readonly float pace, distanceToActivity;
    Phase phase;
    float distance, lapDistance, timeToLeave;
    float passedAt=float.NegativeInfinity;
    int bookedWindow=-1;
    float earliestStart;
    internal bool Participating=>phase==Phase.Activity;
    internal bool Approaching=>phase==Phase.Approach;
    bool boarding, aboard, atSea, steppingOff;

    internal CampusProjectVisit(Transform parent,CampusVenue venue,int slot,int look,CampusFootpath entrance,CampusFootpath lap=null)
    {
        this.venue=venue;this.slot=slot;this.lap=lap;
        seed=(int)venue*11+slot;
        pace=1.48f+seed%5*.055f;
        campusPath=CampusCommute.LeisurePath(venue);
        entrancePath=entrance;
        distanceToActivity=campusPath.Length+entrance.Length;
        actor=CampusSprites.Student(parent,look,CampusCommute.Threshold,1.22f+(slot%3)*.07f);
        actor.Profile=8192+seed;
        crowd=parent.GetComponent<CampusLife>();
        if(crowd)crowd.RegisterClubMember(actor);
        actor.gameObject.SetActive(false);
    }

    bool FindWindow(float now,out int start,out int end)
    {
        int stagger=(seed*7+CampusClock.DayIndex*3)%14;
        start=482+stagger;
        foreach(int bell in AcademicState.TimetableStarts){
            end=bell;
            if(now>=start && now<end)return true;
            if(bell+AcademicState.TimetableLessonMinutes==AcademicState.GroupEndMinute(seed%3))break;
            start=bell+AcademicState.TimetableLessonMinutes+stagger%3;
        }
        start=AcademicState.GroupEndMinute(seed%3)+4+stagger;
        end=1305-stagger;
        return now>=start && now<end;
    }

    internal void Tick(bool enabled,Camera camera,float deltaTime)
    {
        float now=CampusCommute.Minute;
        float dt=Mathf.Min(deltaTime,.18f);
        if(phase==Phase.Inside){
            if(!enabled || !FindWindow(now,out int start,out int end))return;
            int window=CampusClock.DayIndex*1440+start;
            if(bookedWindow!=window){
                bookedWindow=window;
                // Stagger the door even if several clubs open during the same minute.
                earliestStart=now+.9f*(slot+1)+(int)venue*2.35f;
            }
            if(now<earliestStart)return;
            if(crowd && !crowd.ClubPathClear(actor,CampusCommute.Threshold,CampusCommute.Threshold,true))return;
            float trip=distanceToActivity*CampusClock.MinutesPerSecond/pace;
            float extraReturn=lap==null?0:lap.Length*.5f*CampusClock.MinutesPerSecond/pace;
            float latest=end-trip-extraReturn-2;
            if(now+trip+5>latest)return;
            timeToLeave=Mathf.Min(latest,now+trip+18+seed%7*3);
            earliestStart=float.PositiveInfinity;
            actor.transform.position=CampusCommute.Threshold;
            actor.gameObject.SetActive(true);
            phase=Phase.Approach;
        }
        if(!enabled || now>=timeToLeave || bookedWindow/1440!=CampusClock.DayIndex){
            if(phase==Phase.Activity && lap!=null && lapDistance>lap.Length*.5f)lapDistance-=lap.Length;
            phase=Phase.Return;
        }
        float step=pace*dt;
        if(phase==Phase.Activity){
            if(lap!=null){
                lapDistance=Mathf.Repeat(lapDistance+step*(venue==CampusVenue.Court?1f:.67f),lap.Length);
                Move(lap.At(lapDistance),camera,AtVenue(),dt);
            }else if(venue==CampusVenue.Fishing){
                actor.Activity=AtVenue();
                actor.SetSeated(false,0,Vector3.back);
            }else CampusCommute.Step(actor,actor.transform.position,AtVenue(),camera,false);
            return;
        }
        if(phase==Phase.Return && Mathf.Abs(lapDistance)>.0001f){
            lapDistance=Mathf.MoveTowards(lapDistance,0,step);
            Move(lap.At(Mathf.Repeat(lapDistance,lap.Length)),camera,"Возвращается в корпус",dt);
            return;
        }
        bool arriving=phase==Phase.Approach;
        float nextDistance=Mathf.MoveTowards(distance,arriving?distanceToActivity:0,step);
        float lane=CampusPathTraffic.WalkerLane(arriving,slot);
        Vector3 feet;
        if(nextDistance<=campusPath.Length){
            float taper=Mathf.Clamp01(Mathf.Min(nextDistance,campusPath.Length-nextDistance)/1.8f);
            bool passing=Mathf.Abs(nextDistance-passedAt)<1.55f;
            float outer=Mathf.Sign(lane)*.90f;
            feet=campusPath.At(nextDistance,(passing?outer:lane)*taper);
            bool Clear(Vector3 target)=>!crowd || crowd.ClubPathClear(actor,actor.transform.position,
                Vector3.MoveTowards(actor.transform.position,target,step*1.18f),false);
            if(!Clear(feet)){
                passedAt=distance;
                feet=campusPath.At(nextDistance,outer*taper);
                if(!Clear(feet)){actor.TravelPose(Vector3.zero,camera);return;}
            }
        }else feet=entrancePath.At(nextDistance-campusPath.Length);
        // When weather turns, merge onto the opposite lane gradually.
        Move(feet,camera,arriving?OnTheWay():"Возвращается в корпус",dt);
        if((actor.transform.position-feet).sqrMagnitude>.0001f)return;
        distance=nextDistance;
        if(arriving && distance>=distanceToActivity)phase=Phase.Activity;
        if(!arriving && distance<=0){
            phase=Phase.Inside;
            actor.gameObject.SetActive(false); // Beyond the entrance, inside the building.
        }
    }

    internal void VisitYacht(bool enabled,Camera camera,Transform hull,bool moored,float dt)
    {
        Vector3 seat=hull.TransformPoint(new Vector3(-.04f,.36f,-.16f));
        Vector3 boardingPoint=entrancePath.At(entrancePath.Length);
        if(aboard){
            atSea|=!moored;
            if(moored && (atSea || !enabled || CampusCommute.Minute>=timeToLeave)){
                aboard=false;steppingOff=true;
            }else{
                actor.transform.position=seat;
                actor.SetSeated(false,0,hull.forward);
                actor.Activity=moored?"Готовится выйти под парусом":"На прогулке с яхт-клубом";
                return;
            }
        }
        if(boarding && (!moored || !enabled || CampusCommute.Minute>=timeToLeave)){
            boarding=false;steppingOff=true;
        }
        if(steppingOff){
            Move(boardingPoint,camera,"Возвращается на причал",dt);
            if((actor.transform.position-boardingPoint).sqrMagnitude<.0001f){
                steppingOff=false;atSea=false;phase=Phase.Return;
            }
            return;
        }
        if(!boarding)Tick(enabled,camera,dt);
        if(!Participating || !moored || !enabled)return;
        boarding=true;
        Move(seat,camera,"Поднимается на яхту",dt);
        if((actor.transform.position-seat).sqrMagnitude<.0001f){
            boarding=false;aboard=true;
        }
    }

    void Move(Vector3 target,Camera camera,string caption,float dt)
    {
        Vector3 foot=Vector3.MoveTowards(actor.transform.position,target,pace*Mathf.Min(dt,.18f)*1.18f);
        CampusCommute.Step(actor,foot,caption,camera,true);
    }

    string OnTheWay()=>venue switch {
        CampusVenue.Court=>"Идёт на тренировку", CampusVenue.Fishing=>"Несёт снасти на причал",
        CampusVenue.Marina=>"Идёт на парусную прогулку", _=>"Идёт в парк после занятий"
    };
    string AtVenue()=>venue switch {
        CampusVenue.Court=>"Играет на спортплощадке", CampusVenue.Fishing=>"Рыбачит с берега",
        CampusVenue.Marina=>"Ждёт посадки у причала", _=>"Гуляет по аллее парка"
    };
}
