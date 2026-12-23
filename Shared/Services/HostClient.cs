using FluentFTP;
using Shared.Models.Config;
namespace Shared.Services
{
    /// <summary>
    /// Logger and client for using host by ftp client
    /// </summary>
    public class HostClient
    {
        public HostLogger Logger;
        protected FtpClient client;
  
        protected internal static readonly Dictionary<string, BackupExtension> ExtensionMap =
    new(StringComparer.OrdinalIgnoreCase)
{
    { ".asxcdertgbnj134234fgrty", BackupExtension.dotasxcdertgbnj134234fgrty },
    { ".347ujhwqmsjkth480qekmcx", BackupExtension.dot347ujhwqmsjkth480qekmcx },
    { ".tib", BackupExtension.TIB }
};
        public void SetWorkingDirectory(string path)
        {
            client.SetWorkingDirectory(path);
        }

        private void IsHostValid()
        {
            try
            {
                Logger.Info("Подключение к ftp...");
                client.Connect();
                Logger.Info("Успешно подключено!");
            }
            catch (Exception ex)
            {
                Logger.Error($"Ошибка подключения к хосту {ex.Message}");
                throw new Exception($"Ошибка подключения к хосту");
            }
        }

        public HostClient(FtpClient client, string serviceName)
        {
            this.client = client;
            Logger = new HostLogger(client.Host, serviceName);

            IsHostValid();
        }
    }
}
