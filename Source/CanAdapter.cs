using System;

namespace ChainSee;

/// <summary>
/// CAN / CANopen adapter skeleton.
/// Exposes key result fields as CAN messages or CANopen objects.
/// </summary>
public sealed class CanAdapter : IDisposable
{
    private readonly SensorState _state;
    // TODO: open SocketCAN or USB-CAN interface

    public CanAdapter(SensorState state)
    {
        _state = state;
        _state.Current.Status |= SensorResult.BitCanReady;
        _state.Notify();
    }

    /// <summary>
    /// Example: publish current result as a CAN frame.
    /// ID 0x200 = result frame (customize as needed).
    /// </summary>
    public void PublishResult()
    {
        var s = _state.Current;
        var data = new byte[8];
        data[0] = (byte)(s.Sequence & 0xFF);
        data[1] = (byte)s.QueryType;
        data[2] = (byte)(s.ResultYesNo & 0xFF);
        data[3] = (byte)(s.ResultEnum & 0xFF);
        data[4] = (byte)(s.Status & 0xFF);
        data[5] = (byte)(s.LastError & 0xFF);
        // data[6..7] reserved

        // TODO: send CAN frame with ID 0x200
        Console.WriteLine($"[CAN] TX 0x200 {BitConverter.ToString(data)}");
    }

    public void Dispose()
    {
        _state.Current.Status &= unchecked((ushort)~SensorResult.BitCanReady);
        _state.Notify();
    }
}