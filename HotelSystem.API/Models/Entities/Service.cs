using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.API.Models.Entities;

public class Service
{
    [Key]
    public int ServiceId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ServiceName { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [MaxLength(20)]
    public string? Unit { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<BookingService> BookingServices { get; set; } = new List<BookingService>();
}
