using UnityEngine;

internal sealed class CampusFootpath
{
    readonly Vector3[] points;
    readonly float[] offsets;
    internal float Length=>offsets[^1];

    internal CampusFootpath(params Vector3[] waypoints)
    {
        points=waypoints;
        offsets=new float[points.Length];
        for(int i=1;i<points.Length;i++)offsets[i]=offsets[i-1]+Vector3.Distance(points[i-1],points[i]);
    }

    // Only the last few metres merge into a shared endpoint. Long road sections retain full lanes.
    internal float LaneTaper(float metres)=>Mathf.Clamp01(Mathf.Min(metres,Length-metres)/1.8f);

    internal Vector3 At(float metres,float lane=0)
    {
        metres=Mathf.Clamp(metres,0,Length);
        int start=0,end=points.Length-1;
        while(end-start>1){
            int middle=(start+end)/2;
            if(offsets[middle]<metres)start=middle;else end=middle;
        }
        float blend=Mathf.InverseLerp(offsets[start],offsets[end],metres);
        var position=Vector3.Lerp(points[start],points[end],blend);
        if(lane==0)return position;
        var normal=Normal(points[end]-points[start]);
        var before=start>0?(normal+Normal(points[start]-points[start-1]))*.5f:normal;
        var after=end<points.Length-1?(normal+Normal(points[end+1]-points[end]))*.5f:normal;
        return position+Vector3.Lerp(before,after,blend)*lane;
    }

    internal Vector3[] Between(Vector3 from,Vector3 to)
    {
        float a=Nearest(from),b=Nearest(to);
        float start=Mathf.Min(a,b),end=Mathf.Max(a,b);
        var section=new System.Collections.Generic.List<Vector3>{At(start)};
        for(int i=1;i<offsets.Length-1;i++)
            if(offsets[i]>start+.001f && offsets[i]<end-.001f)section.Add(points[i]);
        if(end-start>.001f)section.Add(At(end));
        if(a>b)section.Reverse();
        return section.ToArray();
    }

    static Vector3 Normal(Vector3 tangent)=>new Vector3(tangent.z,0,-tangent.x).normalized;

    internal float Nearest(Vector3 position)
    {
        float closest=float.PositiveInfinity,metres=0;
        for(int i=1;i<points.Length;i++){
            Vector3 step=points[i]-points[i-1];
            float t=Mathf.Clamp01(Vector3.Dot(position-points[i-1],step)/Mathf.Max(.0001f,step.sqrMagnitude));
            float distance=(position-(points[i-1]+step*t)).sqrMagnitude;
            if(distance>=closest)continue;
            closest=distance;metres=Mathf.Lerp(offsets[i-1],offsets[i],t);
        }
        return metres;
    }
}

internal static class CampusOutdoorRoutes
{
    static CampusFootpath shore,stroll;
    static readonly CampusFootpath[] venues=new CampusFootpath[5];
    internal static CampusFootpath Shore=>shore??=new CampusFootpath(CampusLakeside.Shore);
    internal static CampusFootpath Stroll=>stroll??=new CampusFootpath(CampusLakeside.CampusStroll);
    internal static CampusFootpath To(CampusVenue venue)=>venues[(int)venue]??=new CampusFootpath(venue switch{
        CampusVenue.Park=>CampusLakeside.ToPark,
        CampusVenue.Court=>CampusLakeside.ToCourt,
        CampusVenue.Fishing=>CampusLakeside.ToFishing,
        CampusVenue.Marina=>CampusLakeside.ToMarina,
        _=>CampusLakeside.ToCircuit
    });
}
