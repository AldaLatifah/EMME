using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Velex.Models;

[Table("M_Users")]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    
    public string? Password { get; set; } = string.Empty;

    [Required]
    public int Role { get; set; }

    public int? MaintenanceAreaId { get; set; }
    public MaintenanceArea? MaintenanceArea { get; set; }

    public int? DisciplineId { get; set; }
    public Discipline? Discipline { get; set; }

    [Required]
    public bool Status { get; set; }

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

public static class UserRoles
{
    public const int ADMIN = 1;
    public const int SPV = 2;
    public const int SH = 3;
    public const int STAFF = 4;
    public const int MANAGER = 5;

    public static string ToText(int role) => role switch
    {
        ADMIN => "ADMIN",
        SPV => "SPV",
        SH => "SH",
        STAFF => "STAFF",
        MANAGER => "MANAGER",
        _ => "UNKNOWN"
    };
}

public static class PasswordHasher
{
    private const int Iterations = 120000;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const string Prefix = "PBKDF2";

    public static string HashPassword(string password)
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var salt = new byte[SaltSize];
        rng.GetBytes(salt);

        using var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(password, salt, Iterations, System.Security.Cryptography.HashAlgorithmName.SHA256);
        var key = pbkdf2.GetBytes(KeySize);
        var saltB64 = Convert.ToBase64String(salt);
        var keyB64 = Convert.ToBase64String(key);
        return $"{Prefix}${Iterations}${saltB64}${keyB64}";
    }

    public static bool VerifyPassword(string password, string stored)
    {
        try
        {
            var parts = stored.Split('$');
            if (parts.Length != 4 || parts[0] != Prefix) return false;
            var iterations = int.Parse(parts[1]);
            var salt = Convert.FromBase64String(parts[2]);
            var key = Convert.FromBase64String(parts[3]);
            using var pbkdf2 = new System.Security.Cryptography.Rfc2898DeriveBytes(password, salt, iterations, System.Security.Cryptography.HashAlgorithmName.SHA256);
            var computed = pbkdf2.GetBytes(key.Length);
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(computed, key);
        }
        catch { return false; }
    }
}
