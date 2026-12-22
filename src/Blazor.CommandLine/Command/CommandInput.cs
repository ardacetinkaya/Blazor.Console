using System;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Blazor.CommandLine.Command;

public class Input
{
    public string Text { get; set; }
    public DateTime Time { get; } = DateTime.Now;
}

internal class CommandInput
{
    private readonly RootCommand _root = new("Application commands");
    private readonly ParserConfiguration _parser = new() { ResponseFileTokenReplacer = null };

    public CommandInput()
    {
        AddCommand(new OsCommand());
        AddCommand(new VersionCommand());
    }

    public void AddCommand(BaseCommand command)
    {
        if (!_root.Subcommands.Contains(command.Command))
            _root.Add(command.Command);
    }

    public string[] Names => _root.Subcommands.Select(c => c.Name).Append("help").Append("clear").ToArray();

    public async Task RunAsync(string script, Action<string> echo, Action<string, bool> write,
        Action clear, CancellationToken token)
    {
        using var reader = new StringReader(script);
        while (reader.ReadLine() is { } line)
        {
            token.ThrowIfCancellationRequested();
            var input = line.Trim();
            if (input.Length == 0) continue;
            if (input.Equals("clear", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("clr", StringComparison.OrdinalIgnoreCase))
            {
                clear();
                continue;
            }

            echo(input);
            if (input.Equals("help", StringComparison.OrdinalIgnoreCase))
                input = "--help";
            else if (input.StartsWith("help ", StringComparison.OrdinalIgnoreCase))
                input = input[5..].Trim() + " --help";

            var result = _root.Parse(input, _parser);
            if (result.Errors.Count > 0)
            {
                foreach (var error in result.Errors)
                    write(error.Message, true);
                write("Run help to list commands.", true);
                return;
            }

            var console = new ConsoleOut { Stream = write };
            var code = await result.InvokeAsync(console, token);
            token.ThrowIfCancellationRequested();
            var output = console.Output.ToString().TrimEnd();
            var errorText = console.Error.ToString().TrimEnd();
            if (output.Length > 0) write(output, false);
            if (errorText.Length > 0) write(errorText, true);
            if (code != 0 || console.HasErrors || errorText.Length > 0)
            {
                if (!console.HasErrors && errorText.Length == 0) write("Command failed.", true);
                return;
            }
        }
    }
}
