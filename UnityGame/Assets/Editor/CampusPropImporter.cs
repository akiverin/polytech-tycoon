using System;
using System.IO;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(1, "glb")]
public sealed class CampusPropImporter : ScriptedImporter
{
    [Serializable] sealed class Document
    {
        public Model[] meshes;
        public BufferView[] bufferViews;
        public Accessor[] accessors;
    }
    [Serializable] sealed class Model { public Primitive[] primitives; }
    [Serializable] sealed class Primitive { public Attributes attributes; public int indices; }
    [Serializable] sealed class Attributes { public int POSITION, NORMAL, TEXCOORD_0; }
    [Serializable] sealed class BufferView { public int byteOffset, byteStride; }
    [Serializable] sealed class Accessor { public int bufferView, byteOffset, count, componentType; public string type; }

    public override void OnImportAsset(AssetImportContext context)
    {
        using var reader=new BinaryReader(File.OpenRead(context.assetPath));
        if(reader.ReadUInt32()!=0x46546C67 || reader.ReadUInt32()!=2 || reader.ReadUInt32()!=reader.BaseStream.Length)
            throw new InvalidDataException("Expected a glTF 2.0 binary asset.");
        int jsonLength=reader.ReadInt32();
        if(reader.ReadUInt32()!=0x4E4F534A)throw new InvalidDataException("Missing GLB JSON chunk.");
        var doc=JsonUtility.FromJson<Document>(Encoding.UTF8.GetString(reader.ReadBytes(jsonLength)));
        reader.ReadUInt32();
        if(reader.ReadUInt32()!=0x004E4942)throw new InvalidDataException("Missing GLB binary chunk.");
        long start=reader.BaseStream.Position;

        // The studio's palette exports each contain one flattened, indexed mesh.
        if(doc.meshes.Length!=1 || doc.meshes[0].primitives.Length!=1)
            throw new InvalidDataException("Campus props require one indexed primitive.");
        Accessor Access(int index,int componentType,string type,int stride)
        {
            var accessor=doc.accessors[index];
            var view=doc.bufferViews[accessor.bufferView];
            if(accessor.componentType!=componentType || accessor.type!=type || (view.byteStride!=0 && view.byteStride!=stride))
                throw new InvalidDataException("Unexpected campus prop vertex layout.");
            reader.BaseStream.Position=start+view.byteOffset+accessor.byteOffset;
            return accessor;
        }

        var primitive=doc.meshes[0].primitives[0];
        int count=Access(primitive.attributes.POSITION,5126,"VEC3",12).count;
        var vertices=new Vector3[count];
        for(int i=0;i<count;i++)vertices[i]=new Vector3(-reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());

        if(Access(primitive.attributes.NORMAL,5126,"VEC3",12).count!=count)
            throw new InvalidDataException("Prop normal count differs from its positions.");
        var colors=new Color32[count];
        for(int i=0;i<count;i++){
            float x=-reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
            byte shade=(byte)Mathf.RoundToInt(255*Mathf.Clamp(.84f+.13f*y-.038f*x+.025f*z,.72f,1));
            colors[i]=new Color32(shade,shade,shade,255);
        }

        if(Access(primitive.attributes.TEXCOORD_0,5126,"VEC2",8).count!=count)
            throw new InvalidDataException("Prop UV count differs from its positions.");
        var uv=new Vector2[count];
        for(int i=0;i<count;i++)uv[i]=new Vector2(reader.ReadSingle(),1-reader.ReadSingle());

        var indices=new int[Access(primitive.indices,5123,"SCALAR",2).count];
        for(int i=0;i<indices.Length;i++)indices[i]=reader.ReadUInt16();
        var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(context.assetPath),vertices=vertices,uv=uv,colors32=colors,triangles=indices};
        mesh.RecalculateBounds();
        context.AddObjectToAsset("mesh",mesh);
        context.SetMainObject(mesh);
    }
}
