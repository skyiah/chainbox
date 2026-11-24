using System;

namespace ChainSee;

/// <summary>
/// LoRa transparent-mode adapter.
/// Forwards raw result bytes or simple frames; no higher-level LoRa protocol.
/// </summary>
public sealed class LoraTransparentAdapter : IDisposable
{
    private readonly SensorState _state;
    // TODO: open serial/USB to LoRa radio module

    public LoraTransparentAdapter(SensorState state)
    {
        _state = state;
        _state.Current.Status |= SensorResult.BitLoraReady;
        _state.Notify();
    }

    /// <summary>
    /// Build a simple transparent payload from the current result.
    /// Format: [seq][queryType][yesNo][enum][timestamp 4 bytes]
    /// </summary>
    public byte[] BuildPayload()
    {
        var s = _state.Current;
        var payload = new byte[9];
        payload[0] = (byte)(s.Sequence & 0xFF);
        payload[1] = (byte)s.QueryType;
        payload[2] = (byte)(s.ResultYesNo & 0xFF);
        payload[3] = (byte)(s.ResultEnum & 0xFF);
        payload[4] = (byte)(s.Timestamp >> 24);
        payload[5] = (byte)(s.Timestamp >> 16);
        payload[6] = (byte)(s.Timestamp >> 8);
        payload[7] = (byte)(s.Timestamp);
        payload[8] = (byte)(s.Status & 0xFF);
        return payload;
    }

    /// <summary>
    /// Call after a result changes if you want to push over LoRa.
    /// </summary>
    public void SendCurrentResult()
    {
        var payload = BuildPayload();
        // TODO: write payload to LoRa radio (transparent mode)
        Console.WriteLine($"[LoRa] TX {BitConverter.ToString(payload)}");
    }

    public void Dispose()
    {
        _state.Current.Status &= unchecked((ushort)~SensorResult.BitLoraReady);
        _state.Notify();
    }
}