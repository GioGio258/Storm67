internal static class WakeLayout67
{
    internal const int OriginalConquestCount=5;
    // v0 saves key their existing five points by internal slot, not printed flag.
    // New A/F append to the save namespace; the old edits still follow B/C/D/E/G.
    static readonly int[] saved={5,0,1,2,3,6,4};
    internal static int SavePoint(int canonical)=>saved[canonical];
    static readonly int[] canonical={1,2,3,4,6};
    internal static int OldToCanonical(int stock)=>canonical[stock];
    // The two new conquest sites reuse the same surveyed local placement groups.
    internal static int BreachGroupForNewConquestSite(int i)=>i==0?0:i==5?9:-1;
}
