using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Native;

namespace ChainSee;

/// <summary>
/// In-process VLM wrapper for ChainSee sensor box.
/// Loads Qwen3-VL (or compatible) GGUF + mmproj once and runs constrained queries.
/// </summary>
public sealed class ChainSeeVlm : IDisposable
{
    private readonly LLamaWeights _model;
    private readonly LLamaContext _context;
    private readonly MtmdWeights _mtmd;
    private readonly InteractiveExecutor _executor;
    private bool _disposed;

    public ChainSeeVlm(string modelPath, string mmprojPath, int contextSize = 4096, int gpuLayers = 0)
    {
        var modelParams = new ModelParams(modelPath)
        {
            ContextSize = (uint)contextSize,
            GpuLayerCount = gpuLayers,
            // Seed = 42
        };

        _model = LLamaWeights.LoadFromFile(modelParams);
        _context = _model.CreateContext(modelParams);

        var mtmdParams = MtmdContextParams.Default();
        mtmdParams.UseGpu = gpuLayers > 0;
        _mtmd = MtmdWeights.LoadFromFile(mmprojPath, _model, mtmdParams);

        _executor = new InteractiveExecutor(_context, _mtmd);
    }

    /// <summary>
    /// Run a constrained vision query. Returns the raw model text.
    /// </summary>
    public async Task<string> QueryAsync(byte[] imageBytes, string prompt, int maxTokens = 16, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // Clear previous images and add the new one
        // _executor.Images.Clear();
        // _executor.Images.Add(imageBytes);

        var inferenceParams = new InferenceParams
        {
            MaxTokens = maxTokens,
            // Temperature = 0.1f,
            AntiPrompts = new List<string> { "\n", "User:", "USER:", "<|im_end|>", "<|endoftext|>" }
        };

        var sb = new StringBuilder();
        await foreach (var token in _executor.InferAsync(prompt, inferenceParams).WithCancellation(ct))
        {
            sb.Append(token);
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// Yes/No query. Returns true/false or null if the answer could not be parsed.
    /// </summary>
    public async Task<bool?> QueryYesNoAsync(byte[] imageBytes, string question, CancellationToken ct = default)
    {
        var prompt = $"""
                      You are a vision sensor. Answer with exactly one word: YES or NO.
                      {question}
                      """;

        var raw = await QueryAsync(imageBytes, prompt, maxTokens: 8, ct);
        return ParseYesNo(raw);
    }

    /// <summary>
    /// Enumeration query. Expects a single integer (1, 2, 3...). Returns null if parsing fails.
    /// </summary>
    public async Task<int?> QueryEnumAsync(byte[] imageBytes, string question, CancellationToken ct = default)
    {
        var prompt = $"""
                      You are a vision sensor. Answer with exactly one integer number and nothing else.
                      {question}
                      """;

        var raw = await QueryAsync(imageBytes, prompt, maxTokens: 8, ct);
        return ParseInteger(raw);
    }

    private static bool? ParseYesNo(string text)
    {
        var cleaned = text.Trim().ToUpperInvariant();
        if (cleaned.StartsWith("YES") || cleaned == "Y") return true;
        if (cleaned.StartsWith("NO") || cleaned == "N") return false;
        return null;
    }

    private static int? ParseInteger(string text)
    {
        var cleaned = text.Trim();
        if (int.TryParse(cleaned, out var value))
            return value;

        // Fallback: extract first integer found
        var digits = new string(cleaned.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out value) ? value : null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // _executor.Dispose();
        _mtmd.Dispose();
        _context.Dispose();
        _model.Dispose();
    }
}