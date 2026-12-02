using UnityEngine;

internal enum CampusRide { OnFoot, Bicycle, Scooter }

internal static class CampusTravelArt
{
    internal static readonly Vector3 ScooterStand=new(-3.72f,.07f,-2.16f);
    const int PixelsPerUnit=52;
    const int RiderWidth=72,RiderHeight=66,RiderFrames=4;
    static readonly Texture2D[] RiderSheets=new Texture2D[2];
    static readonly Sprite[,,,] Riders=new Sprite[2,3,RiderFrames,CampusSprites.LookCount];

    internal static CampusRide RideFor(int look,int seed)
    {
        int route=(look+seed)%7;
        return route==0?CampusRide.Bicycle:route==1?CampusRide.Scooter:CampusRide.OnFoot;
    }

    internal static Sprite Rider(CampusRide mode,int poseRow,int frame,int look)
    {
        int kind=mode==CampusRide.Bicycle?0:1;
        int direction=poseRow==2?1:poseRow==1 || poseRow==3?2:0;
        frame &= RiderFrames-1;
        var sprite=Riders[kind,direction,frame,look];
        if(sprite)return sprite;
        if(!RiderSheets[kind]){
            string asset=mode==CampusRide.Bicycle?"campus-rider-bicycle":"campus-rider-scooter";
            RiderSheets[kind]=Resources.Load<Texture2D>("CampusArt/"+asset);
        }
        var sheet=RiderSheets[kind];
        var rect=new Rect((direction*RiderFrames+frame)*RiderWidth,
            sheet.height-(look+1)*RiderHeight,RiderWidth,RiderHeight);
        sprite=Sprite.Create(sheet,rect,new Vector2(.5f,0),PixelsPerUnit,0,SpriteMeshType.FullRect);
        sprite.name=mode==CampusRide.Bicycle?"Велосипедист":"Самокатчик";
        return Riders[kind,direction,frame,look]=sprite;
    }

    internal static void BuildScooterStand(Transform parent)
    {
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var rack=new CampusPropMesh();
        const string frame="40535B";
        rack.Box(0,.134f,0,3.55f,.054f,1.08f,"B5A68D");
        rack.Box(0,.57f,.34f,3.20f,.073f,.10f,frame);
        foreach(float side in new[]{-1f,1f}){
            rack.Box(side*1.48f,.34f,.34f,.095f,.46f,.11f,frame);
            rack.Box(side*1.48f,.19f,.34f,.24f,.08f,.19f,"778283");
        }
        string[] colors={"6FB0A0","CE8459","677CAB","B5915E"};
        for(int i=0;i<colors.Length;i++){
            float x=(i-1.5f)*.7f;
            float z=-.10f+(i%2)*.08f;
            rack.Box(x,.244f,z,.13f,.073f,.63f,colors[i]);
            rack.Box(x,.55f,z+.27f,.046f,.62f,.048f,colors[i]);
            rack.Box(x,.88f,z+.27f,.31f,.038f,.050f,frame);
            rack.Box(x,.796f,z+.306f,.073f,.06f,.029f,"FFF0AB");
            foreach(float wheel in new[]{z-.30f,z+.30f}){
                rack.Box(x,.191f,wheel,.085f,.13f,.09f,"343946");
                rack.Box(x,.191f,wheel,.078f,.09f,.133f,"343946");
            }
        }
        rack.Build(parent,"Самокаты у входа",ink,ScooterStand);
    }
}
