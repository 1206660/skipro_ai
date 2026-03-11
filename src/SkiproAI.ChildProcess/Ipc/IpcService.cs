namespace SkiproAI.ChildProcess.Ipc;

public class IpcService
{
    public string Ping()
    {
        return "Pong from child process";
    }

    public int Add(int a, int b)
    {
        return a + b;
    }
}
