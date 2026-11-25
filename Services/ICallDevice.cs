namespace QueueSystem.Services;

// Abstraction for the external "Now Serving" staff-call device (Marvel unit
// with an LCD). The real integration depends on the device SDK/driver, which
// the client is checking for. Until the exact model and SDK are known, the
// built-in display page covers the same job visually.
//
// When the SDK arrives: implement this interface against its DLL/serial/UDP
// protocol, register it in Program.cs instead of NullCallDevice, and the rest
// of the app stays unchanged.
public interface ICallDevice
{
    Task ShowNumberAsync(string ticketCode, string counterName);
}

public class NullCallDevice : ICallDevice
{
    private readonly ILogger<NullCallDevice> _logger;

    public NullCallDevice(ILogger<NullCallDevice> logger)
    {
        _logger = logger;
    }

    public Task ShowNumberAsync(string ticketCode, string counterName)
    {
        _logger.LogInformation("Call device (not connected): {Code} -> {Counter}", ticketCode, counterName);
        return Task.CompletedTask;
    }
}
