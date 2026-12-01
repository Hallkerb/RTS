using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class SpawnerManager : NetworkBehaviour
{
    public static SpawnerManager Instance;

    private Dictionary<uint, Entity> _entitiesByNetId;

    public event Action<GameObject> OnSpawn;

    void Awake()
    {
        Instance = this;

        if (isServer)
            _entitiesByNetId = new Dictionary<uint, Entity>();
    }

    [Server]
    public Entity Spawn(Entity entity, Vector2 position, Quaternion quaternion, int playerID, NetworkConnectionToClient conn)
    {
        Entity obj = ObjectPooler.Instance.Get(entity.gameObject, position, quaternion).GetComponent<Entity>();
        obj.Initialize(playerID);
        NetworkServer.Spawn(obj.gameObject, conn);

        OnSpawn?.Invoke(obj.gameObject);

        return obj;
    }

    [Server]
    public Entity Spawn(Entity entity, Vector2 position, Quaternion quaternion, NetworkConnectionToClient conn)
    {
        GameObject obj = ObjectPooler.Instance.Get(entity.gameObject, position, quaternion);
        NetworkServer.Spawn(obj, conn);

        OnSpawn?.Invoke(obj);

        return obj.GetComponent<Entity>();
    }

    [Server]
    public Entity Spawn(Entity entity, Vector2 position, Quaternion quaternion)
    {
        GameObject obj = ObjectPooler.Instance.Get(entity.gameObject, position, quaternion);
        NetworkServer.Spawn(obj);

        OnSpawn?.Invoke(obj);

        return obj.GetComponent<Entity>();
    }

    [Server]
    public void Register(Entity entity)
    {
        if (entity == null || entity.netId == 0)
            return;

        _entitiesByNetId[entity.netId] = entity;
    }

    [Server]
    public void Unregister(Entity entity)
    {
        if (entity == null)
            return;

        _entitiesByNetId.Remove(entity.netId);
    }

    [Server]
    public bool TryGet(uint netId, out Entity entity)
    {
        return _entitiesByNetId.TryGetValue(netId, out entity) && entity != null;
    }

    [Server]
    public void Clear()
    {
        _entitiesByNetId.Clear();
    }
}
