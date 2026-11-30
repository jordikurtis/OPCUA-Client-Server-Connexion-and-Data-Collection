namespace OPCUA_PROJECT.Api.Models
{
    public class FaultEvent
    {
    public int Id { get; set; }
    public int PlcId { get; set; }
    public string PlcName { get; set; } = "";
    public int VariableId { get; set; }
    public string VariableName { get; set; } = "";


    public string FaultCode { get; set; } = "";
    public string Severity { get; set; } = "Error";


    public DateTime OccurredAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime? InProgressAt { get; set; }
    public DateTime? ClearedAt { get; set; }
   

    public int? ClearedBy { get; set; }
    public string? ClearedByUsername { get; set; }

        // Calculé en SQL (voir FaultEventRepository.SelectBase) — même
        // valeur que l'ancien FaultEventService.ComputeStatus, mais
        // désormais calculée une seule fois, à la source, pour que le
        // filtre par statut et la pagination restent cohérents entre eux.
        public string Status { get; set; } = "Offen";
    }
   
}
