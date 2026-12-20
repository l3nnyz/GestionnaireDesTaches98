namespace GestionnaireDesTaches98;

internal static class ProcessTree
{
    public static readonly Comparer<ProcessRow> ByTreeOrder =
        Comparer<ProcessRow>.Create((left, right) => left.TreeOrder.CompareTo(right.TreeOrder));

    public static void Arrange(IReadOnlyCollection<ProcessRow> rows, IReadOnlyDictionary<int, int> parentIds)
    {
        HashSet<int> runningIds = rows.Select(row => row.Id).ToHashSet();
        List<ProcessRow> rowsInPidOrder = rows.OrderBy(row => row.Id).ToList();
        Dictionary<int, List<ProcessRow>> childrenByParentId = [];
        List<ProcessRow> roots = [];

        foreach (ProcessRow row in rowsInPidOrder)
        {
            if (parentIds.TryGetValue(row.Id, out int parentId) && runningIds.Contains(parentId))
            {
                if (!childrenByParentId.ContainsKey(parentId))
                {
                    childrenByParentId[parentId] = [];
                }
                childrenByParentId[parentId].Add(row);
            }
            else
            {
                roots.Add(row);
            }
        }

        HashSet<int> placedIds = [];
        int order = 0;

        void Place(ProcessRow row, int depth)
        {
            placedIds.Add(row.Id);
            row.Place(depth, order);
            order++;
            if (childrenByParentId.TryGetValue(row.Id, out List<ProcessRow>? children))
            {
                foreach (ProcessRow child in children)
                {
                    if (!placedIds.Contains(child.Id))
                    {
                        Place(child, depth + 1);
                    }
                }
            }
        }

        foreach (ProcessRow root in roots)
        {
            Place(root, 0);
        }
        foreach (ProcessRow row in rowsInPidOrder)
        {
            if (!placedIds.Contains(row.Id))
            {
                Place(row, 0);
            }
        }
    }
}
