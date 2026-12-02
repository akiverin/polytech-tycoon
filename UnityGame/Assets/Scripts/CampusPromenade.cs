using UnityEngine;

internal static class CampusPromenade
{
    static readonly float[] Lamps={-18f,-10f,-3f,6f,14f};
    const string Metal="465B61",Edge="66787C",Joint="2D4349";

    internal static void BuildLamps(Transform parent,Shader shader)
    {
        var frames=new CampusPropMesh();
        var lenses=new CampusPropMesh();
        foreach(float x in Lamps){
            var spot=new Vector3(x,-.01f,-5.8f);
            frames.Place(spot,Quaternion.identity);
            lenses.Place(spot,Quaternion.identity);
            AddLamp(frames,lenses);
        }
        frames.Build(parent,"Светодиодные фонари набережной",new Material(shader),Vector3.zero);
        var led=new Material(shader);
        led.SetFloat("_CampusFacade",3);
        lenses.Build(parent,"Тёплые рассеиватели фонарей",led,Vector3.zero);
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
        lens.Box(0,2.622f,.280f,.172f,.029f,.392f,"DDD7AA");
        for(int i=0;i<4;i++)
            lens.Box(0,2.604f,.146f+i*.09f,.144f,.010f,.058f,"F5E9BA");
        lens.Box(0,2.646f,.550f,.18f,.035f,.021f,"D5D5AE");
    }
}
