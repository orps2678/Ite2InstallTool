using System;

namespace Ite2InstallTool
{
    public class DllInfo
    {
        public string FileName { get; set; }
        public string Version { get; set; }
        public DateTime ReleaseDate { get; set; }
        public string FilePath { get; set; }
    }

    public enum ServiceStartType
    {
        Auto,
        Manual,
        Disabled
    }

    public class ServiceInfo
    {
        public string ServiceName { get; set; }
        public string Version { get; set; }
        public string Status { get; set; }
        public ServiceStartType StartType { get; set; }
        public DateTime? LastWriteTime { get; set; } // 新增最後修改時間欄位
        public string InstallPath { get; set; }
    }

    public class IISInfo
    {
        public string Type { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string Binding { get; set; }
        public string AppPool { get; set; }
        public string Version { get; set; }
        public string PhysicalPath { get; set; }
    }

    public class FirewallRuleInfo
    {
        public bool Apply { get; set; }
        public string Name { get; set; }
        public string Direction { get; set; }
        public string Action { get; set; }
        public string Profile { get; set; }
        public string LocalPort { get; set; }
        public string RemotePort { get; set; }
        public string Protocol { get; set; }
        public string CompareResult { get; set; }
        // 進階欄位
        public bool? Enabled { get; set; }
        public string Group { get; set; }
        public string Description { get; set; }
        public string Program { get; set; }
        public string Service { get; set; }
        public string LocalAddress { get; set; }
        public string RemoteAddress { get; set; }
        public string InterfaceType { get; set; }
        public string EdgeTraversal { get; set; }
    }
}
