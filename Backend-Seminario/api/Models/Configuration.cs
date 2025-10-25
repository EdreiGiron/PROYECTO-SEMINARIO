using System;
using System.ComponentModel.DataAnnotations;

namespace RedDiff.Api.Models;

public class Configuration
{
    [Key]
    public int ConfigId { get; set; }

    public int DeviceId { get; set; }
    public Device? Device { get; set; }

    public DateTime FechaCaptura { get; set; } = DateTime.UtcNow;
    public string Contenido { get; set; } = string.Empty;
    public string? HashSha256 { get; set; }
}
