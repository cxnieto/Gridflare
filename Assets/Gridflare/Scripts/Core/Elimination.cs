using System.Collections.Generic;

public static class Elimination
{
    public static int LapsFor(int cars) => cars - 1;

    public static int Next(IReadOnlyList<int> order, ICollection<int> out_)
    {
        for (int i = order.Count - 1; i >= 0; i--)
            if (!out_.Contains(order[i])) return order[i];
        return -1;
    }
}

public static class Standing
{
    /// Finished cars, then the ones still racing, then the eliminated ones, also when the race is over for them.
    public static int Group(bool finished, bool eliminated) => eliminated ? 2 : finished ? 0 : 1;

    public static int Compare(int groupA, int orderA, float totalA, int groupB, int orderB, float totalB) =>
        groupA != groupB ? groupA.CompareTo(groupB) : groupA == 1 ? totalB.CompareTo(totalA) : orderA.CompareTo(orderB);
}
