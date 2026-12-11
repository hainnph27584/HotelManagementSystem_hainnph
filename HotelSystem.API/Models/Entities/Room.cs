using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Models.Entities;

public class Room
{
    [Key]
    public int RoomId { get; set; }

    [Required]
    [MaxLength(10)]
    public string RoomNumber { get; set; } = string.Empty;

    [Required]
    public int Floor { get; set; }

    [Required]
    public int RoomTypeId { get; set; }

    [Required]
    public RoomStatus CurrentStatus { get; set; }

    // Navigation properties
    [ForeignKey(nameof(RoomTypeId))]
    public RoomType RoomType { get; set; } = null!;

    public ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();
    public ICollection<BookingService> BookingServices { get; set; } = new List<BookingService>();
}
