using UnityEngine;

// Floor plans are drawn in room units. Match their outlines to the two exterior footprints.
internal readonly struct CampusFloorSpace
{
    const float HingeX = -.65f, HingeZ = 5.15f;
    const float WingHalfDepth = 3.95f, HingeSlope = .1975f;
    const float LeftRun = -14f, RightRun = 14.04f;
    const float LeftWidth = 11.85f, RightWidth = 11.95f;
    const float BrickShoulder = 17.90f, BrickJoin = -4f;
    const float BrickStemHalf = 4.15f, BrickHeadHalf = 17f;
    const float BrickStemScale = 2f / BrickStemHalf;
    const float BrickHeadScale = 8.5f / (BrickHeadHalf - BrickStemHalf);
    const float BrickStemDepth = 6.71f / 14.2f, BrickHeadDepth = 4.2f / 8f;
    static readonly Vector2 LeftAxis = new(.924914f, .380177f);
    internal const float VerticalScale = .80f;

    readonly int building;
    internal readonly float Height;

    internal CampusFloorSpace(FloorPlan plan) : this(plan.building, plan.level) { }

    internal CampusFloorSpace(int building, int level)
    {
        this.building = building;
        Height = building == 1 ? CampusArchitecture.MainElevation + (level - 1) * 1.20f : .08f + (level - 1) * 1.08f;
    }

    // Keep local height for the wall cutaway shader. The stage supplies the vertical transform.
    internal Vector3 MeshPoint(Vector3 point)
    {
        if(building==2)
        {
            float x=Mathf.Abs(point.x),run=point.z-BrickJoin;
            float width=x<=BrickStemHalf?x*BrickStemScale:2+(x-BrickStemHalf)*BrickHeadScale;
            return new Vector3(HingeX+Mathf.Sign(point.x)*width,point.y,
                BrickShoulder+run*(run<0?BrickStemDepth:BrickHeadDepth));
        }
        bool left=point.x+HingeSlope*point.z<0;
        float depth=left?point.z*LeftAxis.x-point.x*LeftAxis.y:point.z;
        float along=left?point.x*LeftAxis.x+point.z*LeftAxis.y:point.x;
        float hinge=(left?HingeSlope:-HingeSlope)*depth;
        float fraction=(along-hinge)/((left?LeftRun:RightRun)-hinge);
        return new Vector3(HingeX+fraction*(left?-LeftWidth:RightWidth),point.y,
            HingeZ+depth*(2.5f/WingHalfDepth)-fraction*(left?4.65f:.8f));
    }

    internal Vector3 WorldPoint(Vector3 point)
    {
        Vector3 mapped=MeshPoint(point);
        mapped.y=Height+point.y*VerticalScale;
        return mapped;
    }

    internal Vector3 PlanPoint(Vector3 point)
    {
        float x=point.x-HingeX,y=(point.y-Height)/VerticalScale;
        if(building==2)
        {
            float width=Mathf.Abs(x),run=point.z-BrickShoulder;
            return new Vector3(Mathf.Sign(x)*(width<=2?width/BrickStemScale:BrickStemHalf+(width-2)/BrickHeadScale),
                y,BrickJoin+run/(run<0?BrickStemDepth:BrickHeadDepth));
        }
        bool left=x<0;
        float fraction=x/(left?-LeftWidth:RightWidth);
        float depth=(point.z-HingeZ+fraction*(left?4.65f:.8f))*(WingHalfDepth/2.5f);
        float hinge=(left?HingeSlope:-HingeSlope)*depth;
        float along=Mathf.LerpUnclamped(hinge,left?LeftRun:RightRun,fraction);
        return left?new Vector3(along*LeftAxis.x-depth*LeftAxis.y,y,along*LeftAxis.y+depth*LeftAxis.x):new Vector3(along,y,depth);
    }

    internal Vector3 PlanDirection(Vector3 worldPoint,Vector3 direction) => PlanPoint(worldPoint+direction)-PlanPoint(worldPoint);
}
