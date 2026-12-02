using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CampusBenches
{
    static readonly float[] OldCentres={-8,-1,8,16,-16};
    static readonly Vector3[] Seats={
        new(-8.23f,.40f,-3.21f),new(-3.06f,.40f,-7.74f),new(8.17f,.40f,-2.16f),
        new(18.35f,.40f,-1.47f),new(-13.1f,.40f,-6.61f),
        new(20.20f,.40f,22.72f),new(20.85f,.40f,26.34f)
    };
    static readonly float[] Yaw={174,177,174,181,11,270,300};
    internal static int Count=>Seats.Length;
    internal static Vector3 Seat(int i)=>Seats[i];
    static Quaternion Turn(int i)=>Quaternion.Euler(0,Yaw[i],0);

    internal static bool IsPlantClear(Vector3 point,float margin)
    {
        for(int i=0;i<Seats.Length;i++){
            Vector3 local=Quaternion.Inverse(Turn(i))*(point-Seats[i]);
            if(Mathf.Abs(local.x)<1.17f+margin && Mathf.Abs(local.z)<.62f+margin)return false;
        }
        return true;
    }
    internal static Vector3 Facing(int i)=>Turn(i)*Vector3.forward;

    internal static int[] RemoveBakedSeats(int surface,Vector3[] vertices,int[] triangles)
    {
        if(surface!=7 && surface!=9)return triangles;
        var oldSeat=Array.ConvertAll(vertices,p=>
            p.y>.019f && p.y<.927f && Mathf.Abs(p.z+5.8f)<.344f ?
            Array.FindIndex(OldCentres,x=>Mathf.Abs(p.x-x)<.895f) : -1);
        var result=new List<int>(triangles.Length);
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            if(oldSeat[a]>=0 && oldSeat[a]==oldSeat[b] && oldSeat[b]==oldSeat[c])continue;
            result.Add(a);result.Add(b);result.Add(c);
        }
        return result.ToArray();
    }

    internal static void Build(Transform parent,Shader shader)
    {
        var ink=new Material(shader);
        for(int i=0;i<Count;i++){
            var bench=new CampusPropMesh();
            bench.Box(0,-.055f,.06f,2.18f,.214f,1.05f,"A39579");
            bench.Box(0,.061f,.063f,2.15f,.031f,1.025f,"D4C1A1");
            for(int paver=-1;paver<=1;paver++)
                bench.Box(paver*.69f,.079f,.482f,.657f,.006f,.096f,"BBAB8A");
            Append(bench,0,.066f,0);
            var position=Seat(i);
            position.y=0;
            var installed=bench.Build(parent,"Скамейка с реечным сиденьем",ink,position);
            installed.localRotation=Turn(i);
        }
    }

    internal static void Append(CampusPropMesh mesh,float x,float y,float z)
    {
        const string frame="40535B",edge="65737A",wood="C89869",woodDark="A87554",woodLight="E0AC75";
        foreach(float side in new[]{-.69f,.69f}){
            float leg=x+side;
            mesh.Box(leg,y+.022f,z,.13f,.043f,.60f,"323F48");
            mesh.Box(leg,y+.178f,z+.22f,.093f,.32f,.107f,frame);
            mesh.Box(leg,y+.30f,z-.235f,.093f,.58f,.096f,frame);
            mesh.Box(leg,y+.36f,z,.108f,.15f,.54f,frame);
            mesh.Box(leg,y+.628f,z+.014f,.10f,.053f,.455f,edge);
            mesh.Box(leg,y+.523f,z+.207f,.071f,.19f,.077f,frame);
            mesh.Box(leg,y+.666f,z-.232f,.072f,.32f,.077f,frame);
            mesh.Box(leg,y+.675f,z+.208f,.028f,.018f,.06f,"84928D");
        }
        for(int i=0;i<5;i++){
            float slat=z-.204f+i*.097f;
            mesh.Box(x,y+.446f,slat,1.71f,.083f,.09f,i%2==0?wood:woodDark);
            mesh.Box(x+.18f*(i%3-1),y+.49f,slat+.019f,.88f,.008f,.016f,woodLight);
        }
        for(int i=0;i<3;i++){
            float backY=y+.579f+i*.094f,backZ=z-.193f-.028f*i;
            mesh.Box(x,backY,backZ,1.73f,.079f,.083f,i==1?woodDark:wood);
            mesh.Box(x,backY+.041f,backZ-.011f,1.57f,.008f,.033f,woodLight);
            foreach(float side in new[]{-.69f,.69f})
                mesh.Box(x+side,backY,backZ+.044f,.026f,.027f,.008f,edge);
        }
    }
}
