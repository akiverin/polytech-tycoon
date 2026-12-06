using UnityEngine;

internal sealed class CampusSecurityTeam
{
    const int FrameCount=4, PoseCount=12;
    const int Standing=4, Seated=5, WithDetector=8;
    readonly Transform scene;
    readonly Material ink;
    readonly CampusActor[] actors=new CampusActor[AcademicState.GuardNames.Length];
    readonly Sprite[,,] frames=new Sprite[AcademicState.GuardNames.Length,PoseCount,FrameCount];
    Texture2D sheet;

    internal CampusSecurityTeam(Transform parent)
    {
        scene=new GameObject("Охрана кампуса").transform;
        scene.SetParent(parent,false);
        ink=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
    }

    internal CampusActor Employee(int index)=>index>=0 && index<actors.Length?actors[index]:null;
    internal Sprite Portrait(int index)=>Frame(index,Standing,0);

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
            if(post==null){actor.gameObject.SetActive(false);continue;}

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
            if(actor.gameObject.activeSelf && !seated){
                var before=actor.transform.position;
                at=CampusPedestrians.Move(actor,before,at,Mathf.Min(.12f,Time.deltaTime)*.99f,CampusPedestrians.IndoorGap);
                heading=at-before;
            }else if(!actor.gameObject.activeSelf && !CampusPedestrians.Admit(actor,at,CampusPedestrians.IndoorGap))continue;
            actor.transform.position=at;
            actor.gameObject.SetActive(true);
            actor.transform.rotation=Quaternion.Euler(0,camera.transform.eulerAngles.y,0);
            actor.transform.localScale=new Vector3(1.11f,1.11f/Mathf.Max(.53f,camera.transform.up.y),1.11f);
            var render=actor.GetComponent<SpriteRenderer>();
            int pose;
            if(seated){
                Vector3 seatForward=post.Rotation*Vector3.forward;
                float side=Vector3.Dot(camera.transform.right,seatForward);
                bool profile=Mathf.Abs(side)>.72f;
                pose=Seated+(profile?2:Vector3.Dot(camera.transform.forward,seatForward)>0?1:0);
                render.flipX=profile?side<0:side<-.12f;
            }else{
                float side=Vector3.Dot(camera.transform.right,heading);
                float forward=Vector3.Dot(camera.transform.forward,heading);
                pose=heading.sqrMagnitude<.000001f?Standing:Mathf.Abs(side)>Mathf.Abs(forward)?(side>=0?3:1):(forward>=0?2:0);
                if(state.HasSecurity(SecurityUpgrade.HandheldDetectors))pose+=WithDetector;
                render.flipX=false;
            }
            int frame=(int)(Time.time*(seated?1.6f:6.4f))%FrameCount;
            render.sprite=Frame(i,pose,frame);
        }
    }

    CampusActor CreateGuard(int index)
    {
        var obj=new GameObject(AcademicState.GuardNames[index]);
        obj.transform.SetParent(scene,false);
        var renderer=obj.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial=ink;
        renderer.spriteSortPoint=SpriteSortPoint.Pivot;
        renderer.sprite=Frame(index,index==0?Seated:Standing,0);
        var actor=obj.AddComponent<CampusActor>();
        actor.Job=CampusJob.Guard;
        actor.EmployeeId=index;
        actor.IsStudent=false;
        actor.Building=1;
        actor.Floor=1;
        obj.SetActive(false);
        return actor;
    }

    Sprite Frame(int index,int pose,int frame)
    {
        if(index<0 || index>=actors.Length)return null;
        var sprite=frames[index,pose,frame];
        if(sprite)return sprite;
        if(!sheet)sheet=Resources.Load<Texture2D>("CampusArt/campus-security");
        int width=sheet.width/(FrameCount*actors.Length),height=sheet.height/PoseCount;
        int column=index*FrameCount+frame;
        var rect=new Rect(column*width,(PoseCount-1-pose)*height,width,height);
        bool seated=pose>=Seated && pose<WithDetector;
        return frames[index,pose,frame]=Sprite.Create(sheet,rect,new Vector2(.5f,seated?.07f:0),
            height,0,SpriteMeshType.FullRect);
    }

    internal void Dispose()
    {
        foreach(var frame in frames)
            if(frame)Object.Destroy(frame);
        Object.Destroy(ink);
        if(scene)Object.Destroy(scene.gameObject);
    }
}
