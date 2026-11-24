using System;

namespace ChainSee;

/// <summary>
/// Modbus RTU slave adapter.
/// Maps the shared SensorResult onto holding registers 0–9.
/// </summary>
public sealed class ModbusRtuAdapter : IDisposable
{
    private readonly SensorState _state;
    // TODO: inject real serial port / NModbus slave when hardware is available

    public ModbusRtuAdapter(SensorState state)
    {
        _state = state;
        _state.Current.Status |= SensorResult.BitModbusReady;
        _state.Notify();
    }

    /// <summary>
    /// Read holding registers starting at address.
    /// </summary>
    public ushort[] ReadHoldingRegisters(ushort address, ushort count)
    {
        var result = new ushort[count];
        var s = _state.Current;

        for (ushort i = 0; i < count; i++)
        {
            result[i] = (address + i) switch
            {
                0 => s.Status,
                1 => s.LastError,
                2 => s.QueryType,
                3 => s.Trigger,
                4 => s.ResultYesNo,
                5 => s.ResultEnum,
                6 => s.Sequence,
                7 => (ushort)(s.Timestamp >> 16),
                8 => (ushort)(s.Timestamp & 0xFFFF),
                9 => s.ImageReady,
                _ => 0
            };
        }
        return result;
    }

    /// <summary>
    /// Write a single holding register.
    /// </summary>
    public void WriteHoldingRegister(ushort address, ushort value)
    {
        var s = _state.Current;
        switch (address)
        {
            case 2:
                s.QueryType = value;
                break;
            case 3:
                s.Trigger = value;
                break;
            case 9:
                s.ImageReady = value;
                break;
        }
        _state.Notify();
    }

    public void Dispose()
    {
        _state.Current.Status &= unchecked((ushort)~SensorResult.BitModbusReady);
        _state.Notify();
    }
}