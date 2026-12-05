using UnityEngine;

internal static class CampusSelectedModels
{
    const string Folder="CampusProps/";
    static Material outdoorInk;
    internal static Texture2D Palette=>Resources.Load<Texture2D>(Folder+"polytech-palette");
    internal static Mesh Model(string name)=>Resources.Load<Mesh>(Folder+name);

    static Material OutdoorInk
    {
        get{
            if(!outdoorInk)outdoorInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface")){mainTexture=Palette};
            return outdoorInk;
        }
    }

    internal static void Place(Transform parent,string model,string label,
        Vector3 position,float yaw,Vector3 scale)
    {
        var item=new GameObject(label){layer=8};
        var placed=item.transform;
        placed.SetParent(parent,false);
        placed.localPosition=position;
        placed.localRotation=Quaternion.Euler(0,yaw,0);
        placed.localScale=scale;
        item.AddComponent<MeshFilter>().sharedMesh=Model(model);
        item.AddComponent<MeshRenderer>().sharedMaterial=OutdoorInk;
    }
}
