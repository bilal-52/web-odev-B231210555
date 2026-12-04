namespace VetClinic.Common;

/// <summary>Sistemdeki rol adları (tek bir yerde tanımlı, yazım hatalarını önler).</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Üye";

    public const string AdminOrVeteriner = Admin + "," + Veteriner;
}
