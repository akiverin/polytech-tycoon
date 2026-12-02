using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed partial class AcademicState
{
    internal (int total,int eligible) QuoteRoomBlock(FloorPlan plan,CampusRoom[] block,int selected,RoomUpgrade? upgrade)
    {
        if(plan?.building!=2 || !Available(plan))return (0,0);
        int cost=0,eligible=0,openCount=ClassroomCount;
        for(int i=0;i<block.Length;i++){
            if((selected&(1<<i))==0 || block[i].kind!="class")continue;
            var record=Get(block[i].Key);
            int price=upgrade.HasValue?(record==null?-1:UpgradePrice(record,upgrade.Value)):
                OpenPrice(plan,block[i],openCount);
            if(price<0)continue;
            eligible|=1<<i;cost+=price;
            if(!upgrade.HasValue)openCount++;
        }
        return (cost,eligible);
    }

    internal bool BuyRoomBlock(FloorPlan plan,CampusRoom[] block,int selected,RoomUpgrade? upgrade)
    {
        var (total,eligible)=QuoteRoomBlock(plan,block,selected,upgrade);
        if(eligible==0 || !Spend(CashLine.Construction,total))return false;
        for(int i=0;i<block.Length;i++){
            if((eligible&(1<<i))==0)continue;
            if(upgrade.HasValue)RaiseRoomTier(Get(block[i].Key),upgrade.Value);
            else AddRoom(block[i]);
        }
        if(!upgrade.HasValue)FillTeachingPosts();
        RecordRoomBlock(eligible,upgrade.HasValue);
        Save();
        return true;
    }
}

public sealed partial class CampusFloors
{
    const int RoomBlockSize=4;
    CampusRoom[] roomBlock;
    int blockSelection,blockMode;
    static readonly string[] BlockActions={"Открыть","Места","Интерьер","Оснастить"};

    bool SelectRoomBlock()
    {
        if(chosen==null || plan?.building!=2 || !State.Available(plan))return false;
        roomBlock=NeighboringRooms(plan,chosen);
        blockSelection=(1<<roomBlock.Length)-1;
        blockMode=State.Get(chosen.Key)==null?0:2;
        menu=Flyout.RoomBlock;
        return true;
    }

    static CampusRoom[] NeighboringRooms(FloorPlan floor,CampusRoom anchor)
    {
        bool stem=CampusFloorMesh.SideDoor(anchor);
        float Position(CampusRoom room)=>stem?room.z:room.x;
        float Span(CampusRoom room)=>stem?room.depth:room.width;
        var row=new List<CampusRoom>();
        foreach(var room in floor.rooms)
            if(room.kind=="class" && CampusFloorMesh.SideDoor(room)==stem &&
                Mathf.Abs(stem?room.x-anchor.x:room.z-anchor.z)<.25f)
                row.Add(room);
        row.Sort((a,b)=>Position(a).CompareTo(Position(b)));
        int origin=row.IndexOf(anchor),left=origin,right=origin;
        bool Adjacent(int a,int b)=>Position(row[b])-Position(row[a]) <= (Span(row[a])+Span(row[b]))*.5f+.19f;
        while(right-left+1<RoomBlockSize){
            bool west=left>0 && Adjacent(left-1,left);
            bool east=right+1<row.Count && Adjacent(right,right+1);
            if(west && (!east || origin-left<=right-origin))left--;
            else if(east)right++;
            else break;
        }
        return row.GetRange(left,right-left+1).ToArray();
    }

    void DrawRoomBlock()
    {
        float height=119+roomBlock.Length*32;
        var panel=DockRoomCard(height);
        Plate(panel,CampusPalette.Paper);
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,38),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(panel.x+7,panel.y+6,25,26),CampusPalette.Violet);
        CampusPalette.Icon(new Rect(panel.x+12,panel.y+10,15,15),CampusIcon.Floors,CampusPalette.Navy);
        Label(new Rect(panel.x+39,panel.y+4,panel.width-83,29),"Соседние аудитории",16,true,false,CampusPalette.Paper);
        if(Button(new Rect(panel.xMax-36,panel.y+4,30,31),"×")){menu=Flyout.None;return;}
        float x=panel.x+8,y=panel.y+42,width=panel.width-16,tab=width/BlockActions.Length;
        for(int i=0;i<BlockActions.Length;i++)
            if(Button(new Rect(x+i*tab,y,tab-2,28),BlockActions[i],i==blockMode))blockMode=i;
        RoomUpgrade? upgrade=blockMode==0?null:(RoomUpgrade)(blockMode-1);
        var (_,possible)=State.QuoteRoomBlock(plan,roomBlock,(1<<roomBlock.Length)-1,upgrade);
        y+=33;
        for(int i=0;i<roomBlock.Length;i++){
            var room=roomBlock[i];
            var record=State.Get(room.Key);
            int bit=1<<i;
            bool enabled=(possible&bit)!=0;
            string detail=enabled?(record==null?"Новая группа":"Уровень "+(AcademicState.Tier(record,upgrade.Value)+1)+" → "+(AcademicState.Tier(record,upgrade.Value)+2)):
                record==null?(upgrade.HasValue?"Сначала открыть":"Требования к открытию"):upgrade.HasValue?"Максимум":"Открыта";
            bool selected=(blockSelection&bit)!=0 && enabled;
            string title=(selected?"✓   ":"·   ")+room.code+"      "+detail;
            if(Button(new Rect(x,y+i*32,width,28),title,selected,enabled))blockSelection^=bit;
        }
        var (total,eligible)=State.QuoteRoomBlock(plan,roomBlock,blockSelection,upgrade);
        int count=0;
        for(int i=0;i<roomBlock.Length;i++)if((eligible&(1<<i))!=0)count++;
        string purchase=count==0?"Выберите аудитории":BlockActions[blockMode]+" · "+count+" · "+Price(total);
        if(Button(new Rect(x,panel.yMax-38,width,31),purchase,true,count>0 && State.CanAfford(total)) &&
            State.BuyRoomBlock(plan,roomBlock,blockSelection,upgrade)){
            Rebuild();CampusSound.Play(upgrade.HasValue?"upgrade":"buy");
        }
    }
}
