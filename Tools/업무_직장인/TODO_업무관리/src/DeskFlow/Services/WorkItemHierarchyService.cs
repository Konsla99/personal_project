using DeskFlow.Models;

namespace DeskFlow.Services;

public static class WorkItemHierarchyService
{
    public static bool CanReparent(IReadOnlyCollection<WorkItem> items, Guid itemId, Guid parentId)
    {
        ArgumentNullException.ThrowIfNull(items);

        var item = items.FirstOrDefault(candidate => candidate.Id == itemId);
        if (item is null || itemId == parentId || item.ParentId == parentId
            || items.All(candidate => candidate.Id != parentId))
            return false;

        var childrenByParent = new Dictionary<Guid, List<Guid>>();
        foreach (var candidate in items)
        {
            if (candidate.ParentId is not Guid existingParentId)
                continue;

            if (!childrenByParent.TryGetValue(existingParentId, out var children))
                childrenByParent[existingParentId] = children = [];
            children.Add(candidate.Id);
        }

        var visited = new HashSet<Guid> { itemId };
        var pending = new Stack<Guid>();
        pending.Push(itemId);
        while (pending.TryPop(out var currentId))
        {
            if (!childrenByParent.TryGetValue(currentId, out var children))
                continue;

            foreach (var childId in children)
            {
                if (childId == parentId)
                    return false;
                if (visited.Add(childId))
                    pending.Push(childId);
            }
        }

        return true;
    }

