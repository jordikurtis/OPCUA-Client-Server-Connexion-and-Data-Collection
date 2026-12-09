namespace OPCUA_PROJECT.Api.Models
{
    public class MonitoredVariable
    {
        public int Id { get; set; }

        public int PlcId { get; set; }

        // Dénormalisé en lecture seule via JOIN sur plc_configs — jamais
        // écrit directement.
        public string PlcName { get; set; } = "";

        public int? GroupId { get; set; }

        public string NodeName { get; set; } = "";

        public string VariableName { get; set; } = "";

        public string NodeId { get; set; } = "";

        public string DataType { get; set; } = "";

        public bool Enabled { get; set; }

        // Marque cette variable comme déclencheur de fault_events côté
        // collecteur (voir FaultEventService, OPCUA_PROJECT).
        public bool IsFaultIndicator { get; set; }
    }
}
