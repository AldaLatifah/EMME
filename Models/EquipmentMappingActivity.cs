using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

public enum ActivityStatus
{
    Active = 0,
    WaitingForApproval = 1,
    Reject = 2,
    Approved = 3,
    ApproveByManager = 4
}

[Table("EquipmentMappingActivity")]
public class EquipmentMappingActivity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int EquipmentMappingId { get; set; }

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Remark { get; set; }

    [Required]
    public int StatusNyCheck { get; set; }

    [Required]
    public int StatusMapping { get; set; }

    [Required]
    [EnumDataType(typeof(ActivityStatus))]
    public ActivityStatus StatusActivity { get; set; } = ActivityStatus.WaitingForApproval;

    [Required]
    public int StatusReady { get; set; }

    public decimal Progress { get; set; }

    public int CurrentRoleId { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [Required]
    public int UpdatedBy { get; set; }

    public DateTime? MappingStatusUpdatedAt { get; set; }
}
