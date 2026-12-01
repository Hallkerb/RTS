using Mirror;
using UnityEngine;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class PlayerUnitsController : NetworkBehaviour
{
    private NavigationManager navigationManager;
    private NavigationLineRenderer navigationLineRenderer;
    private Player player;
    private Grid grid;

    private readonly List<Unit> selectedUnits = new List<Unit>();
    private readonly List<Collider2D> overlapResults = new List<Collider2D>(16);
    private readonly FastPriorityQueue<(Collider2D collider, Entity entity)> colliderQueue = new FastPriorityQueue<(Collider2D collider, Entity entity)>(16);
    private readonly List<Collider2D> _resourceOverlapResults = new List<Collider2D>(16);

    private ContactFilter2D _resourceFilter;
    private ContactFilter2D _filter;

    private static readonly Vector2[] offsets = 
    {
        Vector2.up,
        Vector2.down,
        Vector2.left,
        Vector2.right,
    };

    void Awake()
    {
        player = GetComponent<Player>();

        int floorLayer = 1 << 3; // 3 - Floor
        int unitLayer = 1 << 6; // 6 - Units
        int buildingLayer = 1 << 7; // 7 - Buildings
        int constructionLayer = 1 << 8; // 8 - Constructions
        int resourceLayer = 1 << 13; // 13 - Resources

        int combinedLayerMask = floorLayer | unitLayer | buildingLayer | constructionLayer | resourceLayer;

        _filter = new ContactFilter2D
        {
            useLayerMask = true,
            useTriggers = true,
            layerMask = combinedLayerMask
        };

        _resourceFilter = new ContactFilter2D
        {
            useLayerMask = true,
            useTriggers = true,
            layerMask = resourceLayer
        };
    }

    void Start()
    {
        navigationManager = NavigationManager.Instance;
        navigationLineRenderer = NavigationLineRenderer.Instance;
        grid = Grid.Instance;

        if (navigationLineRenderer != null)
            navigationLineRenderer.Initialize(player);
    }

    private void SetSelectedUnits(IReadOnlyList<uint> selectedUnitsID)
    {
        if (selectedUnitsID == null) return;

        selectedUnits.Clear();

        for (int i = 0; i < selectedUnitsID.Count; i++)
        {
            if (SpawnerManager.Instance.TryGet(selectedUnitsID[i], out Entity entity))
            {
                Unit unit = entity as Unit;

                if (unit == null || unit.netIdentity == null || unit.netIdentity.connectionToClient != connectionToClient)
                    continue;

                selectedUnits.Add(entity as Unit);
            }
        }
    }

    [Command]
    public void CmdSetUnitsTasks(List<uint> selectedUnitsID, Vector2 targetPosition) => SetUnitsTask(selectedUnitsID, targetPosition);

    [Server]
    public void SetUnitsTask(IReadOnlyList<uint> selectedUnitsID, Vector2 targetPosition)
    {
        SetSelectedUnits(selectedUnitsID);

        if (selectedUnits.Count > 0)
        {
            var sortedEl = GetHit(targetPosition);

            if (sortedEl.collider != null)
            {
                switch (sortedEl.collider.gameObject)
                {
                    case GameObject go when sortedEl.entity != null:
                        Entity target = sortedEl.entity;
                        Vector2 targetPos = target.transform.position;

                        if (target.PlayerID >= 0 && target.PlayerID != player.ID)
                            AssignTaskToUnits(selectedUnits, target, targetPos, unit => {if (unit is IAttackable attackable) attackable.SetAttackTask(target, false);});
                        else if (target.TryGetComponent(out BuildingPhantom construct))
                            SetUnitsBuilding(selectedUnits, construct, true);
                        else if (target.TryGetComponent(out Resource resource))
                        {
                            if (resource.Type == ResourceType.Materials)
                                target = GetAccessibleResource(resource, sortedEl.collider, selectedUnits[0].transform.position);

                            AssignTaskToUnits(selectedUnits, target, targetPos, unit => {if (unit is IHarvester harvester) harvester.SetHarvestTask(target, false);});
                        }
                        else
                            _ = navigationManager.SetNavigationAsync(selectedUnits, target, targetPosition, player.ID);
                        break;
                    default:
                            _ = navigationManager.SetNavigationAsync(selectedUnits, null, targetPosition, player.ID);
                        break;
                }
            }
        }
    }

    [Server]
    private void AssignTaskToUnits(IReadOnlyList<Unit> unitChoose, Entity target, Vector2 targetPosition, Action<Unit> taskAssigner, bool resetTasks = true)
    {
        if (resetTasks)
            _ = navigationManager.SetNavigationAsync(unitChoose, target, targetPosition, player.ID, resetTasks);

        foreach (Unit unit in unitChoose)
        {
            taskAssigner(unit);
        }
    }

    [Server]
    public void SetUnitsBuilding(IReadOnlyList<Unit> unitChoose, BuildingPhantom construct, bool resetTasks = false)
    {
        AssignTaskToUnits(unitChoose, construct, construct.transform.position, unit => {if (unit is IBuilder builder) builder.SetBuildTask(construct, false);}, resetTasks);
    }

    [Server]
    public void SetUnitsBuilding(IReadOnlyList<uint> selectedUnitsID, BuildingPhantom construct, bool resetTasks = false)
    {
        SetSelectedUnits(selectedUnitsID);

        AssignTaskToUnits(selectedUnits, construct, construct.transform.position, unit => {if (unit is IBuilder builder) builder.SetBuildTask(construct, false);}, resetTasks);
    }

    [Server]
    public Entity GetAccessibleResource(Resource resource, Collider2D resourceCollider, Vector3 unitPos)
    {
        if (IsResourceAccessible(resource.transform, resourceCollider, resource.transform.position, resource.Shape))
            return resource;

        var circle = resourceCollider as CircleCollider2D;

        if (circle == null)
            return null;

        float stepSize = circle.radius * 3 * resource.transform.lossyScale.x;
        Vector3 direction = (unitPos - resource.transform.position).normalized;
        float maxDistance = Vector3.Distance(resource.transform.position, unitPos);

        for (float currentDist = 0; currentDist < maxDistance; currentDist += stepSize)
        {
            Vector2 checkPoint = resource.transform.position + direction * currentDist;

            int hitCount = Physics2D.OverlapCircle(checkPoint, stepSize, _resourceFilter, _resourceOverlapResults);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _resourceOverlapResults[i];

                if (hit.TryGetComponent<Resource>(out var currentResource) && currentResource.Type == ResourceType.Materials)
                {
                    if (IsResourceAccessible(currentResource.transform, hit, currentResource.transform.position, currentResource.Shape))
                        return currentResource;
                }
            }
        }

        return null;
    }

    [Server]
    private bool IsResourceAccessible(Transform resourceTransform, Collider2D resourceCollider, Vector2 resourcePos, EntityShape resourceShape)
    {
        var circle = resourceCollider as CircleCollider2D;
        Vector2 resourceSize = new Vector2(circle.radius * 2 * resourceTransform.lossyScale.x, circle.radius * 2 * resourceTransform.lossyScale.y);

        for(int i = 0; i < offsets.Length; i++)
        {
            Vector2 offset = resourcePos + offsets[i] * resourceSize / 2 + offsets[i] * grid.GetUnitRadius(0) + offsets[i] * grid.GetGridSize();

            Node node = NavigationHelper.GetNode(grid, grid.GridSizeX, grid.GridSizeY, grid.GetGridSize(), offset);

            if (node.IsSizeClear[0])
                return true;
        }

        return false;
    }

    public (Collider2D collider, Entity entity) GetHit(Vector2 worldPoint)
    {
        colliderQueue.Clear();

        int count = Physics2D.OverlapPoint(worldPoint, _filter, overlapResults);
        if (count == 0)
            return (null, null);

        for (int i = 0; i < count; i++)
        {
            Collider2D col = overlapResults[i];
            var res = GetPriority(col);
            colliderQueue.Enqueue(res.cost, (col, res.entity));
        }

        if (colliderQueue.Count > 0)
        {
            var (_, obj) = colliderQueue.Dequeue();
            return obj;
        }

        return (null, null);
    }

    private (float cost, Entity entity) GetPriority(Collider2D col)
    {
        bool isEnemyEntity = col.TryGetComponent(out Entity target) && target.PlayerID != player.ID;
        int layer = col.gameObject.layer;

        float priority = 0f;
        priority += isEnemyEntity ? 0f : 1000f;
        priority += (layer == 8) ? 0f : 100f;
        priority += (layer == 13) ? 0f : 10f;
        priority += (layer == 3) ? 0f : 1f;

        return (priority, target);
    }

    public override void OnStopServer()
    {
        base.OnStopServer();

        DisposeNavigationManager();
    }

    public void DisposeNavigationManager()
    {
        if (navigationManager != null)
            navigationManager.Dispose();
    }
}