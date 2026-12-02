using UnityEngine;

internal sealed class CampusSecurityTeam
{
    const int FrameWidth=24,FrameHeight=33;
    readonly Transform scene;
    readonly Material ink;
    readonly CampusActor[] actors=new CampusActor[AcademicState.GuardNames.Length];
    readonly Sprite[,,,] frames=new Sprite[AcademicState.GuardNames.Length,3,2,4];

    internal CampusSecurityTeam(Transform parent)
    {
        scene=new GameObject("Охрана кампуса").transform;
        scene.SetParent(parent,false);
        ink=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
    }

    internal CampusActor Employee(int index)=>index>=0 && index<actors.Length?actors[index]:null;
    internal Sprite Portrait(int index)=>GuardArt(index,false,false,1,false);

    internal void Tick(AcademicState state,FloorPlan plan,Camera camera)
    {
        bool view=plan?.building==1 && plan.level==1;
        var post=view?System.Array.Find(plan.rooms,room=>room.kind=="security"):null;
        for(int i=0;i<actors.Length;i++){
            if(i>=state.Guards){
                if(actors[i] && actors[i].gameObject.activeSelf)actors[i].gameObject.SetActive(false);
                continue;
            }
            if(!actors[i])actors[i]=CreateGuard(i);
            var actor=actors[i];
            if(actor.gameObject.activeSelf!=(post!=null))actor.gameObject.SetActive(post!=null);
            if(post==null)continue;

            // One employee keeps the desk. Other shifts alternate between the lobby and the right wing.
            bool seated=i==0;
            Vector3 at,heading=Vector3.zero;
            if(seated){
                at=post.Local(-.88f,.18f,-.41f);
                actor.Activity="Дежурит у поста охраны";
            }else{
                float length=i==1?6.6f:4.7f;
                float phase=Mathf.Repeat(Time.time*.83f+i*2.9f,2*length);
                float left=i==1?.37f:7.8f;
                float x=left+(phase<length?phase:2*length-phase);
                at=new Vector3(x,.174f,i==1?.33f:-.30f);
                heading=phase<length?Vector3.right:Vector3.left;
                actor.Activity=i==1?"Наблюдает за входом":"Проверяет правое крыло";
            }
            actor.transform.position=at;
            actor.transform.rotation=Quaternion.Euler(0,camera.transform.eulerAngles.y,0);
            actor.transform.localScale=new Vector3(1.11f,1.11f/Mathf.Max(.53f,camera.transform.up.y),1.11f);
            var render=actor.GetComponent<SpriteRenderer>();
            render.flipX=!seated && Vector3.Dot(camera.transform.right,heading)<0;
            int frame=(int)(Time.time*(seated?1.6f:6.4f))&3;
            render.sprite=GuardArt(i,seated,state.HasSecurity(SecurityUpgrade.HandheldDetectors),frame,seated && camera.transform.forward.z>0);
        }
    }

    CampusActor CreateGuard(int index)
    {
        var obj=new GameObject(AcademicState.GuardNames[index]);
        obj.transform.SetParent(scene,false);
        var renderer=obj.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial=ink;
        renderer.spriteSortPoint=SpriteSortPoint.Pivot;
        renderer.sprite=GuardArt(index,index==0,false,0,false);
        var actor=obj.AddComponent<CampusActor>();
        actor.Job=CampusJob.Guard;
        actor.EmployeeId=index;
        actor.IsStudent=false;
        actor.Building=1;
        actor.Floor=1;
        return actor;
    }

