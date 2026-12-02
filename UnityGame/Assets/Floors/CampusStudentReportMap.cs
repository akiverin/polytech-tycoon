using UnityEngine;

public sealed partial class CampusFloors
{
    internal bool IsShowing(StudentReport report)=>report.Building==0?plan==null:
        plan!=null && plan.building==report.Building && plan.level==report.Floor;

    internal void CenterStudentReport(StudentReport report)
    {
        if(report.Building==0){
            if(IsInside)Exit();
            world.Frame(report.Point+Vector3.up*.44f,Mathf.Max(4.5f,3.8f/world.Cam.aspect),20,48);
            return;
        }
        if(!IsShowing(report)){
            PrepareFloorResources();
            world.ShowExterior(false);
            SetFloor(report.Building,report.Floor);
        }
        menu=Flyout.None;
        CloseRoomCard();
        world.Frame(report.Point+Vector3.up*.42f,Mathf.Max(3.2f,3.6f/world.Cam.aspect),0,54);
    }

    internal void OpenReportAction(StudentReport report)
    {
        switch(report.Action){
            case StudentFollowUp.Room:
                if(IsShowing(report) && plan!=null){
                    var room=System.Array.Find(plan.rooms,candidate=>candidate.Key==report.RoomId);
                    if(room!=null)Select(room);
                }
                break;
            case StudentFollowUp.Transport:CampusTransitPanel.Open();break;
            case StudentFollowUp.Cleaning:CampusServices.Show();break;
            case StudentFollowUp.Security:CampusServices.ShowSecurity();break;
            case StudentFollowUp.Scholarships:OpenScholarships();break;
        }
    }
}
