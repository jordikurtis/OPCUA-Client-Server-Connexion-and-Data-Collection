namespace OPCUA_PROJECT.Api.DTOs
{
    public class PagedResultDto<T>
    {
        // Générique — réutilisé pour Measurements (Historian) et FaultEvents (Störungen)

        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public bool HasMore => (long)Page * PageSize < TotalCount;

    }
}
