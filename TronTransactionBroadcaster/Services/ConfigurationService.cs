using System.IO;
using Newtonsoft.Json;
using TronTransactionBroadcaster.Models;

namespace TronTransactionBroadcaster.Services
{
    /// <summary>
    /// Service for managing application configuration
    /// </summary>
    public class ConfigurationService
    {
        private const string ConfigFileName = "appsettings.json";
        private AppConfiguration? _configuration;
        private readonly string _configFilePath;

        public ConfigurationService()
        {
            // Look for config file in the application directory
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            _configFilePath = Path.Combine(appDirectory, ConfigFileName);
            
            // If not found in app directory, look in the project root (for development)
            if (!File.Exists(_configFilePath))
            {
                var projectRoot = Path.Combine(appDirectory, "..", "..", "..", "..");
                var projectConfigPath = Path.Combine(projectRoot, ConfigFileName);
                if (File.Exists(projectConfigPath))
                {
                    _configFilePath = Path.GetFullPath(projectConfigPath);
                }
            }
        }

        /// <summary>
        /// Gets the current configuration, loading it if necessary
        /// </summary>
        public AppConfiguration GetConfiguration()
        {
            if (_configuration == null)
            {
                LoadConfiguration();
            }
            return _configuration ?? new AppConfiguration();
        }

        /// <summary>
        /// Loads configuration from the JSON file
        /// </summary>
        private void LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    var json = File.ReadAllText(_configFilePath);
                    _configuration = JsonConvert.DeserializeObject<AppConfiguration>(json);
                }
                
                // If configuration is null or file doesn't exist, use defaults
                _configuration ??= new AppConfiguration();
            }
            catch (Exception ex)
            {
                // If there's an error loading config, use defaults and log the error
                _configuration = new AppConfiguration();
                System.Diagnostics.Debug.WriteLine($"Error loading configuration: {ex.Message}");
            }
        }

        /// <summary>
        /// Saves the current configuration to the JSON file
        /// </summary>
        public void SaveConfiguration(AppConfiguration configuration)
        {
            try
            {
                _configuration = configuration;
                var json = JsonConvert.SerializeObject(configuration, Formatting.Indented);
                
                // Ensure the directory exists
                var directory = Path.GetDirectoryName(_configFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                
                File.WriteAllText(_configFilePath, json);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to save configuration: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Gets the path to the configuration file
        /// </summary>
        public string GetConfigFilePath()
        {
            return _configFilePath;
        }

        /// <summary>
        /// Checks if the configuration file exists
        /// </summary>
        public bool ConfigFileExists()
        {
            return File.Exists(_configFilePath);
        }
    }
}
