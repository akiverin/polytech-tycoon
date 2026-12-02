using System;
using System.Collections.Generic;

[Serializable] internal sealed class CorridorFitout
{
    public int building, floor, tier;
}

internal sealed partial class AcademicState
{
    public List<CorridorFitout> corridors=new();
    static readonly int[] corridorPrices={120000,210000,340000};
    static readonly int[] corridorComfort={0,2,4,7};

    internal static bool HasLounge(FloorPlan plan)=>plan!=null && (plan.building==2 || plan.level==3);
    CorridorFitout Corridor(FloorPlan plan)=>corridors?.Find(item=>item.building==plan.building && item.floor==plan.level);
    internal int LoungeTier(FloorPlan plan)=>Math.Clamp(Corridor(plan)?.tier??0,0,3);
    internal const int MaxLoungeSeats=10;
    internal int LoungeSeats(FloorPlan plan)=>4+LoungeTier(plan)*2;
    internal int LoungePrice(FloorPlan plan){
        int tier=LoungeTier(plan);
        return tier<corridorPrices.Length?corridorPrices[tier]:-1;
    }
    public int CorridorHappiness{
        get{
            int points=0;
            if(corridors!=null)foreach(var row in corridors)points+=corridorComfort[Math.Clamp(row.tier,0,3)];
            return Math.Min(points,24);
        }
    }

    internal bool ImproveLounge(FloorPlan plan){
        if(!HasLounge(plan) || !Available(plan) || !CampusPurchasesReady)return false;
        int cost=LoungePrice(plan);
        if(cost<0 || !Spend(CashLine.Construction,cost))return false;
        corridors??=new();
        var area=Corridor(plan);
        if(area==null){area=new CorridorFitout{building=plan.building,floor=plan.level};corridors.Add(area);}
        area.tier++;Save();return true;
    }
}
