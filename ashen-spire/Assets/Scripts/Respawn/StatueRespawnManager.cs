using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class StatueRespawnManager : MonoBehaviour
{
    private static StatueRespawnManager instance;
    private static readonly HashSet<IStatueRespawnable> respawnables = new HashSet<IStatueRespawnable>();
    private static readonly Dictionary<IStatueRespawnable, Coroutine> pendingDespawns = new Dictionary<IStatueRespawnable, Coroutine>();

    public static StatueRespawnManager EnsureInstance()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject existing = GameObject.Find(nameof(StatueRespawnManager));
        if (existing != null && existing.TryGetComponent(out StatueRespawnManager manager))
        {
            instance = manager;
            return instance;
        }

        GameObject owner = new GameObject(nameof(StatueRespawnManager));
        instance = owner.AddComponent<StatueRespawnManager>();
        DontDestroyOnLoad(owner);
        return instance;
    }

    public static void Register(IStatueRespawnable respawnable)
    {
        if (respawnable != null)
        {
            respawnables.Add(respawnable);
        }
    }

    public static void Unregister(IStatueRespawnable respawnable)
    {
        if (respawnable != null)
        {
            respawnables.Remove(respawnable);
        }
    }

    public static void DespawnAfterDelay(IStatueRespawnable respawnable, float delay)
    {
        if (respawnable == null)
        {
            return;
        }

        Register(respawnable);
        StatueRespawnManager manager = EnsureInstance();
        if (pendingDespawns.TryGetValue(respawnable, out Coroutine pendingRoutine) && pendingRoutine != null)
        {
            manager.StopCoroutine(pendingRoutine);
        }

        pendingDespawns[respawnable] = manager.StartCoroutine(DespawnRoutine(respawnable, delay));
    }

    public static void RefreshAll()
    {
        StatueRespawnManager manager = EnsureInstance();
        foreach (Coroutine pendingRoutine in pendingDespawns.Values)
        {
            if (pendingRoutine != null)
            {
                manager.StopCoroutine(pendingRoutine);
            }
        }

        pendingDespawns.Clear();

        List<IStatueRespawnable> snapshot = new List<IStatueRespawnable>(respawnables);
        foreach (IStatueRespawnable respawnable in snapshot)
        {
            MonoBehaviour behaviour = respawnable as MonoBehaviour;
            if (behaviour == null)
            {
                respawnables.Remove(respawnable);
                continue;
            }

            if (respawnable.CanRespawnAtStatue)
            {
                respawnable.RespawnFromStatue();
            }
        }
    }

    private static IEnumerator DespawnRoutine(IStatueRespawnable respawnable, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        MonoBehaviour behaviour = respawnable as MonoBehaviour;
        if (behaviour != null && respawnable.CanRespawnAtStatue)
        {
            respawnable.DespawnForStatueRespawn();
        }

        pendingDespawns.Remove(respawnable);
    }
}
