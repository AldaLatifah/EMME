using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Velex.Data;
using Velex.Models;
using Velex.Helpers;
using ExcelDataReader;
using ClosedXML.Excel;
using System.Text;

namespace Velex.Pages.Equipment;

[AuthorizeRole(4)]
public class AddModel : BaseAuthModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    public AddModel(IWebHostEnvironment env, AppDbContext db)
    {
        _env = env;
        _db = db;
    }

    public SelectList CriticalRatingOptions { get; private set; } = default!;

    public void OnGet()
    {
        LoadOptions();
    }

    private void LoadOptions()
    {
        CriticalRatingOptions = new SelectList(new[]
        {
            new { Id = 1, Name = "LOW" },
            new { Id = 2, Name = "MEDIUM" },
            new { Id = 3, Name = "HIGH" },
        }, "Id", "Name");
    }

    public JsonResult OnGetUnitArea()
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(Array.Empty<object>());

        var unitAreas = _db.MAUnitAreas
            .Where(ma => ma.MaintenanceAreaId == user.MaintenanceAreaId)
            .Join(
                _db.UnitAreas,
                ma => ma.UnitAreaId,
                ua => ua.Id,
                (ma, ua) => new
                {
                    Id = ua.Id,
                    Name = ua.Code
                }
            )
            .OrderBy(x => x.Name)
            .ToList();

        return new JsonResult(unitAreas);
    }

    public JsonResult OnGetEquipmentType()
    {
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(Array.Empty<object>());

        var types = _db.EquipmentTypes
            .Where(x => x.DisciplineId == user.DisciplineId)
            .Select(x => new { x.Id, x.Name })
            .OrderBy(x => x.Name)
            .ToList();

        return new JsonResult(types);
    }

    [BindProperty]
    public IFormFile? ImportFile { get; set; }
    public class EquipmentInput
    {
        public int? UnitAreaId { get; set; }
        public int? EquipmentTypeId { get; set; }
        public string TagNo { get; set; } = "";
        public string Description { get; set; } = "";
        public int? CriticalRating { get; set; }
    }

    [BindProperty]
    public List<EquipmentInput> Equipments { get; set; } = new();

    public class ExcelRowError
    {
        public int Row { get; set; }
        public string TagNumber { get; set; } = "-";
        public List<string> Messages { get; set; } = new List<string>();
    }


    public async Task<IActionResult> OnPostAsync()
    {
        LoadOptions();
        var user = CurrentUser;
        if (user == null)
            return new JsonResult(new { success = false, errors = new[] { "Unauthorized account, please re-login." } });

        if (Equipments == null || !Equipments.Any())
            return new JsonResult(new { success = false, errors = new[] { "No equipment data to save." } });

        foreach (var e in Equipments)
        {
            if (e.UnitAreaId == null || e.UnitAreaId == 0)
                return new JsonResult(new { success = false, errors = new[] { $"Unit Area is required for Tag {e.TagNo}" } });

            if (e.EquipmentTypeId == null || e.EquipmentTypeId == 0)
                return new JsonResult(new { success = false, errors = new[] { $"Equipment Type is required for Tag {e.TagNo}" } });
        }

        var tagNos = Equipments.Select(x => x.TagNo).ToList();
        var existingTags = await _db.EquipmentMappings
            .Where(x => tagNos.Contains(x.TagNumber))
            .Select(x => x.TagNumber)
            .ToListAsync();

        if (existingTags.Any())
            return new JsonResult(new { success = false, errors = new[] { "Duplicate Tag Numbers: " + string.Join(", ", existingTags) } });

        var now = DateTime.Now;

        using var trx = await _db.Database.BeginTransactionAsync();
        try
        {
            foreach (var e in Equipments)
            {
                if (string.IsNullOrWhiteSpace(e.TagNo)) continue;

                _db.EquipmentMappings.Add(new EquipmentMapping
                {
                    UnitAreaId = e.UnitAreaId.Value,
                    EquipmentTypeId = e.EquipmentTypeId.Value,
                    TagNumber = e.TagNo,
                    Description = e.Description ?? "",
                    CriticalRating = e.CriticalRating ?? 0,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = user.Id,
                    UpdatedBy = user.Id
                });
            }

            await _db.SaveChangesAsync();
            await trx.CommitAsync();
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            await trx.RollbackAsync();
            return new JsonResult(new { success = false, errors = new[] { ex.Message } });
        }
    }
    // public async Task<IActionResult> OnPostImportAsync()
    // {
    //     LoadOptions();

    //     if (ImportFile == null || ImportFile.Length == 0)
    //         return new JsonResult(new { success = false, message = "Please upload a valid Excel document!" });

    //     System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    //     var rows = new List<EquipmentTempRow>();

    //     var errorMap = new Dictionary<string, List<int>>();

    //     void AddError(string key, int row)
    //     {
    //         if (!errorMap.ContainsKey(key))
    //             errorMap[key] = new List<int>();

    //         errorMap[key].Add(row);
    //     }

    //     using (var stream = ImportFile.OpenReadStream())
    //     using (var reader = ExcelReaderFactory.CreateReader(stream))
    //     {
    //         var conf = new ExcelDataSetConfiguration
    //         {
    //             ConfigureDataTable = _ => new ExcelDataTableConfiguration
    //             {
    //                 UseHeaderRow = true
    //             }
    //         };

    //         var result = reader.AsDataSet(conf);

    //         if (!result.Tables.Contains("01-upload"))
    //             return new JsonResult(new { success = false, message = "Sheet '01-upload' not found!" });

    //         var table = result.Tables["01-upload"];

    //         for (int i = 0; i < table.Rows.Count; i++)
    //         {
    //             var row = table.Rows[i];

    //             string discipline = row[0]?.ToString()?.Trim() ?? "";
    //             string unitArea = row[1]?.ToString()?.Trim() ?? "";
    //             string equipmentType = row[2]?.ToString()?.Trim() ?? "";
    //             string tagNo = row[3]?.ToString()?.Trim() ?? "";
    //             string description = row[4]?.ToString()?.Trim() ?? "";
    //             string criticalRatingStr = row[5]?.ToString()?.Trim() ?? "";

    //             if (string.IsNullOrWhiteSpace(unitArea) ||
    //                 string.IsNullOrWhiteSpace(equipmentType) ||
    //                 string.IsNullOrWhiteSpace(tagNo))
    //             {
    //                 AddError("Missing required field (Unit Area / Equipment Type / TagNo)", i + 2);
    //                 continue;
    //             }

    //             rows.Add(new EquipmentTempRow
    //             {
    //                 Discipline = discipline,
    //                 UnitArea = unitArea,
    //                 EquipmentType = equipmentType,
    //                 TagNo = tagNo,
    //                 Description = description,
    //                 CriticalRating = criticalRatingStr,
    //                 RowNumber = i + 2
    //             });
    //         }
    //     }

    //     if (!rows.Any())
    //         return new JsonResult(new { success = false, message = "Empty Excel data!" });

    //     var userCurrent = CurrentUser;
    //     if (userCurrent == null)
    //         return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

    //     var excelEquipmentTypes = rows.Select(r => r.EquipmentType).ToHashSet();
    //     var excelUnitAreas = rows.Select(r => r.UnitArea).ToHashSet();
    //     var importTagNos = rows.Select(r => r.TagNo).ToHashSet();

    //     var equipmentTypeMap = await _db.EquipmentTypes
    //         .Where(x => excelEquipmentTypes.Contains(x.Name)
    //             && x.DisciplineId == userCurrent.DisciplineId)
    //         .Select(x => new { x.Name, x.Id })
    //         .ToDictionaryAsync(x => x.Name, x => x.Id);

    //     var unitAreaMap = await (
    //         from ua in _db.UnitAreas
    //         join ma in _db.MAUnitAreas on ua.Id equals ma.UnitAreaId
    //         where excelUnitAreas.Contains(ua.Code)
    //             && ma.MaintenanceAreaId == userCurrent.MaintenanceAreaId
    //         select new { ua.Code, ua.Id }
    //     ).ToDictionaryAsync(x => x.Code, x => x.Id);

    //     var existingTagSet = (await _db.EquipmentMappings
    //         .Where(x => importTagNos.Contains(x.TagNumber))
    //         .Select(x => x.TagNumber)
    //         .ToListAsync())
    //         .ToHashSet();

    //     var nowTime = DateTime.Now;
    //     var newEquipments = new List<EquipmentMapping>();
    //     var excelDuplicateCheck = new HashSet<string>();

    //     foreach (var r in rows)
    //     {
    //         bool valid = true;

    //         if (!equipmentTypeMap.TryGetValue(r.EquipmentType, out var typeId))
    //         {
    //             AddError("Invalid Equipment Type or outside your Discipline", r.RowNumber);
    //             valid = false;
    //         }

    //         if (!unitAreaMap.TryGetValue(r.UnitArea, out var unitId))
    //         {
    //             AddError("Invalid Unit Area or outside your Maintenance Area", r.RowNumber);
    //             valid = false;
    //         }

    //         if (!excelDuplicateCheck.Add(r.TagNo))
    //         {
    //             AddError("Duplicate TagNo in Excel", r.RowNumber);
    //             valid = false;
    //         }

    //         if (existingTagSet.Contains(r.TagNo))
    //         {
    //             AddError("TagNo already exists in system", r.RowNumber);
    //             valid = false;
    //         }

    //         int.TryParse(r.CriticalRating, out int rating);

    //         if (!valid) continue;

    //         newEquipments.Add(new EquipmentMapping
    //         {
    //             UnitAreaId = unitId,
    //             EquipmentTypeId = typeId,
    //             TagNumber = r.TagNo,
    //             Description = r.Description,
    //             CriticalRating = rating,
    //             CreatedAt = nowTime,
    //             UpdatedAt = nowTime,
    //             CreatedBy = userCurrent.Id,
    //             UpdatedBy = userCurrent.Id
    //         });
    //     }

    //     int insertedCount = 0;

    //     _db.ChangeTracker.AutoDetectChangesEnabled = false;

    //     using var transaction = await _db.Database.BeginTransactionAsync();
    //     try
    //     {
    //         const int batchSize = 1000;

    //         for (int i = 0; i < newEquipments.Count; i += batchSize)
    //         {
    //             var batch = newEquipments.Skip(i).Take(batchSize).ToList();

    //             await _db.EquipmentMappings.AddRangeAsync(batch);
    //             await _db.SaveChangesAsync();

    //             insertedCount += batch.Count;
    //             _db.ChangeTracker.Clear();
    //         }

    //         await transaction.CommitAsync();
    //     }
    //     catch (Exception ex)
    //     {
    //         await transaction.RollbackAsync();
    //         return new JsonResult(new
    //         {
    //             success = false,
    //             message = "Database error occurred during import.",
    //             detail = ex.Message
    //         });
    //     }
    //     finally
    //     {
    //         _db.ChangeTracker.AutoDetectChangesEnabled = true;
    //     }

    //     string? errorMessage = null;

    //     if (errorMap.Any())
    //     {
    //         var messages = errorMap.Select(e =>
    //             $"<strong>{e.Key}</strong>:<br/>Please check row number:<br/> {string.Join(", ", e.Value.Distinct())}"
    //         );

    //         errorMessage = string.Join("<br/><br/>", messages);
    //     }

    //     if (insertedCount == 0)
    //     {
    //         return new JsonResult(new
    //         {
    //             success = false,
    //             inserted = 0,
    //             error = errorMessage,
    //             message = errorMessage == null
    //                 ? "Import failed, no data was inserted, because all import data already exists !"
    //                 : $"Import failed, no data was inserted with an error message: <br/> {errorMessage}"
    //         });
    //     }

    //     return new JsonResult(new
    //     {
    //         success = true,
    //         inserted = insertedCount,
    //         error = errorMessage,
    //         message = errorMessage == null
    //             ? $"Import successfull. {insertedCount} rows has been inserted !"
    //             : $"Import completed with warnings. {insertedCount} rows inserted !<br/>Warning errors : {errorMessage}"
    //     });

    // }

    public async Task<IActionResult> OnPostImportAsync()
    {
        LoadOptions();

        if (ImportFile == null || ImportFile.Length == 0)
            return new JsonResult(new { success = false, message = "Please upload a valid Excel document!" });

        System.Text.Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var rows = new List<EquipmentTempRow>();

        using (var stream = ImportFile.OpenReadStream())
        using (var reader = ExcelReaderFactory.CreateReader(stream))
        {
            var conf = new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            };

            var result = reader.AsDataSet(conf);

            if (!result.Tables.Contains("01-upload"))
                return new JsonResult(new { success = false, message = "Sheet '01-upload' not found!" });

            var table = result.Tables["01-upload"];

            for (int i = 0; i < table.Rows.Count; i++)
            {
                var row = table.Rows[i];
                rows.Add(new EquipmentTempRow
                {
                    Discipline = row[0]?.ToString()?.Trim() ?? "",
                    UnitArea = row[1]?.ToString()?.Trim() ?? "",
                    EquipmentType = row[2]?.ToString()?.Trim() ?? "",
                    TagNo = row[3]?.ToString()?.Trim() ?? "",
                    Description = row[4]?.ToString()?.Trim() ?? "",
                    CriticalRating = row[5]?.ToString()?.Trim() ?? "",
                    RowNumber = i + 2
                });
            }
        }

        if (!rows.Any())
            return new JsonResult(new { success = false, message = "Empty Excel data!" });

        var userCurrent = CurrentUser;
        if (userCurrent == null)
            return new JsonResult(new { success = false, message = "Unauthorized account, please re-login." });

        var excelEquipmentTypes = rows.Select(r => r.EquipmentType).ToHashSet();
        var excelUnitAreas = rows.Select(r => r.UnitArea).ToHashSet();
        var importTagNos = rows.Select(r => r.TagNo).ToHashSet();

        var equipmentTypeMap = await _db.EquipmentTypes
            .Where(x => excelEquipmentTypes.Contains(x.Name) && x.DisciplineId == userCurrent.DisciplineId)
            .ToDictionaryAsync(x => x.Name, x => x.Id);

        var unitAreaMap = await (
            from ua in _db.UnitAreas
            join ma in _db.MAUnitAreas on ua.Id equals ma.UnitAreaId
            where excelUnitAreas.Contains(ua.Code) && ma.MaintenanceAreaId == userCurrent.MaintenanceAreaId
            select new { ua.Code, ua.Id }
        ).ToDictionaryAsync(x => x.Code, x => x.Id);

        var existingTagSet = (await _db.EquipmentMappings
            .Where(x => importTagNos.Contains(x.TagNumber))
            .Select(x => x.TagNumber)
            .ToListAsync())
            .ToHashSet();

        var rowErrors = new List<ExcelRowError>();
        var excelDuplicateCheck = new HashSet<string>();

        foreach (var r in rows)
        {
            var errors = new List<string>();

            string unitArea = r.UnitArea?.Trim() ?? "";
            string equipmentType = r.EquipmentType?.Trim() ?? "";
            string tagNo = (r.TagNo?.Trim().ToUpper()) ?? "";

            if (string.IsNullOrWhiteSpace(unitArea)) errors.Add("UNIT AREA IS EMPTY");
            if (string.IsNullOrWhiteSpace(equipmentType)) errors.Add("EQUIPMENT TYPE IS EMPTY");
            if (string.IsNullOrWhiteSpace(tagNo)) errors.Add("TAG NUMBER IS EMPTY");

            if (!string.IsNullOrWhiteSpace(tagNo) && !excelDuplicateCheck.Add(tagNo))
                errors.Add($"DUPLICATE TAG NUMBER {tagNo}");

            if (!string.IsNullOrWhiteSpace(tagNo) && existingTagSet.Contains(tagNo))
                errors.Add("TAG NUMBER ALREADY EXISTS IN SYSTEM");

            if (!string.IsNullOrWhiteSpace(equipmentType) && !equipmentTypeMap.ContainsKey(equipmentType))
                errors.Add("INVALID EQUIPMENT TYPE OR OUTSIDE YOUR DISCIPLINE");

            if (!string.IsNullOrWhiteSpace(unitArea) && !unitAreaMap.ContainsKey(unitArea))
                errors.Add("INVALID UNIT AREA OR OUTSIDE YOUR MAINTENANCE AREA");

            if (!int.TryParse(r.CriticalRating, out int rating) || !(rating >= 1 && rating <= 3))
                errors.Add("CRITICAL RATING MUST BE : 1 (LOW), 2 (MEDIUM) OR 3 (HIGH)");

            if (errors.Any())
            {
                rowErrors.Add(new ExcelRowError
                {
                    Row = r.RowNumber,
                    TagNumber = string.IsNullOrWhiteSpace(tagNo) ? "-" : tagNo,
                    Messages = errors
                });
            }
        }

        if (rowErrors.Any())
        {
            return new JsonResult(new
            {
                success = false,
                inserted = 0,
                errors = rowErrors,
                message = "Import failed due to validation errors."
            });
        }

        var newEquipments = rows.Select(r => new EquipmentMapping
        {
            UnitAreaId = unitAreaMap[r.UnitArea.Trim()],
            EquipmentTypeId = equipmentTypeMap[r.EquipmentType.Trim()],
            TagNumber = r.TagNo.Trim().ToUpper(),
            Description = r.Description,
            CriticalRating = int.Parse(r.CriticalRating),
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
            CreatedBy = userCurrent.Id,
            UpdatedBy = userCurrent.Id
        }).ToList();

        int insertedCount = 0;
        _db.ChangeTracker.AutoDetectChangesEnabled = false;

        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            const int batchSize = 1000;
            for (int i = 0; i < newEquipments.Count; i += batchSize)
            {
                var batch = newEquipments.Skip(i).Take(batchSize).ToList();
                await _db.EquipmentMappings.AddRangeAsync(batch);
                await _db.SaveChangesAsync();

                insertedCount += batch.Count;
                _db.ChangeTracker.Clear();
            }

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return new JsonResult(new
            {
                success = false,
                message = "Database error occurred during insert.",
                detail = ex.Message
            });
        }
        finally
        {
            _db.ChangeTracker.AutoDetectChangesEnabled = true;
        }

        return new JsonResult(new
        {
            success = true,
            inserted = insertedCount,
            errors = (List<ExcelRowError>?)null,
            message = $"Import successful. {insertedCount} rows inserted!"
        });
    }

    public class EquipmentTempRow
    {
        public string Discipline { get; set; } = "";
        public string UnitArea { get; set; } = "";
        public string EquipmentType { get; set; } = "";
        public string TagNo { get; set; } = "";
        public string Description { get; set; } = "";
        public string CriticalRating { get; set; } = "";
        public int RowNumber { get; set; }
    }

    public async Task<IActionResult> OnGetDownloadTemplateAsync()
    {
        try
        {

            var user = CurrentUser;
            if (user == null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Unauthorized. Please login."
                });
            }

            if (!user.MaintenanceAreaId.HasValue || !user.DisciplineId.HasValue)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "User configuration incomplete."
                });
            }

            var filePath = Path.Combine(
                _env.WebRootPath,
                "uploads/templates/equipment_template_upload.xlsx"
            );

            if (!System.IO.File.Exists(filePath))
            {
                return new JsonResult(new
                {
                    success = false,
                    message = "Template file not found."
                });
            }

            byte[] templateBytes = await System.IO.File.ReadAllBytesAsync(filePath);

            var equipmentTypes = await _db.EquipmentTypes
                .Where(x => x.DisciplineId == user.DisciplineId)
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name })
                .AsNoTracking()
                .ToListAsync();

            var equipmentTypesWithNo = equipmentTypes
                .Select((x, i) => new
                {
                    No = i + 1,
                    x.Id,
                    x.Name
                })
                .ToList();

            var unitAreas = await (
                from A in _db.MaintenanceAreas
                join B in _db.MAUnitAreas
                    on A.Id equals B.MaintenanceAreaId
                join C in _db.UnitAreas
                    on B.UnitAreaId equals C.Id
                where A.Id == user.MaintenanceAreaId
                orderby C.Code
                select new
                {
                    MaintenanceName = A.Name,
                    UnitCode = C.Code,
                    Description = C.Name
                }
            )
            .AsNoTracking()
            .ToListAsync();

            var unitAreasWithNo = unitAreas
                .Select((x, i) => new
                {
                    No = i + 1,
                    x.MaintenanceName,
                    x.UnitCode,
                    x.Description
                })
                .ToList();

            using var ms = new MemoryStream(templateBytes);
            using var workbook = new XLWorkbook(ms);

            var unitSheet = workbook.Worksheet("04-unit-area");

            int unitRow = 2;
            foreach (var u in unitAreasWithNo)
            {
                unitSheet.Cell(unitRow, 1).Value = u.No;
                unitSheet.Cell(unitRow, 2).Value = u.MaintenanceName;
                unitSheet.Cell(unitRow, 3).Value = u.UnitCode;
                unitSheet.Cell(unitRow, 4).Value = u.Description;
                unitRow++;
            }

            var typeSheet = workbook.Worksheet("03-equipment-type");

            int typeRow = 2;
            foreach (var t in equipmentTypesWithNo)
            {
                typeSheet.Cell(typeRow, 1).Value = t.No;
                typeSheet.Cell(typeRow, 2).Value = t.Id;
                typeSheet.Cell(typeRow, 3).Value = t.Name;
                typeRow++;
            }

            using var outStream = new MemoryStream();
            workbook.SaveAs(outStream);

            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            var fileName = $"equipment_template_{timestamp}.xlsx";

            Response.Cookies.Append("fileDownload", "true", new CookieOptions
            {
                HttpOnly = false,
                Secure = false,
                SameSite = SameSiteMode.Lax
            });

            return File(
                outStream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        catch (Exception ex)
        {
            return new JsonResult(new
            {
                success = false,
                message = "Failed to generate template.",
                error = ex.Message
            });
        }
    }

}
