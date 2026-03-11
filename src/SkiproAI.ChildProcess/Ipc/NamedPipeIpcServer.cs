using System.IO.Pipes;
using System.Threading.Tasks;
using StreamJsonRpc;

namespace SkiproAI.ChildProcess.Ipc;

public class NamedPipeIpcServer : IIpcServer
{
    private NamedPipeServerStream? _pipeStream;
    private JsonRpc? _rpc;

    public async Task StartAsync(string pipeName)
    {
        _pipeStream = new NamedPipeServerStream(
            pipeName, 
            PipeDirection.InOut, 
            1, 
            PipeTransmissionMode.Byte, 
            PipeOptions.Asynchronous);

        await _pipeStream.WaitForConnectionAsync();
        
        _rpc = JsonRpc.Attach(_pipeStream, new IpcService());
        _rpc.StartListening();
    }

    public async Task StopAsync()
    {
        if (_rpc != null)
        {
            await _rpc.Completion;
            _rpc.Dispose();
        }
        
        _pipeStream?.Dispose();
    }
}
