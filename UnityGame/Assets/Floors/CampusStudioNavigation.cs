using UnityEngine;

public sealed partial class CampusFloors
{
    bool loungeCard;
    bool HasCorridor=>AcademicState.HasLounge(plan) && State.Available(plan);

    void SelectLounge()
    {
        if(!HasCorridor)return;
        chosen=null;menu=Flyout.None;possibleTap=false;loungeCard=true;
        FocusLoungeSeats();
        CampusSound.Play("tap");
    }

    void FocusLoungeSeats()
    {
        int seats=State.LoungeSeats(plan);
        var bounds=CampusStudios.LoungeBounds(plan,seats);
        float half=bounds.extents.x+.97f;
        world.Frame(bounds.center+new Vector3(0,.27f,-.2f),
            Mathf.Max(3.35f,half/world.Cam.aspect),-13,46);
    }

    readonly float[] loungeWalls=new float[64];
    void ShowLoungeSightlines()
    {
        int seats=State.LoungeSeats(plan);
        for(int i=0;i<plan.rooms.Length && i<loungeWalls.Length;i++){
            var room=plan.rooms[i];var inverse=Quaternion.Inverse(room.Rotation);
            var ray=inverse*(-world.Cam.transform.forward);
            bool blocks=false;
            for(int j=0;j<seats && !blocks;j++)
                blocks=CohortJourney.WallBetween(room,inverse,ray,CampusStudios.LoungePlace(plan,j));
            loungeWalls[i]=blocks?.27f:1.7f;
        }
        Shader.SetGlobalFloatArray("_CampusWallHeights",loungeWalls);
        Shader.SetGlobalInt("_CampusCutaways",1);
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
        var center=CampusStudios.LoungeBounds(plan,State.LoungeSeats(plan)).center+Vector3.up*.89f;
        Vector3 p=world.Cam.WorldToScreenPoint(center);
        float x=p.x/scale,y=(Screen.height-p.y)/scale;
        if(p.z<=0 || x<2 || x>Width-2 || y<74 || y>Height-64)return;
        Rect chip=new Rect(Mathf.Clamp(x-39,5,Width-83),y-10,78,20);
        for(int step=1;step<=5 && occupied.Exists(tag=>tag.Overlaps(chip));step++){
            chip.y=y-10-19*step;
            if(chip.y<75)return;
        }
        if(chosen!=null && chip.x<panelWidth+12 && chip.yMax>panelTop)return;
        Fill(chip,Navy,5);
        Fill(new Rect(chip.x+5,chip.y+5,2,10),Gold,1);
        Label(new Rect(chip.x+7,chip.y,chip.width-9,chip.height),"Коворкинг",11,true,true,Cream);
        var hit=new Rect(chip.x,chip.y-4,chip.width,chip.height+8);
        if(GUI.Button(hit,GUIContent.none,GUIStyle.none) && ((Vector2)Input.mousePosition-press).sqrMagnitude<=100*scale*scale)SelectLounge();
    }

    void DrawLoungeCard()
    {
        if(!HasCorridor){loungeCard=false;return;}
        int tier=State.LoungeTier(plan),seats=State.LoungeSeats(plan),cost=State.LoungePrice(plan);
        panelWidth=Mathf.Min(304,Width-18);panelTop=Height-201;
        var panel=new Rect(9,panelTop,panelWidth,153);Plate(panel,Cream,10);
        float x=panel.x+12,y=panel.y+6,w=panel.width-24;
        Label(new Rect(x,y,w-34,14),"КОРИДОР   /   ЭТАЖ "+plan.level,10,true,false,Slate);
        Label(new Rect(x,y+14,w-34,25),"Коворкинг",20,true);
        if(Button(new Rect(panel.xMax-37,panel.y+8,26,25),"×")){loungeCard=false;return;}
        int laptops=Mathf.Max(0,seats-4);
        Label(new Rect(x,y+42,w,18),"Мест для отдыха  "+seats+" / 8     ·     Ноутбуков  "+laptops,13,true);
        for(int i=0;i<4;i++)Fill(new Rect(x+i*(w+3)*.25f,y+65,(w-9)*.25f,4),i<=tier?Teal:Trim,2);
        string detail=tier==0?"Ещё один диван на двоих  ·  +2 к довольству":
            tier==1?"Два места с ноутбуками  ·  +2 к довольству":tier==2?"Стол с лампой и 2 ноутбука  ·  +3 к довольству":"Все места для этой перемены обустроены.";
        Label(new Rect(x,y+74,w,23),detail,12,false,false,Slate);
        if(tier==3){Label(new Rect(x,y+104,w,29),"Максимальный уровень",14,true,true,Teal);return;}
        bool permitted=State.Get(AcademicState.FirstRoom)!=null;
        string action=permitted?"Обустроить   ·   "+Price(cost):"Сначала откройте 1301";
        if(Button(new Rect(x,y+104,w,31),action,true,permitted && State.CanAfford(cost)) && State.ImproveLounge(plan)){
            Rebuild();FocusLoungeSeats();CampusSound.Play("upgrade");
        }
    }
}
