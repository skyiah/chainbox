using System;

namespace ChainBox;

/// <summary>
/// Simple coordinator that wires the vision service and all protocol adapters
/// to the shared SensorState.
/// </summary>
public sealed class ChainSeeHost : IDisposable
{
    public SensorState State { get; } = new();
    public VisionService? Vision { get; private set; }

    public ModbusRtuAdapter? ModbusRtu { get; private set; }
    public LoRaAdapter? Lora { get; private set; }
    public CANAdapter? Can { get; private set; }
    public ZigbeeAdapter? Zigbee { get; private set; }

    public void Initialize(ChainSeeVlm vlm)
    {
        Vision = new VisionService(vlm, State);

        ModbusRtu = new ModbusRtuAdapter(State);
        Lora = new LoRaAdapter(State);
        Can = new CANAdapter(State);
        Zigbee = new ZigbeeAdapter(State);

        // Optional: auto-push on change
        State.Changed += () =>
        {
            Lora?.SendCurrentResult();
            Can?.PublishResult();
            Zigbee?.ReportResult();
        };
    }

    public void Dispose()
    {
        ModbusRtu?.Dispose();
        Lora?.Dispose();
        Can?.Dispose();
        Zigbee?.Dispose();
    }
}