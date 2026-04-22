using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;
using System.Text.RegularExpressions;

namespace Velex.Pages.Equipment;

[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class MonitoringDetailModel : BaseAuthModel
{
    private readonly AppDbContext _db;

    public MonitoringDetailModel(AppDbContext db)
    {
        _db = db;
    }

    public List<MonitoringActivity> MonitoringActivities { get; set; } = new();
    public List<MonitoringIssueViewModel> MonitoringIssues { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var account = CurrentUser;

        if (account == null)
        {
            return RedirectToPage("/Account/Login");
        }

        var query =
            from em in _db.EquipmentMappings
            join u in _db.Users on em.CreatedBy equals u.Id
            join ua in _db.UnitAreas on em.UnitAreaId equals ua.Id
            join mau in _db.MAUnitAreas on ua.Id equals mau.UnitAreaId
            join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
            join d in _db.Disciplines on et.DisciplineId equals d.Id
            where em.Id == id && em.IsFinalApprove && em.DeletedAt == null
            select new
            {
                em.Id,
                em.TagNumber,
                em.Status,
                DisciplineId = d.Id,
                MaintenanceAreaId = mau.MaintenanceAreaId
            };

        if (account.Role == UserRoles.STAFF)
        {
            query = query.Where(x =>
                x.MaintenanceAreaId == account.MaintenanceAreaId
            );
        }
        else if (account.Role == UserRoles.SPV || account.Role == UserRoles.SH)
        {
            query = query.Where(x =>
                x.MaintenanceAreaId == account.MaintenanceAreaId
            );
        }

        bool allowRepair = false;
        bool allowActivity = false;
        var equipment = await query.FirstOrDefaultAsync();

        if (equipment == null)
        {
            return RedirectToPage("/Errors/AccessDenied/Index");
        }

        MonitoringActivities = await _db.MonitoringActivities
        .Where(x => x.EquipmentMappingId == id)
        .OrderByDescending(x => x.CreatedAt)
        .Select(x => new MonitoringActivity
        {
            Id = x.Id,
            EquipmentMappingId = x.EquipmentMappingId,
            Name = x.Name ?? "",
            Monitoring = x.Monitoring ?? "",
            ItemToBeFollowUp = x.ItemToBeFollowUp ?? "",
            Description = x.Description ?? "",
            Pic = x.Pic ?? "",
            AttachmentPath = x.AttachmentPath ?? "",
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        })
        .ToListAsync();

        MonitoringIssues = await (
            from issue in _db.MonitoringIssues
            join user in _db.Users on issue.CreatedBy equals user.Id
            where issue.EquipmentMappingId == id
            orderby issue.CreatedAt descending
            select new MonitoringIssueViewModel
            {
                Id = issue.Id,
                EquipmentMappingId = issue.EquipmentMappingId,
                Description = issue.Description,
                Status = issue.Status,
                CreatedAt = issue.CreatedAt,
                CreatedBy = issue.CreatedBy,
                CreatedByName = user.Name
            }
        ).ToListAsync();

        int[] repairStatuses = { 0, 1, 3 };

        allowRepair =
            account.Role.Equals(UserRoles.STAFF) &&
            repairStatuses.Contains(equipment.Status) &&
            account.MaintenanceAreaId == equipment.MaintenanceAreaId &&
            account.DisciplineId == equipment.DisciplineId;

        allowActivity =
            account.Role.Equals(UserRoles.STAFF) &&
            equipment.Status == 2 &&
            account.MaintenanceAreaId == equipment.MaintenanceAreaId &&
            account.DisciplineId == equipment.DisciplineId;

        ViewData["TagNumber"] = equipment.TagNumber;
        ViewData["EquipmentStatus"] = equipment.Status;
        ViewData["AllowRepair"] = allowRepair;
        ViewData["AllowActivity"] = allowActivity;

        return Page();
    }

    public async Task<IActionResult> OnGetGetActivityAsync(int activityId)
    {
        var user = CurrentUser;
        if (user == null)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Unauthorized user"
            });
        }

        var equipmentAccess = await (
            from em in _db.EquipmentMappings
            join ac in _db.MonitoringActivities on em.Id equals ac.EquipmentMappingId
            join ua in _db.UnitAreas on em.UnitAreaId equals ua.Id
            join mau in _db.MAUnitAreas on ua.Id equals mau.UnitAreaId
            join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
            join d in _db.Disciplines on et.DisciplineId equals d.Id
            where ac.Id == activityId && d.Id == user.DisciplineId && mau.MaintenanceAreaId == user.MaintenanceAreaId
            select new
            {
                em.Id,
                DisciplineId = d.Id,
                MaintenanceAreaId = mau.MaintenanceAreaId,
                em.Status
            }
        ).FirstOrDefaultAsync();

        var activity = await (
            from a in _db.MonitoringActivities
            join e in _db.EquipmentMappings
                on a.EquipmentMappingId equals e.Id
            where a.Id == activityId
            select new
            {
                Activity = new MonitoringActivity
                {
                    Id = a.Id,
                    EquipmentMappingId = a.EquipmentMappingId,
                    Name = a.Name ?? "",
                    Monitoring = a.Monitoring ?? "",
                    ItemToBeFollowUp = a.ItemToBeFollowUp ?? "",
                    Description = a.Description ?? "",
                    Pic = a.Pic ?? "",
                    AttachmentPath = a.AttachmentPath ?? "",
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt,
                    CreatedBy = a.CreatedBy,
                    UpdatedBy = a.UpdatedBy
                },
                EquipmentStatus = e.Status
            }
        ).FirstOrDefaultAsync();

        if (activity == null)
            return new JsonResult(null);

        var logs = await _db.MonitoringActivityLogs
            .Where(x => x.MonitoringActivityId == activityId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                x.Note,
                x.CreatedAt
            })
            .ToListAsync();

        bool allowRepair = false;
        bool allowActivity = false;

        if (equipmentAccess != null)
        {
            int[] repairStatuses = { 0, 1, 3 };

            allowRepair =
                user.Role.Equals(UserRoles.STAFF) &&
                repairStatuses.Contains(equipmentAccess.Status) &&
                user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                user.DisciplineId == equipmentAccess.DisciplineId;

            allowActivity =
                user.Role.Equals(UserRoles.STAFF) &&
                equipmentAccess.Status == 2 &&
                user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                user.DisciplineId == equipmentAccess.DisciplineId;
        }

        return new JsonResult(new
        {
            activity = activity.Activity,
            allowRepair,
            allowActivity,
            logs
        });
    }

    public async Task<IActionResult> OnGetGetIssueAsync(int issueId)
    {
        var issue = await _db.MonitoringIssues.FindAsync(issueId);
        if (issue == null) return new JsonResult(null);

        var logs = await _db.MonitoringIssueLogs
            .Where(x => x.MonitoringIssueId == issueId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                x.Note,
                x.CreatedAt
            })
            .ToListAsync();

        return new JsonResult(new { issue, logs });
    }

    public async Task<IActionResult> OnGetIssueListAsync(int id)
    {
        var data = await (from issue in _db.MonitoringIssues
                          join user in _db.Users on issue.CreatedBy equals user.Id
                          where issue.EquipmentMappingId == id
                          orderby issue.CreatedAt descending
                          select new MonitoringIssueViewModel
                          {
                              Id = issue.Id,
                              EquipmentMappingId = issue.EquipmentMappingId,
                              Description = issue.Description,
                              Status = issue.Status,
                              CreatedAt = issue.CreatedAt,
                              ClosedAt = issue.ClosedAt,
                              CreatedBy = issue.CreatedBy,
                              CreatedByName = user.Name
                          }).ToListAsync();

        return new JsonResult(new { data });
    }

    public class DeleteAttachmentRequest
    {
        public int ActivityId { get; set; }
    }
    private static string SanitizeFileName(string originalFileName)
    {

        var fileName = Path.GetFileName(originalFileName);

        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);

        name = Regex.Replace(name, @"[^a-zA-Z0-9._-]", "_");

        return $"{name}{ext}";
    }

    public async Task<IActionResult> OnPostSaveActivityAsync([FromForm] MonitoringActivityInput input)
    {
        try
        {
            var user = CurrentUser;
            if (user == null)
                return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

            if (input.Attachment != null && input.Attachment.Length > 0)
            {
                var allowedExt = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png" };
                var ext = Path.GetExtension(input.Attachment.FileName).ToLower();

                if (!allowedExt.Contains(ext))
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Invalid file type. Allowed: PDF, Word, Excel and images only"
                    });
                }

                if (input.Attachment.Length > 5 * 1024 * 1024)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Maximum file size is 5MB"
                    });
                }
            }

            if (input.Id == 0)
            {
                int count = await _db.MonitoringActivities
                    .CountAsync(x => x.EquipmentMappingId == input.EquipmentMappingId);

                var activity = new MonitoringActivity
                {
                    EquipmentMappingId = input.EquipmentMappingId,
                    Name = $"Monitoring - Visit #{count + 1}",
                    Monitoring = input.Monitoring ?? string.Empty,
                    ItemToBeFollowUp = input.ItemToBeFollowUp ?? string.Empty,
                    Description = input.Description ?? string.Empty,
                    Pic = input.Pic ?? string.Empty,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                };

                _db.MonitoringActivities.Add(activity);
                await _db.SaveChangesAsync();

                if (input.Attachment != null && input.Attachment.Length > 0)
                {
                    var folderPath = Path.Combine(
                        "wwwroot",
                        "uploads",
                        "monitoring",
                        "activities",
                        activity.Id.ToString()
                    );

                    Directory.CreateDirectory(folderPath);

                    var fileName = SanitizeFileName(input.Attachment.FileName);
                    var fullPath = Path.Combine(folderPath, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await input.Attachment.CopyToAsync(stream);
                    }

                    activity.AttachmentPath =
                        $"/uploads/monitoring/activities/{activity.Id}/{fileName}";

                    await _db.SaveChangesAsync();
                }

                _db.MonitoringActivityLogs.Add(new MonitoringActivityLog
                {
                    MonitoringActivityId = activity.Id,
                    Note = $"Activity '{activity.Name}' Created by {user.Name}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                });
            }
            else
            {
                var existing = await _db.MonitoringActivities
                    .FirstOrDefaultAsync(x => x.Id == input.Id);

                if (existing == null)
                    return new JsonResult(new { success = false, message = "Activity not found" });

                existing.Monitoring = input.Monitoring ?? string.Empty;
                existing.ItemToBeFollowUp = input.ItemToBeFollowUp ?? string.Empty;
                existing.Description = input.Description ?? string.Empty;
                existing.Pic = input.Pic ?? string.Empty;
                existing.CreatedAt = input.Date ?? DateTime.UtcNow;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedBy = user.Id;

                if (input.Attachment != null && input.Attachment.Length > 0)
                {
                    var folderPath = Path.Combine(
                        "wwwroot",
                        "uploads",
                        "monitoring",
                        "activities",
                        existing.Id.ToString()
                    );

                    Directory.CreateDirectory(folderPath);

                    if (!string.IsNullOrWhiteSpace(existing.AttachmentPath))
                    {
                        var oldFile = Path.Combine(
                            "wwwroot",
                            existing.AttachmentPath.TrimStart('/')
                        );

                        if (System.IO.File.Exists(oldFile))
                            System.IO.File.Delete(oldFile);
                    }

                    var fileName = SanitizeFileName(input.Attachment.FileName);
                    var fullPath = Path.Combine(folderPath, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await input.Attachment.CopyToAsync(stream);
                    }

                    existing.AttachmentPath =
                        $"/uploads/monitoring/activities/{existing.Id}/{fileName}";
                }

                _db.MonitoringActivityLogs.Add(new MonitoringActivityLog
                {
                    MonitoringActivityId = existing.Id,
                    Note = $"Activity '{existing.Name}' Updated by {user.Name}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                });
            }

            await _db.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = "An error occurred while saving activity",
                error = ex.Message
            });
        }
    }
    public async Task<IActionResult> OnPostSaveIssueAsync([FromForm] MonitoringIssueInput input)
    {
        try
        {
            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Unauthorized account, please re-login."
                });
            }

            if (input.Attachment != null && input.Attachment.Length > 0)
            {
                var allowedExt = new[]
                {
                    ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png"
                };

                var ext = Path.GetExtension(input.Attachment.FileName).ToLower();

                if (!allowedExt.Contains(ext))
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Invalid file type. Allowed: PDF, Word, Excel, and image files only."
                    });
                }

                if (input.Attachment.Length > 5 * 1024 * 1024)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Maximum file size is 5MB."
                    });
                }
            }

            if (input.Id == 0)
            {
                var issue = new MonitoringIssue
                {
                    EquipmentMappingId = input.EquipmentMappingId,
                    Description = input.Description ?? string.Empty,
                    Status = input.Status,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                };

                if (!input.Status)
                {
                    issue.ClosedAt = DateTime.UtcNow;
                    issue.ClosedBy = user.Id;
                }

                _db.MonitoringIssues.Add(issue);
                await _db.SaveChangesAsync();

                if (input.Attachment != null && input.Attachment.Length > 0)
                {
                    var folderPath = Path.Combine(
                        "wwwroot",
                        "uploads",
                        "monitoring",
                        "issues",
                        issue.Id.ToString()
                    );

                    Directory.CreateDirectory(folderPath);

                    var fileName = SanitizeFileName(input.Attachment.FileName);
                    var fullPath = Path.Combine(folderPath, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await input.Attachment.CopyToAsync(stream);
                    }

                    issue.AttachmentPath = $"/uploads/monitoring/issues/{issue.Id}/{fileName}";

                    await _db.SaveChangesAsync();
                }

                _db.MonitoringIssueLogs.Add(new MonitoringIssueLog
                {
                    MonitoringIssueId = issue.Id,
                    Note = $"Issue created by {user.Name}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                });
            }
            else
            {
                var existing = await _db.MonitoringIssues
                    .FirstOrDefaultAsync(x => x.Id == input.Id);

                if (existing == null)
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Issue not found."
                    });
                }

                existing.Description = input.Description ?? string.Empty;

                if (existing.Status && !input.Status)
                {
                    existing.ClosedAt = DateTime.UtcNow;
                    existing.ClosedBy = user.Id;
                }
                else if (!existing.Status && input.Status)
                {
                    existing.ClosedAt = null;
                    existing.ClosedBy = null;
                }

                existing.Status = input.Status;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedBy = user.Id;

                if (input.Attachment != null && input.Attachment.Length > 0)
                {
                    var folderPath = Path.Combine(
                        "wwwroot",
                        "uploads",
                        "monitoring",
                        "issues",
                        existing.Id.ToString()
                    );

                    Directory.CreateDirectory(folderPath);

                    if (!string.IsNullOrWhiteSpace(existing.AttachmentPath))
                    {
                        var oldFile = Path.Combine(
                            "wwwroot",
                            existing.AttachmentPath.TrimStart('/')
                        );

                        if (System.IO.File.Exists(oldFile))
                            System.IO.File.Delete(oldFile);
                    }

                    var fileName = SanitizeFileName(input.Attachment.FileName);
                    var fullPath = Path.Combine(folderPath, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await input.Attachment.CopyToAsync(stream);
                    }

                    existing.AttachmentPath = $"/uploads/monitoring/issues/{existing.Id}/{fileName}";
                }

                _db.MonitoringIssueLogs.Add(new MonitoringIssueLog
                {
                    MonitoringIssueId = existing.Id,
                    Note = $"Issue updated by {user.Name}",
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = user.Id,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = user.Id
                });
            }

            await _db.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = "An error occurred while saving issue.",
                error = ex.Message
            });
        }
    }
    public async Task<IActionResult> OnPostDeleteIssueAsync([FromBody] DeleteIssueInput input)
    {
        var issue = await _db.MonitoringIssues.FindAsync(input.IssueId);

        if (issue == null)
        {
            return new JsonResult(new { success = false, message = "Issue not found" });
        }

        if (!string.IsNullOrEmpty(issue.AttachmentPath))
        {
            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                issue.AttachmentPath.TrimStart('/')
            );

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        _db.MonitoringIssues.Remove(issue);
        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true, message = "Issue deleted successfully" });
    }

    public class DeleteAttachmentIssueRequest
    {
        public int IssueId { get; set; }
    }

    public async Task<IActionResult> OnPostDeleteIssueAttachment([FromBody] DeleteAttachmentIssueRequest request)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        if (request == null || request.IssueId <= 0)
            return new JsonResult(new { success = false, message = "Invalid parameter request !" });

        var issue = await _db.MonitoringIssues
            .FirstOrDefaultAsync(i => i.Id == request.IssueId);

        if (issue == null)
            return new JsonResult(new { success = false, message = "Issue not found !" });

        if (string.IsNullOrWhiteSpace(issue.AttachmentPath))
            return new JsonResult(new { success = false, message = "No attachment to delete !" });

        try
        {
            var fileName = Path.GetFileName(issue.AttachmentPath);
            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                issue.AttachmentPath.TrimStart('/')
                    .Replace('/', Path.DirectorySeparatorChar)
            );

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            issue.AttachmentPath = string.Empty;
            _db.MonitoringIssues.Update(issue);

            _db.MonitoringIssueLogs.Add(new MonitoringIssueLog
            {
                MonitoringIssueId = issue.Id,
                Note = $"Document '{fileName}' of Issue has been deleted by {user.Name}",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user.Id,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = user.Id
            });

            await _db.SaveChangesAsync();

            return new JsonResult(new { success = true, message = "Attachment deleted successfully" });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = $"Failed to delete attachment: {ex.Message}"
            });
        }
    }
    public async Task<IActionResult> OnPostDeleteActivityAttachment([FromBody] DeleteAttachmentRequest request)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        if (request == null || request.ActivityId <= 0)
            return new JsonResult(new { success = false, message = "Invalid parameter request !" });

        var activity = await _db.MonitoringActivities.FirstOrDefaultAsync(a => a.Id == request.ActivityId);
        if (activity == null)
            return new JsonResult(new { success = false, message = "Activity not found !" });

        if (string.IsNullOrWhiteSpace(activity.AttachmentPath))
            return new JsonResult(new { success = false, message = "No attachment to delete !" });

        try
        {
            var fileName = Path.GetFileName(activity.AttachmentPath);
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), activity.AttachmentPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            activity.AttachmentPath = string.Empty;
            _db.MonitoringActivities.Update(activity);

            _db.MonitoringActivityLogs.Add(new MonitoringActivityLog
            {
                MonitoringActivityId = activity.Id,
                Note = $"Document '{fileName}' of Activity '{activity.Name}' has been deleted by {user.Name}",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user.Id,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = user.Id
            });

            await _db.SaveChangesAsync();

            return new JsonResult(new { success = true, message = "Attachment deleted successfully" });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, message = $"Failed to delete attachment: {ex.Message}" });
        }
    }
    public class DeleteIssueInput
    {
        public int IssueId { get; set; }
    }

    public class MonitoringActivityInput
    {
        public int Id { get; set; }
        public int EquipmentMappingId { get; set; }
        public string? Monitoring { get; set; }
        public string? ItemToBeFollowUp { get; set; }
        public string? Description { get; set; }
        public DateTime? Date { get; set; }
        public string? Pic { get; set; }
        public IFormFile? Attachment { get; set; }
    }

    public class MonitoringIssueInput
    {
        public int Id { get; set; }
        public int EquipmentMappingId { get; set; }
        public string Description { get; set; } = string.Empty;
        public bool Status { get; set; }
        public IFormFile? Attachment { get; set; }
    }

    public class MonitoringIssueViewModel : MonitoringIssue
    {
        public string CreatedByName { get; set; } = string.Empty;
    }

    public class ActivityDataTable
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string Monitoring { get; set; } = string.Empty;
        public string ItemToBeFollowUp { get; set; } = string.Empty;
        public string Pic { get; set; } = string.Empty;
    }

    /* SECTION OF MONITORING REPAIR */
    public class RepairDataTable
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string TimeStatus { get; set; } = string.Empty;
        public string RepairStatus { get; set; } = string.Empty;
        public decimal? Progress { get; set; }
    }

    public async Task<IActionResult> OnPostUpdateStatusEquipmentAsync(int EquipmentId, int Status)
    {
        var user = CurrentUser;
        if (user == null)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Session has expired, please re-login again!"
            });
        }

        if (user.Role != UserRoles.STAFF)
        {
            return new JsonResult(new
            {
                success = false,
                message = "You are not authorized to update equipment status"
            });
        }

        var equipmentAccess = await (
            from em in _db.EquipmentMappings
            join ua in _db.UnitAreas on em.UnitAreaId equals ua.Id
            join mau in _db.MAUnitAreas on ua.Id equals mau.UnitAreaId
            join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
            join d in _db.Disciplines on et.DisciplineId equals d.Id
            where em.Id == EquipmentId && d.Id == user.DisciplineId && mau.MaintenanceAreaId == user.MaintenanceAreaId && em.DeletedAt == null
            select new
            {
                em.Id,
                DisciplineId = d.Id,
                MaintenanceAreaId = mau.MaintenanceAreaId,
                em.Status
            }
        ).FirstOrDefaultAsync();

        if (equipmentAccess == null)
        {
            return new JsonResult(new { success = false, message = "You are not allowed to update this equipment" });
        }

        var equipmentEntity = await _db.EquipmentMappings.FirstOrDefaultAsync(e => e.Id == EquipmentId);

        if (equipmentEntity == null)
        {
            return new JsonResult(new { success = false, message = "Equipment not found" });
        }

        equipmentEntity.Status = Status;

        try
        {
            await _db.SaveChangesAsync();

            bool allowRepair = false;
            bool allowActivity = false;

            if (equipmentAccess != null)
            {
                int[] repairStatuses = { 0, 1, 3 };

                allowRepair =
                    user.Role.Equals(UserRoles.STAFF) &&
                    repairStatuses.Contains(Status) &&
                    user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                    user.DisciplineId == equipmentAccess.DisciplineId;

                allowActivity =
                    user.Role.Equals(UserRoles.STAFF) &&
                    Status == 2 &&
                    user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                    user.DisciplineId == equipmentAccess.DisciplineId;
            }


            return new JsonResult(new
            {
                success = true,
                message = "Equipment status has been updated successfully!",
                allowRepair,
                allowActivity
            });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = ex.Message
            });
        }
    }

    public async Task<JsonResult> OnPostLoadActivityDataAsync()
    {
        var equipmentIdStr = Request.Form["EquipmentId"].FirstOrDefault();
        int equipmentId = !string.IsNullOrEmpty(equipmentIdStr) ? int.Parse(equipmentIdStr) : 0;

        var draw = Request.Form["draw"].FirstOrDefault();
        var start = Request.Form["start"].FirstOrDefault();
        var length = Request.Form["length"].FirstOrDefault();
        var searchValue = Request.Form["search[value]"].FirstOrDefault()?.ToLower();
        var sortColumnIndex = Request.Form["order[0][column]"].FirstOrDefault();
        var sortDirection = Request.Form["order[0][dir]"].FirstOrDefault();
        var startDateStr = Request.Form["StartDate"].FirstOrDefault();
        var endDateStr = Request.Form["EndDate"].FirstOrDefault();
        DateTime? startDate = null;
        DateTime? endDate = null;
        if (!string.IsNullOrEmpty(startDateStr) && DateTime.TryParse(startDateStr, out var s))
        {
            startDate = s.Date;
        }
        if (!string.IsNullOrEmpty(endDateStr) && DateTime.TryParse(endDateStr, out var e))
        {
            endDate = e.Date;
        }

        IQueryable<ActivityDataTable> query = _db.MonitoringActivities
            .Where(x => x.EquipmentMappingId == equipmentId)
            .Select(x => new ActivityDataTable
            {
                Id = x.Id,
                Name = x.Name,
                CreatedAt = x.CreatedAt,
                Monitoring = x.Monitoring ?? "",
                ItemToBeFollowUp = x.ItemToBeFollowUp ?? "",
                Pic = x.Pic ?? ""
            });

        int recordsTotal = await query.CountAsync();

        if (!string.IsNullOrEmpty(searchValue))
        {
            query = query.Where(m =>
                (m.Name ?? "").ToLower().Contains(searchValue) ||
                (m.Monitoring ?? "").ToLower().Contains(searchValue) ||
                (m.ItemToBeFollowUp ?? "").ToLower().Contains(searchValue) ||
                (m.Pic ?? "").ToLower().Contains(searchValue)
            );
        }
        if (startDate.HasValue)
        {
            query = query.Where(m => m.CreatedAt.Date >= startDate.Value);
        }
        if (endDate.HasValue)
        {
            query = query.Where(m => m.CreatedAt.Date <= endDate.Value);
        }

        int recordsFiltered = await query.CountAsync();

        switch (sortColumnIndex)
        {
            case "0":
                query = sortDirection == "asc" ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name);
                break;
            case "1":
                query = sortDirection == "asc" ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
                break;
            case "2":
                query = sortDirection == "asc" ? query.OrderBy(x => x.Monitoring) : query.OrderByDescending(x => x.Monitoring);
                break;
            case "3":
                query = sortDirection == "asc" ? query.OrderBy(x => x.ItemToBeFollowUp) : query.OrderByDescending(x => x.ItemToBeFollowUp);
                break;
            case "4":
                query = sortDirection == "asc" ? query.OrderBy(x => x.Pic) : query.OrderByDescending(x => x.Pic);
                break;
            default:
                query = query.OrderByDescending(x => x.CreatedAt);
                break;
        }

        int skip = start != null ? Convert.ToInt32(start) : 0;
        int pageSize = length != null ? Convert.ToInt32(length) : 10;

        var data = await query.Skip(skip).Take(pageSize).ToListAsync();

        return new JsonResult(new
        {
            draw = draw,
            recordsTotal = recordsTotal,
            recordsFiltered = recordsFiltered,
            data = data
        });
    }
    public async Task<JsonResult> OnPostLoadRepairDataAsync()
    {
        var equipmentIdStr = Request.Form["EquipmentId"].FirstOrDefault();
        int equipmentId = !string.IsNullOrEmpty(equipmentIdStr) ? int.Parse(equipmentIdStr) : 0;

        var draw = Request.Form["draw"].FirstOrDefault();
        var start = Request.Form["start"].FirstOrDefault();
        var length = Request.Form["length"].FirstOrDefault();
        var searchValue = Request.Form["search[value]"].FirstOrDefault()?.ToLower();
        
        var sortColumnIndex = Request.Form["order[0][column]"].FirstOrDefault();
        var sortDirection = Request.Form["order[0][dir]"].FirstOrDefault();

        var today = DateTime.Now.Date;
        IQueryable<RepairDataTable> query = _db.MonitoringRepairActivities
                    .Where(x => x.EquipmentMappingId == equipmentId)
                    .Select(x => new RepairDataTable
                    {
                        Id = x.Id,
                        Title = x.Title,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate,
                        Notes = x.Notes,
                        RepairStatus = (x.EndDate ?? today) > x.StartDate.AddDays(14) ? "MAYOR" : "MINOR",
                        TimeStatus = (x.EndDate ?? today) <= x.StartDate.AddDays(1) ? "ONTIME" : (x.EndDate ?? today) <= x.StartDate.AddDays(3) ? "LIGHT DELAY" : "DELAY",
                        Progress = x.Progress
                    });
        
        int recordsTotal = await query.CountAsync();

        if (!string.IsNullOrEmpty(searchValue))
        {
            query = query.Where(
                m => m.Title.ToLower().Contains(searchValue) || 
                m.Notes.ToLower().Contains(searchValue)
            );
        }

        int recordsFiltered = await query.CountAsync();

        if (sortColumnIndex == "0")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.Title) : query.OrderByDescending(x => x.Title);
        }
        else if (sortColumnIndex == "1")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.StartDate) : query.OrderByDescending(x => x.StartDate);
        }
        else if (sortColumnIndex == "2")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.EndDate) : query.OrderByDescending(x => x.EndDate);
        }
        else if (sortColumnIndex == "3")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.Notes) : query.OrderByDescending(x => x.Notes);
        }
        else if (sortColumnIndex == "4")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.RepairStatus) : query.OrderByDescending(x => x.RepairStatus);
        }
        else if (sortColumnIndex == "5")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.TimeStatus) : query.OrderByDescending(x => x.TimeStatus);
        }
        else if (sortColumnIndex == "6")
        {
            query = sortDirection == "asc" ? query.OrderBy(x => x.Progress) : query.OrderByDescending(x => x.Progress);
        }
        else
        {
            query = query.OrderByDescending(x => x.StartDate);
        }

        int skip = start != null ? Convert.ToInt32(start) : 0;
        int pageSize = length != null ? Convert.ToInt32(length) : 10;
        
        var data = await query.Skip(skip).Take(pageSize).ToListAsync();

        return new JsonResult(new
        {
            draw = draw,
            recordsTotal = recordsTotal,
            recordsFiltered = recordsFiltered,
            data = data
        });
    }
    public async Task<JsonResult> OnPostAddRepairAsync(int EquipmentId)
    {
        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Session has expired, please re-login again!"
                });
            }

            var now = DateTime.Now;

            var activity = new MonitoringRepairActivity
            {
                EquipmentMappingId = EquipmentId,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id,
                Title = "",
                Notes = "",
                StartDate = now,
                Progress = 0m
            };

            _db.MonitoringRepairActivities.Add(activity);
            await _db.SaveChangesAsync();

            var activityLog = new MonitoringRepairActivityLog
            {
                MonitoringRepairActivityId = activity.Id,
                Note = $"<b>Repair Activity</b> was created by <b>{user.Name}</b>",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };

            _db.MonitoringRepairActivityLogs.Add(activityLog);

            var categories = MonitoringCategoryInstallations.GetByDiscipline((int)user.DisciplineId!);

            if (categories.Any())
            {
                var installations = categories.Select(cat => new MonitoringRepairActivityInstallation
                {
                    MonitoringRepairActivityId = activity.Id,
                    Name = cat.Name,
                    Status = false,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                }).ToList();

                _db.MonitoringRepairActivityInstallations.AddRange(installations);
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                message = "Repair has been added successfully !",
                repairActivityId = activity.Id
            });
        }
        catch (Exception error)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new
            {
                success = false,
                message = error.Message
            });
        }
    }
    public async Task<IActionResult> OnPostUploadRepairAttachmentAsync(int repairActivityId, List<IFormFile> files)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account" });

        if (repairActivityId <= 0)
            return new JsonResult(new { success = false, message = "Repair activity is not defined" });

        if (files == null || files.Count == 0)
            return new JsonResult(new { success = false, message = "No files uploaded" });

        var allowedExt = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx",".jpg", ".jpeg", ".png" };
        const long maxFileSize = 5 * 1024 * 1024; // 5MB
        const int maxFiles = 2;

        var existingCount = await _db.MonitoringRepairActivityFiles
            .CountAsync(x => x.MonitoringRepairActivityId == repairActivityId);

        if (existingCount + files.Count > maxFiles)
            return new JsonResult(new
            {
                success = false,
                message = $"Maximum {maxFiles} attachments allowed"
            });

        var folderPath = Path.Combine(
            "wwwroot",
            "uploads",
            "monitoring",
            "repairs",
            repairActivityId.ToString()
        );

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        var uploaded = new List<object>();

        foreach (var file in files)
        {
            if (file.Length == 0)
                continue;

            var ext = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExt.Contains(ext))
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"Invalid file type of {file.FileName}, Allowed file type is PDF, Word, Excel and images only."
                });
            }

            if (file.Length > maxFileSize)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"File too large: {file.FileName} (max 5MB)"
                });
            }

            var safeName = SanitizeFileName(file.FileName);
            var baseName = Path.GetFileNameWithoutExtension(safeName);
            var extension = Path.GetExtension(safeName);

            var finalName = safeName;
            var fullPath = Path.Combine(folderPath, finalName);
            int counter = 1;

            while (System.IO.File.Exists(fullPath))
            {
                finalName = $"{baseName}_{counter}{extension}";
                fullPath = Path.Combine(folderPath, finalName);
                counter++;
            }

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var entity = new MonitoringRepairActivityFile
            {
                MonitoringRepairActivityId = repairActivityId,
                OriginalFileName = file.FileName,
                FilePath = $"/uploads/monitoring/repairs/{repairActivityId}/{finalName}",
                FileSize = file.Length,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = user.Id
            };

            _db.MonitoringRepairActivityFiles.Add(entity);

            uploaded.Add(new
            {
                name = entity.OriginalFileName,
                path = entity.FilePath,
                size = entity.FileSize
            });
        }

        await _db.SaveChangesAsync();

        return new JsonResult(new
        {
            success = true,
            data = uploaded
        });
    }

    public async Task<IActionResult> OnPostDeleteRepairAttachmentAsync(int id)
    {
        var user = CurrentUser;
        if (user == null)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Unauthorized account, please re-login."
            });
        }

        if (id <= 0)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Invalid attachment id."
            });
        }

        var file = await _db.MonitoringRepairActivityFiles
            .FirstOrDefaultAsync(x => x.Id == id);

        if (file == null)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Attachment not found."
            });
        }

        var physicalPath = Path.Combine(
            "wwwroot",
            file.FilePath
                .TrimStart('/')
                .Replace("/", Path.DirectorySeparatorChar.ToString())
        );

        if (System.IO.File.Exists(physicalPath))
        {
            try
            {
                System.IO.File.Delete(physicalPath);
            }
            catch (Exception ex)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Failed to delete physical file.",
                    error = ex.Message
                });
            }
        }

        _db.MonitoringRepairActivityFiles.Remove(file);
        await _db.SaveChangesAsync();

        return new JsonResult(new
        {
            success = true,
            message = "Attachment deleted successfully."
        });
    }

    public async Task<JsonResult> OnGetRepairItem(int EquipmentId, int ItemId)
    {
        try
        {
            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Session has expired, please re-login again!"
                });
            }

            var equipmentAccess = await (
                from em in _db.EquipmentMappings
                join ua in _db.UnitAreas on em.UnitAreaId equals ua.Id
                join mau in _db.MAUnitAreas on ua.Id equals mau.UnitAreaId
                join et in _db.EquipmentTypes on em.EquipmentTypeId equals et.Id
                join d in _db.Disciplines on et.DisciplineId equals d.Id
                where em.Id == EquipmentId && d.Id == user.DisciplineId && mau.MaintenanceAreaId == user.MaintenanceAreaId
                select new
                {
                    em.Id,
                    DisciplineId = d.Id,
                    MaintenanceAreaId = mau.MaintenanceAreaId,
                    em.Status
                }
            ).FirstOrDefaultAsync();

            var item = await (from r in _db.MonitoringRepairActivities
                  join e in _db.EquipmentMappings
                  on r.EquipmentMappingId equals e.Id
                  where r.Id == ItemId && r.EquipmentMappingId == EquipmentId
                  select new
                  {
                      r.Id,
                      r.Title,
                      r.Notes,
                      StatusMonitoring = e.Status
                  }).FirstOrDefaultAsync();

            if (item == null)
            {
                return new JsonResult(new { success = false, message = "Repair not found !" });
            }

            var installations = await _db.MonitoringRepairActivityInstallations
                .Where(x => x.MonitoringRepairActivityId == item.Id)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Status
                }).ToListAsync();

            if (installations == null)
            {
                return new JsonResult(new { success = false, message = "Repair installations not found !" });
            }

            var attachments = await _db.MonitoringRepairActivityFiles
            .Where(x => x.MonitoringRepairActivityId == item.Id)
            .Select(x => new
            {
                Id = x.Id,
                Name = x.OriginalFileName,
                Path = x.FilePath,
                Size = x.FileSize
            })
            .ToListAsync();

            var logs = await _db.MonitoringRepairActivityLogs
                .Where(x => x.MonitoringRepairActivityId == ItemId)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Id,
                    x.Note,
                    x.CreatedAt
                }).ToListAsync();

            bool allowRepair = false;
            bool allowActivity = false;

            if (equipmentAccess != null)
            {
                int[] repairStatuses = { 0, 1, 3 };

                allowRepair =
                    user.Role.Equals(UserRoles.STAFF) &&
                    repairStatuses.Contains(equipmentAccess.Status) &&
                    user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                    user.DisciplineId == equipmentAccess.DisciplineId;

                allowActivity =
                    user.Role.Equals(UserRoles.STAFF) &&
                    equipmentAccess.Status == 2 &&
                    user.MaintenanceAreaId == equipmentAccess.MaintenanceAreaId &&
                    user.DisciplineId == equipmentAccess.DisciplineId;
            }

            return new JsonResult(new { success = true, data = new { repair = item, installments = installations, attachments = attachments,  logs = logs, allowRepair =  allowRepair, allowActivity = allowActivity } });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, message = ex.Message });
        }
    }

    public async Task<JsonResult> OnPostUpdateRepairAsync(int EquipmentId, int RepairId, string? Title, string? Notes)
    {
        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Session has expired, please re-login again!"
                });
            }

            var now = DateTime.Now;
            MonitoringRepairActivity activity;
            MonitoringRepairActivityLog? insertedLog = null;

            if (RepairId > 0)
            {
                activity = await _db.MonitoringRepairActivities.FirstAsync(a => a.Id == RepairId && a.EquipmentMappingId == EquipmentId);

                if (activity == null)
                {
                    return new JsonResult(new { success = false, message = "Repair not found!" });
                }

                var writeLog = "";

                if (!string.IsNullOrWhiteSpace(Title) && activity.Title != Title)
                {
                    if (string.IsNullOrWhiteSpace(activity.Title))
                    {
                        writeLog = $"<b>{user.Name}</b> has set Title to <b>{Title}</b>.";
                    }
                    else
                    {
                        writeLog = $"<b>{user.Name}</b> has updated Title from <b>{activity.Title}</b> to <b>{Title}</b>.";
                    }

                    activity.Title = Title;
                }


                if (!string.IsNullOrWhiteSpace(Notes) && activity.Notes != Notes)
                {
                    if (string.IsNullOrWhiteSpace(activity.Notes))
                    {
                        writeLog = $"<b>{user.Name}</b> has set Notes to <b>{Notes}</b>.";
                    }
                    else
                    {
                        writeLog = $"<b>{user.Name}</b> has updated Notes from <b>{activity.Notes}</b> to <b>{Notes}</b>.";
                    }

                    activity.Notes = Notes;
                }

                activity.UpdatedAt = now;
                activity.UpdatedBy = user.Id;

                if (!string.IsNullOrEmpty(writeLog))
                {
                    var log = new MonitoringRepairActivityLog
                    {
                        MonitoringRepairActivityId = activity.Id,
                        Note = writeLog,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    };
                    _db.MonitoringRepairActivityLogs.Add(log);
                    insertedLog = log;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Update failed, please check your entry parameter request!"
                    });
                }
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                message = "Repair activity has been updated successfully!",
                log = insertedLog != null ? new
                {
                    id = insertedLog.Id,
                    note = insertedLog.Note,
                    createdAt = insertedLog.CreatedAt
                } : null
            });
        }
        catch (Exception error)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new
            {
                success = false,
                message = error.Message
            });
        }
    }

    public async Task<JsonResult> OnPostUpdateInstallmentAsync(int EquipmentId, int RepairActivityId, int InstallmentId, bool Status)
    {
        using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Session has expired, please re-login again!"
                });
            }

            var now = DateTime.Now;

            var installment = await _db.MonitoringRepairActivityInstallations
                .Where(x => x.Id == InstallmentId && x.MonitoringRepairActivityId == RepairActivityId)
                .FirstOrDefaultAsync();

            if (installment == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Installment not found!"
                });
            }

            if (installment.Status == Status)
            {
                return new JsonResult(new
                {
                    success = true,
                    message = "No changes detected."
                });
            }

            installment.Status = Status;
            installment.UpdatedAt = now;
            installment.UpdatedBy = user.Id;

            var activity = await _db.MonitoringRepairActivities
                .FirstOrDefaultAsync(a =>
                    a.Id == RepairActivityId &&
                    a.EquipmentMappingId == EquipmentId
                );

            if (activity == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Repair activity not found!"
                });
            }

            var installments = await _db.MonitoringRepairActivityInstallations
                .Where(i => i.MonitoringRepairActivityId == RepairActivityId)
                .ToListAsync();
            
            var totalInstallments = installments.Count;

            var completedInstallments = installments.Count(i =>
                i.Id == InstallmentId ? Status : i.Status
            );

            decimal progress = 0;

            if (totalInstallments > 0)
            {
                progress = Math.Round(
                    (decimal)completedInstallments / totalInstallments * 100m,
                    2
                );
            }

            var allInstallmentsCompleted = installments.All(i => 
                i.Id == InstallmentId ? Status : i.Status
            );

            activity.EndDate = allInstallmentsCompleted ? now : (DateTime?)null;
            activity.UpdatedAt = now;
            activity.UpdatedBy = user.Id;
            activity.Progress = progress;

            var log = new MonitoringRepairActivityLog
            {
                MonitoringRepairActivityId = activity.Id,
                Note = Status
                    ? $"<b>{user.Name}</b> has completed installment <b>{installment.Name}</b>."
                    : $"<b>{user.Name}</b> has unchecked installment <b>{installment.Name}</b>.",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };

            _db.MonitoringRepairActivityLogs.Add(log);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                message = "Installment has been updated successfully!",
                log = new
                {
                    id = log.Id,
                    note = log.Note,
                    createdAt = log.CreatedAt
                }
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new
            {
                success = false,
                message = ex.Message
            });
        }
    }

    /* END OF MONITORING REPAIR*/ 
}
