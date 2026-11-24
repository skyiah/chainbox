using System;

namespace ChainSee;

/// <summary>
/// Modbus TCP server adapter.
/// Same register map as Modbus RTU (addresses 0–9).
/// </summary>
public sealed class ModbusTcpAdapter : IDisposable
{
    private readonly SensorState _state;
    private readonly int _port;
    // TODO: start NModbus TCP listener when ready

    public ModbusTcpAdapter(SensorState state, int port = 502)
    {
        _state = state;
        _port = port;
        _state.Current.Status |= SensorResult.BitModbusTcpReady;
        _state.Notify();
    }

    public ushort[] ReadHoldingRegisters(ushort address, ushort count)
    {
        // Reuse the same mapping as RTU
        var rtu = new ModbusRtuAdapter(_state);
        try
        {
            return rtu.ReadHoldingRegisters(address, count);
        }
        finally
        {
            /* do not dispose shared state */
        }
    }

    public void WriteHoldingRegister(ushort address, ushort value)
    {
        var rtu = new ModbusRtuAdapter(_state);
        rtu.WriteHoldingRegister(address, value);
    }

    public void Dispose()
    {
        _state.Current.Status &= unchecked((ushort)~SensorResult.BitModbusTcpReady);
        _state.Notify();
    }
}