namespace OPCUA_PROJECT.Api.DTOs
{
    public class FaultEventDto
    {

        public int Id { get; set; }
        public int PlcId { get; set; }
        public string PlcName { get; set; } = "";
        public int VariableId { get; set; }
        public string VariableName { get; set; } = "";
        public string FaultCode { get; set; } = "";
        public string Severity { get; set; } = "";
        public DateTime OccurredAt { get; set; }
        public DateTime? AcknowledgedAt { get; set; }
        public DateTime? InProgressAt { get; set; }
        public DateTime? ClearedAt { get; set; }
        public string? ClearedByUsername { get; set; }
        // Calculé côté service — "Offen" | "Quittiert" | "In Bearbeitung" | "Erledigt"
        public string Status { get; set; } = "Offen";
    }

    /*
    public int Id { get; set; }
    public int PlcId { get; set; }
    public string PlcName { get; set; } = "";
    public int VariableId { get; set; }
    public string VariableName { get; set; } = "";
    public string FaultCode { get; set; } = "";
    public string Severity { get; set; } = "";
    public DateTime OccurredAt { get; set; }
    public DateTime? ClearedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }

    // Pratique côté frontend : pas besoin de recalculer ClearedAt == null
    public bool IsActive => ClearedAt == null;
    */
}

