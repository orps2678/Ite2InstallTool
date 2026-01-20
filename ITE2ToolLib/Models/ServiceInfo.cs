using System;

namespace ITE2ToolLib.Models
{
    public class ServiceInfo
    {
        public string ServiceName { get; set; }
        public string Version { get; set; }
        public string Status { get; set; }
        public ServiceStartType StartType { get; set; }
        public DateTime? LastWriteTime { get; set; }
        public string InstallPath { get; set; }
    }
}
