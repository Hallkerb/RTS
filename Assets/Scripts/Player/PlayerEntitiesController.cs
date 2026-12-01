using UnityEngine;
using Mirror;
using System.Collections.Generic;

public class PlayerEntitiesController : NetworkBehaviour
{
    private readonly List<Entity> selectedEntities = new List<Entity>();

    public void DeleteEntity(List<uint> selectedUnitsNetIds, List<uint> selectedBuildingsNetIds, List<uint> selectedConstructionsNetIds) => CmdDeleteEntity(selectedUnitsNetIds, selectedBuildingsNetIds, selectedConstructionsNetIds);

    private void SetSelectedEntities(IReadOnlyList<uint> selectedEntityIDs)
    {
        if (selectedEntityIDs == null) return;

        for (int i = 0; i < selectedEntityIDs.Count; i++)
        {
            if (SpawnerManager.Instance.TryGet(selectedEntityIDs[i], out Entity entity))
            {
                if (entity == null || entity.netIdentity == null || entity.netIdentity.connectionToClient != connectionToClient)
                    continue;

                selectedEntities.Add(entity);
            }
        }
    }

    [Command]
    private void CmdDeleteEntity(List<uint> selectedUnitsNetIds, List<uint> selectedBuildingsNetIds, List<uint> selectedConstructionsNetIds)
    {
        selectedEntities.Clear();

        SetSelectedEntities(selectedUnitsNetIds);
        SetSelectedEntities(selectedBuildingsNetIds);
        SetSelectedEntities(selectedConstructionsNetIds);

        foreach (var entity in selectedEntities)
            entity.Destruction();
    }
}
