using System.Threading.Tasks;

namespace SkiproAI.ChildProcess.Ipc;

public interface IIpcServer
{
    Task StartAsync(string pipeName);
    Task StopAsync();
}
