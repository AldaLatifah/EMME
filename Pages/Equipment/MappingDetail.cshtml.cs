using Microsoft.AspNetCore.Mvc;
using Velex.Data;
using Velex.Helpers;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Velex.Models;
using System.IO;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Velex.Services.Interfaces;

namespace Velex.Pages.Equipment;

[AuthorizeRole(UserRoles.SPV, UserRoles.STAFF, UserRoles.SH, UserRoles.MANAGER)]
public class MappingDetailModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notificationService;
    public MappingDetailModel(AppDbContext db, INotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }
    public async Task<IActionResult> OnPostManagerFinalization([FromBody] ManagerFinalizationPayload payload)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized. Please re-login." });

        if (user.Role != UserRoles.MANAGER)
            return new JsonResult(new { success = false, message = "Unauthorized: Only Managers can perform this action." });

        var now = DateTime.Now;
        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var activity = await _db.EquipmentMappingActivities.FindAsync(payload.ActivityId);
            if (activity == null)
                return new JsonResult(new { success = false, message = "Activity not found." });

            if (activity.StatusActivity != ActivityStatus.Approved && activity.StatusActivity != ActivityStatus.ApproveByManager && activity.StatusActivity != ActivityStatus.Reject)
                return new JsonResult(new { success = false, message = "Activity is not in a state to be finalized by Manager." });

            var mapping = await _db.EquipmentMappings.FirstOrDefaultAsync(m => m.Id == activity.EquipmentMappingId && m.DeletedAt == null);
            if (mapping == null)
                return new JsonResult(new { success = false, message = "Equipment mapping not found." });

            string logNote = "";
            int newStatus = 0;
            decimal progress = activity.Progress;
            string? notificationMessage = null;
            var rolesToNotify = new List<int>();

            if (payload.Decision == "approve")
            {
                activity.StatusReady = progress == 100 ? 1 : 0;
                activity.StatusActivity = ActivityStatus.ApproveByManager;
                activity.UpdatedAt = now;
                activity.UpdatedBy = user.Id;

                mapping.IsFinalApprove = true;
                mapping.UpdatedAt = now;
                mapping.UpdatedBy = user.Id;

                newStatus = (int)ActivityStatus.ApproveByManager;
                logNote = $"Manager <b>{user.Name}</b> has been approved this activity";

                notificationMessage = $"Finalization of equipment {activity.Name} was completed by Manager {user.Name}.";
                rolesToNotify.Add(UserRoles.SH);
                rolesToNotify.Add(UserRoles.SPV);
                rolesToNotify.Add(UserRoles.STAFF);
            }
            else
            {
                activity.StatusActivity = ActivityStatus.Reject;
                activity.UpdatedAt = now;
                activity.UpdatedBy = user.Id;

                mapping.IsFinalApprove = false;
                mapping.UpdatedAt = now;
                mapping.UpdatedBy = user.Id;

                newStatus = (int)ActivityStatus.Reject;
                logNote = $"Manager <b>{user.Name}</b> has been rejected this activity with reason \"{payload.Reason ?? "-"}\"";
            }

            var log = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = payload.ActivityId,
                Note = logNote,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };
            _db.EquipmentMappingLogs.Add(log);

            if (!string.IsNullOrEmpty(notificationMessage) && rolesToNotify.Count > 0)
            {
                foreach (var role in rolesToNotify)
                {
                    var notification = new EquipmentMappingActivityNotification
                    {
                        EquipmentMappingActivityId = payload.ActivityId,
                        RecipientRole = role,
                        Message = notificationMessage,
                        IsRead = false,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    };
                    _db.EquipmentMappingActivityNotifications.Add(notification);
                }
            }

            // Update Manager Approval Status
            var approval = await _db.EquipmentMappingActivityApprovals
                .FirstOrDefaultAsync(a => a.EquipmentMappingActivityId == payload.ActivityId && a.RoleId == user.Role);

            if (approval == null)
            {
                approval = new EquipmentMappingActivityApproval
                {
                    EquipmentMappingActivityId = payload.ActivityId,
                    RoleId = user.Role,
                    CreatedAt = now,
                    CreatedBy = user.Id
                };
                _db.EquipmentMappingActivityApprovals.Add(approval);
            }

            approval.Status = payload.Decision == "approve";
            approval.Reason = payload.Decision == "reject" ? payload.Reason : null;
            approval.UpdatedAt = now;
            approval.UpdatedBy = user.Id;

            await _db.SaveChangesAsync();
            if (!string.IsNullOrEmpty(notificationMessage) && rolesToNotify.Count > 0)
            {
                await _notificationService.SendEquipmentMappingNotificationAsync();
            }
            await tx.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                statusActivity = newStatus,
                progress = progress,
                activityId = payload.ActivityId,
                log = new { note = log.Note, date = log.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") }
            });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new JsonResult(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    public class ManagerFinalizationPayload
    {
        public int ActivityId { get; set; }
        public string Decision { get; set; }
        public string Reason { get; set; }
    }

    public class ItemVm
    {
        public int Id { get; set; }
        public int UnitAreaId { get; set; }
        public string UnitAreaName { get; set; } = string.Empty;
        public string EquipmentTypeName { get; set; } = string.Empty;
        public string TagNumber { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CriticalRating { get; set; }
        public decimal Progress { get; set; }
        public int? CreatorMaintenanceAreaId { get; set; }
        public int? CreatorDisciplineId { get; set; }
        public bool IsFinalApprove { get; set; }
    }

    public ItemVm? Item { get; private set; }
    public bool IsStaffRestricted { get; private set; }
    public bool HasCompletedActivitySubmission { get; private set; }
    public class ImageRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public long? Size { get; set; }
        public bool IsThumbnail { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public List<ImageRow> Images { get; private set; } = new();
    [BindProperty]
    public List<IFormFile>? ImageFiles { get; set; }
    [BindProperty]
    public List<IFormFile>? FilesToUpload { get; set; }
    public class FileRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public long? Size { get; set; }
    }
    public List<FileRow> Files { get; private set; } = new();
    public class ActivityRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int StatusActivity { get; set; }
    }
    public List<ActivityRow> Activities { get; private set; } = new();
    public class InstallationRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Order { get; set; }
        public bool Status { get; set; }
    }
    public List<InstallationRow> Installations { get; private set; } = new();

    public class OrderModel
    {
        public int Id { get; set; }
        public int Order { get; set; }
    }

    public class ReorderPayload
    {
        public int ActivityId { get; set; }
        public List<OrderModel>? Installations { get; set; }
    }

    public class SaveMappingPayload
    {
        public int ActivityId { get; set; }
        public bool MappingStatus { get; set; }
        public bool NyCheck { get; set; }
        public string? Remark { get; set; }
        public List<MappingItem> Items { get; set; } = new();
    }
    public class ApprovePayload
    {
        public int ActivityId { get; set; }
        public string? Reason { get; set; }
    }

    public class MappingItem
    {
        public int InstallationId { get; set; }
        public bool Checked { get; set; }
    }

    public class UnitAreaOption
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
    public List<UnitAreaOption> UnitAreaList { get; set; } = new();

    public class DocumentTitle
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = "-";
        public bool IsDefault { get; set; }
    }

    public static class DocumentTitles
    {
        public static List<DocumentTitle> List => new List<DocumentTitle>
        {

            new() { Key = "Datasheet", Label = "Datasheet", IsDefault = false, Value = "-" },
            new() { Key = "Earthing_Layout", Label = "Earthing Layout", IsDefault = false, Value = "-" },
            new() { Key = "General_Arrangement_Drawing", Label = "General Arrangement Drawing", IsDefault = false, Value = "-" },
            new() { Key = "Manual_Book", Label = "Manual Book", IsDefault = false, Value = "-" },
            new() { Key = "Motor_Datasheet", Label = "Motor Datasheet", IsDefault = false, Value = "-" },
            new() { Key = "Motor_Drawing_Datasheet", Label = "Motor Drawing & Datasheet", IsDefault = false, Value = "-" },
            new() { Key = "P_ID", Label = "P&ID", IsDefault = false, Value = "-" },
            new() { Key = "Sectional_Drawing", Label = "Sectional Drawing", IsDefault = false, Value = "-" },
            new() { Key = "Sectional_Motor_Drawing", Label = "Sectional/Motor Drawing", IsDefault = false, Value = "-" },
            new() { Key = "Single_Line_Diagram", Label = "Single Line Diagram", IsDefault = false, Value = "-" },

            new() { Key = "Switchgear_Panel", Label = "Switchgear/ Panel", IsDefault = true, Value = "-" },
            new() { Key = "Drawer_Location", Label = "Drawer Location", IsDefault = true, Value = "-" },
            new() { Key = "Substation", Label = "Substation", IsDefault = true, Value = "-" },
            new() { Key = "Feeder_Type", Label = "Feeder Type", IsDefault = true, Value = "-" },
            new() { Key = "Current_A", Label = "Current (A)", IsDefault = true, Value = "-" },
            new() { Key = "Rated_Power_kW", Label = "Rated Power (kW)", IsDefault = true, Value = "-" },
            new() { Key = "Voltage_V", Label = "Voltage (V)", IsDefault = true, Value = "-" },
            new() { Key = "Heater", Label = "Heater", IsDefault = true, Value = "-" }
        };

    }

    public class BasicInformationRequest
    {

        [Required]
        public string TagNumber { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public int EquipmentTypeId { get; set; }

        [Required]
        public int UnitId { get; set; }

        public int CriticalRating { get; set; }



        public List<AdditionalInfoDto> AdditionalInfo { get; set; } = new();
    }

    public class AdditionalInfoDto
    {
        [Required]
        public string Key { get; set; } = string.Empty;

        public string? Label { get; set; } = string.Empty;
        public bool IsDefault { get; set; }

        [Required]
        public string Value { get; set; } = string.Empty;
    }



    public string ScheduleText { get; private set; } = string.Empty;
    public string ScheduleBadgeClass { get; private set; } = string.Empty;

    public IActionResult OnGet(int id)
    {
        var item =
            (from x in _db.EquipmentMappings
             join ua in _db.UnitAreas on x.UnitAreaId equals ua.Id into uaj
             from ua in uaj.DefaultIfEmpty()
             join et in _db.EquipmentTypes on x.EquipmentTypeId equals et.Id into etj
             from et in etj.DefaultIfEmpty()
             join u in _db.Users on x.CreatedBy equals u.Id into uj
             from u in uj.DefaultIfEmpty()
             where x.Id == id && x.DeletedAt == null
             select new ItemVm
             {
                 Id = x.Id,
                 UnitAreaId = ua.Id,
                 UnitAreaName = ua.Name,
                 EquipmentTypeName = et.Name,
                 TagNumber = x.TagNumber,
                 Description = x.Description,
                 CriticalRating = x.CriticalRating,
                 Progress = x.Progress,
                 IsFinalApprove = x.IsFinalApprove,
                 CreatorMaintenanceAreaId = u.MaintenanceAreaId,
                 CreatorDisciplineId = u.DisciplineId
             }).FirstOrDefault();

        if (item == null) return RedirectToPage("/Equipment/Mapping");
        Item = item;

        if (CurrentUser.Role == UserRoles.SPV || CurrentUser.Role == UserRoles.SH)
        {
            if (CurrentUser.MaintenanceAreaId != item.CreatorMaintenanceAreaId)
            {
                return RedirectToPage("/Equipment/Mapping");
            }
        }
        else if (CurrentUser.Role == UserRoles.STAFF)
        {
            var isMaMatch = _db.MAUnitAreas.Any(x => x.UnitAreaId == item.UnitAreaId && x.MaintenanceAreaId == (CurrentUser.MaintenanceAreaId ?? 0));
            if (!isMaMatch)
            {
                return RedirectToPage("/Equipment/Mapping");
            }
        }

        var isMaMatchForUser = _db.EquipmentMappings
            .Where(m => m.Id == id)
            .Join(_db.MAUnitAreas, m => m.UnitAreaId, ma => ma.UnitAreaId, (m, ma) => ma.MaintenanceAreaId)
            .Any(maId => maId == (CurrentUser.MaintenanceAreaId ?? 0));

        var isDisciplineMatchForUser = _db.EquipmentMappings
            .Where(m => m.Id == id)
            .Join(_db.EquipmentTypes, m => m.EquipmentTypeId, et => et.Id, (m, et) => et.DisciplineId)
            .Any(dId => (dId ?? 0) == (CurrentUser.DisciplineId ?? 0));

        IsStaffRestricted = CurrentUser.Role == UserRoles.STAFF && (!isMaMatchForUser || !isDisciplineMatchForUser);
        HasCompletedActivitySubmission = _db.EquipmentMappingActivities.Any(a =>
            a.EquipmentMappingId == id &&
            a.Progress == 100m &&
            a.StatusActivity != ActivityStatus.Reject
        );

        UnitAreaList = (from a in _db.MAUnitAreas
                        join b in _db.UnitAreas on a.UnitAreaId equals b.Id
                        where a.MaintenanceAreaId == CurrentUser!.DisciplineId
                        select new UnitAreaOption
                        {
                            Id = a.Id,
                            Code = b.Code,
                            Name = b.Name
                        }).ToList();


        Images = _db.MappingImages
            .Where(m => m.EquipmentMappingId == id)
            .Select(m => new ImageRow
            {
                Id = m.Id,
                Name = m.Name,
                Path = m.Path,
                Size = m.Size,
                IsThumbnail = m.IsThumbnail,
                UpdatedAt = m.UpdatedAt
            })
            .OrderByDescending(x => x.UpdatedAt)
            .ToList();

        Files = _db.FileManagements
            .Where(f => f.EquipmentMappingId == id)
            .Select(f => new FileRow
            {
                Id = f.Id,
                Name = f.Name,
                Path = f.Path,
                Extension = f.Extension,
                UpdatedAt = f.UpdatedAt,
                Size = null
            })
            .OrderByDescending(x => x.UpdatedAt)
            .ToList();

        foreach (var file in Files)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(file.Path) && file.Path.StartsWith('/'))
                {
                    var physical = Path.Combine("wwwroot", file.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(physical)) file.Size = new FileInfo(physical).Length;
                }
            }
            catch { }
        }
        Activities = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == id)
            .Select(a => new ActivityRow
            {
                Id = a.Id,
                Name = a.Name,
                Date = a.UpdatedAt,
                StatusActivity = (int)a.StatusActivity
            })
            .OrderByDescending(x => x.Date)
            .ToList();

        var latestAct = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == id)
            .OrderByDescending(a => a.UpdatedAt)
            .FirstOrDefault();


        var dueDays = _db.Configurations.OrderBy(x => x.Id).Select(x => x.DueDateMapping).FirstOrDefault();
        var firstCreatedAt = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == id)
            .OrderBy(a => a.CreatedAt)
            .Select(a => a.CreatedAt)
            .FirstOrDefault();
        if (firstCreatedAt != default)
        {
            var dueDate = firstCreatedAt.AddDays(dueDays);
            if (DateTime.Now <= dueDate)
            {
                ScheduleText = "Time On Schedule";
                ScheduleBadgeClass = "bg-success";
            }
            else
            {
                ScheduleText = "Overdue";
                ScheduleBadgeClass = "bg-danger";
            }
        }
        if (latestAct != null)
        {
            Installations = _db.EquipmentMappingInstallations
                .Where(i => i.EquipmentMappingActivityId == latestAct.Id)
                .OrderBy(i => i.Order)
                .Select(i => new InstallationRow
                {
                    Id = i.Id,
                    Name = i.Name,
                    Order = i.Order,
                    Status = i.Status
                })
                .ToList();
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAddActivity(int id)
    {
        var user = CurrentUser;
        if (user == null) return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mapping = await _db.EquipmentMappings.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);
        if (mapping == null) return new JsonResult(new { success = false, message = "Equipment mapping not found." });
        if (mapping.Progress == 100m) return new JsonResult(new { success = false, message = "Equipment mapping has been finished all activities." });

        var hasCompletedSubmission = await _db.EquipmentMappingActivities.AnyAsync(a =>
            a.EquipmentMappingId == id &&
            a.Progress == 100m &&
            a.StatusActivity != ActivityStatus.Reject
        );
        if (hasCompletedSubmission)
        {
            return new JsonResult(new { success = false, message = "Cannot create a new activity because an activity with 100% progress has already been submitted." });
        }

        var hasDraft = await _db.EquipmentMappingActivities.AnyAsync(x => x.EquipmentMappingId == id && x.StatusActivity == (ActivityStatus)0);
        if (hasDraft)
        {
            return new JsonResult(new { success = false, message = "There cannot be two records with StatusActivity = 0." });
        }

        var now = DateTime.UtcNow;
        EquipmentMappingActivity entity;
        int sequence = 0;
        string message = string.Empty;
        using (var tx = await _db.Database.BeginTransactionAsync())
        {
            var existingCount = _db.Set<EquipmentMappingActivity>().Count(x => x.EquipmentMappingId == id);
            sequence = existingCount + 1;

            var activity = _db.Set<EquipmentMappingActivity>()
                .Where(x => x.EquipmentMappingId == id)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            entity = new EquipmentMappingActivity
            {
                EquipmentMappingId = id,
                Name = $"MAP-{mapping.TagNumber} VISIT #{sequence}",
                Remark = null,
                StatusNyCheck = existingCount > 0 ? activity!.StatusNyCheck : 0,
                StatusMapping = 1,
                StatusActivity = (ActivityStatus)0,
                StatusReady = 0,
                Progress = 0,
                CurrentRoleId = UserRoles.SPV,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };

            _db.Add(entity);
            await _db.SaveChangesAsync();

            var approvals = new List<EquipmentMappingActivityApproval>
            {
                new EquipmentMappingActivityApproval
                {
                    EquipmentMappingActivityId = entity.Id,
                    Status = false,
                    Reason = null,
                    RoleId = UserRoles.SPV,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                },
                new EquipmentMappingActivityApproval
                {
                    EquipmentMappingActivityId = entity.Id,
                    Status = false,
                    Reason = null,
                    RoleId = UserRoles.SH,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                },
                new EquipmentMappingActivityApproval
                {
                    EquipmentMappingActivityId = entity.Id,
                    Status = false,
                    Reason = null,
                    RoleId = UserRoles.MANAGER,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                }
            };
            await _db.EquipmentMappingActivityApprovals.AddRangeAsync(approvals);
            await _db.SaveChangesAsync();

            var prevActivity = _db.EquipmentMappingActivities
                .Where(a => a.EquipmentMappingId == id && a.Id != entity.Id)
                .OrderByDescending(a => a.UpdatedAt)
                .FirstOrDefault();

            var prevInstalls = prevActivity == null
                ? new List<EquipmentMappingInstallation>()
                : _db.EquipmentMappingInstallations
                    .Where(i => i.EquipmentMappingActivityId == prevActivity.Id)
                    .OrderBy(i => i.Order)
                    .ToList();

            List<EquipmentMappingInstallation> installationsToCreate = new();
            if (prevInstalls.Count > 0)
            {
                foreach (var pi in prevInstalls)
                {
                    installationsToCreate.Add(new EquipmentMappingInstallation
                    {
                        EquipmentMappingActivityId = entity.Id,
                        Order = pi.Order,
                        Name = pi.Name,
                        Status = pi.Status,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    });
                }
            }
            else
            {
                var disciplineName = (user.Discipline?.Name ?? string.Empty).Trim();
                var installNames = disciplineName switch
                {
                    "Instrument" => new List<string> { "Install", "Kabel", "Field Instrument", "Loop Check" },
                    "Mech Stationary" => new List<string> { "Install", "Mock Up", "Holding", "Box Up" },
                    "Mech Rotating" => new List<string> { "Install", "Mock Up", "Holding", "Box Up" },
                    "Electrical" => new List<string> { "LCS", "Kabel", "Motor", "Grounding" },
                    _ => new List<string>()
                };
                for (int i = 0; i < installNames.Count; i++)
                {
                    installationsToCreate.Add(new EquipmentMappingInstallation
                    {
                        EquipmentMappingActivityId = entity.Id,
                        Order = i + 1,
                        Name = installNames[i],
                        Status = false,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    });
                }
            }

            if (installationsToCreate.Count > 0)
            {
                await _db.EquipmentMappingInstallations.AddRangeAsync(installationsToCreate);
                await _db.SaveChangesAsync();
            }

            var note = $"Activity <b>{entity.Name}</b> has been created by <b>{user?.Name ?? "-"}</b>.";

            var log = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = entity.Id,
                Note = note,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user!.Id,
                UpdatedBy = user!.Id
            };

            _db.Add(log);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
        }

        var firstCreatedAt = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == id)
            .OrderBy(a => a.CreatedAt)
            .Select(a => a.CreatedAt)
            .FirstOrDefault();

        return new JsonResult(new
        {
            success = true,
            activity = new
            {
                id = entity.Id,
                name = entity.Name,
                date = entity.UpdatedAt,
                statusActivity = (int)entity.StatusActivity
            },
            scheduleText = GetScheduleText(id),
            scheduleBadgeClass = GetScheduleBadgeClass(id),
            mappingStatus = 0, // Force to 0 (spinning) as SH hasn't approved
            statusReady = 0,
            statusNyCheck = 0, // Force to 0 (spinning) as SH hasn't approved
            mappingDate = firstCreatedAt.ToString("dd/MM/yyyy HH:mm")
        });
    }

    private string GetScheduleText(int mappingId)
    {
        var dueDays = _db.Configurations.OrderBy(x => x.Id).Select(x => x.DueDateMapping).FirstOrDefault();
        var firstCreatedAt = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == mappingId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => a.CreatedAt)
            .FirstOrDefault();
        if (firstCreatedAt == default) return string.Empty;
        var dueDate = firstCreatedAt.AddDays(dueDays);
        return DateTime.Now <= dueDate ? "Time On Schedule" : "Overdue";
    }

    private string GetScheduleBadgeClass(int mappingId)
    {
        var dueDays = _db.Configurations.OrderBy(x => x.Id).Select(x => x.DueDateMapping).FirstOrDefault();
        var firstCreatedAt = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == mappingId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => a.CreatedAt)
            .FirstOrDefault();
        if (firstCreatedAt == default) return "bg-secondary";
        var dueDate = firstCreatedAt.AddDays(dueDays);
        return DateTime.Now <= dueDate ? "bg-success" : "bg-danger";
    }

    public IActionResult OnGetActivityList(int id)
    {
        var rows = _db.EquipmentMappingActivities
            .Where(a => a.EquipmentMappingId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new
            {
                id = a.Id,
                activityName = a.Name,
                date = a.CreatedAt.ToString("dd/MM/yyyy"),
                status = ((int)a.StatusActivity) == 0 ? "-" :
                         (((int)a.StatusActivity) == 1 ? "Waiting For Approval" :
                         (((int)a.StatusActivity) == 2 ? "Rejected" :
                         (((int)a.StatusActivity) == 3 ? "Approved" : "Approved By Manager")))
            })
            .ToList();

        return new JsonResult(rows);
    }

    public IActionResult OnGetIssueGrid(int id)
    {
        var query = from issue in _db.EquipmentMappingActivityIssues
                    join act in _db.EquipmentMappingActivities on issue.EquipmentMappingActivityId equals act.Id
                    join usr in _db.Users on issue.CreatedBy equals usr.Id
                    where act.EquipmentMappingId == id
                    orderby issue.UpdatedAt descending
                    select new
                    {
                        id = issue.Id,
                        activityName = act.Name,
                        description = issue.Description,
                        createdAt = issue.CreatedAt.ToString("dd/MM/yyyy"),
                        createdBy = usr.Name
                    };

        var items = query.ToList();
        return new JsonResult(new { items, total = items.Count });
    }

    public IActionResult OnGetIssueCount(int id)
    {
        var total = (from issue in _db.EquipmentMappingActivityIssues
                     join act in _db.EquipmentMappingActivities on issue.EquipmentMappingActivityId equals act.Id
                     where act.EquipmentMappingId == id
                     select issue.Id).Count();
        return new JsonResult(new { total });
    }

    public IActionResult OnGetActivityDetail(int id, int activityId)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var activity = _db.EquipmentMappingActivities
            .FirstOrDefault(a => a.Id == activityId && a.EquipmentMappingId == id);
        if (activity == null)
            return new JsonResult(new { success = false, message = "Activity not found." });

        var statusText = ((int)activity.StatusActivity) == 0 ? "-" :
            (((int)activity.StatusActivity) == 1 ? "Waiting For Approval" :
            (((int)activity.StatusActivity) == 2 ? "Rejected" :
            (((int)activity.StatusActivity) == 3 ? "Approved" : "Approved By Manager")));
        var installations = _db.EquipmentMappingInstallations
            .Where(i => i.EquipmentMappingActivityId == activity.Id)
            .OrderBy(i => i.Order)
            .Select(i => new { id = i.Id, name = i.Name, status = i.Status, order = i.Order })
            .ToList();

        var approvals = _db.EquipmentMappingActivityApprovals
            .Where(a => a.EquipmentMappingActivityId == activity.Id && a.Status)
            .ToList();

        var spvApproval = approvals.FirstOrDefault(a => a.RoleId == UserRoles.SPV);
        var shApproval = approvals.FirstOrDefault(a => a.RoleId == UserRoles.SH);
        var managerApproval = approvals.FirstOrDefault(a => a.RoleId == UserRoles.MANAGER);

        var isMaMatch = _db.EquipmentMappings
            .Where(m => m.Id == id && m.DeletedAt == null)
            .Join(_db.MAUnitAreas, m => m.UnitAreaId, ma => ma.UnitAreaId, (m, ma) => ma.MaintenanceAreaId)
            .Any(maId => maId == (user.MaintenanceAreaId ?? 0));

        var isDisciplineMatch = _db.EquipmentMappings
             .Where(m => m.Id == id && m.DeletedAt == null)
             .Join(_db.EquipmentTypes, m => m.EquipmentTypeId, et => et.Id, (m, et) => et.DisciplineId)
             .Any(dId => (dId ?? 0) == (user.DisciplineId ?? 0));

        var isStaffRestricted = user.Role == UserRoles.STAFF && (!isMaMatch || !isDisciplineMatch);

        return new JsonResult(new
        {
            success = true,
            title = activity.Name,
            remark = activity.Remark,
            statusText,
            statusActivity = (int)activity.StatusActivity,
            statusMapping = activity.StatusMapping,
            statusReady = activity.StatusReady,
            progress = activity.Progress,
            statusNyCheck = activity.StatusNyCheck,
            finalNyCheck = activity.StatusNyCheck != 1 ? 0 : installations.Any() ? 1 : activity.StatusMapping == 1 ? 1 : 0,
            installations,
            currentRoleId = activity.CurrentRoleId,
            spvApprovedDate = spvApproval?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
            shApprovedDate = shApproval?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
            managerApprovedDate = managerApproval?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
            isStaffRestricted,
            isMaMatch
        });
    }

    public async Task<IActionResult> OnPostAddInstallation(int id, int activityId, string name)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        name = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return new JsonResult(new { success = false, message = "Name is required." });

        var activity = await _db.EquipmentMappingActivities.FindAsync(activityId);
        if (activity == null || activity.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "Activity not found." });

        var now = DateTime.UtcNow;
        var nextOrder = (_db.EquipmentMappingInstallations
            .Where(i => i.EquipmentMappingActivityId == activityId)
            .Select(i => (int?)i.Order)
            .Max() ?? 0) + 1;

        var entity = new EquipmentMappingInstallation
        {
            EquipmentMappingActivityId = activityId,
            Order = nextOrder,
            Name = name,
            Status = false,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.Id,
            UpdatedBy = user.Id
        };

        _db.EquipmentMappingInstallations.Add(entity);
        await _db.SaveChangesAsync();

        var logNote = $"Installation <b>{entity.Name}</b> added by <b>{user.Name}</b> in <b>{activity.Name}</b>.";
        var log = new EquipmentMappingLog
        {
            EquipmentMappingActivityId = activityId,
            Note = logNote,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.Id,
            UpdatedBy = user.Id
        };

        _db.EquipmentMappingLogs.Add(log);
        await _db.SaveChangesAsync();

        return new JsonResult(new
        {
            success = true,
            installation = new { id = entity.Id, name = entity.Name, status = entity.Status, order = entity.Order },
            log = new { note = log.Note, date = log.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") }
        });
    }

    public async Task<IActionResult> OnPostDeleteInstallation(int id, int installationId)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var ins = await _db.EquipmentMappingInstallations.FindAsync(installationId);
        if (ins == null)
            return new JsonResult(new { success = false, message = "Installation not found." });

        var act = await _db.EquipmentMappingActivities.FindAsync(ins.EquipmentMappingActivityId);
        if (act == null || act.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "Invalid installation context." });

        var now = DateTime.UtcNow;
        _db.EquipmentMappingInstallations.Remove(ins);
        await _db.SaveChangesAsync();

        var delLog = new EquipmentMappingLog
        {
            EquipmentMappingActivityId = act.Id,
            Note = $"Installation <b>{ins.Name}</b> deleted by <b>{user.Name}</b> in <b>{act.Name}</b>.",
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = user.Id,
            UpdatedBy = user.Id
        };
        _db.EquipmentMappingLogs.Add(delLog);
        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true, log = new { note = delLog.Note, date = delLog.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") } });
    }

    public async Task<IActionResult> OnPostUpdateInstallation(int id, int installationId, string name)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        name = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return new JsonResult(new { success = false, message = "Name is required." });

        var ins = await _db.EquipmentMappingInstallations.FindAsync(installationId);
        if (ins == null)
            return new JsonResult(new { success = false, message = "Installation not found." });

        var act = await _db.EquipmentMappingActivities.FindAsync(ins.EquipmentMappingActivityId);
        if (act == null || act.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "Invalid installation context." });

        var oldName = ins.Name;
        var now2 = DateTime.UtcNow;
        ins.Name = name;
        ins.UpdatedAt = now2;
        ins.UpdatedBy = user.Id;
        await _db.SaveChangesAsync();

        var updLog = new EquipmentMappingLog
        {
            EquipmentMappingActivityId = act.Id,
            Note = $"Installation name changed from <b>{oldName}</b> to <b>{name}</b> by <b>{user.Name}</b> in <b>{act.Name}</b>.",
            CreatedAt = now2,
            UpdatedAt = now2,
            CreatedBy = user.Id,
            UpdatedBy = user.Id
        };
        _db.EquipmentMappingLogs.Add(updLog);
        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true, log = new { note = updLog.Note, date = updLog.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") } });
    }

    public async Task<IActionResult> OnPostUploadImagesAsync(int id)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        if (ImageFiles == null || ImageFiles.Count == 0)
            return new JsonResult(new { success = false, message = "Please select image files to upload." });

        const long maxBytes = 5L * 1024L * 1024L;
        var oversized = ImageFiles
            .Where(f => f != null && f.Length > maxBytes)
            .Select(f => Path.GetFileName(f.FileName))
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct()
            .ToList();
        if (oversized.Count > 0)
            return new JsonResult(new { success = false, message = $"Image max 5MB. Remove: {string.Join(", ", oversized)}" });

        var uploadDir = Path.Combine("wwwroot", "uploads", "mapping", id.ToString());
        Directory.CreateDirectory(uploadDir);
        var now = DateTime.UtcNow;
        var created = new List<MappingImage>();
        foreach (var f in ImageFiles)
        {
            var fileName = Path.GetFileName(f.FileName);
            var destPath = Path.Combine(uploadDir, fileName);
            using (var stream = new FileStream(destPath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }

            var webPath = $"/uploads/mapping/{id}/{fileName}";
            var entity = new MappingImage
            {
                EquipmentMappingId = id,
                Name = fileName,
                Path = webPath,
                Size = f.Length,
                IsThumbnail = false,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };
            _db.MappingImages.Add(entity);
            created.Add(entity);
        }

        await _db.SaveChangesAsync();
        var images = created.Select(e => new
        {
            id = e.Id,
            name = e.Name,
            path = e.Path,
            size = e.Size,
            isThumbnail = e.IsThumbnail,
            updatedAt = e.UpdatedAt
        }).ToList();
        return new JsonResult(new { success = true, images });
    }

    public async Task<IActionResult> OnPostSetThumbnailAsync(int id, int imageId)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var images = _db.MappingImages.Where(m => m.EquipmentMappingId == id).ToList();
        if (images.Count == 0)
            return new JsonResult(new { success = false, message = "No images to update." });

        var now = DateTime.UtcNow;
        foreach (var img in images)
        {
            img.IsThumbnail = img.Id == imageId;
            img.UpdatedAt = now;
            img.UpdatedBy = user.Id;
        }
        await _db.SaveChangesAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostRenameImageAsync(int id, int imageId, string name)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        name = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return new JsonResult(new { success = false, message = "Name is required." });

        var img = await _db.MappingImages.FindAsync(imageId);
        if (img == null || img.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "Image not found." });

        img.Name = name;
        img.UpdatedAt = DateTime.UtcNow;
        img.UpdatedBy = user.Id;
        await _db.SaveChangesAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostDeleteImageAsync(int id, int imageId)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        var img = await _db.MappingImages.FindAsync(imageId);
        if (img == null || img.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "Image not found." });

        try
        {
            if (!string.IsNullOrWhiteSpace(img.Path) && img.Path.StartsWith("/"))
            {
                var physical = Path.Combine("wwwroot", img.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(physical)) System.IO.File.Delete(physical);
            }
        }
        catch { /* ignore file delete errors */ }

        _db.MappingImages.Remove(img);
        await _db.SaveChangesAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostRenameFileAsync(int id, int fileId, string name)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        name = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return new JsonResult(new { success = false, message = "Name is required." });

        var file = await _db.FileManagements.FindAsync(fileId);
        if (file == null || file.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "File not found." });

        file.Name = name;
        file.UpdatedAt = DateTime.UtcNow;
        file.UpdatedBy = user.Id;
        await _db.SaveChangesAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostDeleteFileAsync(int id, int fileId)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        var file = await _db.FileManagements.FindAsync(fileId);
        if (file == null || file.EquipmentMappingId != id)
            return new JsonResult(new { success = false, message = "File not found." });

        try
        {
            if (!string.IsNullOrWhiteSpace(file.Path) && file.Path.StartsWith("/"))
            {
                var physical = Path.Combine("wwwroot", file.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(physical)) System.IO.File.Delete(physical);
            }
        }
        catch { }

        _db.FileManagements.Remove(file);
        await _db.SaveChangesAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostUploadFilesAsync(int id)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var mappingExists = await _db.EquipmentMappings.AnyAsync(m => m.Id == id && m.DeletedAt == null);
        if (!mappingExists)
            return new JsonResult(new { success = false, message = "Equipment mapping not found." });

        if (FilesToUpload == null || FilesToUpload.Count == 0)
            return new JsonResult(new { success = false, message = "Please select files to upload." });
        var allowed = new HashSet<string>(new[] { "xls", "xlsx", "csv", "docx", "pdf" }, StringComparer.OrdinalIgnoreCase);
        foreach (var f in FilesToUpload)
        {
            var extCheck = (System.IO.Path.GetExtension(f.FileName) ?? string.Empty).TrimStart('.');
            if (string.IsNullOrWhiteSpace(extCheck) || !allowed.Contains(extCheck))
                return new JsonResult(new { success = false, message = "Unsupported file type. Allowed: XLS, XLSX, CSV, DOCX, PDF" });
        }

        var uploadDir = Path.Combine("wwwroot", "uploads", "mapping", id.ToString(), "files");
        Directory.CreateDirectory(uploadDir);
        var now = DateTime.UtcNow;

        var created = new List<FileManagement>();
        foreach (var f in FilesToUpload)
        {
            var fileName = Path.GetFileName(f.FileName);
            var destPath = Path.Combine(uploadDir, fileName);
            using (var stream = new FileStream(destPath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }

            var webPath = $"/uploads/mapping/{id}/files/{fileName}";
            var ext = Path.GetExtension(fileName)?.TrimStart('.')?.ToLowerInvariant() ?? string.Empty;
            var entity = new FileManagement
            {
                EquipmentMappingId = id,
                Name = fileName,
                Path = webPath,
                Extension = ext,
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };
            _db.FileManagements.Add(entity);
            created.Add(entity);
        }

        await _db.SaveChangesAsync();
        var files = created.Select(e =>
        {
            long? size = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(e.Path) && e.Path.StartsWith("/"))
                {
                    var physical = Path.Combine("wwwroot", e.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(physical)) size = new FileInfo(physical).Length;
                }
            }
            catch { }
            return new
            {
                id = e.Id,
                name = e.Name,
                path = e.Path,
                extension = e.Extension,
                updatedAt = e.UpdatedAt,
                size
            };
        }).ToList();
        return new JsonResult(new { success = true, files });
    }

    public async Task<IActionResult> OnPostReorderInstallation([FromBody] ReorderPayload payload)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });
        if (payload.Installations == null)
            return new JsonResult(new { success = false, message = "Parameter is not defined." });

        var now = DateTime.Now;

        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {

            var ids = payload.Installations.Select(x => x.Id).ToList();
            var installations = _db.EquipmentMappingInstallations
                                   .Where(x => ids.Contains(x.Id))
                                   .ToList();

            foreach (var item in payload.Installations)
            {
                var data = installations.FirstOrDefault(x => x.Id == item.Id);
                if (data != null)
                {
                    data.Order = item.Order;
                }
            }

            var activity = _db.EquipmentMappingActivities.FirstOrDefault(a => a.Id == payload.ActivityId);

            var log = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = payload.ActivityId,
                Note = $"Reordered mapping position for activity <b>{activity!.Name}</b> by <b>{user.Name}</b>.",
                CreatedBy = user!.Id,
                CreatedAt = now,
                UpdatedBy = user!.Id,
                UpdatedAt = now
            };
            _db.EquipmentMappingLogs.Add(log);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new JsonResult(new
            {
                success = true,
                log = new { note = log.Note, date = log.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") }
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    public async Task<IActionResult> OnPostApproveActivity([FromBody] ApprovePayload payload)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized. Please re-login." });

        var now = DateTime.Now;
        var mappingId = 0;
        string? notificationMessage = null;
        var rolesToNotify = new List<int>();

        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var approval = _db.EquipmentMappingActivityApprovals
                .FirstOrDefault(a => a.EquipmentMappingActivityId == payload.ActivityId && a.RoleId == user.Role);
            if (approval == null)
            {
                approval = _db.EquipmentMappingActivityApprovals
                    .FirstOrDefault(a => a.EquipmentMappingActivityId == payload.ActivityId && (user.Role == UserRoles.SPV ? a.RoleId == UserRoles.SPV : a.RoleId == UserRoles.SH));
            }

            if (approval == null)
                return new JsonResult(new { success = false, message = "Approval record not found." });

            if (approval.Status)
                return new JsonResult(new { success = false, message = "You have already approved this activity." });

            var activityCheck = await _db.EquipmentMappingActivities.FindAsync(payload.ActivityId);
            if (activityCheck == null)
                return new JsonResult(new { success = false, message = "Activity not found." });

            mappingId = activityCheck.EquipmentMappingId;

            if (activityCheck.CurrentRoleId != user.Role)
                return new JsonResult(new { success = false, message = "Role mismatch: You are not authorized to approve at this stage." });

            if (activityCheck.StatusActivity != ActivityStatus.WaitingForApproval && activityCheck.StatusActivity != ActivityStatus.Approved)
                return new JsonResult(new { success = false, message = "Approval is allowed only when activity is WaitingForApproval or Approved." });


            var isMaMatch = await (from m in _db.EquipmentMappings
                                   join ma in _db.MAUnitAreas on m.UnitAreaId equals ma.UnitAreaId
                                   where m.Id == activityCheck.EquipmentMappingId && ma.MaintenanceAreaId == (user.MaintenanceAreaId ?? 0)
                                   select ma.Id).AnyAsync();

            if (!isMaMatch && user.Role != UserRoles.MANAGER)
                return new JsonResult(new { success = false, message = "Unauthorized: Maintenance Area mismatch." });

            approval.Status = true;
            approval.UpdatedAt = now;
            approval.UpdatedBy = user.Id;

            var allInstalls = _db.EquipmentMappingInstallations
                                 .Where(i => i.EquipmentMappingActivityId == payload.ActivityId)
                                 .ToList();
            var total = allInstalls.Count;
            var done = allInstalls.Count(i => i.Status);
            var progress = total > 0 ? (decimal)Math.Round((done * 100m) / total, 0) : 0m;

            var activity = await _db.EquipmentMappingActivities.FindAsync(payload.ActivityId);
            if (activity != null)
            {
                activity.Progress = progress;
                activity.StatusReady = progress == 100 ? 1 : 0;
                activity.UpdatedAt = now;
                activity.UpdatedBy = user.Id;

                if (user.Role == UserRoles.SPV)
                {
                    activity.CurrentRoleId = UserRoles.SH;
                    notificationMessage = $"Activity {activity.Name} needs your approval.";
                    rolesToNotify.Add(UserRoles.SH);
                }
                else if (user.Role == UserRoles.SH)
                {
                    activity.CurrentRoleId = UserRoles.MANAGER;
                    activity.StatusActivity = ActivityStatus.Approved;

                    if (progress == 100)
                    {
                        notificationMessage = $"Equipment {activity.Name} needs your confirmation.";
                        rolesToNotify.Add(UserRoles.MANAGER);
                    }

                    var mapping = await _db.EquipmentMappings.FindAsync(activity.EquipmentMappingId);
                    if (mapping != null)
                    {
                        mapping.Progress = activity.Progress;
                        mapping.UpdatedAt = now;
                        mapping.UpdatedBy = user.Id;
                    }
                }
                else if (user.Role == UserRoles.MANAGER)
                {
                    activity.StatusActivity = ActivityStatus.ApproveByManager;
                    var mapping = await _db.EquipmentMappings.FindAsync(activity.EquipmentMappingId);
                    if (mapping != null)
                    {
                        mapping.Progress = activity.Progress;
                        mapping.IsFinalApprove = true;
                        mapping.UpdatedAt = now;
                        mapping.UpdatedBy = user.Id;
                    }
                }
            }

            var roleName = user.Role == UserRoles.SPV ? "SPV" : (user.Role == UserRoles.SH ? "SH" : (user.Role == UserRoles.MANAGER ? "Manager" : "User"));
            var approveLog = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = payload.ActivityId,
                Note = $"{roleName} <b>{user.Name}</b> has been approved this activity",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };
            _db.EquipmentMappingLogs.Add(approveLog);

            if (!string.IsNullOrEmpty(notificationMessage) && rolesToNotify.Count > 0)
            {
                foreach (var role in rolesToNotify)
                {
                    var notification = new EquipmentMappingActivityNotification
                    {
                        EquipmentMappingActivityId = payload.ActivityId,
                        RecipientRole = role,
                        Message = notificationMessage,
                        IsRead = false,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    };
                    _db.EquipmentMappingActivityNotifications.Add(notification);
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // if (!string.IsNullOrEmpty(notificationMessage) && rolesToNotify.Count > 0)
            // {
            //     foreach (var role in rolesToNotify)
            //     {
            //         await SignalRHelper.SendNotificationToRole(role, new { message = notificationMessage, mappingId = mappingId });
            //     }
            // }
            await _notificationService.SendEquipmentMappingNotificationAsync();

            var activityStatus = (int)activity!.StatusActivity;
            return new JsonResult(new { success = true, progress, statusActivity = activityStatus, activityId = payload.ActivityId, log = new { note = approveLog.Note, date = approveLog.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") } });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new JsonResult(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
        }
    }
    public async Task<IActionResult> OnPostRejectActivity([FromBody] ApprovePayload payload)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized. Please re-login." });

        var now = DateTime.Now;
        var mappingId = 0;
        string? notificationMessage = null;
        var rolesToNotify = new List<int>();
        using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var activity = await _db.EquipmentMappingActivities.FindAsync(payload.ActivityId);
            if (activity == null)
                return new JsonResult(new { success = false, message = "Activity not found." });

            mappingId = activity.EquipmentMappingId;

            if (activity.CurrentRoleId != user.Role)
                return new JsonResult(new { success = false, message = "Role mismatch: You are not authorized to reject at this stage." });

            if (activity.StatusActivity != ActivityStatus.WaitingForApproval && activity.StatusActivity != ActivityStatus.Approved)
                return new JsonResult(new { success = false, message = "Reject is allowed only when activity is WaitingForApproval or Approved." });

            var isMaMatch = await (from m in _db.EquipmentMappings
                                   join ma in _db.MAUnitAreas on m.UnitAreaId equals ma.UnitAreaId
                                   where m.Id == activity.EquipmentMappingId && ma.MaintenanceAreaId == (user.MaintenanceAreaId ?? 0)
                                   select ma.Id).AnyAsync();

            if (!isMaMatch && user.Role != UserRoles.MANAGER)
                return new JsonResult(new { success = false, message = "Unauthorized: Maintenance Area mismatch." });

            var myApproval = await _db.EquipmentMappingActivityApprovals
                .FirstOrDefaultAsync(a => a.EquipmentMappingActivityId == payload.ActivityId && a.RoleId == user.Role);

            if (myApproval != null && myApproval.Status)
                return new JsonResult(new { success = false, message = "You have already approved this activity." });

            var approvalsQuery = _db.EquipmentMappingActivityApprovals
                .Where(a => a.EquipmentMappingActivityId == payload.ActivityId);

            if (user.Role == UserRoles.SPV)
            {
                approvalsQuery = approvalsQuery.Where(a => a.RoleId == UserRoles.SPV);
            }
            // For SH, apply to all approvals for this activityId (no role filter)

            var approvals = await approvalsQuery.ToListAsync();
            foreach (var approval in approvals)
            {
                approval.Status = false;
                if (approval.RoleId == user.Role)
                {
                    approval.Reason = payload.Reason;
                }
                approval.UpdatedAt = now;
                approval.UpdatedBy = user.Id;
            }

            var allInstalls = _db.EquipmentMappingInstallations
                                 .Where(i => i.EquipmentMappingActivityId == payload.ActivityId)
                                 .ToList();
            var total = allInstalls.Count;
            var done = allInstalls.Count(i => i.Status);
            var progress = total > 0 ? (decimal)Math.Round((done * 100m) / total, 0) : 0m;

            activity.StatusActivity = ActivityStatus.Reject;
            activity.UpdatedAt = now;
            activity.UpdatedBy = user.Id;

            // Add log entry for rejection
            var roleName = user.Role == UserRoles.SPV ? "SPV" : (user.Role == UserRoles.SH ? "SH" : (user.Role == UserRoles.MANAGER ? "Manager" : "User"));
            var rejectLog = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = activity.Id,
                Note = $"{roleName} <b>{user.Name}</b> has been rejected this activity with reason \"{payload.Reason ?? "-"}\"",
                CreatedAt = now,
                UpdatedAt = now,
                CreatedBy = user.Id,
                UpdatedBy = user.Id
            };
            _db.EquipmentMappingLogs.Add(rejectLog);

            if (user.Role == UserRoles.SPV)
            {
                notificationMessage = $"Activity {activity.Name} was rejected by Supervisor {user.Name}.";
                rolesToNotify.Add(UserRoles.STAFF);
            }
            else if (user.Role == UserRoles.SH)
            {
                notificationMessage = $"Activity {activity.Name} was rejected by Section Head {user.Name}.";
                rolesToNotify.Add(UserRoles.SPV);
                rolesToNotify.Add(UserRoles.STAFF);
            }

            if (!string.IsNullOrWhiteSpace(notificationMessage) && rolesToNotify.Count > 0)
            {
                foreach (var role in rolesToNotify.Distinct())
                {
                    var notification = new EquipmentMappingActivityNotification
                    {
                        EquipmentMappingActivityId = activity.Id,
                        RecipientRole = role,
                        Message = notificationMessage,
                        IsRead = false,
                        CreatedAt = now,
                        UpdatedAt = now,
                        CreatedBy = user.Id,
                        UpdatedBy = user.Id
                    };
                    _db.EquipmentMappingActivityNotifications.Add(notification);
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // try
            // {
            //     if (!string.IsNullOrWhiteSpace(notificationMessage) && rolesToNotify.Count > 0)
            //     {
            //         var payloadObj = new { message = notificationMessage, mappingId };
            //         foreach (var role in rolesToNotify.Distinct())
            //         {
            //             await SignalRHelper.SendNotificationToRole(role, payloadObj);
            //         }
            //     }
            // }
            // catch
            // {
            // }
            await _notificationService.SendEquipmentMappingNotificationAsync();

            return new JsonResult(new { success = true, progress, statusActivity = (int)ActivityStatus.Reject, activityId = payload.ActivityId, log = new { note = rejectLog.Note, date = rejectLog.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") } });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new JsonResult(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
        }
    }
    public async Task<IActionResult> OnGetActivityLogs(int id, int activityId)
    {
        try
        {
            var logs = await _db.EquipmentMappingLogs
                                .Where(l => l.EquipmentMappingActivityId == activityId)
                                .OrderByDescending(l => l.CreatedAt)
                                .Take(5)
                                .Select(l => new
                                {
                                    note = l.Note,
                                    date = l.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                                })
                                .ToListAsync();

            return new JsonResult(logs);
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, message = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostSaveMapping([FromBody] SaveMappingPayload payload)
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, message = "Unauthorized. Please re-login." });

        if (payload.Items == null)
            return new JsonResult(new { success = false, message = "Items not provided." });

        var now = DateTime.Now;

        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var installationIds = payload.Items.Select(x => x.InstallationId).ToList();
            var installations = _db.EquipmentMappingInstallations
                                   .Where(i => installationIds.Contains(i.Id))
                                   .ToList();

            foreach (var item in payload.Items)
            {
                var data = installations.FirstOrDefault(i => i.Id == item.InstallationId);
                if (data != null)
                {
                    data.Status = item.Checked;
                    data.UpdatedBy = user.Id;
                    data.UpdatedAt = now;
                }
            }

            var allInstalls = _db.EquipmentMappingInstallations
                                 .Where(i => i.EquipmentMappingActivityId == payload.ActivityId)
                                 .ToList();
            var total = allInstalls.Count;
            var done = allInstalls.Count(i => i.Status);
            var progress = total > 0 ? (decimal)Math.Round((done * 100m) / total, 0) : 0m;

            var activity = _db.EquipmentMappingActivities.FirstOrDefault(a => a.Id == payload.ActivityId);
            if (activity != null)
            {
                var equipmentMapping = _db.EquipmentMappings.FirstOrDefault(e => e.Id == activity.EquipmentMappingId);
                if (equipmentMapping != null)
                {
                    equipmentMapping.Progress = 0;
                    equipmentMapping.UpdatedAt = now;
                    equipmentMapping.UpdatedBy = user.Id;
                }

                activity.StatusMapping = payload.MappingStatus ? 1 : 0;
                activity.StatusNyCheck = done > 0 ? 2 : (payload.NyCheck ? 1 : 0);
                activity.Remark = payload.Remark ?? "";
                activity.StatusActivity = ActivityStatus.WaitingForApproval;
                activity.StatusReady = progress == 100 ? 1 : 0;
                activity.Progress = progress;
                activity.UpdatedAt = now;
                activity.UpdatedBy = user.Id;
                if (payload.MappingStatus)
                {
                    activity.MappingStatusUpdatedAt = now;
                }
            }

            if (!string.IsNullOrWhiteSpace(payload.Remark))
            {
                var issue = new EquipmentMappingActivityIssue
                {
                    EquipmentMappingActivityId = payload.ActivityId,
                    Description = payload.Remark!.Trim(),
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                };
                _db.EquipmentMappingActivityIssues.Add(issue);
            }
            var approval = _db.EquipmentMappingActivityApprovals
                .FirstOrDefault(a => a.EquipmentMappingActivityId == payload.ActivityId && a.RoleId == user.Role);
            if (approval != null)
            {
                approval.Status = true;
                approval.UpdatedAt = now;
                approval.UpdatedBy = user.Id;
            }

            var selectedNames = string.Join(", ", installations.Where(i => i.Status).Select(i => i.Name));
            var remarkText = string.IsNullOrWhiteSpace(payload.Remark) ? "" : $" with remark '{payload.Remark.Trim()}'";
            var checkedText = string.IsNullOrWhiteSpace(selectedNames) ? "-" : selectedNames;

            var progressText = progress == 100 ? ", progress: 100%" : "";
            var mappingStatusText = (payload.MappingStatus && payload.NyCheck)
                                    ? $". All mapping checks passed{progressText}"
                                    : "";

            var noteText = $"{checkedText} has been checked{remarkText}{mappingStatusText}, updated by {user.Name}";

            var log = new EquipmentMappingLog
            {
                EquipmentMappingActivityId = payload.ActivityId,
                Note = noteText,
                CreatedBy = user.Id,
                CreatedAt = now,
                UpdatedBy = user.Id,
                UpdatedAt = now
            };
            _db.EquipmentMappingLogs.Add(log);

            if (activity != null)
            {
                var notificationMessage = $"Activity {activity.Name} needs your approval.";
                var notification = new EquipmentMappingActivityNotification
                {
                    EquipmentMappingActivityId = payload.ActivityId,
                    RecipientRole = UserRoles.SPV,
                    Message = notificationMessage,
                    IsRead = false,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                };
                _db.EquipmentMappingActivityNotifications.Add(notification);
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            if (activity != null)
            {
                await _notificationService.SendEquipmentMappingNotificationAsync();
                // var notificationMessage = $"Activity {activity.Name} needs your approval.";
                // await SignalRHelper.SendNotificationToRole(UserRoles.SPV, new { message = notificationMessage, mappingId = activity.EquipmentMappingId });
            }

            var latestInstDate = (from i in _db.EquipmentMappingInstallations
                                  join a in _db.EquipmentMappingActivities on i.EquipmentMappingActivityId equals a.Id
                                  where a.EquipmentMappingId == activity!.EquipmentMappingId
                                  select (DateTime?)i.UpdatedAt)
                                 .OrderByDescending(x => x)
                                 .FirstOrDefault();
            var latestInstDateText = latestInstDate.HasValue ? latestInstDate.Value.ToString("dd/MM/yyyy HH:mm") : "-";
            var earliestMapCreatedAt = _db.EquipmentMappingActivities
                .Where(a => a.EquipmentMappingId == activity!.EquipmentMappingId)
                .OrderBy(a => a.CreatedAt)
                .Select(a => a.CreatedAt)
                .FirstOrDefault();
            var latestMapStatusDateText = earliestMapCreatedAt == default ? "-" : earliestMapCreatedAt.ToString("dd/MM/yyyy HH:mm");

            var shApproval = await _db.EquipmentMappingActivityApprovals
                .FirstOrDefaultAsync(a => a.EquipmentMappingActivityId == payload.ActivityId && a.RoleId == UserRoles.SH);
            var isShApproved = shApproval?.Status ?? false;

            var approvals = await _db.EquipmentMappingActivityApprovals
                .Where(a => a.EquipmentMappingActivityId == payload.ActivityId && a.Status)
                .ToListAsync();

            var spvApp = approvals.FirstOrDefault(a => a.RoleId == UserRoles.SPV);
            var shApp = approvals.FirstOrDefault(a => a.RoleId == UserRoles.SH);
            var managerApp = approvals.FirstOrDefault(a => a.RoleId == UserRoles.MANAGER);

            var statusText = ((int)activity!.StatusActivity) == 0 ? "-" :
                (((int)activity.StatusActivity) == 1 ? "Waiting For Approval" :
                (((int)activity.StatusActivity) == 2 ? "Rejected" :
                (((int)activity.StatusActivity) == 3 ? "Approved" : "Approved By Manager")));

            return new JsonResult(new
            {
                success = true,
                progress,
                statusActivity = (int)activity!.StatusActivity,
                statusText,
                activityId = payload.ActivityId,
                statusMapping = (activity!.StatusMapping == 1 && !isShApproved) ? 0 : activity.StatusMapping,
                realStatusMapping = activity.StatusMapping,
                statusReady = (activity!.StatusReady == 1 && !isShApproved) ? 0 : activity.StatusReady,
                statusNyCheck = (activity!.StatusNyCheck == 1 && !isShApproved) ? 0 : activity.StatusNyCheck,
                latestInstallationUpdatedAt = latestInstDateText,
                latestMappingStatusUpdatedAt = latestMapStatusDateText,
                latestRemark = remarkText,
                spvApprovedDate = spvApp?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
                shApprovedDate = shApp?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
                managerApprovedDate = managerApp?.UpdatedAt.ToString("dd/MM/yyyy HH:mm") ?? "-",
                log = new { note = log.Note, date = log.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") }
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
        }
    }

    public async Task<JsonResult> OnGetBasicInformationAsync(int Id)
    {
        try
        {
            var user = CurrentUser;
            if (user == null)
                return new JsonResult(new { ok = false, message = "Unauthorized. Please re-login." });

            var query = from A in _db.EquipmentMappings
                        join B in _db.UnitAreas on A.UnitAreaId equals B.Id
                        join E in _db.MAUnitAreas on B.Id equals E.UnitAreaId
                        join C in _db.EquipmentTypes on A.EquipmentTypeId equals C.Id
                        join D in _db.Disciplines on C.DisciplineId equals D.Id
                        where A.Id == Id
                        select new
                        {
                            A.TagNumber,
                            A.Description,
                            C.DisciplineId,
                            DisciplineName = D.Name,
                            UnitArea = B.Name,
                            E.MaintenanceAreaId,
                            EquipmentName = C.Name,
                            A.CriticalRating
                        };

            if (user.Role == UserRoles.STAFF)
            {
                query = query.Where(x =>
                    x.MaintenanceAreaId == user.MaintenanceAreaId
                );
            }
            else if (user.Role == UserRoles.SPV || user.Role == UserRoles.SH)
            {
                query = query.Where(x =>
                    x.MaintenanceAreaId == user.MaintenanceAreaId
                );
            }


            var result = query.FirstOrDefault();

            if (result == null)
                return new JsonResult(new { ok = false, message = "Not Found" });

            string ratingName = result.CriticalRating switch
            {
                1 => "LOW",
                2 => "MEDIUM",
                3 => "HIGH",
                _ => ""
            };

            var oldEMI = await _db.EquipmentMappingInformations
                .Where(x => x.EquipmentMappingId == Id)
                .OrderBy(x => x.Id)
                .ToListAsync();

            var response = new List<object>
            {
                new { Label = "Discipline", Value = result.DisciplineName },
                new { Label = "Tag Number", Value = result.TagNumber },
                new { Label = "Description", Value = result.Description },
                new { Label = "Unit Area", Value = result.UnitArea },
                new { Label = "Equipment Type", Value = result.EquipmentName },
                new { Label = "Critical Rating", Value = ratingName },
            };

            List<object> additionalInfo;

            if (oldEMI.Any())
            {
                additionalInfo = oldEMI
                    .Select(x => new { Label = x.Label, Value = x.Value })
                    .ToList<object>();
            }
            else if (user.DisciplineId == 2)
            {
                additionalInfo = DocumentTitles.List
                    .Where(x => x.IsDefault)
                    .Select(x => new { Label = x.Label, Value = "-" })
                    .ToList<object>();
            }
            else
            {
                additionalInfo = new List<object>();
            }

            response.AddRange(additionalInfo);

            bool allowOperation =
                user.Role == UserRoles.STAFF &&
                user.DisciplineId.Equals(result.DisciplineId) &&
                user.MaintenanceAreaId.Equals(result.MaintenanceAreaId);

            return new JsonResult(new { ok = true, data = response, allowOperation = allowOperation });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                ok = false,
                message = "Failed retrieving basic information!",
                error = ex.Message
            });
        }
    }
    public async Task<JsonResult> OnGetBasicInformationItemAsync(int Id)
    {
        try
        {
            var user = CurrentUser;
            if (user == null)
                return new JsonResult(new { ok = false, message = "Unauthorized. Please re-login." });

            var item = await (
                from A in _db.EquipmentMappings
                join B in _db.UnitAreas
                    on A.UnitAreaId equals B.Id
                join M in _db.MAUnitAreas
                    on B.Id equals M.UnitAreaId
                join C in _db.EquipmentTypes
                    on A.EquipmentTypeId equals C.Id
                join D in _db.Disciplines
                    on C.DisciplineId equals D.Id
                where A.Id == Id
                select new
                {
                    A.TagNumber,

                    DisciplineId = D.Id,
                    DisciplineName = D.Name,

                    MaintenanceAreaId = M.MaintenanceAreaId,

                    UnitId = B.Id,
                    UnitCode = B.Code,

                    EquipmentTypeId = C.Id,
                    EquipmentTypeName = C.Name,

                    A.Description,
                    A.CriticalRating
                }
            )
            .AsNoTracking()
            .FirstOrDefaultAsync();

            if (item == null)
                return new JsonResult(new { ok = false, message = "Not Found" });

            var types = await (
                from A in _db.EquipmentTypes
                where A.DisciplineId == item.DisciplineId
                select new
                {
                    A.Id,
                    A.Name
                }
            ).ToListAsync();


            var units = await (
                from A in _db.UnitAreas
                join B in _db.MAUnitAreas
                    on A.Id equals B.UnitAreaId
                join C in _db.MaintenanceAreas
                    on B.MaintenanceAreaId equals C.Id
                where B.MaintenanceAreaId == item.MaintenanceAreaId
                select new
                {
                    Id = A.Id,
                    Name = A.Code
                }
            )
            .ToListAsync();
            var isElectrical = user.DisciplineId == 2 && item.DisciplineId == 2;

            var extras = await (
                from A in _db.EquipmentMappingInformations
                where A.EquipmentMappingId == Id
                orderby A.Id ascending
                select new
                {
                    A.Id,
                    A.Key,
                    A.Label,
                    A.Value,
                    A.IsDefault
                }
            ).ToListAsync();

            return new JsonResult(new { ok = true, data = new { isElectrical = isElectrical, item = item, types = types, units = units, titles = DocumentTitles.List, extras = extras } });
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                ok = false,
                message = "Failed retrieving basic information!",
                error = ex.Message
            });
        }
    }

    public async Task<JsonResult> OnPostUpsertBasicInformation(int Id, [FromBody] BasicInformationRequest request)
    {
        if (!ModelState.IsValid)
            return new JsonResult(new { success = false, message = "Invalid parameter request, please check the mandatory fields !" });

        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { ok = false, message = "Unauthorized. Please re-login." });

        var now = DateTime.UtcNow;

        var equipment = await _db.EquipmentMappings.FirstOrDefaultAsync(x => x.Id == Id);

        if (equipment == null)
            return new JsonResult(new { success = false, message = "Equipment not found !" });

        var isDuplicate = await _db.EquipmentMappings.AnyAsync(x => x.TagNumber == request.TagNumber && x.Id != Id);

        if (isDuplicate)
        {
            return new JsonResult(new
            {
                success = false,
                message = $"Failed to saved, equipment tag number '{request.TagNumber}' is already exists !"
            });
        }

        equipment.TagNumber = request.TagNumber;
        equipment.Description = request.Description;
        equipment.EquipmentTypeId = request.EquipmentTypeId;
        equipment.UnitAreaId = request.UnitId;
        equipment.CriticalRating = request.CriticalRating;
        equipment.UpdatedAt = now;
        equipment.UpdatedBy = user.Id;

        var listAdditionalInfo = DocumentTitles.List
        .Where(x => x.IsDefault)
        .Select(x => new AdditionalInfoDto
        {
            Key = x.Key,
            Label = x.Label,
            Value = ""
        })
        .ToList();

        var oldEMI = await _db.EquipmentMappingInformations
            .Where(x => x.EquipmentMappingId == equipment.Id)
            .ToListAsync();

        var emiLookup = oldEMI.ToDictionary(
            x => $"{x.Key}|{x.Label}",
            x => x
        );

        foreach (var info in request.AdditionalInfo)
        {
            if (string.IsNullOrEmpty(info.Key))
                continue;

            var lookupKey = $"{info.Key}|{info.Label ?? "--No Label--"}";
            if (emiLookup.TryGetValue(lookupKey, out var existing))
            {
                existing.Value = info.Value ?? "";
                existing.UpdatedAt = now;
                existing.UpdatedBy = user.Id;
            }
            else
            {
                var newInfo = new EquipmentMappingInformation
                {
                    EquipmentMappingId = equipment.Id,
                    Key = info.Key,
                    Label = info.Label ?? "--No Label--",
                    Value = info.Value ?? "",
                    IsDefault = info.IsDefault,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                };
                _db.EquipmentMappingInformations.Add(newInfo);

                emiLookup[lookupKey] = newInfo;
            }
        }

        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true, message = $"Update basic information for equipment tag number {equipment.TagNumber} has been successfully!" });
    }

    public async Task<JsonResult> OnPostDeleteAdditionalInfo([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("mapId", out var mapIdProp) || !body.TryGetProperty("addId", out var addIdProp))
            return new JsonResult(new { success = false, message = "Invalid parameter request!" });

        int mapId = mapIdProp.GetInt32();
        int addId = addIdProp.GetInt32();

        var emi = await _db.EquipmentMappingInformations
            .FirstOrDefaultAsync(x => x.Id == addId && x.EquipmentMappingId == mapId);

        if (emi == null)
            return new JsonResult(new { success = false, message = "Additional info not found!" });

        _db.EquipmentMappingInformations.Remove(emi);
        await _db.SaveChangesAsync();

        return new JsonResult(new { success = true, message = "Deleted successfully!" });
    }

}
