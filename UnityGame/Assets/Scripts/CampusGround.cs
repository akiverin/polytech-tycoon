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
        if(texture!=null)m.mainTexture=texture;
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
        Shader.SetGlobalFloat("_CampusModelEast",CampusSite.ModelEast);
        Shader.SetGlobalFloat("_CampusModelScale",CampusSite.ModelScale);
        ReadLayers(parent,shader,pond,"grounds");
        var campus=new GameObject("Кампус по фотографиям").transform;
        campus.SetParent(parent,false);campus.localPosition=CampusSite.ModelOffset;
        ReadLayers(campus,shader,pond,"campus-photo");
        CampusLakeside.Build(parent,shader);
        AddPark(parent,shader);
        CampusSite.Build(parent,shader);
        CampusBenches.Build(parent,shader);
        CampusPromenade.BuildLamps(parent,shader);
        CampusWayfinding.Build(parent,shader);
    }

    static void ReadLayers(Transform parent,Shader shader,Shader pond,string resource)
    {
        bool building=resource=="campus-photo";
        var data=Resources.Load<TextAsset>("CampusModel/"+resource);
        using var source=new MemoryStream(data.bytes);
        using var unpack=new GZipStream(source,CompressionMode.Decompress);
        // Layers are consumed in order. Keep only a window of decompressed bytes beside the current mesh.
        using var buffered=new BufferedStream(unpack,32*1024);
        using var reader=new BinaryReader(buffered);
        int count=reader.ReadInt32();
        for(int layer=0;layer<count;layer++){
            int tex=reader.ReadInt32();bool clear=reader.ReadInt32()!=0;
            int vertices=reader.ReadInt32(),indices=reader.ReadInt32();
            var relief=building && tex==-1 ? CampusPhotoArchitecture.EntranceTrim() : null;
            var pos=new Vector3[vertices+(relief?.VertexCount??0)];
            var uv=relief==null?new Vector2[vertices]:null;
            var colors=new Color32[pos.Length];
            for(int i=0;i<vertices;i++){
                pos[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var coord=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                if(uv!=null)uv[i]=coord;
                colors[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            }
            var triangles=new int[indices+(relief?.IndexCount??0)];
            for(int i=0;i<indices;i++)triangles[i]=reader.ReadInt32();
            if(relief!=null){
                CampusPhotoArchitecture.FoldCoping(pos,colors,vertices);
                relief.AppendTo(pos,colors,triangles,vertices,indices);
            }
            if(building && tex==-2)AssignGlassCircuits(pos,triangles,colors);
            var m=new Mesh{name="Кампус "+layer,indexFormat=pos.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            m.vertices=pos;
            if(uv!=null)m.uv=uv;
            m.colors32=colors;
            if(!building){
                triangles=CampusLakeside.RemoveBakedPaths(tex,pos,triangles);
                triangles=CampusPondScenery.RemoveExportedProps(tex,pos,triangles);
                triangles=CampusBenches.RemoveBakedSeats(tex,pos,triangles);
            }
            m.triangles=triangles;
            m.UploadMeshData(true);
            string texture=(building?"photo-":"surface")+tex;
            var ink=Surface(!building && tex is 12 or 16?pond:shader,tex>=0?Resources.Load<Texture2D>("CampusModel/"+texture):null,clear);
            if(!building && tex==11)CampusGroundPaths.Apply(ink);
            if(building){
                ink.SetFloat("_CampusStorey",3.6f);
                if(relief!=null){
                    ink.SetFloat("_CampusPhotoMetal",1f);
                    ink.SetTexture(CampusPropMesh.PrintProperty,CampusPropMesh.SurfacePrint);
                }
                if(tex>=20 && tex<=24){
                    ink.SetFloat("_CampusFacade",1);
                    ink.SetFloat("_CampusCircuitTile",tex<22?tex-20:tex-21);
                }
                if(tex==10)ink.SetFloat("_CampusFacade",2);
                if(tex==-2)ink.SetFloat("_CampusFacade",5);
                if(tex==32 || tex==35)ink.SetFloat("_CampusRoofSign",1);
            }
            AddMesh(parent,building?"Фасады и кровля "+tex:m.name,m,ink);
        }
    }
    // In the photo mesh each glass face is an indexed quad. Assign its room at the centre so
    // both triangles, including panes straddling a room boundary, use a single light switch.
    static void AssignGlassCircuits(Vector3[] vertices,int[] triangles,Color32[] colours)
    {
        for(int i=0;i<triangles.Length;i+=6){
            var bounds=new Bounds(vertices[triangles[i]],Vector3.zero);
            for(int j=1;j<6;j++)bounds.Encapsulate(vertices[triangles[i+j]]);
            byte circuit=PhotoRoomCircuit(bounds.center);
            for(int j=0;j<6;j++)colours[triangles[i+j]].a=circuit;
        }
    }

    internal static byte PhotoRoomCircuit(Vector3 local)
    {
        if(local.z<10)return 255; // Vestibule doors, side glazing and transoms.
        if(local.z<22.5f && local.y>7 && local.y<10.5f)return 217; // Enclosed bridge.
        int col=Mathf.FloorToInt((local.x+30)/5.1f);
        int row=Mathf.FloorToInt((local.z+.25f)/5.1f);
        int floor=Mathf.FloorToInt(local.y/3.6f);
        uint key=unchecked((uint)(col*73856093 ^ row*19349663 ^ floor*83492791));
        key=(key^(key>>16))*0x7feb352du;
        return (byte)(1+((key^(key>>15))%249));
    }

    [System.Serializable] class Plant {public float x,y,h;public int k;public bool flip;}
    [System.Serializable] class Grove {public Plant[] plants;}
    static void AddPark(Transform parent,Shader surface)
    {
        var plants=new List<Plant>(JsonUtility.FromJson<Grove>(Resources.Load<TextAsset>("CampusModel/grove").text).plants);
        foreach(var p in CampusSite.Woodland())
            plants.Add(new Plant{x=p.x,y=p.z,h=p.height,k=p.kind,flip=p.flip});
        var canopy=Resources.Load<Shader>("Shaders/Canopy");
        var shadows=new List<Vector3>();var shadowColors=new List<Color32>();var shadowIndices=new List<int>();
        for(int kind=0;kind<11;kind++){
            var texture=Resources.Load<Texture2D>("CampusArt/"+(kind<8?"tree-"+kind:"shrub-"+(kind-8)));
            if(!texture)continue;
            var anchors=new List<Vector3>();var offsets=new List<Vector2>();var uvs=new List<Vector2>();var colors=new List<Color32>();var tris=new List<int>();
            foreach(var p in plants){
                if(p.k!=kind || !CampusProjects.KeepTree(p.x,p.y,p.k) || !CampusSite.KeepTree(p.x,p.y))continue;
                float floor=p.y< -42?-.40f:-.075f;
                var foot=CampusFence.PlantFoot(p.x,floor,p.y,kind>=8);
                if(!CampusLakeside.IsVegetationClear(foot,kind>=8?.27f:.39f))continue;
                float w=p.h*texture.width/texture.height;
                if(!CampusBenches.IsPlantClear(foot,w*.5f+.14f) || !CampusShoreGarden.IsPlantClear(foot,.65f))continue;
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
