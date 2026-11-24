using System;

namespace ChainSee;

/// <summary>
/// Shared state container. Protocol adapters and the vision service
/// all read/write this object.
/// </summary>
public sealed class SensorState
{
    public SensorResult Current { get; } = new();

    public event Action? Changed;

    public void Notify() => Changed?.Invoke();

    public void Update(Action<SensorResult> updater)
    {
        updater(Current);
        Notify();
    }
}