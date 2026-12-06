using UnityEngine;

public static class CampusSprites
{
    const int ClassicLookCount=16;
    public const int LookCount = 24;
    const int PoseCount = 8;
    static readonly Sprite[,,] frames = new Sprite[LookCount,PoseCount,4];
    public static CampusActor Student(Transform parent,int look,Vector3 position,float height)
    {
        look=Mathf.Abs(look)%LookCount;
        EnsureFrames(look);
        var obj=new GameObject("Студент "+(look+1));obj.transform.SetParent(parent,false);obj.layer=parent.gameObject.layer;obj.transform.position=position;
        obj.transform.localScale=Vector3.one*height;
        var actor=obj.AddComponent<CampusActor>();actor.Init(look);
        return actor;
    }
    internal static Sprite Portrait(int look)
    {
        EnsureFrames(look);
        return frames[look,4,0];
    }
    static void EnsureFrames(int look)
    {
        if(!frames[look,0,0]){
            var sheet=Resources.Load<Texture2D>("CampusArt/student-"+look);
            if(!sheet)throw new System.InvalidOperationException("Missing student sheet "+look);
            int w=sheet.width/4,h=sheet.height/PoseCount;
            for(int row=0;row<PoseCount;row++)for(int col=0;col<4;col++){
                var rect=new Rect(col*w,(PoseCount-1-row)*h,w,h);
                frames[look,row,col]=Sprite.Create(sheet,rect,new Vector2(.5f,0),h,0,SpriteMeshType.FullRect);
            }
        }
    }
    static readonly Sprite[,,,] seated=new Sprite[LookCount,2,3,4];
    static Texture2D seatedSheet,autumnSeatedSheet;
    internal static Sprite ChairFrame(int look,bool eating,int direction,int frame)
    {
        int action=eating?1:0;
        frame &= 3;
        var sprite=seated[look,action,direction,frame];
        if(sprite)return sprite;
        Texture2D sheet;
        bool autumn=look>=ClassicLookCount;
        if(autumn){
            if(!autumnSeatedSheet)autumnSeatedSheet=Resources.Load<Texture2D>("CampusArt/student-seated-autumn");
            sheet=autumnSeatedSheet;
        }else{
            if(!seatedSheet)seatedSheet=Resources.Load<Texture2D>("CampusArt/student-seated");
            sheet=seatedSheet;
        }
        int w=36,h=sheet.height/24;
        int row=(action*3+direction)*4+frame;
        var rect=new Rect((look%ClassicLookCount)*w,(23-row)*h,w,h);
        sprite=Sprite.Create(sheet,rect,new Vector2(.5f,.07f),h,0,SpriteMeshType.FullRect);
        seated[look,action,direction,frame]=sprite;
        return sprite;
    }
    static Sprite[] cookFrames;
    public static void Cook(Transform parent,Vector3 position)
    {
        if(cookFrames==null){
            var sheet=Resources.Load<Texture2D>("CampusArt/canteen-cook");
            int width=sheet.width/4;
            cookFrames=new Sprite[4];
            for(int i=0;i<4;i++)cookFrames[i]=Sprite.Create(sheet,new Rect(i*width,0,width,sheet.height),
                new Vector2(.5f,0),sheet.height,0,SpriteMeshType.FullRect);
        }
        var obj=new GameObject("Повар на раздаче") { layer=parent.gameObject.layer };
        obj.transform.SetParent(parent,false);obj.transform.position=position;
        obj.transform.localScale=Vector3.one*1.03f;
        var actor=obj.AddComponent<CampusActor>();actor.IsStudent=false;actor.Job=CampusJob.Cook;actor.Activity="Готовит обеды для кампуса";actor.Init(LookCount);
    }
    public static Sprite Frame(int look,int row,int frame)=>look==LookCount?cookFrames[frame&3]:frames[look,Mathf.Clamp(row,0,PoseCount-1),frame&3];

    const int RainWidth=52, RainHeight=64, RainRows=32, CleanerLooks=3;
    static readonly Sprite[,] rainFrames=new Sprite[LookCount+CleanerLooks,RainRows];
    static Texture2D rainSheet;

    internal static Sprite RainFrame(int look,int row,float pixelsPerUnit,bool seated)
    {
        var sprite=rainFrames[look,row];
        if(sprite)return sprite;
        if(!rainSheet)rainSheet=Resources.Load<Texture2D>("CampusArt/campus-rain");
        var rect=new Rect(look*RainWidth,(RainRows-1-row)*RainHeight,RainWidth,RainHeight);
        sprite=Sprite.Create(rainSheet,rect,new Vector2(.5f,seated?.07f*pixelsPerUnit/RainHeight:0),
            pixelsPerUnit,0,SpriteMeshType.FullRect);
        return rainFrames[look,row]=sprite;
    }
}

