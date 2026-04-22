using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("EquipmentMapping")]
public class EquipmentMapping
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public int UnitAreaId { get; set; }

    [Required]
    public int EquipmentTypeId { get; set; }

    [Required]
    [MaxLength(200)]
    public string TagNumber { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public int CriticalRating { get; set; }

    [Required]
    public decimal Progress { get; set; }

    [Required]
    public int Status { get; set; }

    [Required]
    public bool IsFinalApprove { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [Required]
    public int UpdatedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
}
