namespace ChainBox;

/// <summary>
/// Protocol-agnostic sensor result model.
/// Single source of truth for all protocol adapters.
/// </summary>
public sealed class SensorResult
{
    public ushort Status { get; set; }
    public ushort LastError { get; set; }
    public ushort QueryType { get; set; }       // 0 = idle, 1 = yes/no, 2 = enum
    public ushort Trigger { get; set; }         // write 1 to run a query
    public ushort ResultYesNo { get; set; }     // 0 = NO, 1 = YES, 65535 = invalid
    public ushort ResultEnum { get; set; }      // integer result, 65535 = invalid
    public ushort Sequence { get; set; }
    public uint   Timestamp { get; set; }       // Unix timestamp (seconds)
    public ushort ImageReady { get; set; }

    // Status bit flags
    public const ushort BitVlmReady      = 1 << 0;
    public const ushort BitCameraReady   = 1 << 1;
    public const ushort BitQueryRunning  = 1 << 2;
    public const ushort BitLastOk        = 1 << 3;
    public const ushort BitLastFailed    = 1 << 4;
    public const ushort BitModbusReady   = 1 << 5;
    public const ushort BitLoraReady     = 1 << 6;
    public const ushort BitCanReady      = 1 << 7;
    public const ushort BitZigbeeReady   = 1 << 8;
    public const ushort BitModbusTcpReady = 1 << 9;

    public const ushort InvalidResult = 65535;

    public void ClearResults()
    {
        ResultYesNo = InvalidResult;
        ResultEnum = InvalidResult;
        LastError = 0;
    }
}