internal enum CampusJob { Student, Faculty, Cleaner, Cook, Guard, Medic }

[DefaultExecutionOrder(-25)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class CampusActor : MonoBehaviour
{
    SpriteRenderer display;
    static Material pixelInk;
    int look,chairFrame,poseRow,poseFrame;
    CampusRide riding;
    int facing=4, pendingFacing=-1;
    float turnDistance, stride, lastStride=-1;
    SpriteRenderer travelArt;
    bool sitting,eating;
    Vector3 seatForward,roadOffset,roadDisplayPosition;
    bool showingRoadOffset;
    Vector3 previousFeet;
    int previousWalkFrame=-1;
    float passOpacity=1;
    public int Look => look;
    internal CampusJob Job;
    internal int EmployeeId, Building, Floor;
    internal int Profile=-1;
    internal bool Selectable=true,IsEnrolled;
    internal bool OnFooting=true;
    internal bool IsSitting=>sitting;
    internal CampusPedestrians.Passage Passage;
    internal Vector3 RoadFeet=>showingRoadOffset?transform.position:transform.position+roadOffset;
    internal Vector3 WalkingVelocity { get; private set; }
    internal bool YieldingToVehicle=>roadOffset.sqrMagnitude>.04f;
    internal string WaitingRoom;
    internal Sprite Portrait => Job==CampusJob.Medic?CampusServices.MedicPortrait:Job==CampusJob.Cleaner?GetComponent<SpriteRenderer>().sprite:
        Job==CampusJob.Cook?CampusSprites.Frame(look,0,0):CampusSprites.Portrait(look);
    public bool IsStudent {get;set;} = true;
    public string Activity {get;set;}
    internal void Init(int style){
        display=GetComponent<SpriteRenderer>();
        if(!pixelInk)pixelInk=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
        display.sharedMaterial=pixelInk;
        display.spriteSortPoint=SpriteSortPoint.Pivot;
        look=style;SetPose(4,0);
    }
    public void SetPose(int row,int frame,bool flip=false){
        if(row==5 || row==6){
            SetSeated(row==6,frame,transform.parent?transform.parent.forward:Vector3.forward);
            return;
        }
        sitting=false;
        if(row==4){
            // A person who stops keeps facing the same way, with feet planted.
            row=facing;
            frame=Time.time-lastStride<.14f && poseRow==facing?poseFrame:0;
        }else if(row>=0 && row<4)facing=row;
        poseRow=row;poseFrame=frame;
        display.sprite=CampusSprites.Frame(look,row,frame);
        display.flipX=flip;
    }
    internal void TravelPose(Vector3 displacement,Camera camera,bool carrying=false)
    {
        displacement.y=0;
        float metres=displacement.magnitude;
        if(metres<.0001f || !camera){
            if(carrying)SetPose(7,0,display.flipX);
            else SetPose(4,0);
            return;
        }
        lastStride=Time.time;
        float x=Vector3.Dot(camera.transform.right,displacement);
        float z=Vector3.Dot(camera.transform.forward,displacement);
        bool lateral=Mathf.Abs(x)>Mathf.Abs(z)*(facing==1 || facing==3?.83f:1.13f);
        int next=lateral?(x>0?3:1):(z>0?2:0);
        if(next!=pendingFacing){pendingFacing=next;turnDistance=0;}
        turnDistance+=metres;
        if(facing==4 || turnDistance>=.095f)facing=next;
        // The same foot stays down when a queue advances by a few pixels.
        stride=Mathf.Repeat(stride+Mathf.Min(metres,.5f)*5.8f,4f);
        SetPose(carrying?7:facing,(int)stride,carrying && facing==1);
    }

    public void SetSeated(bool meal,int frame,Vector3 toward)
    {
        sitting=true;eating=meal;chairFrame=frame;seatForward=toward;
    }
    internal void SetRide(CampusRide mode)=>riding=mode;

    SpriteRenderer AttachTravelArt()
    {
        var obj=new GameObject("Уличная анимация"){layer=gameObject.layer};
        obj.transform.SetParent(transform,false);
        var layer=obj.AddComponent<SpriteRenderer>();
        layer.sharedMaterial=display.sharedMaterial;
        layer.color=display.color;
        layer.spriteSortPoint=SpriteSortPoint.Pivot;
        return layer;
    }

    void UpdateTravelArt(int seatedDirection=0)
    {
        if(!display)display=GetComponent<SpriteRenderer>();
        bool outdoors=gameObject.layer==8;
        bool cycle=outdoors && !sitting && riding!=CampusRide.OnFoot && Job!=CampusJob.Cleaner;
        bool umbrella=outdoors && !cycle && CampusClock.Raining && Job!=CampusJob.Cook && Job!=CampusJob.Guard;
        if(!umbrella && !cycle){
            display.enabled=true;
            if(travelArt)travelArt.enabled=false;
            return;
        }
        if(!travelArt)travelArt=AttachTravelArt();
        if(travelArt.sharedMaterial!=display.sharedMaterial)travelArt.sharedMaterial=display.sharedMaterial;
        travelArt.gameObject.layer=gameObject.layer;
        travelArt.enabled=true;
        display.enabled=false;
        if(umbrella){
            int style=look;
            int row=sitting?20+seatedDirection*4+(chairFrame&3):Mathf.Clamp(poseRow,0,4)*4+(poseFrame&3);
            if(Job==CampusJob.Cleaner){
                style=CampusSprites.LookCount+EmployeeId;
                row=(int)(display.sprite.rect.x/display.sprite.rect.width);
            }
            travelArt.flipX=display.flipX;
            travelArt.sprite=CampusSprites.RainFrame(style,row,display.sprite.pixelsPerUnit,sitting);
            return;
        }

        travelArt.flipX=poseRow==1;
        travelArt.sprite=CampusTravelArt.Rider(riding,poseRow,poseFrame,look);
    }

    void RestoreRoadPosition()
    {
        if(!showingRoadOffset)return;
        // A schedule can rehome an actor before disabling it.
        if((transform.position-roadDisplayPosition).sqrMagnitude<.000001f)transform.position-=roadOffset;
        showingRoadOffset=false;
    }

    void Update()
    {
        RestoreRoadPosition();
        if(gameObject.layer!=8)return;
        Vector3 position=transform.position;
        float delta=Time.deltaTime;
        if(delta>0 && previousWalkFrame+1==Time.frameCount){
            var velocity=(position-previousFeet)/delta;
            WalkingVelocity=velocity.sqrMagnitude<42f?Vector3.Lerp(WalkingVelocity,velocity,.57f):Vector3.zero;
        }else WalkingVelocity=Vector3.zero;
        previousFeet=position;previousWalkFrame=Time.frameCount;
    }

    void OnEnable()=>CampusPedestrians.Add(this);

    void OnDisable()
    {
        CampusPedestrians.Remove(this);
        RestoreRoadPosition();
        roadOffset=Vector3.zero;
        previousWalkFrame=-1;WalkingVelocity=Vector3.zero;
        if(passOpacity<1)ApplyPassOpacity(1);
    }

    void YieldAtRoad()
    {
        if(gameObject.layer!=8 || sitting || look==CampusSprites.LookCount){
            roadOffset=Vector3.zero;
            return;
        }
        var feet=transform.position;
        Vector3 target=CampusPathTraffic.Refuge(feet,FacultyParking.PedestrianOffset(feet),Profile>=0?Profile:Look);
        float pace=target==Vector3.zero?2.45f:6.4f;
        roadOffset=CampusPedestrians.Move(this,feet+roadOffset,feet+target,
            Mathf.Min(.12f,Time.deltaTime)*pace,CampusPedestrians.OutdoorGap,true)-feet;
        if(roadOffset.sqrMagnitude<.000001f)return;
        roadDisplayPosition=transform.position+roadOffset;
        transform.position=roadDisplayPosition;
        showingRoadOffset=true;
    }

    static void SetPassOpacity(SpriteRenderer sprite,float opacity)
    {
        if(!sprite)return;
        var color=sprite.color;
        if(color.a==opacity)return;
        color.a=opacity;sprite.color=color;
    }

    void ApplyPassOpacity(float opacity)
    {
        passOpacity=opacity;
        SetPassOpacity(display,opacity);SetPassOpacity(travelArt,opacity);
    }

    void LateUpdate(){
        YieldAtRoad();
        float opacity=CampusPedestrians.IsFaded(this)?.54f:1;
        if(opacity!=passOpacity)ApplyPassOpacity(opacity);
        if(Job==CampusJob.Medic)return;
        if(Job==CampusJob.Cleaner || Job==CampusJob.Guard){UpdateTravelArt();return;}
        if(look==CampusSprites.LookCount)SetPose(0,(int)(Time.time*3.3f));
        var cam=CampusWorld.ActiveCamera;
        if(!cam)return;
        int direction=0;
        if(sitting){
            Vector3 across=cam.transform.right;across.y=0;across.Normalize();
            Vector3 ahead=Vector3.Cross(across,Vector3.up);
            float side=Vector3.Dot(across,seatForward),along=Vector3.Dot(ahead,seatForward);
            direction=Mathf.Abs(side)>.72f?2:along>0?1:0;
            display.sprite=CampusSprites.ChairFrame(look,eating,direction,chairFrame);
            display.flipX=direction==2?side<0:side<-.12f;
        }
        // An upright sprite writes the depth of its head and feet separately.
        transform.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
        var size=transform.localScale.x;
        transform.localScale=new Vector3(size,size/Mathf.Max(.53f,cam.transform.up.y),size);
        UpdateTravelArt(direction);
    }
}
