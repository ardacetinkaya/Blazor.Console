using System.Threading.Tasks;
using System.CommandLine;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Blazor.CommandLine.Command;

public abstract class BaseCommand
{
    private Argument<List<string>> _arguments;
    internal System.CommandLine.Command Command { get; }

    protected BaseCommand(string name, string description, bool longRunning = false)
    {
        System.ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Command = new System.CommandLine.Command(name, description);

        if (longRunning)
        {
            Command.SetAction(async (result, token) =>
            {
                var console = Prepare(result);
                return await ExecuteAsync(console, token, GetOptionsValue(result).ToArray()) ? 0 : 1;
            });
        }
        else
        {
            Command.SetAction(result =>
            {
                var console = Prepare(result);
                return Execute(console, GetOptionsValue(result).ToArray()) ? 0 : 1;
            });
        }
    }

    private ConsoleOut Prepare(ParseResult result)
    {
        var console = (ConsoleOut)result.InvocationConfiguration;
        if (_arguments != null)
            console.Arguments = result.GetValue(_arguments) ?? [];
        return console;
    }

    private IEnumerable<KeyValuePair<string, string>> GetOptionsValue(ParseResult context)
    {
        foreach (var option in Command.Options)
        {
            if (option is not Option<string> strOption) continue;

            var optionValue = context.GetValue<string>(strOption);

            if (!string.IsNullOrEmpty(optionValue))
            {
                yield return new KeyValuePair<string, string>(option.Name.Trim('-'), optionValue);
            }
        }
    }

    protected virtual Task<bool> ExecuteAsync(ConsoleOut console, CancellationToken cancellationToken = default,
        params KeyValuePair<string, string>[] options)
    {
        console.Write("ExecuteAsync() is not implemented.", isError: true);
        return Task.FromResult(false);
    }

    protected virtual bool Execute(ConsoleOut console, params KeyValuePair<string, string>[] options)
    {
        console.Write("Execute() is not implemented.", isError: true);
        return false;
    }

    protected void AddOption(string name, string description)
    {
        System.ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = $"--{name.Trim('-')}";
        if (Command.Options.Any(o => o.Name == name))
            throw new System.ArgumentException($"Duplicate option '{name}' in '{Command.Name}'.");

        Command.Add(new Option<string>(name, $"-o{Command.Options.Count + 1}")
        {
            Description = description
        });
    }

    public void UseArguments(string description)
    {
        System.ArgumentException.ThrowIfNullOrWhiteSpace(description);
        _arguments = new Argument<List<string>>("args")
        {
            Description = description,
            Arity = ArgumentArity.ZeroOrMore
        };
        Command.Add(_arguments);
    }
}
