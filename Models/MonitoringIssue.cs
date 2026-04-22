using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("MonitoringIssue")]
public class MonitoringIssue
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int EquipmentMappingId { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;
    public string? AttachmentPath { get; set; }

    [Required]
    public bool Status { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [Required]
    public int UpdatedBy { get; set; }

    public int? ClosedBy { get; set; }
}
