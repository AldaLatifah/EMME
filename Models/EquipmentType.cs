using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("M_Equipment_Type")]
public class EquipmentType
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public int? DisciplineId { get; set; }

    [Required]
    public bool Status { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    [Required]
    public int CreatedBy { get; set; } = 0;

    [Required]
    public int UpdatedBy { get; set; } = 0;

    public DateTime? DeletedAt { get; set; }
}
