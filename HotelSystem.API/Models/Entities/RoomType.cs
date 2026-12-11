using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.API.Models.Entities;

public class RoomType
{
    [Key]
    public int RoomTypeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string TypeName { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal BasePrice { get; set; }

    [Required]
    public int MaxAdults { get; set; }

    [Required]
    public int MaxChildren { get; set; }

    public double? AreaSqm { get; set; }

    [MaxLength(500)]
    public string? Amenities { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    // Navigation properties
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
    public ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();
}
