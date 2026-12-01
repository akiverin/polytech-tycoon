using UnityEngine;

public static class CampusSprites
{
    public const int LookCount = 16;
    const int PoseCount = 8;
    static readonly Sprite[,,] frames = new Sprite[LookCount,PoseCount,4];
    public static CampusActor Student(Transform parent,int look,Vector3 position,float height)
    {
        look=Mathf.Abs(look)%LookCount;
        if(!frames[look,0,0]){
            var sheet=Resources.Load<Texture2D>("CampusArt/student-"+look);
            if(!sheet)throw new System.InvalidOperationException("Missing student sheet "+look);
            int w=sheet.width/4,h=sheet.height/PoseCount;
            for(int row=0;row<PoseCount;row++)for(int col=0;col<4;col++){
                var rect=new Rect(col*w,(PoseCount-1-row)*h,w,h);
                frames[look,row,col]=Sprite.Create(sheet,rect,new Vector2(.5f,0),h,0,SpriteMeshType.FullRect);
            }
        }
        var obj=new GameObject("Студент "+(look+1));obj.transform.SetParent(parent,false);obj.layer=parent.gameObject.layer;obj.transform.position=position;
        obj.transform.localScale=Vector3.one*height;
        var actor=obj.AddComponent<CampusActor>();actor.Init(look);
        return actor;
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
        var actor=obj.AddComponent<CampusActor>();actor.IsStudent=false;actor.Init(LookCount);
    }
    public static Sprite Frame(int look,int row,int frame)=>look==LookCount?cookFrames[frame&3]:frames[look,Mathf.Clamp(row,0,PoseCount-1),frame&3];
}

[RequireComponent(typeof(SpriteRenderer))]
public sealed class CampusActor : MonoBehaviour
{
    SpriteRenderer display;
    static Material pixelInk;
    int look;
    public int Look => look;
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
        display.sprite=CampusSprites.Frame(look,row,frame);
        display.flipX=flip;
    }
    void LateUpdate(){
        if(look==CampusSprites.LookCount)SetPose(0,(int)(Time.time*3.3f));
        var cam=CampusWorld.ActiveCamera;
        if(!cam)return;
        // An upright sprite writes the depth of its head and feet separately.
        transform.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
        var size=transform.localScale.x;
        transform.localScale=new Vector3(size,size/Mathf.Max(.53f,cam.transform.up.y),size);
    }
}
