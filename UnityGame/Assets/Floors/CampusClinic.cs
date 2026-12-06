using UnityEngine;

internal sealed partial class AcademicState
{
    internal const string MedicName="Валерия Соколова";
    // Zero means the consultation room is available but unstaffed, including older saves.
    public int clinicStaffLevel,clinicEquipment;
    internal bool ClinicOnDuty=>clinicStaffLevel>0;
    internal int ClinicComfort=>ClinicOnDuty?3+2*(clinicStaffLevel-1)+clinicEquipment:0;
    internal int MedicSalary=>ClinicOnDuty?8500+2200*(clinicStaffLevel-1):0;
    internal int MedicPrice=>clinicStaffLevel switch {0=>110000,1=>145000,2=>265000,_=>-1};
    internal int ClinicEquipmentPrice=>clinicEquipment switch {0=>175000,1=>340000,_=>-1};
    internal string NextClinicEquipment=>clinicEquipment==0?"Шкаф первой помощи":"Диагностическая стойка";

    internal string ClinicRequirement=>!CampusPurchasesReady?"Сначала откройте 1301":ActivitySkillRequirement(CampusSkill.Clinic);

    internal bool RaiseMedic()
    {
        if(ClinicRequirement!=null || MedicPrice<0 || !Spend(CashLine.Personnel,MedicPrice))return false;
        clinicStaffLevel++;
        Save();
        return true;
    }

    internal bool EquipClinic()
    {
        if(!ClinicOnDuty || ClinicRequirement!=null || ClinicEquipmentPrice<0 || !Spend(CashLine.Construction,ClinicEquipmentPrice))return false;
        clinicEquipment++;
        Save();
        return true;
    }
}

internal sealed class CampusMedic
{
    readonly Transform scene;
    readonly Sprite[] poses=new Sprite[2];
    CampusActor actor;
    SpriteRenderer display;
    Material ink;

    internal CampusMedic(Transform parent)=>scene=parent;
    internal CampusActor Employee=>actor;
    internal Sprite Portrait=>Frame(0);

    Sprite Frame(int index)
    {
        if(poses[index])return poses[index];
        var texture=Resources.Load<Texture2D>("CampusArt/campus-medic");
        int width=texture.width/poses.Length;
        return poses[index]=Sprite.Create(texture,new Rect(index*width,0,width,texture.height),
            new Vector2(.5f,0),texture.height,0,SpriteMeshType.FullRect);
    }

    internal void Tick(AcademicState state,FloorPlan plan,Camera camera)
    {
        if(!state.ClinicOnDuty){
            if(actor && actor.gameObject.activeSelf)actor.gameObject.SetActive(false);
            return;
        }
        if(!actor){
            var obj=new GameObject(AcademicState.MedicName);
            obj.transform.SetParent(scene,false);
            var first=System.Array.Find(CampusPlans.Load().floors,p=>p.building==1 && p.level==1);
            var clinic=System.Array.Find(first.rooms,r=>r.kind=="clinic");
            obj.transform.position=clinic.Local(.26f,.173f,-.04f);
            display=obj.AddComponent<SpriteRenderer>();
            ink=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
            display.sharedMaterial=ink;
            display.spriteSortPoint=SpriteSortPoint.Pivot;
            actor=obj.AddComponent<CampusActor>();
            actor.Job=CampusJob.Medic;
            actor.IsStudent=false;
            actor.Building=actor.Floor=1;
            actor.Activity="Ведёт приём в медпункте";
            display.sprite=Portrait;
        }
        bool visible=plan?.building==1 && plan.level==1;
        if(actor.gameObject.activeSelf!=visible)actor.gameObject.SetActive(visible);
        if(!visible)return;
        actor.transform.rotation=Quaternion.Euler(0,camera.transform.eulerAngles.y,0);
        actor.transform.localScale=new Vector3(1.11f,1.11f/Mathf.Max(.53f,camera.transform.up.y),1.11f);
        display.sprite=Frame(Time.time%4f<.7f?1:0);
    }

    internal void Dispose()
    {
        if(actor)Object.Destroy(actor.gameObject);
        if(ink)Object.Destroy(ink);
        foreach(var pose in poses)if(pose)Object.Destroy(pose);
    }
}

