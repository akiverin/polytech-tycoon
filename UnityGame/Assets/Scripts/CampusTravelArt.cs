using UnityEngine;

internal enum CampusRide { OnFoot, Bicycle, Scooter }

internal static class CampusTravelArt
{
    const int Width=76, Height=72, PixelsPerUnit=52;
    static readonly Color32 Outline=new(29,36,47,255), Rubber=new(53,66,72,255),
        Spokes=new(128,151,154,255), Steel=new(205,218,191,255), Amber=new(248,179,93,255);
    static readonly Color32[] Fabric={
        new(60,141,137,255),new(194,103,84,255),new(126,107,174,255),
        new(207,148,74,255),new(81,115,174,255),new(109,137,87,255)
    };
    static readonly Sprite[,,,] Rides=new Sprite[2,2,4,6];
    static readonly Sprite[,] Umbrellas=new Sprite[6,2];

    internal static CampusRide RideFor(int look,int seed)
    {
        int route=(look+seed)%7;
        return route==0?CampusRide.Bicycle:route==1?CampusRide.Scooter:CampusRide.OnFoot;
    }

    sealed class Pixels
    {
        readonly Color32[] canvas=new Color32[Width*Height];
        public void Put(int x,int y,Color32 ink)
        {
            if(x>=0 && x<Width && y>=0 && y<Height)canvas[y*Width+x]=ink;
        }
        public void Line(int ax,int ay,int bx,int by,int weight,Color32 ink)
        {
            int steps=Mathf.Max(1,Mathf.Max(Mathf.Abs(bx-ax),Mathf.Abs(by-ay)));
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                int x=Mathf.RoundToInt(Mathf.Lerp(ax,bx,t)),y=Mathf.RoundToInt(Mathf.Lerp(ay,by,t));
                for(int u=0;u<weight;u++)for(int v=0;v<weight;v++)Put(x+u-weight/2,y+v-weight/2,ink);
            }
        }
        public void Wheel(int x,int y,int rx,int ry,int frame)
        {
            for(int u=-rx;u<=rx;u++)for(int v=-ry;v<=ry;v++){
                float ring=(float)(u*u)/(rx*rx)+(float)(v*v)/(ry*ry);
                if(ring>1.09f || ring<.47f)continue;
                Put(x+u,y+v,ring>.79f?Outline:v>0?Spokes:Rubber);
            }
            if(rx>3){
                double angle=frame*Mathf.PI/4;
                for(int i=0;i<2;i++,angle+=Mathf.PI/2){
                    int u=Mathf.RoundToInt((rx-2)*(float)System.Math.Cos(angle));
                    int v=Mathf.RoundToInt((ry-2)*(float)System.Math.Sin(angle));
                    Line(x-u,y-v,x+u,y+v,1,Spokes);
                }
            }
            Line(x-1,y,x+1,y,2,Steel);
        }
        public Sprite Finish(string name)
        {
            var tex=new Texture2D(Width,Height,TextureFormat.RGBA32,false){
                name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            tex.SetPixels32(canvas);tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,Width,Height),new Vector2(.5f,0),PixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name=name;
            return sprite;
        }
    }

    static Color32 Shade(Color32 tint,float factor)=>new Color32((byte)(tint.r*factor),(byte)(tint.g*factor),(byte)(tint.b*factor),255);

    internal static Sprite Umbrella(int look,int frame)
    {
        int color=look%Fabric.Length;
        int phase=(frame>>1)&1;
        if(Umbrellas[color,phase])return Umbrellas[color,phase];
        var pixels=new Pixels();
        int center=40+phase, rim=50;
        Color32 fabric=Fabric[color];
        pixels.Line(center+5,28,center,62,2,Outline);
        pixels.Line(center+6,30,center+1,60,1,Steel);
        pixels.Line(center+3,28,center+6,28,2,Rubber);
        int[] widths={24,24,23,22,22,20,19,17,15,12,8,2};
        for(int y=0;y<widths.Length;y++){
            int width=widths[y];
            for(int x=-width;x<=width;x++){
                bool edge=y==0||y==widths.Length-1||Mathf.Abs(x)>=width-1;
                float light=y<2?.70f:x<-width*.37f?.85f:x>width*.37f?.77f:1.04f;
                bool stitch=y>=2 && (x==Mathf.RoundToInt(width*.39f)||x==-Mathf.RoundToInt(width*.43f));
                pixels.Put(center+x,rim+y,edge?Outline:Shade(fabric,stitch?light*.71f:light));
            }
        }
        pixels.Line(center-4,rim+10,center+4,rim+10,1,Steel);
        for(int i=-2;i<=2;i++)pixels.Put(center+i*9,rim-1,Outline);
        return Umbrellas[color,phase]=pixels.Finish("Пиксельный зонт");
    }

    internal static Sprite Ride(CampusRide mode,bool side,int frame,int look)
    {
        int kind=mode==CampusRide.Bicycle?0:1, angle=side?0:1, color=look%Fabric.Length;
        frame &=3;
        var sprite=Rides[kind,angle,frame,color];
        if(sprite)return sprite;
        var p=new Pixels();
        if(mode==CampusRide.Bicycle)Bicycle(p,side,frame,Fabric[color]);
        else Scooter(p,side,frame,Fabric[color]);
        return Rides[kind,angle,frame,color]=p.Finish(mode==CampusRide.Bicycle?"Велосипед":"Самокат");
    }

    static void FrameLine(Pixels p,int ax,int ay,int bx,int by,Color32 tint)
    {
        p.Line(ax,ay,bx,by,4,Outline);
        p.Line(ax,ay,bx,by,2,tint);
    }

    static void Bicycle(Pixels p,bool side,int frame,Color32 tint)
    {
        int rear=side?15:32,front=side?62:44, frontY=side?9:8;
        int pivot=side?36:37, saddle=side?31:37, stem=side?55:41;
        p.Wheel(rear,10,side?10:5,9,frame);
        p.Wheel(front,frontY,side?10:5,side?8:7,frame);
        FrameLine(p,rear,10,pivot,11,tint);
        FrameLine(p,rear,10,saddle,25,tint);
        FrameLine(p,saddle,25,pivot,11,tint);
        FrameLine(p,pivot,11,stem,23,tint);
        FrameLine(p,saddle,25,stem,23,tint);
        FrameLine(p,stem,29,front,frontY,tint);
        p.Line(stem-4,31,stem+4,31,2,Outline);
        p.Line(stem,26,stem,31,2,Steel);
        p.Line(saddle-5,26,saddle+4,26,3,Outline);
        p.Line(saddle-4,27,saddle+2,27,1,Rubber);
        int px=pivot+(frame<2?3:-3),py=11+(frame%2==0?3:-3);
        p.Line(pivot,11,px,py,2,Rubber);
        p.Line(px-2,py,px+2,py,2,Steel);
        p.Line(stem+1,23,stem+4,23,2,Amber);
    }

    static void Scooter(Pixels p,bool side,int frame,Color32 tint)
    {
        int rear=side?17:36,front=side?60:43, frontY=side?5:4;
        int stem=side?55:41;
        p.Wheel(rear,6,side?6:3,5,frame);
        p.Wheel(front,frontY,side?6:3,4,frame);
        FrameLine(p,rear,8,stem,8,tint);
        FrameLine(p,front,frontY,stem,33,tint);
        p.Line(stem-(side?4:9),34,stem+(side?5:9),34,3,Outline);
        p.Line(stem-1,34,stem+1,34,2,Steel);
        p.Line(rear,10,stem-4,10,1,Steel);
        p.Line(stem+1,19,stem+1,23,2,Amber);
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
        rack.Build(parent,"Самокаты у входа",ink,new Vector3(1.75f,.07f,-1.30f));
    }
}
