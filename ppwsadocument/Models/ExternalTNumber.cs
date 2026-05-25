using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ppwsadocument.Models;

[Table("TNumber")]
public class ExternalTNumber
{
    [Key]
    [Column("Product_ID")]
    public string ProductId { get; set; } = "";

    [Column("Start_Num")]
    public int StartNum { get; set; }
}
