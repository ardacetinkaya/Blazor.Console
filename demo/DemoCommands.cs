using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Blazor.CommandLine;
using Blazor.CommandLine.Command;

namespace BlazorConsoleDemo;

internal sealed class DemoState
{
    public int TtlSeconds { get; set; } = 60;
    public HashSet<string> Cache { get; } = ["users", "products", "orders"];
}

internal sealed class StatusCommand(DemoState state) : BaseCommand("status", "Show cache contents and lifetime.")
{
    protected override bool Execute(ConsoleOut console, params KeyValuePair<string, string>[] options)
    {
        console.Write($"Cache lifetime: {state.TtlSeconds}s");
        console.Write($"Cached endpoints ({state.Cache.Count}): {string.Join(", ", state.Cache)}");
        return true;
    }
}

internal sealed class ConfigCommand : BaseCommand
{
    private readonly DemoState _state;

    public ConfigCommand(DemoState state) : base("config", "Set the sandbox cache lifetime.")
    {
        _state = state;
        AddOption("ttl", "Lifetime in seconds (1–3600).");
    }

    protected override bool Execute(ConsoleOut console, params KeyValuePair<string, string>[] options)
    {
        if (!int.TryParse(options.FirstOrDefault(o => o.Key == "ttl").Value, out var seconds)
            || seconds is < 1 or > 3600)
        {
            console.Write("Provide --ttl with a whole number from 1 to 3600.", isError: true);
            return false;
        }

        _state.TtlSeconds = seconds;
        console.Write($"Cache lifetime updated to {seconds}s.");
        return true;
    }
}

internal sealed class LongCommand() : BaseCommand("lng", "Simulate a long-running maintenance task.", longRunning: true)
{
    protected override async Task<bool> ExecuteAsync(ConsoleOut console, CancellationToken token,
        params KeyValuePair<string, string>[] options)
    {
        await Task.Delay(5000, token);
        console.Write("Maintenance completed.");
        return true;
    }
}

internal sealed class CacheCommand : BaseCommand
{
    private readonly DemoState _state;

    public CacheCommand(DemoState state) : base("cache", "Clear or warm the sandbox cache.", longRunning: true)
    {
        _state = state;
        UseArguments("clear or warm");
    }

    protected override async Task<bool> ExecuteAsync(ConsoleOut console, CancellationToken token,
        params KeyValuePair<string, string>[] options)
    {
        switch (console.Arguments)
        {
            case ["clear"]:
                _state.Cache.Clear();
                console.Write("Cache cleared.");
                return true;
            case ["warm"]:
                string[] endpoints = ["users", "products", "orders", "reports", "inventory"];
                for (int i = 0; i < endpoints.Length; i++)
                {
                    await Task.Delay(900, token);
                    _state.Cache.Add(endpoints[i]);
                    console.Write($"[{i + 1}/{endpoints.Length}] Cached /{endpoints[i]}");
                }
                return true;
            default:
                console.Write("Usage: cache clear | cache warm", isError: true);
                return false;
        }
    }
}
