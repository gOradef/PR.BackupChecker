using Shared.Models.Config;

namespace WebUi.Services;
public class ServersService
{
    IEnumerable<HostConfig>? config = null;

    public ServersService()
    {
        config = Shared.HostLoader.LoadCurrentConfig();
    }
}
