using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

public static class CampusGround
{
    static Material Surface(Shader shader,Texture texture,bool transparent)
    {
        var m=new Material(shader);
        if(texture!=null){m.mainTexture=texture;if(texture.height==284)m.SetFloat("_CampusFacade",1);}
        if(transparent){
            m.SetInt("_Src",(int)BlendMode.SrcAlpha);m.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_Write",0);m.renderQueue=2990;
        }
        return m;
    }
    static void AddMesh(Transform parent,string title,Mesh mesh, Material material)
    {
        var o=new GameObject(title);o.transform.SetParent(parent,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    public static void Build(Transform parent)
    {
        var shader=Resources.Load<Shader>("Shaders/CampusSurface");
        var pond=Resources.Load<Shader>("Shaders/CampusPond");
        Shader.SetGlobalTexture("_CampusWindowCircuits",Resources.Load<Texture2D>("CampusModel/window-circuits"));
        var data=Resources.Load<TextAsset>("CampusModel/grounds");
        using var source=new MemoryStream(data.bytes);
        using var unpack=new GZipStream(source,CompressionMode.Decompress);
        using var raw=new MemoryStream();unpack.CopyTo(raw);raw.Position=0;
        using var reader=new BinaryReader(raw);
        int count=reader.ReadInt32();
        for(int layer=0;layer<count;layer++){
            int tex=reader.ReadInt32();bool clear=reader.ReadInt32()!=0;
            int vertices=reader.ReadInt32(),indices=reader.ReadInt32();
            var pos=new Vector3[vertices];var uv=new Vector2[vertices];var colors=new Color32[vertices];
            for(int i=0;i<vertices;i++){
                pos[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                colors[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            }
            var triangles=new int[indices];for(int i=0;i<indices;i++) triangles[i]=reader.ReadInt32();
            triangles=CampusRoofs.RemoveExportedUnits(tex,pos,triangles);
            CampusArchitecture.RaiseMainBuilding(tex,pos);
            var m=new Mesh{name="Кампус "+layer,indexFormat=vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            triangles=CampusTravelArt.RemoveBakedCycles(tex,pos,colors,triangles);
            triangles=CampusLakeside.RemoveBakedPaths(tex,pos,triangles);
            triangles=CampusPondScenery.RemoveExportedProps(tex,pos,triangles);
            m.vertices=pos;m.uv=uv;m.colors32=colors;m.triangles=CampusBenches.RemoveBakedSeats(tex,pos,triangles);m.UploadMeshData(true);
            var ink=Surface(tex is 12 or 16?pond:shader,tex>=0?Resources.Load<Texture2D>("CampusModel/surface"+tex):null,clear);
            if(tex is >=0 and <=5 or 10 or 15)ink.SetFloat("_CampusShell",1);
            else if(tex==7)ink.SetFloat("_CampusShell",5);
            if(tex==10)ink.SetFloat("_CampusFacade",2);
            if(tex is 0 or 1 or 3 or 4)ink.SetFloat("_CampusCircuitTile",tex<2?tex:tex-1);
            AddMesh(parent,m.name,m,ink);
        }
        CampusArchitecture.Build(parent,shader);
        CampusPassage.Build(parent,shader);
        CampusLakeside.Build(parent,shader);
        AddPark(parent,shader);
        CampusBenches.Build(parent,shader);
        CampusPromenade.BuildLamps(parent,shader);
        CampusWayfinding.Build(parent,shader);
    }
    [System.Serializable] class Plant {public float x,y,h;public int k;public bool flip;}
    [System.Serializable] class Grove {public Plant[] plants;}
    static void AddPark(Transform parent,Shader surface)
    {
        var plants=JsonUtility.FromJson<Grove>(Resources.Load<TextAsset>("CampusModel/grove").text).plants;
        var canopy=Resources.Load<Shader>("Shaders/Canopy");
        var shadows=new List<Vector3>();var shadowColors=new List<Color32>();var shadowIndices=new List<int>();
        for(int kind=0;kind<11;kind++){
            var texture=Resources.Load<Texture2D>("CampusArt/"+(kind<8?"tree-"+kind:"shrub-"+(kind-8)));
            if(!texture)continue;
            var anchors=new List<Vector3>();var offsets=new List<Vector2>();var uvs=new List<Vector2>();var colors=new List<Color32>();var tris=new List<int>();
            foreach(var p in plants){
                if(p.k!=kind || !CampusProjects.KeepTree(p.x,p.y,p.k))continue;
                float floor=p.y< -42?-.40f:-.075f;
                var foot=CampusFence.PlantFoot(p.x,floor,p.y,kind>=8);
                if(!CampusLakeside.IsVegetationClear(foot,kind>=8?.27f:.39f))continue;
                float w=p.h*texture.width/texture.height;
                if(!CampusBenches.IsPlantClear(foot,w*.5f+.14f))continue;
                int first=anchors.Count;
                byte tone=(byte)(242+Mathf.Abs(p.x*3.1f+p.y)%14);
                for(int i=0;i<4;i++){bool right=(i&1)!=0,top=i>=2;
                    anchors.Add(foot);offsets.Add(new Vector2((right?.5f:-.5f)*w,top?p.h:0));
                    uvs.Add(new Vector2(right!=p.flip?1:0,top?1:0));colors.Add(new Color32(tone,tone,tone,255));
                }
                Quad(tris,first);
                // Pool the near-black contact shadows in one transparent ground mesh.
                int center=shadows.Count;var start=foot+new Vector3(w*.11f,.066f,p.h*.07f);
                shadows.Add(start);shadowColors.Add(new Color32(68,65,41,95));
                for(int j=0;j<=10;j++){
                    float a=j*Mathf.PI/5;shadows.Add(start+new Vector3(Mathf.Cos(a)*w*.36f,0,Mathf.Sin(a)*p.h*.16f));shadowColors.Add(new Color32(84,77,47,24));
                    if(j>0){shadowIndices.Add(center);shadowIndices.Add(center+j);shadowIndices.Add(center+j+1);}
                }
            }
            var mesh=new Mesh{name="Кроны "+kind};mesh.SetVertices(anchors);mesh.SetUVs(0,uvs);mesh.SetUVs(1,offsets);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(280,24,280));
            AddMesh(parent,mesh.name,mesh,new Material(canopy){mainTexture=texture});
        }
        var shade=new Mesh{name="Тени парка"};shade.SetVertices(shadows);shade.SetColors(shadowColors);shade.SetTriangles(shadowIndices,0);
        AddMesh(parent,shade.name,shade,Surface(surface,null,true));
    }
    static void Quad(List<int> t,int i){t.Add(i);t.Add(i+2);t.Add(i+1);t.Add(i+1);t.Add(i+2);t.Add(i+3);}
}
