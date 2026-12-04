using UnityEngine;

internal static class CampusPassage
{
    internal const float CenterX = -.65f;
    const float Length = 4.20f;
    const float HalfWidth = 1.02f;

    internal static void Build(Transform parent,Shader shader)
    {
        var link=new GameObject("Переход между корпусами · 3 этаж").transform;
        link.SetParent(parent,false);
        // Keep both ends embedded in their respective third-floor landings.
        // Shear the section so the slopes do not reduce the horizontal span.
        link.localPosition=new Vector3(CenterX,2.4f+CampusArchitecture.MainElevation,7.11f);
        var slope=Matrix4x4.identity;
        slope.m12=-(.16f+CampusArchitecture.MainElevation)/Length;

        var frame=new CampusPropMesh();
        var glass=new CampusPropMesh();
        frame.Place(slope);
        glass.Place(slope);
        const string metal="3A524D", trim="A09678", roof="A69173";
        frame.Box(0,-.116f,Length*.5f,2.11f,.232f,Length,trim);
        frame.Box(0,-.24f,Length*.5f,1.81f,.088f,Length,"695C4E");
        frame.Box(0,1.08f,Length*.5f,2.19f,.14f,Length,roof);

        void Panels(float position,int count)
        {
            float bay=Length/count;
            frame.Box(position,.14f,Length*.5f,.13f,.24f,Length,metal);
            frame.Box(position,.99f,Length*.5f,.13f,.10f,Length,metal);
            for(int i=0;i<count;i++){
                float center=(i+.5f)*bay;
                glass.Box(position,.605f,center,.055f,.672f,bay-.044f,i%2==0?"729691":"668D8A");
                glass.Box(position,.408f,center,.061f,.172f,bay-.056f,"466C66");
                glass.Box(position,.792f,center-.093f,.063f,.095f,bay*.62f,"9AB2A2");
                glass.Box(position,.895f,center+.07f,.066f,.033f,bay*.39f,"ADC0A8");
            }
            for(int i=0;i<=count;i++)
                frame.Box(position,.605f,i*bay,.102f,.76f,.054f,metal);
        }

        const int bays=6;
        Panels(-HalfWidth,bays);
        Panels(HalfWidth,bays);
        for(int i=0;i<bays;i++){
            float z=(i+.52f)*Length/bays;
            frame.Box(0,1.153f,z,2.10f,.006f,.029f,"8D7D65");
            frame.Box(i%2==0?-.44f:.36f,1.154f,z+.22f,.13f,.007f,.085f,"B09A7A");
        }
        var opaque=new Material(shader);
        opaque.SetFloat("_CampusShell",3);
        frame.Build(link,"Настил, кровля и переплёты",opaque,Vector3.zero);
        var glazing=new Material(shader);
        glazing.SetFloat("_CampusFacade",2);
        glazing.SetFloat("_CampusShell",3);
        glass.Build(link,"Остекление перехода",glazing,Vector3.zero);
    }
}
