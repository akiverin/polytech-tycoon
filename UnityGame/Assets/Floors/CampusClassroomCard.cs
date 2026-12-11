using UnityEngine;

public sealed partial class CampusFloors
{
    int cardScreenWidth, cardScreenHeight;
    float cardScale;

    internal bool ViewingDiningCard => chosen?.Key=="1-3-service" && menu==Flyout.None && !RankingVisible;
    internal void VisitDiningCard()
    {
        if (plan?.building!=1 || plan.level!=3) Enter(1);
        var room=System.Array.Find(plan.rooms,c=>c.Key=="1-3-service");
        if (room!=null) Select(room);
    }

    internal bool ShowingFirstClassroom => chosen?.Key==AcademicState.FirstRoom && menu==Flyout.None && !RankingVisible;
    bool ClassroomSideDock=>Width>=570 && (Width/Height>1.12f || Height<530);
    bool CompactClassroomCard=>ClassroomSideDock && Height<440;

    float FloorGuiScale=>CampusOptions.InterfaceScale;

    Rect ClassroomCardRect()
    {
        bool opened=State.Get(chosen.Key)!=null;
        float height=opened?(CompactClassroomCard?211:246):129;
        return DockRoomCard(height);
    }

    Rect DockRoomCard(float height)
    {
        float width=ClassroomSideDock?Mathf.Min(336,Width*.45f):Mathf.Min(465,Width-16);
        return new Rect(ClassroomSideDock?Width-width-8:(Width-width)*.5f,DockTop-2-height,width,height);
    }

    Rect RoomCardClearArea(Rect panel)
    {
        const float safeTop=91;
        var clear=ClassroomSideDock?new Rect(12,safeTop,panel.x-24,DockTop-safeTop-6):
            new Rect(10,safeTop,Width-20,panel.y-safeTop-8);
        if(clear.height<68){float end=clear.yMax;clear.y=62;clear.height=Mathf.Max(22,end-clear.y);}
        return clear;
    }

