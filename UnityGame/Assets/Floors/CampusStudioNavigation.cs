using UnityEngine;

public sealed partial class CampusFloors
{
    bool loungeCard;
    bool HasCorridor=>AcademicState.HasLounge(plan) && State.Available(plan);

    void SelectLounge()
    {
        if(!HasCorridor)return;
        chosen=null;menu=Flyout.None;loungeCard=true;
        RefreshRoomMarker();
        FocusLoungeSeats();
        CampusSound.Play("tap");
    }

    void FocusLoungeSeats()
    {
        scale=FloorGuiScale;
        int seats=State.LoungeSeats(plan);
        var bounds=CampusStudios.LoungeBounds(plan,seats);
        float yaw=FloorYaw,pitch=54;
        var rotation=Quaternion.Euler(pitch,yaw,0);
        var right=rotation*Vector3.right;var up=rotation*Vector3.up;
        float side=bounds.extents.x+.93f;
        var local=bounds.center+new Vector3(0,.33f,.1f);
        var focus=FloorSpace.WorldPoint(local);
        var length=FloorSpace.WorldPoint(local+Vector3.right*side)-focus;
        var depth=FloorSpace.WorldPoint(local+Vector3.forward*.62f)-focus;
        float halfWidth=Mathf.Abs(Vector3.Dot(right,length))+Mathf.Abs(Vector3.Dot(right,depth));
        float halfHeight=Mathf.Abs(Vector3.Dot(up,length))+Mathf.Abs(Vector3.Dot(up,depth))+Mathf.Abs(up.y)*.52f;
        FrameClearArea(RoomCardClearArea(LoungeCardRect()),focus,right,up,-halfWidth,halfWidth,-halfHeight,halfHeight,yaw,pitch);
        cardScale=scale;cardScreenWidth=Screen.width;cardScreenHeight=Screen.height;
    }

    readonly float[] loungeWalls=new float[64];
    FloorPlan loungeSightlinePlan;
    Vector3 loungeSightlineView;
    int loungeSightlineSeats;
    void ShowLoungeSightlines()
    {
        int seats=State.LoungeSeats(plan);
        Vector3 view=FloorSpace.PlanDirection(FloorSpace.WorldPoint(Vector3.zero),-world.Cam.transform.forward);
        if(loungeSightlinePlan!=plan || loungeSightlineView!=view || loungeSightlineSeats!=seats){
            loungeSightlinePlan=plan;loungeSightlineView=view;loungeSightlineSeats=seats;
            for(int i=0;i<plan.rooms.Length && i<loungeWalls.Length;i++){
                var room=plan.rooms[i];var inverse=Quaternion.Inverse(room.Rotation);
                var ray=inverse*view;
                bool blocks=false;
                for(int j=0;j<seats && !blocks;j++)
                    blocks=CohortJourney.WallBetween(room,inverse,ray,CampusStudios.LoungePlace(plan,j));
                loungeWalls[i]=blocks?.27f:1.7f;
            }
        }
        CampusFloorMesh.ApplyCutaways(loungeWalls);
    }

    bool PickLounge(Vector3 hit)
    {
        if(!HasCorridor || hit.z<.02f || hit.z>.63f)return false;
        int bays=State.LoungeSeats(plan)/2;
        for(int i=0;i<bays;i++){
            if(Mathf.Abs(hit.x-CampusStudios.LoungeBay(plan,i))>.79f)continue;
            SelectLounge();return true;
        }
        return false;
    }

    void DrawLoungeMarker()
    {
        if(menu!=Flyout.None || !HasCorridor || loungeCard)return;
        if(world.Cam.orthographicSize*world.Cam.aspect<4.2f)return;
        var center=CampusStudios.LoungeBounds(plan,Mathf.Min(4,State.LoungeSeats(plan))).center+Vector3.up*.84f;
        Vector3 p=world.Cam.WorldToScreenPoint(FloorSpace.WorldPoint(center));
        float x=p.x/scale,y=(Screen.height-p.y)/scale;
        if(p.z<=0 || x<2 || x>Width-2 || y<74 || y>Height-64)return;
        Rect chip=new Rect(Mathf.Clamp(x-36,5,Width-76),y-7,71,14);
        for(int step=1;step<=5 && occupied.Exists(tag=>tag.Overlaps(chip));step++){
            chip.y=y-7-15*step;
            if(chip.y<75)return;
        }
        if(chosen?.kind=="class" && ClassroomCardRect().Overlaps(chip))return;
        if(FloorRailRect().Overlaps(chip))return;
        if(chosen!=null && chosen.kind!="class" && chip.x<panelWidth+12 && chip.yMax>panelTop)return;
        Fill(chip,new Color32(250,247,237,222),4);
        Label(chip,"Коворкинг",10,true,true,Navy);
        var hit=new Rect(chip.x,chip.y-4,chip.width,chip.height+8);
        if(GUI.Button(hit,GUIContent.none,GUIStyle.none) && ((Vector2)Input.mousePosition-press).sqrMagnitude<=100*scale*scale)SelectLounge();
    }

    Rect LoungeCardRect()=>DockRoomCard(147);

    void DrawLoungeCard()
    {
        if(!HasCorridor){loungeCard=false;return;}
        if(cardScreenWidth!=Screen.width || cardScreenHeight!=Screen.height || !Mathf.Approximately(cardScale,scale))
            FocusLoungeSeats();
        int tier=State.LoungeTier(plan),seats=State.LoungeSeats(plan),cost=State.LoungePrice(plan);
        var panel=LoungeCardRect();
        Plate(panel,CampusPalette.Paper);
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,38),CampusPalette.Navy);
        CampusPalette.Tile(new Rect(panel.x+7,panel.y+6,25,26),CampusPalette.Mint);
        CampusPalette.Icon(new Rect(panel.x+6,panel.y+5,26,26),CampusIcon.Lounge);
        Label(new Rect(panel.x+39,panel.y+4,panel.width-83,29),"Коворкинг · этаж "+plan.level,17,true,false,CampusPalette.Paper);
        if(Button(new Rect(panel.xMax-36,panel.y+4,30,31),"×")){CloseRoomCard();return;}
        float x=panel.x+10,y=panel.y+42,w=panel.width-20;
        Label(new Rect(x,y,w,19),"Мест: "+seats+" / "+AcademicState.MaxLoungeSeats+"   ·   С ноутбуками: "+(seats-4),13,true);
        for(int i=0;i<4;i++)Fill(new Rect(x+i*(w+4)*.25f,y+23,(w-12)*.25f,5),i<=tier?Teal:Trim,2);
        string detail=tier<3?"+2 рабочих места   ·   +"+(tier==2?3:2)+" к довольству":"Все рабочие места обустроены";
        Label(new Rect(x,y+34,w,20),detail,12,false,false,Slate);
        if(tier==3){Label(new Rect(x,y+63,w,31),"Максимальный уровень",14,true,true,Teal);return;}
        bool permitted=State.CampusPurchasesReady;
        string action=permitted?"Расширить · "+Price(cost):"Сначала откройте 1301";
        if(Button(new Rect(x,y+63,w,31),action,true,permitted && State.CanAfford(cost)) && State.ImproveLounge(plan)){
            Rebuild();FocusLoungeSeats();CampusSound.Play("upgrade");
        }
    }
}
