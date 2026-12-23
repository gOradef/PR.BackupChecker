using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HostLoader = Shared.HostLoader;
using Shared.Models.Config;

namespace WebUi.Pages
{
    public class ServersModel : PageModel
    {
        public required IEnumerable<HostConfig> servers;
        public void OnGet()
        {
            this.servers = HostLoader.LoadCurrentConfig();
        }
    }
}
