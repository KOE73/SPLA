using System;
using SPLA.Domain.Interfaces;
using SPLA.Domain.Models;

namespace SPLA.Domain.Agent;

/// <summary>
/// Ephemeral in-memory <see cref="ITokenUsageStore"/> used when a session has no disk-backed
/// project root bucket (e.g. virtual/in-memory sessions), avoiding writes into workspace directories.
/// </summary>
public sealed class MemoryTokenUsageStore : ITokenUsageStore
{
    private readonly object _gate = new();
    private readonly TokenUsageTotals _total = new();
    private readonly TokenUsageTotals _session = new();

    public TokenUsageTotals Total
    {
        get { lock (_gate) return _total.Clone(); }
    }

    public TokenUsageTotals Session
    {
        get { lock (_gate) return _session.Clone(); }
    }

    public event EventHandler? Changed;

    public void Record(int? promptTokens, int? completionTokens)
    {
        if (promptTokens is null && completionTokens is null) return;

        lock (_gate)
        {
            _total.Add(promptTokens, completionTokens);
            _session.Add(promptTokens, completionTokens);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
