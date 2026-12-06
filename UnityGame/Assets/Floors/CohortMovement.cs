using System.Collections.Generic;

internal sealed partial class CohortJourney
{
    internal sealed class FloorTraffic
    {
        internal readonly HashSet<CampusRoom> Restrooms=new();
    }

    internal void RegisterTraffic(FloorTraffic traffic)
    {
        if(students.Length==0 || students[0].traffic==traffic)return;
        foreach(var walker in students)walker.traffic=traffic;
    }
}
