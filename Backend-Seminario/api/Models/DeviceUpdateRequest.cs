namespace RedDiff.Api.Models
{
    public class DeviceUpdateRequest
    {
        public string? Nombre { get; set; }
        public string? IpAddress { get; set; }
        public string? Tipo { get; set; }       
        public string? Protocolo { get; set; }
        public int? Puerto { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; } 
        public string? Enable { get; set; }         
        public bool? Activo { get; set; }         
    }
}
