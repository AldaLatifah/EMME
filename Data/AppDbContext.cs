using Microsoft.EntityFrameworkCore;
using Velex.Models;

namespace Velex.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<MaintenanceArea> MaintenanceAreas => Set<MaintenanceArea>();
    public DbSet<Discipline> Disciplines => Set<Discipline>();
    public DbSet<UnitArea> UnitAreas => Set<UnitArea>();
    public DbSet<EquipmentType> EquipmentTypes => Set<EquipmentType>();
    public DbSet<EquipmentMapping> EquipmentMappings => Set<EquipmentMapping>();
    public DbSet<EquipmentMappingActivity> EquipmentMappingActivities => Set<EquipmentMappingActivity>();
    public DbSet<MappingImage> MappingImages => Set<MappingImage>();
    public DbSet<FileManagement> FileManagements => Set<FileManagement>();
    public DbSet<Configuration> Configurations => Set<Configuration>();
    public DbSet<MAUnitArea> MAUnitAreas => Set<MAUnitArea>();
    public DbSet<User> Users => Set<User>();
    public DbSet<EquipmentMappingActivityApproval> EquipmentMappingActivityApprovals => Set<EquipmentMappingActivityApproval>();
    public DbSet<EquipmentMappingInformation> EquipmentMappingInformations => Set<EquipmentMappingInformation>();
    public DbSet<EquipmentMappingInstallation> EquipmentMappingInstallations => Set<EquipmentMappingInstallation>();
    public DbSet<EquipmentMappingLog> EquipmentMappingLogs => Set<EquipmentMappingLog>();
    public DbSet<EquipmentMappingActivityIssue> EquipmentMappingActivityIssues => Set<EquipmentMappingActivityIssue>();
    public DbSet<MonitoringActivity> MonitoringActivities => Set<MonitoringActivity>();
    public DbSet<MonitoringIssue> MonitoringIssues => Set<MonitoringIssue>();
    public DbSet<MonitoringRepairActivity> MonitoringRepairActivities => Set<MonitoringRepairActivity>();
    public DbSet<MonitoringRepairActivityFile> MonitoringRepairActivityFiles => Set<MonitoringRepairActivityFile>();
    public DbSet<MonitoringRepairActivityInstallation> MonitoringRepairActivityInstallations => Set<MonitoringRepairActivityInstallation>();
    public DbSet<MonitoringRepairActivityLog> MonitoringRepairActivityLogs => Set<MonitoringRepairActivityLog>();
    public DbSet<MonitoringActivityLog> MonitoringActivityLogs => Set<MonitoringActivityLog>();
    public DbSet<MonitoringIssueLog> MonitoringIssueLogs => Set<MonitoringIssueLog>();
    public DbSet<EquipmentMappingActivityNotification> EquipmentMappingActivityNotifications => Set<EquipmentMappingActivityNotification>();

}
