using UnityEngine;

internal static class CampusPromenade
{
    const string Metal="465B61",Edge="66787C",Joint="2D4349";
    static readonly Vector3 LensCenter=new(0,2.604f,.28f);
    static readonly Color32 Warm=new(255,215,154,225);
    static readonly Vector3[] ShorePosts={
        new(-10f,CampusSite.LawnY,-6.85f),new(-3f,CampusSite.LawnY,-6.92f),
        new(6f,CampusSite.LawnY,-6.37f),new(14f,CampusSite.LawnY,-6.10f)
    };

    internal static void BuildLamps(Transform parent,Shader shader)
    {
        var frames=new CampusPropMesh();
        var lenses=new CampusPropMesh(CampusFinish.Plain);
        var light=new CampusRoadLightMesh();
        const float roadsideZ=-13.5f;
        var roadside=new Vector3(CampusStreet.SidewalkEdgeX(roadsideZ)+.42f,CampusSite.LawnY,roadsideZ);
        var roadAxis=new Vector3(CampusTraffic.Slope,0,1).normalized;
        var sidewalk=CampusTraffic.Road(0,(CampusStreet.SidewalkInner+CampusStreet.SidewalkOuter)*.5f,CampusStreet.SidewalkY);
        var roadsideTarget=sidewalk+roadAxis*Vector3.Dot(roadside-sidewalk,roadAxis);
        PlaceLamp(frames,lenses,light,roadside,roadsideTarget,roadAxis);

        var shore=CampusOutdoorRoutes.Shore;
        foreach(var spot in ShorePosts){
            float distance=shore.Nearest(spot);
            Vector3 tangent=(shore.At(distance+.4f)-shore.At(distance-.4f)).normalized;
            PlaceLamp(frames,lenses,light,spot,shore.At(distance),tangent);
        }
        frames.Build(parent,"Светодиодные фонари набережной",new Material(shader),Vector3.zero);
        var led=new Material(shader);
        led.SetFloat("_CampusFacade",3);
        lenses.Build(parent,"Тёплые рассеиватели фонарей",led,Vector3.zero);
        light.Build(parent,"Освещение тротуара и набережной");
    }

    static void PlaceLamp(CampusPropMesh frames,CampusPropMesh lenses,CampusRoadLightMesh light,
        Vector3 spot,Vector3 target,Vector3 tangent)
    {
        var towardsPath=target-spot;
        towardsPath.y=0;
        var rotation=Quaternion.LookRotation(towardsPath);
        frames.Place(spot,rotation);
        lenses.Place(spot,rotation);
        AddLamp(frames,lenses);

        var emitter=spot+rotation*LensCenter;
        var landing=target+Vector3.up*.012f;
        var across=Vector3.Cross(Vector3.up,tangent).normalized;
        light.PathPool(landing,across*1.22f,tangent*2.15f,Warm);
        light.Haze(emitter,landing,tangent,.11f,1.38f,Warm);
        light.Haze(emitter,landing,across,.09f,.95f,Warm);
    }

    static void AddLamp(CampusPropMesh pole,CampusPropMesh lens)
    {
        pole.Box(0,.024f,0,.36f,.076f,.36f,"6C7268");
        pole.Box(0,.105f,0,.195f,.096f,.218f,Joint);
        pole.Box(0,1.207f,0,.103f,2.24f,.122f,Metal);
        pole.Box(.036f,1.29f,-.006f,.034f,2.02f,.106f,Edge);
        pole.Box(0,.49f,-.064f,.067f,.238f,.017f,Joint);
        pole.Box(0,.577f,-.075f,.031f,.019f,.006f,"74837D");

        ColorUtility.TryParseHtmlString("#"+Metal,out Color steel);
        ColorUtility.TryParseHtmlString("#"+Edge,out Color cap);
        Vector3 bottom=new(0,2.29f,0),top=new(0,2.69f,.245f);
        var across=Vector3.right*.052f;
        var pitch=new Vector3(0,-.048f,.029f);
        pole.Face(steel,bottom-across-pitch,top-across-pitch,top-across+pitch,bottom-across+pitch);
        pole.Face(cap,bottom+across-pitch,top+across-pitch,top+across+pitch,bottom+across+pitch);
        pole.Face(cap,bottom-across-pitch,top-across-pitch,top+across-pitch,bottom+across-pitch);
        pole.Face(steel,bottom-across+pitch,top-across+pitch,top+across+pitch,bottom+across+pitch);
        pole.Box(0,2.71f,.268f,.263f,.116f,.559f,Joint);
        pole.Box(0,2.775f,.256f,.203f,.039f,.499f,Edge);
        pole.Box(0,2.638f,.278f,.218f,.055f,.468f,Metal);
        lens.Box(LensCenter.x,LensCenter.y+.018f,LensCenter.z,.172f,.029f,.392f,"DDD7AA");
        for(int i=0;i<4;i++)
            lens.Box(LensCenter.x,LensCenter.y,LensCenter.z+(i-1.5f)*.09f,.144f,.010f,.058f,"F5E9BA");
        lens.Box(0,2.646f,.550f,.18f,.035f,.021f,"D5D5AE");
    }
}
