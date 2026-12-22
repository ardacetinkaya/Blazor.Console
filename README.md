# Blazor.CommandLine (Blazor.Console)

[![Actions Status](https://github.com/ardacetinkaya/Blazor.Console/workflows/Build/badge.svg)](https://github.com/ardacetinkaya/Blazor.Console/actions)
[![NuGet version (Blzr.Components.CommandLine)](https://img.shields.io/nuget/v/Blzr.Components.CommandLine.svg)](https://www.nuget.org/packages/Blzr.Components.CommandLine/)

Run application maintenance commands from an interactive Blazor Server page. Register C# handlers for operations such as clearing a cache, changing a setting or starting a job. The terminal runs registered commands only.

## Try the demo

With the .NET 11.0.100 SDK installed, run the following from the repository root.

```sh
dotnet run --project demo --no-launch-profile --urls http://127.0.0.1:5187
```

Open [the sandbox](http://127.0.0.1:5187). Click an example to put it in the editor, or paste this batch and press **Run**.

```text
status
config --ttl 120
cache clear
cache warm
status
```

The cache and lifetime setting are in memory for this page. Refresh to reset them. Try stopping the warm-up halfway through and running `status` to see which endpoints were cached.

## Terminal controls

| Action | Control |
| --- | --- |
| Run the whole editor | Enter or Run |
| Add another command | Shift+Enter |
| Edit a previous batch | ↑ on the first line, ↓ on the last line, or History |
| Return to your draft | ↓ past the newest entry |
| Complete a unique command name | Tab after a prefix |
| Empty the editor | Escape |
| Stop an async command | Stop or Ctrl+C with no selection |
| Copy or paste | Native selection and Ctrl/Cmd+C or Ctrl/Cmd+V |
| Copy the transcript | Copy output, with manual selection fallback |
| Clear the transcript | Clear, `clear` or `clr` |
| Erase recall history | History → Forget history |
| Discover commands | `help`, `help config`, `version`, `os` |

Pasting never executes a command. Each nonblank line runs in order. A parse error, false return, error write, exception or cancellation stops the batch. Completed changes remain in place. The editor accepts up to 8 KiB of UTF-8 per submission. History keeps the last 50 submissions in component memory in the browser. Output retains 500 entries by default. Clearing one leaves the other intact.

## Integrate with Blazor Server

Install `Blzr.Components.CommandLine` or use the project reference in the demo to test the local changes before release.

In `Program.cs`, call `builder.Services.AddCommandLine();` before building the app. Add `app.UseCommandLine();` before static files and fallback endpoints. The existing overload accepting the web root still works. Assets are served directly from the assembly. Remove any old generated copies from the host.

Add the stylesheet to the host page. The component imports its JavaScript module automatically.

```html
<link href="Blazor.CommandLine/styles.css" rel="stylesheet" />
```

Pass a list of commands when the component first renders. Set `HistoryLimit="0"` to disable recall. To load an example without running it, call `await terminal.SetInputAsync("status");` on the component reference after it is ready.

```razor
@using Blazor.CommandLine
@using Blazor.CommandLine.Command

<BlazorCommandLine Name="Maintenance" Commands="_commands" HistoryLimit="25" OutputLimit="300" />

@code {
    private readonly List<BaseCommand> _commands = [new MyCustomCommand()];
}
```

**Before deployment**, restrict the page to authorized operators and enforce authorization in the services performing each operation. The demo has no authentication. Commands and results appear in plain text and may be copied, so keep secrets out of both. The parser disables response file expansion. Output is rendered as text, including HTML-like strings.

## Creating Custom Commands

To create a command, inherit from `BaseCommand` and override the `Execute` or `ExecuteAsync` method.

```csharp
using Blazor.CommandLine.Command;
using Blazor.CommandLine;

public class MyCustomCommand : BaseCommand
{
    public MyCustomCommand() : base("my-cmd", "A sample custom command")
    {
        // Define options: becomes --target (or -o1)
        AddOption("target", "Specify the target to operate on");
    }

    protected override bool Execute(ConsoleOut console, params KeyValuePair<string, string>[] options)
    {
        // Retrieve option values
        var target = options.FirstOrDefault(o => o.Key == "target").Value;

        if (string.IsNullOrEmpty(target))
        {
            console.Write("Target is required.", isError: true);
            return false;
        }

        console.Write($"Executing command on target: {target}");
        return true;
    }
}
```

Call `UseArguments("description")` in the constructor for positional arguments and read them from `console.Arguments`. Use double quotes around values with spaces. Options also get aliases such as `-o1`. See [the demo handlers](demo/DemoCommands.cs) for examples with shared application state.

### Async Commands

Pass `longRunning: true` to `BaseCommand` and override `ExecuteAsync`. The terminal shows **Running** and **Stop** even when the handler produces no intermediate output. Try `lng` in the demo for a five-second task or `cache warm` for streaming progress. The next line in a batch waits for the task to finish.

```csharp
public class LongRunningCommand : BaseCommand
{
    public LongRunningCommand() : base("process", "Starts a long process", longRunning: true)
    {
    }

    protected override async Task<bool> ExecuteAsync(ConsoleOut console, CancellationToken ct, params KeyValuePair<string, string>[] options)
    {
        console.Write("Starting process...");
        await Task.Delay(3000, ct); // Simulate work
        console.Write("Process completed successfully!");
        return true;
    }
}
```

Pass the supplied cancellation token through to your service calls. Stop requests are cooperative. Synchronous handlers should finish quickly. Each `console.Write` streams a text entry. Unexpected exceptions are logged on the server and the prompt becomes available again.

## Browser tests

With the demo running at the address above, install Playwright Core and the headless Chromium binary, then run the checks.

```sh
npm install --no-save --package-lock=false playwright-core
npx playwright-core install chromium --only-shell
node tests/terminal.cjs
```

Set `DEMO_URL` or `CHROMIUM_PATH` to use another address or local Chromium executable.

## Contributing

This project was built to solve a specific need, but I'm sure there are many ways it can be improved. If you have ideas for new features, better styling, or bug fixes, I'd really appreciate your help!

Feel free to open an issue to discuss ideas or submit a pull request. Let's make this a much useful tool.

## License

This project is licensed under the MIT License.

