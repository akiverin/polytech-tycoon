using System.Collections.Generic;

internal sealed partial class CohortJourney
{
    internal sealed class FloorTraffic
    {
        internal readonly HashSet<CampusRoom> Restrooms=new();
    }

    internal void RegisterTraffic(FloorTraffic traffic)
    {
        foreach(var walker in students)walker.traffic=traffic;
    }
}
