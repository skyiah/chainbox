using System;
using System.Threading;
using System.Threading.Tasks;

namespace ChainBox;

/// <summary>
/// Runs constrained VLM queries and writes results into SensorState.
/// </summary>
public sealed class VisionService
{
    private readonly ChainSeeVlm _vlm;
    private readonly SensorState _state;

    public VisionService(ChainSeeVlm vlm, SensorState state)
    {
        _vlm = vlm;
        _state = state;
        _state.Current.Status |= SensorResult.BitVlmReady;
        _state.Notify();
    }

    /// <summary>
    /// Execute the query currently configured in SensorState.
    /// Called when Trigger is written to 1.
    /// </summary>
    public async Task RunQueryAsync(byte[] imageBytes, CancellationToken ct = default)
    {
        var s = _state.Current;
        s.Status |= SensorResult.BitQueryRunning;
        s.Status &= unchecked((ushort)~(SensorResult.BitLastOk | SensorResult.BitLastFailed));
        s.ClearResults();
        _state.Notify();

        try
        {
            if (s.QueryType == 1)
            {
                var result = await _vlm.QueryYesNoAsync(imageBytes, "Is the condition true?", ct);
                s.ResultYesNo = result switch
                {
                    true => 1,
                    false => 0,
                    _ => SensorResult.InvalidResult
                };
            }
            else if (s.QueryType == 2)
            {
                var result = await _vlm.QueryEnumAsync(imageBytes, "How many items are visible?", ct);
                s.ResultEnum = (ushort)(result ?? SensorResult.InvalidResult);
            }

            s.Sequence++;
            s.Timestamp = (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            s.Status |= SensorResult.BitLastOk;
        }
        catch (Exception)
        {
            s.LastError = 1;
            s.Status |= SensorResult.BitLastFailed;
        }
        finally
        {
            s.Status &= unchecked((ushort)~SensorResult.BitQueryRunning);
            s.Trigger = 0;
            s.ImageReady = 0;
            _state.Notify();
        }
    }
}