    Sprite GuardArt(int index,bool sits,bool detector,int frame,bool back)
    {
        int pose=back?2:sits?1:0,gear=detector?1:0;
        var existing=frames[index,pose,gear,frame];
        if(existing)return existing;

        Color32 inkTone=new(40,39,53,255),shadow=new(42,62,81,255),uniform=new(55,87,104,255);
        Color32 trim=new(96,132,142,255),shirt=new(199,196,164,255),badge=new(232,188,86,255);
        Color32 skin=index==0?new(225,172,129,255):index==1?new(212,153,116,255):new(173,112,83,255);
        Color32 skinShadow=Color32.Lerp(skin,new Color32(81,49,53,255),.34f);
        var data=new Color32[FrameWidth*FrameHeight];
        void Block(int x,int y,int width,int height,Color32 value){
            for(int row=y;row<y+height;row++)
                for(int col=x;col<x+width;col++)data[(FrameHeight-1-row)*FrameWidth+col]=value;
        }

        int lowering=sits?7:frame==1 || frame==3?1:0;
        void Body(int x,int y,int width,int height,Color32 value)=>Block(x,y+lowering,width,height,value);
        int gait=frame==0?-2:frame==2?2:0;
        int leftFoot=sits?10:8+gait,rightFoot=sits?15:13-gait;
        int legLength=sits?5:9;
        Block(leftFoot-1,31-legLength,5,legLength+1,inkTone);
        Block(rightFoot-1,31-legLength,5,legLength+1,inkTone);
        Block(leftFoot,31-legLength,3,legLength-1,shadow);
        Block(rightFoot,31-legLength,3,legLength-1,uniform);
        Block(leftFoot-2,30,6,2,inkTone);
        Block(rightFoot-1,30,6,2,inkTone);
        if(sits){
            Block(7,25,11,3,shadow);
            Block(10,25,8,2,uniform);
        }

        Body(6,14,12,10,inkTone);
        Body(7,15,10,8,uniform);
        Body(7,15,10,2,trim);
        Body(12,17,5,6,shadow);
        Body(7,22,10,2,inkTone);
        if(back){
            Body(8,17,8,2,shadow);
            Body(9,17,6,1,shirt);
            Body(8,19,1,3,trim);
            Body(15,19,1,3,trim);
        }else{
            Body(10,22,3,1,badge);
            Body(11,14,2,4,shirt);
            Body(14,17,2,2,badge);
        }
        int armShift=sits?2:gait/2;
        Body(4,16,3,6+armShift,shadow);
        Body(17,16,3,6-armShift,shadow);
        Body(4,22+armShift,3,2,skin);
        Body(17,22-armShift,3,2,skin);
        if(detector){
            Body(18,20-armShift,2,5,inkTone);
            Body(17,20-armShift,4,1,shadow);
            Body(19,21-armShift,1,1,trim);
        }

        Body(7,7,10,7,inkTone);
        Body(8,8,8,5,skin);
        if(back){
            Body(9,8,6,4,inkTone);
            Body(8,9,2,3,inkTone);
            Body(14,9,2,3,inkTone);
            Body(8,12,8,1,skinShadow);
        }else{
            Body(7,10,2,2,skinShadow);
            Body(14,9,2,4,skinShadow);
            if(frame!=3)Body(10,10,1,1,inkTone);
            Body(13,10,1,1,inkTone);
            Body(11,12,3,1,skinShadow);
            if(index==0)Body(9,12,4,1,inkTone);
        }
        if(index==1)Body(6,9,2,5,inkTone);
        Body(7,5,10,4,inkTone);
        Body(8,4,8,3,uniform);
        Body(8,5,7,1,trim);
        Body(8,7,back?8:11,1,inkTone);
        if(!back)Body(11,5,2,2,badge);

        var sheet=new Texture2D(FrameWidth,FrameHeight,TextureFormat.RGBA32,false)
        {
            name="Пиксельный охранник",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        sheet.SetPixels32(data);
        sheet.Apply(false,true);
        return frames[index,pose,gear,frame]=Sprite.Create(sheet,new Rect(0,0,FrameWidth,FrameHeight),new Vector2(.5f,0),FrameHeight);
    }

    internal void Dispose()
    {
        foreach(var frame in frames){
            if(!frame)continue;
            Object.Destroy(frame.texture);
            Object.Destroy(frame);
        }
        Object.Destroy(ink);
        Object.Destroy(scene.gameObject);
    }
}
