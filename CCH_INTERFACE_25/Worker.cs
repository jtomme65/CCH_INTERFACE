using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace CCH_INTERFACE_25
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IConfiguration _configuration;
        private readonly string _xmlInputPath;
        private readonly string _xmlOutputPath;

        public Worker(ILogger<Worker> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
            _xmlInputPath = _configuration["XmlInputPath"];
            _xmlOutputPath = _configuration["XmlOutputPath"];
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Directory.CreateDirectory(_xmlInputPath);
            Directory.CreateDirectory(_xmlOutputPath);

            while (!stoppingToken.IsCancellationRequested)
            {
                var files = Directory.GetFiles(_xmlInputPath, "*.xml");
                foreach (var file in files)
                {
                    string content = await File.ReadAllTextAsync(file, stoppingToken);
                    _logger.LogInformation("Processing file: {file}\nContent:\n{content}", file, content);

                    var fileName = Path.GetFileName(file);
                    var destPath = Path.Combine(_xmlOutputPath, fileName);
                    await File.WriteAllTextAsync(destPath, content, stoppingToken);

                    File.Delete(file);
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
