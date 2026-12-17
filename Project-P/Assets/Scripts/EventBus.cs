using System;
using System.Collections.Generic;
using UnityEngine;

public struct EvtStartStage { }

public struct EvtStageReady { }

public struct EvtGameOver
{
    public bool isVictory;
    public string reason;
}

public struct EvtWeaponImpact
{
    public Vector2 pos;
    public float damage;
    public bool isHeavy;
}

public struct EvtFlarePulse
{
    public Vector2 pos;
    public float radius;
}

public struct EvtScannerPulse
{
    public Vector2 pos;
    public float radius;
}

public static class EventBus
{
    private static readonly Dictionary<Type, Delegate> _subscribers = new Dictionary<Type, Delegate>();

    public static void Subscribe<T>(Action<T> handler) where T : struct
    {
        if (handler == null) return;

        Type eventType = typeof(T);
        if (_subscribers.TryGetValue(eventType, out Delegate existing))
        {
            _subscribers[eventType] = Delegate.Combine(existing, handler);
        }
        else
        {
            _subscribers[eventType] = handler;
        }
    }

    public static void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        if (handler == null) return;

        Type eventType = typeof(T);
        if (_subscribers.TryGetValue(eventType, out Delegate existing))
        {
            Delegate updated = Delegate.Remove(existing, handler);
            if (updated == null)
            {
                _subscribers.Remove(eventType);
            }
            else
            {
                _subscribers[eventType] = updated;
            }
        }
    }

    public static void Publish<T>(T evt) where T : struct
    {
        Type eventType = typeof(T);
        if (_subscribers.TryGetValue(eventType, out Delegate existing))
        {
            if (existing is Action<T> callback)
            {
                callback.Invoke(evt);
            }
        }
    }

    public static void ClearAll()
    {
        _subscribers.Clear();
    }
}
