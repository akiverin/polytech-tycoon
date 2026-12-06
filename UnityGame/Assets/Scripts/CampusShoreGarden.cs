using System.Collections.Generic;
using UnityEngine;

// A single point-filtered sheet supplies the campus flowerbeds, waterside rushes and mallards.
internal sealed class CampusShoreGarden
{
    const int Cells=8;
    static readonly float[] OldPlanters={-10.2f,-4.8f,7f,12.4f};
    static readonly Vector3[] Beds=BuildBeds();

    static Vector3[] BuildBeds()
    {
        var beds=new List<Vector3>();
        var road=new CampusFootpath(CampusSite.WaterfrontDrive);
        foreach(float x in new[]{-10.2f,-6.48f,7f,12.16f}){
            float along=road.Nearest(CampusSite.Point(x,-3.1f));
            var center=road.At(along);
            var inland=Vector3.Cross(road.At(along+.30f)-road.At(along-.30f),Vector3.up).normalized;
            foreach(float setback in new[]{3.22f,3.75f,4.0f}){
                Vector3 bed=center+inland*setback;
                bed.y=CampusBenches.Lawn;
                if(!CampusSite.FurnitureClear(bed,Quaternion.identity,.92f,.45f))continue;
                beds.Add(bed);
                break;
            }
        }
        return beds.ToArray();
    }

    internal static bool IsPlantClear(Vector3 point,float margin)
    {
        foreach(var bed in Beds)
            if(Mathf.Abs(point.x-bed.x)<.91f+margin && Mathf.Abs(point.z-bed.z)<.43f+margin)return false;
        return true;
    }
    readonly List<Vector3> anchors=new();
    readonly List<Vector2> uv=new(),offsets=new();
    readonly List<Color32> colors=new();
    readonly List<int> triangles=new();

    internal static bool WasPlanter(Vector3 p,int surface)
    {
        if(Mathf.Abs(p.z+3.8f)>.40f)return false;
        if(surface==7 && (p.y<.234f || p.y>.656f))return false;
        if(surface==9 && (p.y<-.001f || p.y>.301f))return false;
        foreach(float x in OldPlanters)if(Mathf.Abs(x-p.x)<.88f)return true;
        return false;
    }

    internal void Sprite(int cell,Vector3 position,float size,bool flip=false)
    {
        int first=anchors.Count;
        for(int i=0;i<4;i++){
            bool right=(i&1)!=0,top=i>1;
            anchors.Add(position);
            offsets.Add(new Vector2((right?.5f:-.5f)*size,top?size:0));
            uv.Add(new Vector2((cell+(right!=flip?1:0))/(float)Cells,top?1:0));
            colors.Add(new Color32(255,255,255,255));
        }
        triangles.Add(first);triangles.Add(first+2);triangles.Add(first+1);
        triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first+3);
    }

    internal void Install(Transform parent)
    {
        var mesh=new Mesh{name="Цветы, камыши и утки"};
        mesh.SetVertices(anchors);mesh.SetUVs(0,uv);mesh.SetUVs(1,offsets);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
        // Vertex positions are the roots. The canopy shader unfolds their painted silhouettes.
        var bounds=mesh.bounds;bounds.Expand(2.4f);mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        var obj=new GameObject(mesh.name){layer=8};
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Shaders/Canopy")){
            mainTexture=Resources.Load<Texture2D>("CampusArt/waterside-botany")
        };
    }

    internal void Planters(CampusPropMesh pottery)
    {
        for(int i=0;i<Beds.Length;i++){
            Vector3 foot=Beds[i];
            pottery.Place(foot,Quaternion.identity);
            Vessel(pottery,i%2==0);
            for(int j=0;j<5;j++){
                float x=(j-2)*.325f,z=j%2==0?.114f:-.142f;
                float size=(j%2==0?.66f:.48f)+.048f*((i*3+j*2)%4);
                Sprite((i+(j%2==0?0:1))%4,foot+new Vector3(x,.445f,z),size,(i+j)%3==0);
            }
        }
        pottery.Place(Vector3.zero,Quaternion.identity);
    }

    static Vector3[] Lip(float x,float z,float y)
    {
        const float cut=.14f;
        return new[]{new Vector3(-x+cut,y,-z),new Vector3(x-cut,y,-z),new Vector3(x,y,-z+cut),
            new Vector3(x,y,z-cut),new Vector3(x-cut,y,z),new Vector3(-x+cut,y,z),
            new Vector3(-x,y,z-cut),new Vector3(-x,y,-z+cut)};
    }

    static void Vessel(CampusPropMesh pot,bool terra)
    {
        var heel=Lip(.70f,.277f,.01f);var lower=Lip(.71f,.283f,.10f);
        var belly=Lip(.845f,.367f,.40f);var rim=Lip(.872f,.395f,.482f);var soil=Lip(.759f,.282f,.449f);
        for(int k=0;k<8;k++){
            int next=(k+1)%8;
            float face=k is 4 or 5 or 6?.84f:k is 1 or 2?.93f:1;
            void Strip(Vector3[] from,Vector3[] to,Color c)=>pot.Face(c*face,from[k],from[next],to[next],to[k]);
            Strip(heel,lower,new Color32(94,79,75,255));
            Strip(lower,belly,terra?new Color32(166,101,73,255):new Color32(76,108,103,255));
            Strip(belly,rim,terra?new Color32(189,126,88,255):new Color32(109,138,122,255));
            Strip(rim,soil,terra?new Color32(224,167,119,255):new Color32(166,183,148,255));
        }
        pot.Face(new Color32(100,82,62,255),soil);
        for(int i=0;i<13;i++){
            float x=((i*19)%31-15)*.044f,z=((i*7)%13-6)*.036f;
            pot.Box(x,.451f,z,.038f+(i%3)*.016f,.007f,.028f,i%3==0?"B3976F":"77634E");
        }
        // An inset band of glazed tiles follows both long faces of the taper.
        foreach(int side in new[]{-1,1}){
            for(int tile=-2;tile<=2;tile++){
                float x=tile*.256f;
                pot.Face(terra?new Color32(196,133,91,255):new Color32(110,145,128,255),
                    new Vector3(x-.113f,.233f,side*.322f),new Vector3(x+.113f,.233f,side*.322f),
                    new Vector3(x+.113f,.338f,side*.353f),new Vector3(x-.113f,.338f,side*.353f));
                pot.Face(new Color32(228,186,131,255),new Vector3(x-.039f,.281f,side*.339f),
                    new Vector3(x,.313f,side*.348f),new Vector3(x+.039f,.281f,side*.339f),new Vector3(x,.25f,side*.33f));
            }
        }
    }
}
