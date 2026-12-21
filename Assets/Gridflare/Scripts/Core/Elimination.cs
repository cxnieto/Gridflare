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
