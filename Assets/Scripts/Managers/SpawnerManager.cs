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
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        _entitiesByNetId = new Dictionary<uint, Entity>(2048);
    }

    [Server]
    public Entity Spawn(Entity entity, Vector2 position, Quaternion quaternion, NetworkConnectionToClient conn = null, int playerID = -1)
    {
        Entity obj = ObjectPooler.Instance.Get(entity.gameObject, position, quaternion).GetComponent<Entity>();
        obj.Initialize(playerID);
        NetworkServer.Spawn(obj.gameObject, conn);

        Register(obj);
        obj.OnDeath -= HandleOnDeath;
        obj.OnDeath += HandleOnDeath;

        OnSpawn?.Invoke(obj.gameObject);

        return obj;
    }

    [Server]
    private void HandleOnDeath(Entity entity)
    {
        Unregister(entity);
    }
    
    [Server]
    private void Register(Entity entity)
    {
        _entitiesByNetId[entity.netId] = entity;
    }

    [Server]
    private void Unregister(Entity entity)
    {
        if (entity == null)
            return;

        _entitiesByNetId.Remove(entity.netId);

        entity.OnDeath -= HandleOnDeath;
    }

    [Server]
    public bool TryGet(uint netId, out Entity entity)
    {
        return _entitiesByNetId.TryGetValue(netId, out entity) && entity != null;
    }
}