internal sealed partial class CampusFloorMesh
{
    void ClinicFixtures(CampusRoom room,AcademicState state)
    {
        // The examination couch runs front to back so the doorway and centre aisle stay clear.
        const float bedX=-1.52f;
        for(int side=-1;side<=1;side+=2)
            for(int end=-1;end<=1;end+=2)
                Box(bedX+side*.30f,.32f,end*.69f,.06f,.33f,.08f,"667E7B");
        Box(bedX,.495f,0,.79f,.10f,1.63f,"788D88");
        Box(bedX,.571f,0,.83f,.11f,1.68f,"8AC0B1");
        Box(bedX,.637f,-.05f,.75f,.036f,1.40f,"C6DFCD");
        Box(bedX,.688f,-.55f,.60f,.089f,.32f,"F5E9CF");
        Box(bedX,.644f,.50f,.79f,.047f,.43f,"65A9A1");
        Box(bedX,.670f,.35f,.77f,.013f,.058f,"A0D1BB");

        // A washstand, a clinical lamp and the first-aid symbol identify even an unstaffed room.
        Box(1.62f,.48f,-.68f,1.13f,.64f,.52f,"719C94");
        Box(1.62f,.82f,-.68f,1.19f,.065f,.56f,"E3DCC2");
        Box(1.62f,.86f,-.68f,.53f,.041f,.35f,"B3C9C0");
        Box(1.62f,.881f,-.68f,.39f,.016f,.25f,"88ABA9");
        Box(1.80f,.99f,-.85f,.045f,.27f,.048f,"688988");
        Box(1.80f,1.115f,-.78f,.045f,.034f,.17f,"91AAA5");
        Box(1.49f,.65f,-.409f,.24f,.024f,.024f,"DBCCAA");
        Box(-.77f,.192f,-.68f,.28f,.06f,.25f,"6B8380");
        Box(-.77f,.70f,-.68f,.045f,.98f,.045f,"92AAA1");
        Box(-.85f,1.18f,-.68f,.19f,.04f,.05f,"698784");
        Box(-.96f,1.16f,-.68f,.17f,.11f,.19f,"ACC8C1");
        Box(-.96f,1.096f,-.68f,.14f,.02f,.15f,"FAEAC0");
        wallIndex=roomIndex;
        float signZ=DoorSide(room)*(room.depth*.5f-.04f);
        if(DoorSide(room)<0)
            Box(-.90f,.555f,signZ,.057f,.57f,.061f,"54726E");
        Box(-.90f,.94f,signZ,.48f,.44f,.14f,"477F78");
        for(int face=-1;face<=1;face+=2){
            float z=signZ+face*.077f;
            Box(-.90f,.94f,z,.09f,.29f,.015f,"F3E9CB");
            Box(-.90f,.94f,z+face*.01f,.28f,.09f,.012f,"F3E9CB");
        }
        wallIndex=0;
        if(state.clinicEquipment>=1){
            Box(.63f,.78f,1.03f,.67f,1.23f,.38f,"638E87");
            Box(.63f,.90f,.83f,.59f,.76f,.038f,"B2D3C5");
            for(int shelf=0;shelf<2;shelf++){
                float y=.69f+shelf*.31f;
                Box(.63f,y,.793f,.56f,.035f,.055f,"E1D8B9");
                for(int bottle=0;bottle<3;bottle++){
                    float x=.46f+bottle*.16f;
                    Box(x,y+.094f,.80f,.092f,.15f,.069f,bottle==1?"D9AA72":"D6E4CF");
                    Box(x,y+.185f,.80f,.065f,.033f,.06f,"5A8D8B");
                }
            }
        }
        if(state.clinicEquipment>=2){
            float x=-.60f,z=.52f;
            Box(x,.218f,z,.35f,.10f,.32f,"607C7A");
            Box(x,.58f,z,.065f,.65f,.065f,"91AAA0");
            Box(x,1f,z,.46f,.34f,.13f,"849D99");
            Box(x,1f,z-.074f,.38f,.25f,.024f,"35545D");
            for(int i=0;i<8;i++){
                float dy=i==3?.068f:i==4?-.042f:0;
                Box(x+(i-3.5f)*.037f,1f+dy,z-.09f,.04f,.027f,.01f,"99DDB3");
            }
        }
    }
}
