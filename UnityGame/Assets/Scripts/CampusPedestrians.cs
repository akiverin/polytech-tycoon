using System.Collections.Generic;
using UnityEngine;

// A single occupancy check for actors animated by independent schedules and path followers.
internal static class CampusPedestrians
{
    internal const float IndoorGap=.43f, OutdoorGap=.55f;
    const float MeaningfulProgress=.18f, ReportAfter=1.1f, RecoverAfter=1.65f, PassSeconds=1f;
    static int sequence;
    internal static int Stalls { get; private set; }
    internal static int Passes { get; private set; }
    internal static float LongestStall { get; private set; }
    internal static System.Action<CampusActor,CampusActor,float,bool> RecoveryObserved;

    internal struct Passage
    {
        internal int order, frame;
        internal CampusActor blocker, passing;
        internal Vector3 anchor,heading,lookAhead,asideTarget;
        internal float since,until,opacityUntil,cooldown,steerUntil,steerSide,asideUntil,asideRetry;
        internal bool stalled, reported, transient;
    }

    const float LookSeconds=1.12f;
    static readonly float[] SideChoices={.31f,-.31f,.55f,-.55f,.76f,-.76f,.91f,-.91f,0,.46f,-.46f,0};
    // Scratch data for one local steering query. Crowd movement runs on Unity's main thread.
    static readonly Threat[] threats=new Threat[16];

    readonly struct Threat
    {
        internal readonly Vector2 location,velocity;
        internal readonly float margin;
        internal Threat(Vector2 location,Vector2 velocity,float margin)
        {
            this.location=location;this.velocity=velocity;this.margin=margin;
        }
    }

    static readonly HashSet<CampusActor> active=new();

    internal static void Add(CampusActor actor)
    {
        if(actor.Passage.order==0)actor.Passage.order=++sequence;
        active.Add(actor);
    }
    internal static void Remove(CampusActor actor)
    {
        active.Remove(actor);
        actor.Passage=new Passage{order=actor.Passage.order};
    }

    internal static void Stop(CampusActor actor)=>actor.Passage=new Passage{
        order=actor.Passage.order,opacityUntil=actor.Passage.opacityUntil,cooldown=actor.Passage.cooldown
    };

    internal static bool IsPassing(CampusActor actor)=>(actor.Passage.transient || actor.Passage.passing) && Time.unscaledTime<actor.Passage.until;
    internal static bool IsFaded(CampusActor actor)=>Time.unscaledTime<actor.Passage.opacityUntil;

    static bool PassingPair(CampusActor actor,CampusActor other,float now)
        =>actor.Passage.transient && now<actor.Passage.until || actor.Passage.passing==other && now<actor.Passage.until ||
            other.Passage.passing==actor && now<other.Passage.until;

    internal static float BlockedFor(CampusActor actor)=>actor.Passage.stalled && Time.frameCount-actor.Passage.frame<=1?
        Time.unscaledTime-actor.Passage.since:0;

    static bool Neighbors(CampusActor actor,CampusActor other)
        =>other!=actor && other && other.gameObject.layer==actor.gameObject.layer &&
            other.gameObject.activeInHierarchy && other.OnFooting &&
            (actor.Building==0 || other.Building==0 || actor.Building==other.Building && actor.Floor==other.Floor);

    static float Gap(CampusActor other,float gap)=>other.IsSitting?Mathf.Min(.32f,gap):gap;

