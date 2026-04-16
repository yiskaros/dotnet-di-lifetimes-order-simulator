using System.ComponentModel.DataAnnotations;

namespace OrderProcessing.Api.Models;

public sealed class ProcessOrderRequest
{
    [Required(AllowEmptyStrings = false)]
    public string? OrderReference { get; set; }
}
