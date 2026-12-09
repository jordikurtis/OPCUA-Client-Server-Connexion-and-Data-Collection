namespace OPCUA_PROJECT.Api.DTOs
{
    public class MonitoredVariableCreateDto
    {
        public int PlcId { get; set; }
        public int? GroupId { get; set; }
        public string NodeName { get; set; } = "";
        public string VariableName { get; set; } = "";
        public string NodeId { get; set; } = "";
        public string DataType { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public bool IsFaultIndicator { get; set; } = false;
    }

    // Édition : volontairement PAS de PlcId/GroupId ici — une variable ne
    // change pas de PLC une fois créée.
    public class MonitoredVariableUpdateDto
    {
        public string NodeName { get; set; } = "";
        public string VariableName { get; set; } = "";
        public string NodeId { get; set; } = "";
        public string DataType { get; set; } = "";
        public bool Enabled { get; set; }
        public bool IsFaultIndicator { get; set; }
    }
}
