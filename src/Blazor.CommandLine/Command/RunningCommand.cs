using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blazor.CommandLine.Command;

public class RunningCommand : IRunningCommand
{
    private readonly List<RunningTask> _tasks = [];
    private event Action<ICommandStatus> Changed;

    public async Task StartCommandAsync(Func<ICommandStatus, Task> action, string maintext = null, string subtext = null)
    {
        using var task = new RunningTask(this, maintext, subtext);
        _tasks.Add(task);
        Notify();
        await action(task);
    }

    public void SubscribeToCommandProgressChanged(Action<ICommandStatus> action) => Changed += action;
    public void UnsubscribeFromCommandProgressChanged(Action<ICommandStatus> action) => Changed -= action;
    private void Notify() => Changed?.Invoke(_tasks.Count == 0 ? null : _tasks[^1]);

    private sealed class RunningTask(RunningCommand owner, string main, string sub) : ICommandStatus
    {
        public double? ProgressValue { get; set { field = value; owner.Notify(); } }
        public double? ProgressMax { get; set { field = value; owner.Notify(); } }
        public string Maintext { get; set { field = value; owner.Notify(); } } = main;
        public string Subtext { get; set { field = value; owner.Notify(); } } = sub;
        public Exception Exception { get; set { field = value; owner.Notify(); } }

        public void DismissException()
        {
            if (Exception != null) Dispose();
        }

        public void Dispose()
        {
            if (owner._tasks.Remove(this)) owner.Notify();
        }
    }
}
