using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] internal sealed class CleaningZone
{
    public int building, floor, debris, serial;
    public int Count {
        get { int count=0;for(int bits=debris;bits!=0;bits&=bits-1)count++;return count; }
    }
}

[Serializable] internal sealed class CleanerContract
{
    public int grade, collected, building=1, floor=3;
}

internal sealed partial class AcademicState
{
    public List<CleaningZone> serviceZones=new();
    public List<CleanerContract> cleaners=new();
    public static readonly string[] CleanerNames={"Нина Михайловна","Ольга Сергеевна","Ирина Викторовна"};
    public int CleanerPayroll {
        get{
            int total=0;if(cleaners!=null)foreach(var c in cleaners)total+=CleanerSalary(c.grade);
            return total;
        }
    }
    public static int CleanerSalary(int grade)=>16000+grade*4000;
    public int CleanerHirePrice=>60000+35000*(cleaners?.Count??0);
    public static int CleanerTrainingPrice(int grade)=>grade==0?75000:145000;
    public int LitterCount{
        get{int total=0;if(serviceZones!=null)foreach(var zone in serviceZones)total+=zone.Count;return total;}
    }
    public int SanitationComfort{
        get{int bonus=0;foreach(var room in rooms)if(room.kind=="wc")bonus+=3+room.interior;return System.Math.Min(12,bonus);}
    }
    public int Cleanliness=>Mathf.Clamp(100-3*LitterCount,40,100);
    public CleaningZone ZoneAt(int building,int floor)=>serviceZones?.Find(z=>z.building==building && z.floor==floor);
    // The calling meal or lesson operation saves its finances and its footprint together.
    public void DropLitter(int building,int floor,int amount){
        if(building<1 || building>2 || floor<1 || floor>8 || amount<=0)return;
        serviceZones??=new();var zone=ZoneAt(building,floor);
        if(zone==null){zone=new CleaningZone{building=building,floor=floor};serviceZones.Add(zone);}
        for(int i=0;i<amount && zone.Count<12;i++){
            int index=zone.serial++%12;
            while((zone.debris&(1<<index))!=0)index=(index+1)%12;
            zone.debris|=1<<index;
        }
    }
    internal string CleaningRequirement=>!CampusPurchasesReady?"Сначала откройте 1301":ActivitySkillRequirement(CampusSkill.Cleaning);

    public bool HireCleaner(){
        cleaners??=new();
        if(CleaningRequirement!=null || cleaners.Count>=3 || !ChargeOperations(CleanerHirePrice))return false;
        cleaners.Add(new CleanerContract());Save();return true;
    }
    public bool TrainCleaner(int staff){
        if(CleaningRequirement!=null || cleaners==null || staff<0 || staff>=cleaners.Count)return false;
        var c=cleaners[staff];
        if(c.grade>=2 || !ChargeOperations(CleanerTrainingPrice(c.grade)))return false;
        c.grade++;Save();return true;
    }
    public void Sweep(CleanerContract c,CleaningZone zone,int index){
        int bit=1<<index;if((zone.debris&bit)==0)return;
        zone.debris&=~bit;c.collected++;Save();
    }
}
