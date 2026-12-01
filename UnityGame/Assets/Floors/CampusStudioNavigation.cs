using UnityEngine;

public sealed partial class CampusFloors
{
    // At room magnification the bay is visible directly. On the floor plan this
    // sign also gives touch players a target bigger than its tiny seats.
    void DrawLoungeMarker()
    {
        if(menu!=Flyout.None || !State.Available(plan) || (plan.building!=2 && plan.level!=3))return;
        if(world.Cam.orthographicSize*world.Cam.aspect<7.5f)return;
        var center=CampusStudios.LoungeEntry(plan)+new Vector3(1.74f,.51f,0);
        Vector3 p=world.Cam.WorldToScreenPoint(center);
        float x=p.x/scale,y=(Screen.height-p.y)/scale;
        if(p.z<=0 || x<2 || x>Width-2 || y<74 || y>Height-64)return;
        Rect chip=new Rect(Mathf.Clamp(x-39,5,Width-83),y-10,78,20);
        if(occupied.Exists(tag=>tag.Overlaps(chip))){
            float original=chip.y;
            // Each candidate is checked after clamping so labels near the right screen
            // edge never land on room numbers, even on a narrow portrait viewport.
            for(int i=1;i<=4;i++){
                chip.y=original+((i+1)/2)*21*(i%2==1?1:-1);
                if(chip.y>=57 && chip.yMax<Height-48 && !occupied.Exists(tag=>tag.Overlaps(chip)))break;
            }
        }
        if(chosen!=null && chip.x<panelWidth+12 && chip.yMax>panelTop)return;
        Fill(chip,Navy,5);
        var stripe=new Rect(chip.x+5,chip.y+5,2,10);
        Fill(stripe,new Color32(223,180,111,255),1);
        Label(new Rect(chip.x+7,chip.y,chip.width-9,chip.height),"Коворкинг",11,true,true,Cream);
        var hit=new Rect(chip.x,chip.y-4,chip.width,chip.height+8);
        if(!GUI.Button(hit,GUIContent.none,GUIStyle.none))return;
        if(((Vector2)Input.mousePosition-press).sqrMagnitude>100*scale*scale)return;
        chosen=null;possibleTap=false;
        var focus=new Vector3(center.x,.38f,center.z);
        world.Frame(focus,Mathf.Max(3.45f,2.73f/world.Cam.aspect),-19f,49f);
        CampusSound.Play("tap");
    }
}
