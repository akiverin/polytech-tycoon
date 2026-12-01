using UnityEngine;

public static class CampusSprites
{
    static readonly Sprite[,,] frames = new Sprite[8,6,4];
    public static CampusActor Student(Transform parent,int look,Vector3 position,float height)
    {
        look=Mathf.Abs(look)%8;
        if(!frames[look,0,0]){
            var sheet=Resources.Load<Texture2D>("CampusArt/student-"+look);
            if(!sheet)throw new System.InvalidOperationException("Missing student sheet "+look);
            int w=sheet.width/4,h=sheet.height/6;
            for(int row=0;row<6;row++)for(int col=0;col<4;col++){
                var rect=new Rect(col*w,(5-row)*h,w,h);
                frames[look,row,col]=Sprite.Create(sheet,rect,new Vector2(.5f,0),h,0,SpriteMeshType.FullRect);
            }
        }
        var obj=new GameObject("Студент "+(look+1));obj.transform.SetParent(parent,false);obj.layer=parent.gameObject.layer;obj.transform.position=position;
        obj.transform.localScale=Vector3.one*height;
        var actor=obj.AddComponent<CampusActor>();actor.Init(look);
        return actor;
    }
    public static Sprite Frame(int look,int row,int frame)=>frames[look,Mathf.Clamp(row,0,5),frame&3];
}

[RequireComponent(typeof(SpriteRenderer))]
public sealed class CampusActor : MonoBehaviour
{
    SpriteRenderer display;
    int look;
    internal void Init(int style){display=GetComponent<SpriteRenderer>();look=style;SetPose(4,0);}
    public void SetPose(int row,int frame,bool flip=false){
        display.sprite=CampusSprites.Frame(look,row,frame);
        display.flipX=flip;
    }
    void LateUpdate(){
        if(CampusWorld.ActiveCamera)transform.rotation=CampusWorld.ActiveCamera.transform.rotation;
    }
}