    internal static bool Admit(CampusActor actor,Vector3 position,float gap)
    {
        if(actor.transform.parent && !actor.transform.parent.gameObject.activeInHierarchy)return true;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            var offset=other.transform.position-position;
            if(Mathf.Abs(offset.y)>.28f)continue;
            offset.y=0;
            float required=Gap(other,gap);
            if(offset.sqrMagnitude<required*required)return false;
        }
        return true;
    }

    internal static float Clearance(CampusActor actor,Vector3 start,Vector3 direction,float distance,float gap,bool visual=false)
        =>Clearance(actor,start,direction,distance,gap,visual,out _);

    static float Clearance(CampusActor actor,Vector3 start,Vector3 direction,float distance,float gap,bool visual,out CampusActor blocker)
    {
        blocker=null;
        if(!actor.gameObject.activeInHierarchy)return distance;
        float now=Time.unscaledTime;
        foreach(var other in active){
            if(!Neighbors(actor,other) || !visual && PassingPair(actor,other,now))continue;
            float limit=Clearance(start,direction,distance,visual?other.RoadFeet:other.transform.position,Gap(other,gap));
            if(limit>=distance)continue;
            distance=limit;blocker=other;
            if(distance<.0001f)break;
        }
        return distance;
    }

    internal static float Clearance(Vector3 start,Vector3 direction,float distance,Vector3 other,float gap)
    {
        var offset=other-start;
        float finalHeight=offset.y-direction.y*distance;
        if(offset.y>.28f && finalHeight>.28f || offset.y<-.28f && finalHeight<-.28f)return distance;
        offset.y=0;
        direction.y=0;
        float groundSpeed=direction.magnitude;
        if(groundSpeed<.0001f)return distance;
        float ahead=Vector3.Dot(offset,direction)/groundSpeed;
        // If a room swap or a formation already put actors close, let them move apart.
        if(ahead<=0 || ahead>distance*groundSpeed+gap)return distance;
        float sideways=Mathf.Max(0,offset.sqrMagnitude-ahead*ahead);
        if(sideways>=gap*gap)return distance;
        return Mathf.Clamp((ahead-Mathf.Sqrt(gap*gap-sideways))/groundSpeed,0,distance);
    }

    internal static bool Clear(CampusActor actor,Vector3 start,Vector3 next,float gap,bool joining=false)
    {
        if(joining)return Admit(actor,next,gap);
        var movement=next-start;
        float distance=movement.magnitude;
        return distance<.0001f || Clearance(actor,start,movement/distance,distance,gap)>=distance-.0002f;
    }

    internal static Vector3 Move(CampusActor actor,Vector3 start,Vector3 target,float travel,float gap,bool visual=false)
    {
        var movement=target-start;
        float distance=movement.magnitude;
        if(distance<.0001f)return target;
        float allowed=Clearance(actor,start,movement/distance,Mathf.Min(travel,distance),gap,visual);
        return start+movement*(allowed/distance);
    }

    internal static Vector3 Advance(CampusActor actor,Vector3 start,Vector3 target,float travel,float gap,
        Vector3 lookAhead,bool recover=true,bool eastMerge=false,bool steer=true,float recoveryWait=RecoverAfter,bool transit=false)
    {
        var motion=target-start;
        float distance=motion.magnitude,step=Mathf.Min(travel,distance);
        if(distance<.0001f || step<=0)return start;
        Vector3 heading=motion/distance;
        ref Passage passage=ref actor.Passage;
        float now=Time.unscaledTime;
        if(!transit || now>=passage.until)passage.transient=false;
        float allowed=Clearance(actor,start,heading,step,gap,false,out var blocker);
        if(!recover){Stop(actor);return start+heading*allowed;}
        if(!actor.gameObject.activeInHierarchy)return start+heading*allowed;
        if(passage.stalled && (Time.frameCount-passage.frame>1 ||
            (start-passage.anchor).sqrMagnitude>=MeaningfulProgress*MeaningfulProgress)){
            passage.stalled=false;passage.reported=false;passage.blocker=null;
        }
        passage.frame=Time.frameCount;passage.heading=heading;passage.lookAhead=lookAhead;
        bool canStepAside=eastMerge && Mathf.Abs(heading.y)<.2f && !actor.YieldingToVehicle && !IsPassing(actor) &&
            CampusSite.GroundDistanceSquared(start,CampusSite.EastJunction)<3.3f*3.3f;
        bool indoors=actor.Building>0 && actor.gameObject.layer!=8 && !actor.IsSitting;
        if((canStepAside || indoors) && now<passage.asideUntil){
            var move=passage.asideTarget-start;
            if(move.sqrMagnitude<.0004f)return start;
            float amount=Mathf.Min(move.magnitude,travel*1.28f);
            float clearance=Clearance(actor,start,move.normalized,amount,gap);
            if(clearance>=amount*.72f)return start+move.normalized*clearance;
            passage.asideUntil=0;
        }
        if(steer && actor.gameObject.layer==8 && !actor.IsSitting && !actor.YieldingToVehicle && !IsPassing(actor) &&
            Anticipate(actor,start,target,lookAhead,step,travel,gap,out var steered))return steered;
        if(!blocker || allowed>=step*.45f)return start+heading*allowed;
        if(Time.frameCount-blocker.Passage.frame<=1 && Vector3.Dot(blocker.WalkingVelocity,heading)>.16f &&
            Vector3.Dot(blocker.Passage.heading,heading)>.58f){
            // Wait behind someone headed the same way. Their own route resolves the obstruction ahead.
            passage.stalled=false;passage.reported=false;passage.blocker=null;
            return start+heading*allowed;
        }
        if(!passage.stalled){
            passage.stalled=true;passage.since=now;passage.anchor=start;
        }
        passage.blocker=blocker;
        float seconds=now-passage.since;
        if((canStepAside || indoors) && seconds>=.42f && now>=passage.asideRetry && now>=blocker.Passage.asideUntil &&
            TryStepAside(actor,start,heading,blocker,gap,indoors,out passage.asideTarget)){
            // Commit to one side briefly so the other walker can clear the merge.
            passage.asideUntil=now+.70f;
            passage.asideRetry=now+1.65f;
            return Move(actor,start,passage.asideTarget,travel*1.28f,gap);
        }
        LongestStall=Mathf.Max(LongestStall,seconds);
        if(!passage.reported && seconds>=ReportAfter){
            passage.reported=true;
            Stalls++;
            RecoveryObserved?.Invoke(actor,blocker,seconds,false);
        }
        // At multi-way doors several stationary people can each obstruct the same
        // narrow aisle. Follow its authored waypoints during one brief faded crossing.
        if(transit && seconds>=3f && now>=passage.cooldown){
            passage.transient=true;passage.passing=null;passage.until=passage.opacityUntil=now+PassSeconds;
            passage.cooldown=passage.until+.5f;passage.stalled=passage.reported=false;
            Passes++;RecoveryObserved?.Invoke(actor,blocker,seconds,true);
            return start+heading*step;
        }
        if(seconds<recoveryWait || now<passage.cooldown || !CanPass(actor,blocker,start,heading,lookAhead,gap,now))
            return start+heading*allowed;
        passage.passing=blocker;passage.until=passage.opacityUntil=now+PassSeconds;passage.cooldown=now+PassSeconds*2;
        passage.stalled=false;passage.reported=false;
        Passes++;
        RecoveryObserved?.Invoke(actor,blocker,seconds,true);
        return start+heading*Clearance(actor,start,heading,step,gap);
    }

    static bool TryStepAside(CampusActor actor,Vector3 start,Vector3 heading,CampusActor blocker,float gap,bool indoors,out Vector3 target)
    {
        var side=Vector3.Cross(Vector3.up,heading).normalized;
        if(Vector3.Dot(side,blocker.transform.position-start)>0)side=-side;
        float space=indoors?gap+.045f:.57f;
        for(int i=0;i<2;i++,side=-side){
            var landing=start+side*space;
            bool walkable=indoors?CampusInteriorNavigation.ClearMovement(actor,start,landing) &&
                CampusInteriorNavigation.ClearMovement(actor,landing,landing+heading*gap):
                CampusPathTraffic.ClearSteering(start+side*space*.5f) && CampusPathTraffic.ClearSteering(landing);
            if(!walkable)continue;
            if(Clearance(actor,start,side,space,gap)<space-.001f)continue;
            target=landing;
            return true;
        }
        target=start;
        return false;
    }

    static Vector2 Flat(Vector3 value)=>new(value.x,value.z);

    static bool Anticipate(CampusActor actor,Vector3 start,Vector3 target,Vector3 lookAhead,float step,float travel,float gap,out Vector3 next)
    {
        next=start;
        var motion=Flat(target-start);
        float dt=Time.deltaTime;
        if(dt<=0 || motion.sqrMagnitude<.0000005f || Mathf.Abs(target.y-start.y)>.07f)return false;
        Vector2 direct=motion.normalized;
        Vector2 planned=Flat(lookAhead-target);
        Vector2 forward=planned.sqrMagnitude>.0225f?planned.normalized:direct;
        if(Vector2.Dot(forward,direct)<-.18f)forward=direct;
        Vector2 right=new(forward.y,-forward.x);
        ref Passage passage=ref actor.Passage;
        float now=Time.unscaledTime;
        bool committed=now<passage.steerUntil;
        float speed=Mathf.Clamp(travel/Mathf.Min(.12f,dt),.2f,5.25f);
        float margin=Mathf.Max(gap,CampusClock.Raining?.78f:.59f)+.10f;
        float within=Mathf.Min(5.3f,speed*LookSeconds+2.35f);
        float range=within*within;
        int count=0;
        foreach(var other in active){
            if(!Neighbors(actor,other) || PassingPair(actor,other,now))continue;
            var offset=other.transform.position-start;
            if(Mathf.Abs(offset.y)>.23f || offset.sqrMagnitude>range)continue;
            Vector2 location=Flat(offset), velocity=Flat(other.WalkingVelocity);
            if(Vector2.Dot(location,forward)<-.48f)continue;
            var threat=new Threat(location,velocity,other.IsSitting?Mathf.Max(.49f,gap):margin);
            if(count<threats.Length){threats[count++]=threat;continue;}
            // Tight scenes can contain more extras. Keep the people immediately around this actor.
            int furthest=0;
            for(int i=1;i<count;i++)if(threats[i].location.sqrMagnitude>threats[furthest].location.sqrMagnitude)furthest=i;
            if(location.sqrMagnitude<threats[furthest].location.sqrMagnitude)threats[furthest]=threat;
        }
        if(count==0)return false;
        float directRisk=Risk(direct*speed,count);
        if((!committed && directRisk<.032f) || !CampusPathTraffic.CanAnticipate(start))return false;
        float best=committed?float.PositiveInfinity:directRisk-.008f;
        bool found=false;
        float sideChosen=0;
        for(int i=0;i<SideChoices.Length;i++){
            float side=SideChoices[i];
            float factor=i<8?1:i==11?.35f:.62f;
            Vector2 direction=forward*Mathf.Sqrt(1-side*side)+right*side;
            if(Vector2.Dot(direction,forward)<.17f)continue;
            float cost=Risk(direction*(speed*factor),count)+.14f*(1-Vector2.Dot(direction,forward))+.23f*(1-factor);
            if(!committed && side<0)cost+=.036f;
            if(committed && side*passage.steerSide<0)cost+=.19f;
            // Return to the authored lane gradually; the next route target is at most one step ahead.
            cost+=.065f*(1-Vector2.Dot(direction,direct));
            if(cost>=best)continue;
            var bearing=new Vector3(direction.x,0,direction.y);
            float amount=step*factor;
            var candidate=start+bearing*amount;
            if(!CampusPathTraffic.ClearSteering(candidate) ||
                !CampusPathTraffic.ClearSteering(start+bearing*(.18f+Mathf.Abs(side)*.32f)))continue;
            float allowed=Clearance(actor,start,bearing,amount,gap);
            if(allowed<amount*.58f)continue;
            best=cost;found=true;sideChosen=side;
            next=start+bearing*allowed;
            next.y=Mathf.MoveTowards(start.y,target.y,allowed*.18f);
        }
        if(found && Mathf.Abs(sideChosen)>.12f && (!committed || directRisk>.06f)){
            passage.steerSide=sideChosen;
            passage.steerUntil=now+.61f;
        }
        return found;
    }

    static float Risk(Vector2 velocity,int count)
    {
        float worst=0,total=0;
        for(int i=0;i<count;i++){
            var threat=threats[i];
            Vector2 closing=velocity-threat.velocity;
            float closingIn=Vector2.Dot(threat.location,closing);
            if(closingIn<=0)continue;
            float seconds=Mathf.Min(LookSeconds,closingIn/Mathf.Max(.004f,closing.sqrMagnitude));
            float separation=(threat.location-closing*seconds).magnitude;
            float intrusion=Mathf.Max(0,1-separation/threat.margin);
            float risk=intrusion*intrusion*(2.15f+1.6f*(1-seconds/LookSeconds));
            worst=Mathf.Max(worst,risk);total+=risk;
        }
        return worst+total*.27f;
    }

    static bool CanPass(CampusActor actor,CampusActor blocker,Vector3 start,Vector3 motion,Vector3 lookAhead,float gap,float now)
    {
        if(actor.IsSitting || !actor.OnFooting || IsPassing(blocker))return false;
        if(!ClearBeyond(actor,blocker,start,motion,lookAhead,gap))return false;
        ref Passage other=ref blocker.Passage;
        bool reciprocal=other.blocker==actor && other.stalled && Time.frameCount-other.frame<=1 && now-other.since>.7f;
        // Only yield priority if the person on the other side can actually go first.
        return !reciprocal || other.order>=actor.Passage.order ||
            !ClearBeyond(blocker,actor,blocker.transform.position,other.heading,other.lookAhead,gap);
    }

    static bool ClearBeyond(CampusActor actor,CampusActor blocker,Vector3 start,Vector3 motion,Vector3 lookAhead,float gap)
    {
        Vector3 heading=Vector3.ProjectOnPlane(motion,Vector3.up).normalized;
        var other=blocker.transform.position;
        float required=Gap(blocker,gap);
        // No recovery onto a shared endpoint. Both people need space to separate afterwards.
        if(Vector3.Dot(lookAhead-other,heading)<required+.07f || Mathf.Abs(motion.y)>.48f)return false;
        float advance=Vector3.Dot(other-start,heading)+required+.12f;
        var landing=start+motion*(advance/Mathf.Max(.08f,Vector3.Dot(motion,heading)));
        foreach(var neighbor in active){
            if(neighbor==blocker || !Neighbors(actor,neighbor))continue;
            var delta=neighbor.transform.position-landing;
            if(Mathf.Abs(delta.y)>.23f)continue;
            delta.y=0;
            float needed=Gap(neighbor,gap);
            if(delta.sqrMagnitude>=needed*needed)continue;
            // Opposing movers can pass one pair at a time. Other people still block every step.
            if(Time.frameCount-neighbor.Passage.frame<=1 && Vector3.Dot(neighbor.Passage.heading,heading)<-.5f)continue;
            return false;
        }
        return true;
    }

    internal static bool Sidestep(CampusActor actor,Vector3 start,Vector3 origin,Vector3 end,float travel,out Vector3 next)
    {
        next=start;
        var route=end-origin;route.y=0;
        float length=route.magnitude;
        if(length<.7f || travel<.006f)return false;
        var tangent=route/length;
        var side=Vector3.Cross(Vector3.up,tangent);
        float lateral=Vector3.Dot(start-origin,side);
        float forward=Vector3.Dot(start-origin,tangent);
        if(forward<.12f || forward>length-.25f)return false;
        var lobby=actor.Building==1 && actor.Floor==1?GroundLobby():null;
        bool lobbyAisle=lobby!=null && InLobbyAisle(lobby,start);
        float preferred=1,closest=1.2f;
        foreach(var other in active){
            if(!Neighbors(actor,other))continue;
            var offset=other.transform.position-start;
            if(Mathf.Abs(offset.y)>.28f)continue;
            float ahead=Vector3.Dot(offset,tangent),across=Vector3.Dot(offset,side);
            if(ahead<0 || ahead>=closest || Mathf.Abs(across)>=IndoorGap)continue;
            closest=ahead;
            preferred=across>.12f?-1:1;
        }
        if(lobbyAisle && !InLobbyAisle(lobby,start+side*(IndoorGap*preferred)) &&
            InLobbyAisle(lobby,start-side*(IndoorGap*preferred)))preferred=-preferred;
        for(int i=0;i<2;i++){
            float sign=i==0?preferred:-preferred;
            float limit=Mathf.Min(.285f-lateral*sign,travel*.72f);
            if(lobbyAisle){
                limit=travel*.72f;
                if(!InLobbyAisle(lobby,start+side*(limit*sign)))continue;
            }
            if(limit<=.004f || Clearance(actor,start,side*sign,limit,IndoorGap)<limit-.001f)continue;
            var candidate=start+side*(limit*sign);
            if(!CampusInteriorNavigation.ClearMovement(actor,start,candidate))continue;
            next=candidate;
            return true;
        }
        return false;
    }

    static CampusRoom GroundLobby()
        =>CampusLobby.Room(System.Array.Find(CampusPlans.Load().floors,plan=>plan.building==1 && plan.level==1));

    static bool InLobbyAisle(CampusRoom lobby,Vector3 point)
        =>point.x>.56f && point.x<13.90f && Mathf.Abs(point.z)<.53f ||
            Mathf.Abs(point.x-lobby.x)<.53f && point.z>lobby.z-lobby.depth*.5f+.09f && point.z<.35f;
}
