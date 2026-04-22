using System.Collections.Generic;
using System.Linq;

public class MonitoringCategory
{
    public int Id { get; set; }
    public int DisciplineId { get; set; }
    public string Name { get; set; }
}

public static class MonitoringCategoryInstallations
{
    private static readonly List<MonitoringCategory> _categories =
        new List<MonitoringCategory>
        {
            new MonitoringCategory { Id = 1, DisciplineId = 3, Name = "Remove" },
            new MonitoringCategory { Id = 2, DisciplineId = 3, Name = "Repair" },
            new MonitoringCategory { Id = 3, DisciplineId = 3, Name = "Kalibrasi" },
            new MonitoringCategory { Id = 4, DisciplineId = 3, Name = "Function Test" },

            new MonitoringCategory { Id = 5, DisciplineId = 5, Name = "Gas Freeing / Dekontaminasi" },
            new MonitoringCategory { Id = 6, DisciplineId = 5, Name = "Unbolting" },
            new MonitoringCategory { Id = 7, DisciplineId = 5, Name = "Repair / Bolting" },
            new MonitoringCategory { Id = 8, DisciplineId = 5, Name = "Test" },

            new MonitoringCategory { Id = 9, DisciplineId = 4, Name = "Dismantle" },
            new MonitoringCategory { Id = 10, DisciplineId = 4, Name = "Repair (Workshop / Onsite)" },
            new MonitoringCategory { Id = 11, DisciplineId = 4, Name = "Assembly" },
            new MonitoringCategory { Id = 12, DisciplineId = 4, Name = "Test" },

            new MonitoringCategory { Id = 13, DisciplineId = 2, Name = "Dismantle" },
            new MonitoringCategory { Id = 12, DisciplineId = 2, Name = "Repair" },
            new MonitoringCategory { Id = 12, DisciplineId = 2, Name = "Assembly" },
            new MonitoringCategory { Id = 12, DisciplineId = 2, Name = "Solo Run / Function Test" }
        };

    public static List<MonitoringCategory> GetByDiscipline(int disciplineId)
    {
        return _categories
            .Where(x => x.DisciplineId == disciplineId)
            .OrderBy(x => x.Id).ToList();
    }
}
