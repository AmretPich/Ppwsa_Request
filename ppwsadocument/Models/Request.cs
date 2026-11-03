using System.ComponentModel.DataAnnotations;

namespace ppwsadocument.Models;

public class Request
{
    public int Id { get; set; }

    [StringLength(20)]
    public string FormNumber { get; set; } = "";

    [StringLength(100)]
    public string Department { get; set; } = "";

    [StringLength(100)]
    public string Office { get; set; } = "";

    [StringLength(100)]
    public string Requester { get; set; } = "";

    [StringLength(50)]
    public string? UserId { get; set; }

    [StringLength(100)]
    public string RequestType { get; set; } = "";

    [Required(ErrorMessage = "សូមជ្រើសរើសលេខ FA")]
    [StringLength(50)]
    public string? FaNumber { get; set; } = "";

    [StringLength(2000)]
    public string Description { get; set; } = "";

    [StringLength(2000)]
    public string? Remark { get; set; }

    [StringLength(200)]
    public string? Product_Name { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
