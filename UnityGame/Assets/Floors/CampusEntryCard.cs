using UnityEngine;

public sealed partial class CampusFloors
{
    internal void RefreshEntryService()
    {
        if(plan?.building==1 && plan.level==1)Rebuild();
    }

    void DrawEntryServiceCard(CampusRoom room,RoomProgress record)
    {
        bool isPost=room.kind=="security", clinic=room.kind=="clinic";
        panelWidth=Mathf.Min(304,Width-18);
        float height=isPost || clinic || record==null?113:153;
        panelTop=DockTop-2-height;
        var panel=new Rect(9,panelTop,panelWidth,height);
        Plate(panel,Cream,10);
        CampusPalette.Tile(new Rect(panel.x,panel.y,panel.width,41),CampusPalette.Navy);
        var accent=isPost?CampusPalette.Sun:CampusPalette.Mint;
        CampusPalette.Tile(new Rect(panel.x+9,panel.y+6,30,30),accent);
        var badge=new Rect(panel.x+10,panel.y+7,27,27);
        if(clinic)CampusServices.DrawClinicKit(badge);
        else CampusPalette.Icon(badge,isPost?CampusIcon.Guard:CampusIcon.Coat);
        Label(new Rect(panel.x+47,panel.y+2,panel.width-89,15),"ВЕСТИБЮЛЬ",10,true,false,accent);
        Label(new Rect(panel.x+47,panel.y+15,panel.width-88,21),room.name,17,true,false,CampusPalette.Paper);
        if(CampusPalette.CloseButton(new Rect(panel.x,panel.y,panel.width,41))){CloseRoomCard();return;}
        float x=panel.x+11,y=panel.y+47,w=panel.width-22;
        if(clinic){
            string summary=State.ClinicOnDuty?"На смене фельдшер  ·  +"+State.ClinicComfort+" к довольству":(State.ClinicRequirement ?? "Смена свободна  ·  можно нанять фельдшера");
            Label(new Rect(x,y,w,16),summary,12,true);
            if(Button(new Rect(x,y+24,w,30),"Управление медпунктом",true))CampusServices.ShowClinic();
            return;
        }
        if(isPost){
            Label(new Rect(x,y,w,16),"Безопасность "+State.SecurityScore+" / 100  ·  Смена "+State.Guards+"/"+AcademicState.GuardNames.Length,12,true);
            if(Button(new Rect(x,y+24,w,30),"Управление охраной",true))CampusServices.ShowSecurity();
            return;
        }

        if(record==null){
            int cost=State.OpenPrice(plan,room);
            Label(new Rect(x,y,w,16),cost<0?"Сначала откройте аудиторию 1301":"18 мест для одежды  ·  +3 к довольству",12,true);
            if(Button(new Rect(x,y+24,w,30),cost<0?"Гардероб закрыт":"Открыть · "+Price(cost),true,State.CanAfford(cost))
                && State.Open(plan,room)){
                CampusSound.Play("buy");
                Rebuild();
            }
            return;
        }

        Label(new Rect(x,y,w,16),AcademicState.CoatCapacity(record.equipment)+" мест хранения  ·  +"+AcademicState.CloakroomComfort(record)+" к довольству",12,true,false,Teal);
        bool enabled=State.Available(plan);
        UpgradeRow(new Rect(x,y+23,w,Row),record,RoomUpgrade.Interior,"Стойки и скамьи","+2 к довольству",enabled);
        UpgradeRow(new Rect(x,y+23+Row,w,Row),record,RoomUpgrade.Equipment,"Секции хранения","+12 мест · +1 к довольству",enabled);
    }
}
