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

[RequireComponent(typeof(SpriteRenderer))]
public sealed class CampusActor : MonoBehaviour
{
    SpriteRenderer display;
    static Material pixelInk;
    int look,chairFrame,poseRow,poseFrame;
    CampusRide riding;
    SpriteRenderer travelArt;
    bool sitting,eating;
    Vector3 seatForward;
    public int Look => look;
    internal CampusJob Job;
    internal int EmployeeId, Building, Floor;
    internal int Profile=-1;
    internal bool Selectable=true,IsEnrolled;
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
        poseRow=row;poseFrame=frame;
        display.sprite=CampusSprites.Frame(look,row,frame);
        display.flipX=flip;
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
        layer.spriteSortPoint=SpriteSortPoint.Pivot;
        return layer;
    }

    void UpdateTravelArt(int seatedDirection=0)
    {
        if(!display)display=GetComponent<SpriteRenderer>();
        bool outdoors=gameObject.layer==8;
        bool umbrella=outdoors && CampusClock.Raining && Job!=CampusJob.Cook && Job!=CampusJob.Guard;
        bool cycle=outdoors && !umbrella && !sitting && riding!=CampusRide.OnFoot && Job!=CampusJob.Cleaner;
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

        float rate=riding==CampusRide.Bicycle?9f:6f;
        travelArt.flipX=poseRow==1;
        travelArt.sprite=CampusTravelArt.Rider(riding,poseRow,(int)(Time.time*rate)+look,look);
    }

    void LateUpdate(){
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
