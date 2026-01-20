namespace ITE2ToolLib.Models
{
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
