using System;
using System.Collections.Generic;

namespace RedDiff.Api.Models
{
    public class Device
    {
        public int DeviceId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string? Tipo { get; set; }
        public string Protocolo { get; set; } = "Telnet"; // Telnet | SSH
        public int Puerto { get; set; } = 23;
        public string? UsernameDev { get; set; }
        public string? PasswordDevEnc { get; set; }       // almacenado cifrado (AES)
        public string? EnablePasswordEnc { get; set; }    // cifrado
        public bool Activo { get; set; } = true;
        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
        public List<Configuration> Configurations { get; set; } = new();
    }
}
