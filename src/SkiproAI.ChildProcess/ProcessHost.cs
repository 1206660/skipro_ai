using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkiproAI.ChildProcess.Ipc;

namespace SkiproAI.ChildProcess;

public class ProcessHost
{
    private readonly IIpcServer _ipcServer;

    public ProcessHost(IIpcServer ipcServer)
    {
        _ipcServer = ipcServer;
    }

    public async Task RunAsync(string[] args)
    {
        // Parse pipe name from arguments
        var pipeName = args.FirstOrDefault() ?? "skiproai_ipc_pipe";
        
        await _ipcServer.StartAsync(pipeName);
        
        // Keep process running until exit signal
        var exitEvent = new ManualResetEventSlim();
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            exitEvent.Set();
        };
        
        exitEvent.Wait();
        
        await _ipcServer.StopAsync();
    }
}