    public static IReadOnlyList<WorkItem> GetDepthEligibleItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        int maxDepth)
    {
        ArgumentNullException.ThrowIfNull(allItems);
        ArgumentNullException.ThrowIfNull(filteredItems);

        var byId = allItems.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var cycleIds = FindCycleIds(byId);
        var depths = FindStoredDepths(byId, cycleIds);
        var normalizedDepth = NormalizeDepth(maxDepth);
        var seen = new HashSet<Guid>();

        return filteredItems
            .Where(item => seen.Add(item.Id)
                && byId.ContainsKey(item.Id)
                && (normalizedDepth == -1 || depths[item.Id] <= normalizedDepth))
            .Select(item => byId[item.Id])
            .ToList();
    }

    public static IReadOnlyList<WorkItemViewNode> BuildViewTree(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        int maxDepth,
        IReadOnlySet<Guid> expandedIds)
    {
        ArgumentNullException.ThrowIfNull(allItems);
        ArgumentNullException.ThrowIfNull(filteredItems);
        ArgumentNullException.ThrowIfNull(expandedIds);

        var normalizedDepth = NormalizeDepth(maxDepth);
        var byId = allItems.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var eligibleItems = GetDepthEligibleItems(allItems, filteredItems, normalizedDepth);
        var viewItems = eligibleItems.ToList();
        var viewIds = viewItems.Select(item => item.Id).ToHashSet();

        if (normalizedDepth == 0)
        {
            var rootIds = viewItems.Select(item => item.Id).ToHashSet();
            foreach (var candidate in filteredItems)
            {
                if (candidate.ParentId is not Guid parentId
                    || !rootIds.Contains(parentId)
                    || !byId.TryGetValue(candidate.Id, out var child)
                    || !viewIds.Add(child.Id))
                    continue;

                viewItems.Add(child);
            }
        }

        var viewById = viewItems.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var cycleIds = FindCycleIds(byId);
        var childrenByParent = new Dictionary<Guid, List<WorkItem>>();
        var roots = new List<WorkItem>();

        foreach (var item in viewItems)
        {
            if (item.ParentId is Guid parentId
                && viewById.TryGetValue(parentId, out var parent)
                && !(cycleIds.Contains(item.Id) && cycleIds.Contains(parentId)))
            {
                if (!childrenByParent.TryGetValue(parent.Id, out var children))
                    childrenByParent[parent.Id] = children = [];
                children.Add(item);
            }
            else
            {
                roots.Add(item);
            }
        }

        return roots.Select(root => BuildNode(root, 0, childrenByParent, expandedIds)).ToList();
    }

    public static IReadOnlyList<WorkItemViewNode> FlattenExpandedTree(IReadOnlyList<WorkItemViewNode> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);

        var visibleNodes = new List<WorkItemViewNode>();
        foreach (var root in roots)
            AddExpandedBranch(root, visibleNodes);
        return visibleNodes;
    }

    public static string GetParentPath(Guid itemId, IReadOnlyCollection<WorkItem> allItems)
    {
        ArgumentNullException.ThrowIfNull(allItems);

        return GetParentPath(itemId, BuildItemIndex(allItems));
    }

    public static IReadOnlyDictionary<Guid, string> GetParentPaths(
        IReadOnlyCollection<WorkItem> items,
        IReadOnlyCollection<WorkItem> allItems)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(allItems);

        var byId = BuildItemIndex(allItems);
        return items.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => GetParentPath(group.Key, byId));
    }

    private static string GetParentPath(Guid itemId, IReadOnlyDictionary<Guid, WorkItem> byId)
    {
        if (!byId.TryGetValue(itemId, out var item))
            return string.Empty;

        var path = new List<string>();
        var visited = new HashSet<Guid> { itemId };
        var parentId = item.ParentId;
        while (parentId is Guid id && visited.Add(id) && byId.TryGetValue(id, out var parent))
        {
            if (!string.IsNullOrWhiteSpace(parent.Title))
                path.Add(parent.Title);
            parentId = parent.ParentId;
        }

        path.Reverse();
        return string.Join(" › ", path);
    }

    private static Dictionary<Guid, WorkItem> BuildItemIndex(IEnumerable<WorkItem> items) =>
        items.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());

    public static IReadOnlyList<WorkItem> RebuildChildren(IReadOnlyCollection<WorkItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
            item.Children.Clear();

        var byId = items.GroupBy(item => item.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var cycleIds = FindCycleIds(byId);
        var roots = new List<WorkItem>();

        foreach (var item in items)
        {
            if (item.ParentId is Guid parentId
                && byId.TryGetValue(parentId, out var parent)
                && !(cycleIds.Contains(item.Id) && cycleIds.Contains(parentId)))
            {
                parent.Children.Add(item);
            }
            else
            {
                roots.Add(item);
            }
        }

        var sortedRoots = SortByDueDateAndTitle(roots).ToList();
        SortChildren(sortedRoots);
        return sortedRoots;
    }

    private static HashSet<Guid> FindCycleIds(IReadOnlyDictionary<Guid, WorkItem> byId)
    {
        var cycleIds = new HashSet<Guid>();
        var visited = new HashSet<Guid>();

        foreach (var start in byId.Values)
        {
            if (visited.Contains(start.Id))
                continue;

            var path = new List<Guid>();
            var pathPositions = new Dictionary<Guid, int>();
            var current = start;

            while (true)
            {
                if (pathPositions.TryGetValue(current.Id, out var cycleStart))
                {
                    for (var index = cycleStart; index < path.Count; index++)
                        cycleIds.Add(path[index]);
                    break;
                }

                if (visited.Contains(current.Id))
                    break;

                pathPositions[current.Id] = path.Count;
                path.Add(current.Id);

                if (current.ParentId is not Guid parentId || !byId.TryGetValue(parentId, out var parent))
                    break;

                current = parent;
            }

            foreach (var id in path)
                visited.Add(id);
        }

        return cycleIds;
    }

    private static Dictionary<Guid, int> FindStoredDepths(
        IReadOnlyDictionary<Guid, WorkItem> byId,
        IReadOnlySet<Guid> cycleIds)
    {
        var depths = cycleIds.ToDictionary(id => id, _ => 0);

        foreach (var start in byId.Values)
        {
            if (depths.ContainsKey(start.Id))
                continue;

            var path = new List<Guid>();
            var current = start;
            while (!depths.ContainsKey(current.Id))
            {
                path.Add(current.Id);
                if (current.ParentId is not Guid parentId || !byId.TryGetValue(parentId, out var parent))
                    break;
                current = parent;
            }

            for (var index = path.Count - 1; index >= 0; index--)
            {
                var id = path[index];
                var item = byId[id];
                depths[id] = item.ParentId is Guid parentId && byId.ContainsKey(parentId)
                    ? depths.GetValueOrDefault(parentId) + 1
                    : 0;
            }
        }

        return depths;
    }

    private static WorkItemViewNode BuildNode(
        WorkItem item,
        int depth,
        IReadOnlyDictionary<Guid, List<WorkItem>> childrenByParent,
        IReadOnlySet<Guid> expandedIds)
    {
        var children = childrenByParent.TryGetValue(item.Id, out var directChildren)
            ? SortByDueDateAndTitle(directChildren)
                .Select(child => BuildNode(child, depth + 1, childrenByParent, expandedIds))
                .ToList()
            : [];
        return new WorkItemViewNode(item, depth, children, expandedIds.Contains(item.Id));
    }

    private static void AddExpandedBranch(WorkItemViewNode node, ICollection<WorkItemViewNode> visibleNodes)
    {
        visibleNodes.Add(node);
        if (!node.IsExpanded)
            return;

        foreach (var child in node.Children)
            AddExpandedBranch(child, visibleNodes);
    }

    private static int NormalizeDepth(int maxDepth) => maxDepth is 0 or 1 or 2 or -1 ? maxDepth : 0;

    private static IEnumerable<WorkItem> SortByDueDateAndTitle(IEnumerable<WorkItem> items) =>
        items.OrderBy(item => item.DueDate ?? DateTime.MaxValue)
            .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase);

    private static void SortChildren(IEnumerable<WorkItem> parents)
    {
        foreach (var parent in parents)
        {
            var sortedChildren = SortByDueDateAndTitle(parent.Children).ToList();
            parent.Children.Clear();
            foreach (var child in sortedChildren)
                parent.Children.Add(child);

            SortChildren(sortedChildren);
        }
    }
}
