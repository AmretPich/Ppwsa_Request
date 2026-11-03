using Microsoft.AspNetCore.Mvc.Rendering;

namespace ppwsadocument.Models;

public class RequestCreateViewModel
{
    public Request Request { get; set; } = new();

    public string FormNumberDisplay { get; set; } = "GRS000001";
    public string KhmerDate { get; set; } = "";
    public string KhmerDate1 { get; set; } = "";

    public List<SelectListItem> Departments { get; set; } = new();
    public List<SelectListItem> Offices { get; set; } = new();
    public List<SelectListItem> Requesters { get; set; } = new();
    public List<SelectListItem> UserIds { get; set; } = new();
    public List<SelectListItem> RequestTypes { get; set; } = new();
    public List<SelectListItem> Product_Name { get; set; } = new();
}

