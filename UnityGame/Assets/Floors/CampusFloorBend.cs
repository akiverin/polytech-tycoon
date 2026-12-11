using UnityEngine;

internal sealed partial class CampusFloorMesh
{
    const float BendSlope = .1975f;
    const float LiftClearance = .48f;

    readonly struct BendExtension
    {
        public readonly CampusRoom Room;
        public readonly float Seam, Near, Far, NearEdge, FarEdge;

        public BendExtension(CampusRoom room)
        {
            Room=room;
            Seam=room.bend*room.width*.5f;
            Near=room.kind=="library" && room.bend<0?.65f:-room.depth*.5f;
            Far=room.depth*.5f;
            NearEdge=Corner(room,Near);
            FarEdge=Corner(room,Far);
        }

        static float Corner(CampusRoom room,float z)
        {
            Vector3 point=room.Local(0,0,z);
            Vector3 right=room.Rotation*Vector3.right;
            float edge=(-room.bend*.049f-point.x-BendSlope*point.z)/(right.x+BendSlope*right.z);
            if(room.bend<0)return edge;
            return Mathf.Max(room.width*.5f,Mathf.Min(edge,(LiftClearance-point.x)/right.x));
        }

        public float Edge(float z) => Mathf.Lerp(NearEdge,FarEdge,Mathf.InverseLerp(Near,Far,z));
    }

    public static bool Contains(CampusRoom room,Vector3 point)
    {
        Vector3 local=Quaternion.Inverse(room.Rotation)*(point-room.Position);
        if(Mathf.Abs(local.z)>room.depth*.5f)return false;
        if(Mathf.Abs(local.x)<=room.width*.5f)return true;
        if(room.bend==0)return false;
        var bend=new BendExtension(room);
        return local.z>=bend.Near && room.bend*local.x>=room.bend*bend.Seam &&
            room.bend*local.x<=room.bend*bend.Edge(local.z);
    }

    internal static float CornerX(CampusRoom room,int side,float z)
    {
        float straight=side*room.width*.5f;
        if(room.bend!=side)return straight;
        var bend=new BendExtension(room);
        return z<bend.Near?straight:bend.Edge(z);
    }

    void BuildJoinedSlab(FloorFootprint left,FloorFootprint right)
    {
        Vector3 Cut(float depth)
        {
            Vector3 start=left.Local(0,0,depth);
            Vector3 along=left.Rotation*Vector3.right;
            float z=right.z+depth;
            return start+along*((z-start.z)/along.z);
        }

        float half=left.depth*.5f;
        var near=Cut(-half);
        var far=Cut(half);
        var outline = new[] {
            left.Local(-left.width*.5f,0,-half),near,right.Local(right.width*.5f,0,-half),
            right.Local(right.width*.5f,0,half),far,left.Local(-left.width*.5f,0,half)
        };
        Vector3 top=Vector3.up*.03f, trim=Vector3.down*.059f, underside=Vector3.down*.47f;
        for(int i=0;i<outline.Length;i++){
            Vector3 a=outline[i],b=outline[(i+1)%outline.Length];
            float length=Vector3.Distance(a,b);
            Quad(a+underside,b+underside,b+trim,a+trim,Ink("A77560")*tone[1+i%3],length,.41f);
            Quad(a+trim,b+trim,b+top,a+top,Ink("BDA988")*tone[2],length,.089f);
        }
        Quad(outline[0]+top,near+top,far+top,outline[5]+top,Ink("DBC8A3"),left.width,left.depth);
        Quad(near+top,outline[2]+top,outline[3]+top,far+top,Ink("DBC8A3"),right.width,right.depth);

        // The terrazzo runner follows the walkable route through the miter and into the lift lobby.
        void Runner(float z0,float z1,float height,string color)
        {
            Vector3 y=Vector3.up*height;
            Vector3 a=Cut(z0)+y,d=Cut(z1)+y;
            Quad(left.Local(left.width*.5f-2.0f,height,z0),a,d,left.Local(left.width*.5f-2.0f,height,z1),Ink(color),2f,z1-z0);
            Quad(a,new Vector3(3.43f,height,z0),new Vector3(3.43f,height,z1),d,Ink(color),3.43f,z1-z0);
        }
        Runner(-.49f,.49f,.039f,"D3C0A0");
        Runner(-.47f,-.41f,.045f,"A69878");
        Runner(.41f,.47f,.045f,"A69878");
        Runner(-.43f,-.413f,.046f,"E5D2A9");
        Runner(.413f,.43f,.046f,"E5D2A9");
    }