    void FrameClassroomCard()
    {
        scale=FloorGuiScale;
        var clear=RoomCardClearArea(ClassroomCardRect());
        bool workshop=plan.building==2;
        float yaw=workshop?-19:0,pitch=workshop?49:53;
        var rotation=Quaternion.Euler(pitch,yaw,0);
        var right=rotation*Vector3.right;var up=rotation*Vector3.up;
        var focus=chosen.Position+Vector3.up*.62f;
        float minX=float.PositiveInfinity,minY=minX,maxX=float.NegativeInfinity,maxY=maxX;
        int side=CampusFloorMesh.DoorSide(chosen);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)for(int y=0;y<=1;y++){
            float edge=CampusFloorMesh.CornerX(chosen,x,z*chosen.depth*.5f)+x*.18f;
            var point=chosen.Local(edge,.15f+y*1.52f,
                z*(chosen.depth*.5f+.18f+(z==side?.92f:0)))-focus;
            float px=Vector3.Dot(point,right),py=Vector3.Dot(point,up);
            minX=Mathf.Min(minX,px);maxX=Mathf.Max(maxX,px);
            minY=Mathf.Min(minY,py);maxY=Mathf.Max(maxY,py);
        }
        FrameClearArea(clear,focus,right,up,minX,maxX,minY,maxY,yaw,pitch);
        cardScale=scale;cardScreenWidth=Screen.width;cardScreenHeight=Screen.height;
    }

    void FrameClearArea(Rect clear,Vector3 focus,Vector3 right,Vector3 up,
        float minX,float maxX,float minY,float maxY,float yaw,float pitch)
    {
        float pixelsPerUnit=Mathf.Min(clear.width/(maxX-minX),clear.height/(maxY-minY))*.93f;
        float cameraHeight=world.Cam.pixelHeight/scale;
        float size=Mathf.Max(2.3f,cameraHeight/(2*pixelsPerUnit));
        float guiPerUnit=cameraHeight/(2*size);
        var center=CampusViewport.FromScreen(world.Cam.pixelRect.center,scale);
        focus+=right*((minX+maxX)*.5f-(clear.center.x-center.x)/guiPerUnit)
             +up*((minY+maxY)*.5f+(clear.center.y-center.y)/guiPerUnit);
        world.Frame(focus,size,yaw,pitch);
    }

    void CloseRoomCard()
    {
        chosen=null;
        loungeCard=false;
        possibleTap=false;
        RefreshRoomMarker();
    }

    string ClassroomStatus(RoomProgress room)
    {
        if(State.Teacher(room.instructor)==null)return "Нет преподавателя";
        if(State.timetableEnabled){
            if(!AcademicState.ScheduledRoom(room))return "Группа ещё не пришла";
            return State.IsRoomTeaching(room.id)?"Идёт пара · до "+AcademicState.SlotTime(State.timetableStart+AcademicState.TimetableLessonMinutes):
                State.timetableStage==1?"Новая группа · со следующей пары":
                State.timetableStage==2?"Перемена":"Пара в "+AcademicState.SlotTime(State.timetableStart);
        }
        if(lesson==room)return ManualLessonCaption;
        if(State.assigned!=room.id)return "Группа не назначена";
        return InTransit?MotionStatus:"Ожидает звонка";
    }

    void DrawClassroomCard(CampusRoom room,RoomProgress progress)
    {
        if(cardScreenWidth!=Screen.width || cardScreenHeight!=Screen.height || !Mathf.Approximately(cardScale,scale))
            FrameClassroomCard();
        var panel=ClassroomCardRect();
        Plate(panel,CampusPalette.Paper);
        var studio=CampusStudios.For(room.Key);
        Color accent=studio==null?CampusPalette.Mint:CampusPalette.Violet;
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,38),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(panel.x+7,panel.y+6,25,26),accent);
        CampusPalette.Icon(new Rect(panel.x+7,panel.y+5,27,27),CampusIcon.Chalkboard);
        string title=studio==null?room.name:room.code+" · "+studio.Name;
        bool batch=plan.building==2 && panel.width>=234 && State.Available(plan);
        float right=batch?134:83;
        Label(new Rect(panel.x+39,panel.y+4,panel.width-right,29),title,batch?15:17,true,false,CampusPalette.Paper);
        if(batch && Button(new Rect(panel.xMax-91,panel.y+4,51,31),"Рядом") && SelectRoomBlock())return;
        if(CampusPalette.CloseButton(new Rect(panel.x,panel.y,panel.width,38))){CloseRoomCard();return;}
        float x=panel.x+8,w=panel.width-16,y=panel.y+39;
        if(progress==null){
            bool floorOpen=State.Available(plan);
            int price=State.OpenPrice(plan,room);
            string requirement=!floorOpen?"Купите доступ к этажу":price<0?(studio?.OpeningRequirement(State)??"Сначала откройте 1301"):
                room.IsHall?"Новая группа и преподаватель · 16 мест":"Новая группа и преподаватель · 4 места";
            Label(new Rect(x,y,w,42),requirement,13,true,false,CampusPalette.Quiet,true);
            string action=price>=0?"Открыть · "+Price(price):floorOpen?"Условия открытия":"Перейти к этажам";
            var buy=new Rect(x,panel.yMax-41,w,35);
            if(room.Key==AcademicState.FirstRoom)CampusSession.MarkOrientationButton(buy,OrientationStep.Classroom);
            if(Button(buy,action,true,!floorOpen || State.CanAfford(price))){
                if(!floorOpen){Toggle(Flyout.Floors);return;}
                if(State.Open(plan,room)){CampusSound.Play("buy");Rebuild();Select(room);}
            }
            return;
        }

        bool compact=CompactClassroomCard;
        bool manage=State.Available(plan);
        string stats="Мест: "+progress.Seats+"    ·    "+(compact?Price(State.ClassroomMargin(progress))+" за полную пару":
            Price(State.Tuition(progress))+" за студента");
        Label(new Rect(x+3,y,w-6,19),stats,13,true);
        if(!compact){
            string detail=ClassroomStatus(progress);
            string forecast=Price(State.ClassroomMargin(progress))+" · до окладов";
            Label(new Rect(x+3,y+18,w-150,16),detail,11,false,false,CampusPalette.Quiet);
            CampusUI.Label(new Rect(x+w-146,y+18,143,16),forecast,11,CampusPalette.Quiet,false,TextAnchor.MiddleRight);
        }
        y+=compact?21:36;
        float row=compact?39:45;
        var equipment=studio?.Craft switch {
            StudioCraft.Models=>CampusIcon.Design,StudioCraft.Print=>CampusIcon.Art,StudioCraft.Sound=>CampusIcon.Headphones,
            StudioCraft.Cinema=>CampusIcon.PhotoCamera,StudioCraft.Robotics=>CampusIcon.Robot,_=>CampusIcon.Lab};
        ClassroomUpgradeRow(new Rect(x,y,w,row),progress,RoomUpgrade.Seats,"Вместимость",CampusIcon.Desks,CampusPalette.Mint,manage);
        ClassroomUpgradeRow(new Rect(x,y+row,w,row),progress,RoomUpgrade.Interior,studio?.InteriorName??"Интерьер",CampusIcon.Paint,CampusPalette.Peach,manage);
        ClassroomUpgradeRow(new Rect(x,y+row*2,w,row),progress,RoomUpgrade.Equipment,studio?.EquipmentName??"Оборудование",equipment,CampusPalette.Violet,manage);

        float footer=panel.yMax-(compact?31:34);
        bool assigned=State.Teacher(progress.instructor)!=null;
        string teacher=assigned?AcademicState.Faculty[progress.instructor]:"Преподаватель";
        bool transfer=!State.timetableEnabled && assigned && progress.id!=State.assigned;
        if(Button(new Rect(x,footer,transfer?w*.48f:w,28),teacher,false,manage)){
            if(State.Teachers==1 && !assigned){State.Assign(progress,0);Rebuild();}
            else OpenStaff();
        }
        if(transfer && Button(new Rect(x+w*.48f+5,footer,w*.52f-5,28),"Направить группу",false,lesson==null && !InTransit)){
            SendGroup(progress);CampusSound.Play("tap");
        }
    }

    void ClassroomUpgradeRow(Rect r,RoomProgress room,RoomUpgrade upgrade,string title,CampusIcon icon,Color accent,bool enabled)
    {
        int tier=room.lectureHall && upgrade==RoomUpgrade.Seats?AcademicState.MaxUpgrade:AcademicState.Tier(room,upgrade);
        int cost=AcademicState.UpgradePrice(room,upgrade);
        var gain=State.ClassroomUpgradeGain(room,upgrade);
        bool affordable=enabled && State.CanAfford(cost);
        var body=new Color32(237,229,212,255);
        CampusUI.Fill(new Rect(r.x,r.y,r.width,r.height-2),body,3);
        var badge=new Rect(r.x+3,r.y+4,26,r.height-9);
        CampusPalette.Tile(badge,accent);
        CampusPalette.Icon(new Rect(badge.x,badge.y,26,badge.height),icon);
        float priceWidth=r.width>300?85:76;
        float textX=r.x+34,textWidth=r.width-34;
        Label(new Rect(textX,r.y+1,textWidth-priceWidth-4,17),title,r.width<293?11:13,true);
        float barY=r.y+(r.height<42?16:19);
        for(int i=0;i<3;i++){
            var segment=new Rect(textX+i*12,barY,10,5);
            CampusUI.Fill(segment,i<=tier?Color.Lerp(accent,CampusPalette.Navy,.36f):new Color32(199,195,181,255),0);
        }
        Label(new Rect(textX+38,barY-4,38,12),(tier+1)+"/3",10,true,false,CampusPalette.Quiet);
        string effect=cost<0?(upgrade==RoomUpgrade.Seats?room.Seats+" мест · максимум":"Максимальный уровень"):
            (gain.seats>0?"+"+gain.seats+" места   ·   ":"")+"+"+Price(gain.lesson)+" к марже пары";
        Label(new Rect(textX,r.yMax-16,textWidth-1,13),effect,r.width<293?10:12,true,false,CampusPalette.Teal);
        Rect hit=new Rect(r.xMax-priceWidth,r.y,priceWidth,r.height-2);
        Rect ticket=new Rect(hit.x,hit.y+2,hit.width-3,24);
        if(GUI.Button(hit,GUIContent.none,GUIStyle.none) && affordable && State.Upgrade(room,upgrade)){
            CampusSound.Play("upgrade");Rebuild();
        }
        Color button=affordable?(hit.Contains(Event.current.mousePosition)?new Color32(255,220,112,255):CampusPalette.Sun):new Color32(204,200,192,255);
        CampusPalette.Tile(ticket,button);
        Label(ticket,cost<0?"Максимум":Price(cost),cost>=1000000?10:11,true,true);
    }
}
