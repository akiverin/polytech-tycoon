using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CampusBenches
{
    static readonly float[] OldCentres={-8,-1,8,16,-16};
    // The exported lawn is at -0.14. Both steel skids bear directly on that surface.
    internal const float Lawn=-.14f;
    const float BinOffset=1.27f;
    readonly struct Bay
    {
        internal readonly Vector3 position;
        internal readonly Quaternion rotation;
        internal Bay(Vector3 point,Vector3 facing)
        {
            position=new Vector3(point.x,Lawn,point.z);
            rotation=Quaternion.LookRotation(facing,Vector3.up);
        }

        internal bool Fits => CampusSite.FurnitureClear(position,rotation,.92f,.40f) &&
            CampusSite.FurnitureClear(position+rotation*new Vector3(BinOffset,0,-.05f),rotation,.23f,.23f);
    }

    static readonly Bay[] Bays=BuildBays();

    static Bay[] BuildBays()
    {
        var bays=new List<Bay>();
        Add(CampusSite.WaterfrontDrive,-19.7f,-3.6f,-1,3.55f);
        Add(CampusSite.WaterfrontDrive,-.9f,-3.6f,-1,3.55f);
        Add(CampusSite.WaterfrontDrive,18.7f,-2.8f,-1,3.55f);
        Add(CampusSite.WaterfrontDrive,43.3f,-1.2f,-1,3.55f);
        Add(CampusSite.ParkingEntry,-21.5f,-2.7f,-1,3.60f);
        Add(CampusSite.ParkingEntry,-15.7f,5.1f,1,3.60f);
        Add(CampusSite.ForecourtDrive,10.1f+CampusSite.ModelEast,11.4f,1,3.65f);
        Add(CampusSite.OuterDrive,34.8f+CampusSite.ModelEast,17.1f,1,3.65f);
        return bays.ToArray();

        void Add(Vector3[] path,float x,float z,float side,float setback)
        {
            var sample=new Vector3(x,CampusLakeside.SurfaceY,z);
            var road=new CampusFootpath(path);
            float station=road.Nearest(sample);
            foreach(float shift in new[]{0f,1.9f,-1.9f,3.8f,-3.8f}){
                float at=station+shift;
                var point=road.At(at);
                var normal=Vector3.Cross(Vector3.up,road.At(at+.25f)-road.At(at-.25f)).normalized;
                if(normal.sqrMagnitude<.0001f)continue;
                foreach(float bank in new[]{side,-side}){
                    var facing=normal*bank;
                    var bay=new Bay(point-facing*setback,facing);
                    if(!bay.Fits)continue;
                    if(bays.Exists(other=>CampusSite.GroundDistanceSquared(other.position,bay.position)<7.8f))continue;
                    bays.Add(bay);
                    return;
                }
            }
        }
    }

    internal static int Count=>Bays.Length;
    internal static Vector3 Seat(int i)=>Bays[i].position+Vector3.up*.49f;
    internal static Vector3 Facing(int i)=>Bays[i].rotation*Vector3.forward;

    internal static bool IsPlantClear(Vector3 point,float margin)
    {
        var fishing=point-CampusRecreation.FishingShelter;
        if(Mathf.Abs(fishing.x)<1.70f+margin && Mathf.Abs(fishing.z)<.77f+margin)return false;
        Vector3 park=point-CampusProjects.Park;
        if(Mathf.Abs(park.x)<1.72f+margin && Mathf.Abs(park.z)<1.66f+margin)return false;
        if(Mathf.Abs(Mathf.Abs(park.x)-4.64f)<.60f+margin && Mathf.Abs(park.z)<1.61f+margin)return false;
        foreach(var bay in Bays){
            Vector3 p=Quaternion.Inverse(bay.rotation)*(point-bay.position);
            if(p.x> -1.02f-margin && p.x<BinOffset+.29f+margin && Mathf.Abs(p.z)<.55f+margin)return false;
        }
        return true;
    }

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
        var furniture=new CampusPropMesh();
        foreach(var bay in Bays){
            furniture.Place(bay.position,bay.rotation);
            Append(furniture,0,0,0);
        }
        var installed=furniture.Build(parent,"Скамейки и урны на набережной и в парке",new Material(shader),Vector3.zero);
        installed.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
    }

    internal static void LitterBin(CampusPropMesh mesh,float x,float y,float z)
    {
        // Recessed mouth and an overhanging rain hood read at the isometric game scale.
        mesh.Box(x,y+.051f,z,.286f,.099f,.284f,"36474A");
        mesh.Box(x,y+.314f,z,.35f,.444f,.33f,"3E5556");
        for(int i=-1;i<=1;i++){
            mesh.Box(x+i*.102f,y+.318f,z+.170f,.080f,.38f,.019f,i==0?"B98156":"C59161",finish:CampusFinish.Timber);
            mesh.Box(x+i*.102f,y+.318f,z-.170f,.080f,.38f,.019f,"AD7855",finish:CampusFinish.Timber);
        }
        mesh.Box(x,y+.544f,z,.376f,.033f,.352f,"72847D");
        mesh.Box(x,y+.565f,z,.280f,.011f,.246f,"263D42");
        foreach(float side in new[]{-.146f,.146f})
            mesh.Box(x+side,y+.621f,z-.093f,.028f,.154f,.038f,"405B5B");
        mesh.Box(x,y+.704f,z-.008f,.407f,.056f,.384f,"597270");
        mesh.Box(x,y+.735f,z+.11f,.368f,.012f,.070f,"8B9C8A");
    }

    internal static void Append(CampusPropMesh mesh,float x,float y,float z)
    {
        const string frame="354E54",edge="697E7C",wood="C89669",woodDark="AE7958",woodLight="E6BD83";
        LitterBin(mesh,x+BinOffset,y,z-.05f);
        mesh.Box(x,y+.303f,z-.165f,1.42f,.075f,.066f,frame);
        foreach(float side in new[]{-.69f,.69f}){
            float leg=x+side;
            mesh.Box(leg,y+.022f,z,.13f,.043f,.60f,"323F48");
            mesh.Box(leg,y+.178f,z+.22f,.093f,.32f,.107f,frame);
            mesh.Box(leg,y+.30f,z-.235f,.093f,.58f,.096f,frame);
            mesh.Box(leg,y+.36f,z,.108f,.15f,.54f,frame);
            mesh.Box(leg,y+.628f,z+.014f,.10f,.053f,.455f,edge);
            mesh.Box(leg,y+.523f,z+.207f,.071f,.19f,.077f,frame);
            mesh.Box(leg,y+.666f,z-.232f,.072f,.32f,.077f,frame);
            mesh.Box(leg,y+.658f,z+.015f,.114f,.021f,.411f,"BE915F",finish:CampusFinish.Timber);
        }
        for(int i=0;i<5;i++){
            float slat=z-.204f+i*.097f;
            mesh.Box(x,y+.446f,slat,1.71f,.083f,.09f,i%2==0?wood:woodDark,finish:CampusFinish.Timber);
            mesh.Box(x+.18f*(i%3-1),y+.489f,slat+.019f,.88f,.007f,.016f,woodLight);
            mesh.Box(x-.39f+i*.12f,y+.489f,slat-.019f,.18f,.007f,.012f,"936647");
        }
        for(int i=0;i<3;i++){
            float backY=y+.579f+i*.094f,backZ=z-.193f-.028f*i;
            mesh.Box(x,backY,backZ,1.73f,.079f,.083f,i==1?woodDark:wood,finish:CampusFinish.Timber);
            mesh.Box(x,backY+.041f,backZ-.011f,1.57f,.008f,.033f,woodLight);
            foreach(float side in new[]{-.69f,.69f})
                mesh.Box(x+side,backY,backZ+.044f,.026f,.027f,.008f,edge);
        }
    }
}
