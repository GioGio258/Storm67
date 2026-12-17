using System;

// Only for the full reverse Dijkstra fields, whose edges have non-negative integer
// cost. A* has a different ordering contract and continues to use its binary heap.
// Both run to completion without yielding. Cell 0 is a blocked border cell, so
// it is a safe end-of-list marker. The two scratch arrays are shared with A*.
internal sealed class CostBuckets67
{
    readonly int[] next, previous;
    readonly int infinity;
    int[] heads = new int[8192];
    int first = int.MaxValue;
    int count;

    internal CostBuckets67(int[] next, int[] previous, int infinity)
    {
        this.next = next;
        this.previous = previous;
        this.infinity = infinity;
    }

    internal void Lower(int cell, int score, int[] field)
    {
        int old = field[cell];
        if (score >= old) return;
        if (old != infinity)
        {
            // A strictly cheaper path to a finite cell can only be a decrease-key
            // on an open cell. Settled cells never need to be re-enqueued.
            int a = previous[cell], b = next[cell];
            if (a == 0) heads[old] = b; else next[a] = b;
            if (b != 0) previous[b] = a;
        }
        else count++;
        if (score >= heads.Length) Array.Resize(ref heads, Math.Max(score + 1, heads.Length * 2));
        int head = heads[score];
        if (head != 0) previous[head] = cell;
        previous[cell] = 0;
        next[cell] = head;
        heads[score] = cell;
        field[cell] = score;
        if (score < first) first = score;
    }

    internal void Reset()
    {
        Array.Clear(heads,0,heads.Length);
        first=int.MaxValue;count=0;
    }

    internal bool TryTake(out int cell)
    {
        if (count == 0)
        {
            first = int.MaxValue;
            cell = 0;
            return false;
        }
        while (heads[first] == 0) first++;
        cell = heads[first];
        int rest = next[cell];
        heads[first] = rest;
        if (rest != 0) previous[rest] = 0;
        previous[cell] = 0;
        count--;
        return true;
    }
}
