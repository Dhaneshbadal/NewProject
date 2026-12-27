namespace REPL.Api.Services;

public sealed class DeviceEmployeeOptions
{
    public const string SectionName = "DeviceEmployee";

    public string EmployeeId { get; set; } = string.Empty;

    public string EmployeeNumberId { get; set; } = string.Empty;

    public string EmployeeName { get; set; } = string.Empty;

    public int EmployeeType { get; set; }

    public string EmployeePhone { get; set; } = string.Empty;

    public int DevicePassNumber { get; set; }

    public int DevicePassTimeOver { get; set; }

    public string FaceType { get; set; } = string.Empty;

    public string EmployeePhotoWay { get; set; } = string.Empty;

    public string ImagePath { get; set; } = string.Empty;

    public string PublicBaseUrl { get; set; } = string.Empty;
}