    void BuildStemSlab(FloorFootprint head,FloorFootprint stem,CampusRoom stairs)
    {
        float left=head.x-head.width*.5f,right=head.x+head.width*.5f;
        float leftStem=stem.x-stem.width*.5f,rightStem=stem.x+stem.width*.5f;
        float join=head.z-head.depth*.5f,front=head.z+head.depth*.5f,end=stem.z-stem.depth*.5f;
        var rim=new[]{
            new Vector3(left,.03f,join),new Vector3(leftStem,.03f,join),new Vector3(leftStem,.03f,end),
            new Vector3(rightStem,.03f,end),new Vector3(rightStem,.03f,join),new Vector3(right,.03f,join),
            new Vector3(right,.03f,front),new Vector3(left,.03f,front)
        };
        Vector3 trim=Vector3.down*.087f,bottom=Vector3.down*.48f;
        for(int i=0;i<rim.Length;i++){
            Vector3 a=rim[i],b=rim[(i+1)%rim.Length];
            float span=Vector3.Distance(a,b);
            Quad(a+bottom,b+bottom,b+trim,a+trim,Ink("A77560")*tone[1+i%3],span,.393f);
            Quad(a+trim,b+trim,b,a,Ink("BDA988")*tone[2],span,.087f);
        }
        Quad(rim[2],rim[3],rim[4],rim[1],Ink("DBC8A3"),stem.width,join-end);
        void Top(float a,float b,float z0,float z1) =>
            Quad(new Vector3(a,.03f,z0),new Vector3(b,.03f,z0),new Vector3(b,.03f,z1),new Vector3(a,.03f,z1),
                Ink("DBC8A3"),b-a,z1-z0);
        if(stairs==null){Top(left,right,join,front);return;}
        float cutLeft=stairs.x+.03f,cutRight=stairs.x+stairs.width*.5f;
        float back=stairs.z-stairs.depth*.5f,landing=stairs.z+CampusStairs.Start;
        Top(left,cutLeft,join,front);Top(cutRight,right,join,front);
        Top(cutLeft,cutRight,join,back);Top(cutLeft,cutRight,landing,front);
    }

    void BendBand(BendExtension bend,float y,string color,float inset=0,CampusFinish finish=CampusFinish.Mineral)
    {
        int side=bend.Room.bend;
        float a=bend.Near+inset,b=bend.Far-inset;
        float seam=bend.Seam-side*inset;
        float x0=bend.Edge(a)-side*inset,x1=bend.Edge(b)-side*inset;
        Quad(section.Local(Mathf.Min(seam,x0),y,a),section.Local(Mathf.Max(seam,x0),y,a),
            section.Local(Mathf.Max(seam,x1),y,b),section.Local(Mathf.Min(seam,x1),y,b),
            Ink(color),Mathf.Abs(x1-seam),b-a,finish);
    }

