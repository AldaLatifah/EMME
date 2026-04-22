using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("EquipmentMappingActivityNotification")]
public class EquipmentMappingActivityNotification
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int EquipmentMappingActivityId { get; set; }

    [Required]
    public int RecipientRole { get; set; }

    [Required]
    public string Message { get; set; } = string.Empty;

    [Required]
    public bool IsRead { get; set; } = false;

    [Required]
    public bool StatusEmail { get; set; } = false;

    [Required]
    public int CreatedBy { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    [Required]
    public int UpdatedBy { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; }

    [NotMapped]
    public string RecipientRoleText => UserRoles.ToText(RecipientRole);
}

public class Notification
{
    public int Id { get; set; }
    public long NotificationId { get; set; }
    public int MappingId { get; set; }
    public int EquipmentActivityId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public bool Status { get; set; }
}
