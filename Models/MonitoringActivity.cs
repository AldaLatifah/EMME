using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("MonitoringActivity")]
public class MonitoringActivity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public int EquipmentMappingId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Monitoring { get; set; }
    public string? ItemToBeFollowUp { get; set; }
    public string? Description { get; set; }
    public string? Pic { get; set; }

    public string? AttachmentPath { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public int CreatedBy { get; set; }
    public int UpdatedBy { get; set; }
}
