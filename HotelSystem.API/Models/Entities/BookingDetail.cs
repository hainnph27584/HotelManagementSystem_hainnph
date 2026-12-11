using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.API.Models.Entities;

public class BookingDetail
{
    [Key]
    public int BookingDetailId { get; set; }

    [Required]
    public int BookingId { get; set; }

    [Required]
    public int RoomTypeId { get; set; }

    public int? RoomId { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerNight { get; set; }

    // Navigation properties
    [ForeignKey(nameof(BookingId))]
    public Booking Booking { get; set; } = null!;

    [ForeignKey(nameof(RoomTypeId))]
    public RoomType RoomType { get; set; } = null!;

    [ForeignKey(nameof(RoomId))]
    public Room? Room { get; set; }
}
