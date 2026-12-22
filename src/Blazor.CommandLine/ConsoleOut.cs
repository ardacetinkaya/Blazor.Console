using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;

namespace Blazor.CommandLine;

public class ConsoleOut : InvocationConfiguration
{
    public event Action<string> OnOutput;
    public IReadOnlyList<string> Arguments { get; internal set; } = [];
    internal bool HasErrors { get; private set; }
    internal Action<string, bool> Stream { get; init; }

    public ConsoleOut()
    {
        Error = new StringWriter();
        Output = new StringWriter();
        EnableDefaultExceptionHandler = false;
        ProcessTerminationTimeout = null;
    }

    public void Write(string value, bool isError = false)
    {
        if (isError) HasErrors = true;
        if (!isError && OnOutput is { } handler)
            handler(value);
        else if (Stream != null)
            Stream(value, isError);
        else
            (isError ? Error : Output).WriteLine(value);
    }
}
