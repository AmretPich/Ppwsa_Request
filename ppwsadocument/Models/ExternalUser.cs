using System.ComponentModel.DataAnnotations.Schema;

namespace ppwsadocument.Models;

[Table("tbl_User")]
public class ExternalUser
{
    [Column("Department_KH")]
    public string? DepartmentKh { get; set; }

    [Column("Office_Kh")]
    public string? OfficeKh { get; set; }

    [Column("UName_KH")]
    public string? UNameKh { get; set; }

    [Column("UName_EN")]
    public string? UNameEn { get; set; }

    [Column("USER_ID")]
    public string? UserId { get; set; }
}
