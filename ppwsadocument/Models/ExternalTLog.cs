using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ppwsadocument.Models;

[Table("TLog")]
public class ExternalTLog
{
    [Key]
    [Column("Entry_No")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int EntryNo { get; set; }

    [Column("Log_ID")]
    [StringLength(50)]
    public string? LogId { get; set; }

    [Column("Request_Name")]
    [StringLength(30)]
    public string? RequestName { get; set; }

    [Column("Request_Office")]
    [StringLength(50)]
    public string? RequestOffice { get; set; }

    [Column("Request_Dept")]
    [StringLength(50)]
    public string? RequestDept { get; set; }

    [Column("Start_Date")]
    public DateTime? StartDate { get; set; }

    [Column("Remark")]
    [StringLength(300)]
    public string? Remark { get; set; }

    [Column("Description")]
    [StringLength(700)]
    public string? Description { get; set; }

    [Column("Section_Code")]
    [StringLength(50)]
    public string? SectionCode { get; set; }

    [Column("Device_Group")]
    [StringLength(50)]
    public string? DeviceGroup { get; set; }

    [Column("Ref_No")]
    [StringLength(50)]
    public string? RefNo { get; set; }
}
