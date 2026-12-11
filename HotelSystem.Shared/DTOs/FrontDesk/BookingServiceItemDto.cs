using System;
using System.Collections.Generic;
using System.Text;

namespace HotelSystem.Shared.DTOs.FrontDesk;

public class BookingServiceItemDto
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}
