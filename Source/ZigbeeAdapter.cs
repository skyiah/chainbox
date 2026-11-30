using System;

namespace ChainBox;

/// <summary>
/// Zigbee end-device adapter skeleton.
/// </summary>
public sealed class ZigbeeAdapter : IDisposable
{
    private readonly SensorState _state;
    // TODO: open Zigbee radio (USB dongle or module)

    public ZigbeeAdapter(SensorState state)
    {
        _state = state;
        _state.Current.Status |= SensorResult.BitZigbeeReady;
        _state.Notify();
    }

    /// <summary>
    /// Example: report current result as a simple Zigbee payload.
    /// </summary>
    public void ReportResult()
    {
        var s = _state.Current;
        var payload = new byte[]
        {
            (byte)(s.Sequence & 0xFF),
            (byte)s.QueryType,
            (byte)(s.ResultYesNo & 0xFF),
            (byte)(s.ResultEnum & 0xFF)
        };

        // TODO: send via Zigbee radio
        Console.WriteLine($"[Zigbee] Report {BitConverter.ToString(payload)}");
    }

    public void Dispose()
    {
        _state.Current.Status &= unchecked((ushort)~SensorResult.BitZigbeeReady);
        _state.Notify();
    }
}