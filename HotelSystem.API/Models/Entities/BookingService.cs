using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.API.Models.Entities;

public class BookingService
{
    [Key]
    public int BookingServiceId { get; set; }

    [Required]
    public int BookingId { get; set; }

    [Required]
    public int RoomId { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Required]
    public int Quantity { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PriceAtTime { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    [ForeignKey(nameof(BookingId))]
    public Booking Booking { get; set; } = null!;

    [ForeignKey(nameof(RoomId))]
    public Room Room { get; set; } = null!;

    [ForeignKey(nameof(ServiceId))]
    public Service Service { get; set; } = null!;
}
