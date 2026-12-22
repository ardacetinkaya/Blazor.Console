using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blazor.CommandLine.Command;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Blazor.CommandLine;

public class BlazorCommandLineComponent : ComponentBase, IAsyncDisposable
{
    [Parameter] public string Name { get; set; } = "Terminal";
    [Parameter] public string Description { get; set; }
    [Parameter] public List<BaseCommand> Commands { get; set; } = [];
    [Parameter] public int HistoryLimit { get; set; } = 50;
    [Parameter] public int OutputLimit { get; set; } = 500;
    [Inject] private IJSRuntime JS { get; set; }
    [Inject] private ILogger<BlazorCommandLineComponent> Logger { get; set; }
    [Inject] public IRunningCommand RunningCommand { get; set; }

    protected ElementReference Terminal;
    protected readonly Queue<Entry> Entries = new();
    protected record Entry(string Text, string Kind);
    protected bool Busy => _current != null;
    protected bool Stopping => _current?.IsCancellationRequested == true;
    protected bool Ready { get; private set; }

    private readonly CommandInput _runner = new();
    private CancellationTokenSource _current;
    private DotNetObjectReference<BlazorCommandLineComponent> _reference;
    private IJSObjectReference _module;
    private bool _disposed;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        foreach (var command in Commands) _runner.AddCommand(command);
        _reference = DotNetObjectReference.Create(this);
        try
        {
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Blazor.CommandLine/terminal.js");
            if (_disposed)
            {
                await _module.DisposeAsync();
                return;
            }
            await _module.InvokeVoidAsync("attach", Terminal, _reference, _runner.Names, Math.Max(0, HistoryLimit));
            if (_disposed) return;
            Ready = true;
            StateHasChanged();
        }
        catch (JSDisconnectedException)
        {
            Logger.LogDebug("Browser disconnected during terminal initialization.");
        }
    }

    public async Task SetInputAsync(string text)
    {
        if (!Ready || Busy || _disposed) return;
        try
        {
            await _module.InvokeVoidAsync("setInput", Terminal, text);
        }
        catch (JSDisconnectedException)
        {
            Logger.LogDebug("Browser disconnected while setting terminal input.");
        }
    }

    protected void Clear() => Entries.Clear();
    protected void Cancel() => _current?.Cancel();

    private void Append(string text, string kind)
    {
        if (_disposed) return;
        while (Entries.Count >= Math.Max(1, OutputLimit)) Entries.Dequeue();
        Entries.Enqueue(new Entry(text, kind));
        StateHasChanged();
    }

    [JSInvokable]
    public async Task Run(string script)
    {
        if (!Ready || _disposed || Busy || string.IsNullOrWhiteSpace(script)) return;
        if (System.Text.Encoding.UTF8.GetByteCount(script) > 8192)
        {
            Append("Input exceeds 8 KiB. Split it into smaller batches.", "error");
            return;
        }

        using var source = new CancellationTokenSource();
        _current = source;
        try
        {
            StateHasChanged();
            await RunningCommand.StartCommandAsync(status => _runner.RunAsync(script,
                line => Append($"{DateTime.Now:HH:mm:ss}  > {line}", "command"),
                (text, error) => _ = InvokeAsync(() => Append(text, error ? "error" : "output")),
                Clear, source.Token), "Running");
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            Append("Cancelled. Remaining commands skipped.", "error");
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Terminal command failed");
            Append("Command failed. Check the application logs.", "error");
        }
        finally
        {
            _current = null;
            if (!_disposed) StateHasChanged();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Cancel();
        _reference?.Dispose();
        if (_module == null) return;
        try { await _module.DisposeAsync(); }
        catch (JSDisconnectedException) { }
    }
}