    void BendFloor(CampusRoom room,string surface,string seam,bool opened,CampusFinish finish)
    {
        var bend=new BendExtension(room);
        BendBand(bend,.154f,surface,.06f,finish);
        for(float z=bend.Near+.64f;z<bend.Far-.15f;z+=.67f){
            float a=bend.Seam-room.bend*.095f,b=bend.Edge(z)-room.bend*.08f;
            Box((a+b)*.5f,.156f,z,Mathf.Abs(b-a),.006f,.018f,seam);
        }
        if(!opened || (room.kind!="class" && room.kind!="library"))return;
        float shelfZ=bend.Far-.31f;
        float available=Mathf.Abs(bend.Edge(shelfZ)-bend.Seam);
        if(available>=.67f)
            Books(bend.Seam+room.bend*available*.50f,shelfZ,available-.20f);
        if(room.kind!="class")return;
        float direction=room.bend;
        // The narrow end remains an aisle, while built-in storage occupies the wider end.
        for(int i=0;i<5;i++){
            float z=Mathf.Lerp(bend.Near+.24f,shelfZ-.28f,i/4f);
            float width=Mathf.Abs(bend.Edge(z)-bend.Seam);
            if(width<.24f)continue;
            float rail=bend.Edge(z)-direction*.125f;
            Box(rail,.162f,z,.045f,.006f,.247f,"C8A56E");
            Box(bend.Seam+direction*width*.53f,.161f,z,width*.40f,.007f,.233f,i%2==0?"A0A68B":"9CA78C");
        }
        float bayZ=bend.Far-.97f,bayWidth=Mathf.Abs(bend.Edge(bayZ)-bend.Seam);
        if(bayWidth>.80f){
            float x=bend.Seam+direction*bayWidth*.54f;
            Box(x,.32f,bayZ,.44f,.30f,.58f,"785E52");
            Box(x,.492f,bayZ,.49f,.048f,.63f,"C9A97B");
            Box(x,.426f,bayZ-.297f,.18f,.035f,.020f,"BDB798");
            Box(x-.069f,.536f,bayZ+.07f,.226f,.034f,.17f,"65948B");
            Box(x-.043f,.566f,bayZ+.055f,.176f,.014f,.138f,"E7D7B5");
        }
    }

    void BendWalls(CampusRoom room,string plaster,bool opened,float doorSide)
    {
        var bend=new BendExtension(room);
        bool library=room.kind=="library";
        const float gap=.45f;

        void Partition(float x0,float z0,float x1,float z1,float top,string tint,float baseHeight=.15f,float thickness=.08f)
        {
            var a=section.Local(x0,baseHeight,z0);
            var b=section.Local(x1,baseHeight,z1);
            float length=Vector3.Distance(a,b);
            if(length<.012f)return;
            var side=Vector3.Cross((b-a)/length,Vector3.up)*(.5f*thickness);
            var up=Vector3.up*(top-baseHeight);
            Quad(a-side+up,b-side+up,b+side+up,a+side+up,Ink(tint),length,thickness);
            Quad(a-side,b-side,b-side+up,a-side+up,Ink(tint)*tone[2],length,top-baseHeight);
            Quad(b+side,a+side,a+side+up,b+side+up,Ink(tint)*tone[3],length,top-baseHeight);
            Quad(a+side,a-side,a-side+up,a+side+up,Ink(tint)*tone[4],thickness,top-baseHeight);
            Quad(b-side,b+side,b+side+up,b-side+up,Ink(tint)*tone[4],thickness,top-baseHeight);
        }

        void Side(float x0,float z0,float x1,float z1)
        {
            Partition(x0,z0,x1,z1,.65f,plaster);
            Partition(x0,z0,x1,z1,.671f,"EDE2CB",.65f,.095f);
            if(room.kind=="class" && opened)
                Partition(x0,z0,x1,z1,.274f,"75866F",.202f,.097f);
        }

        float back=library || doorSide!=1?1.51f:1.50f;
        Partition(bend.Seam,bend.Far,bend.FarEdge,bend.Far,back,plaster);
        Partition(bend.Seam,bend.Near,bend.NearEdge,bend.Near,doorSide<0 && !library?.37f:.32f,plaster);

        if(!library){
            Side(bend.NearEdge,bend.Near,bend.FarEdge,bend.Far);
            return;
        }
        if(room.bend>0){
            Side(bend.NearEdge,bend.Near,bend.Edge(-gap),-gap);
            Side(bend.Edge(gap),gap,bend.FarEdge,bend.Far);
        }else{
            Side(bend.NearEdge,bend.Near,bend.FarEdge,bend.Far);
            Side(bend.Seam,-room.depth*.5f,bend.Seam,-gap);
            Side(bend.Seam,gap,bend.Seam,bend.Near);
        }
        float entryX=room.bend>0?bend.Edge(0):bend.Seam;
        Box(entryX,.173f,0,.144f,.017f,2*gap,opened?"B8A171":"A6A08E");
    }
}
