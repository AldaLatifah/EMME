using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("MonitoringRepairActivityInstallation")]
public class MonitoringRepairActivityInstallation
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int MonitoringRepairActivityId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public bool Status { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [Required]
    public int UpdatedBy { get; set; }
}
