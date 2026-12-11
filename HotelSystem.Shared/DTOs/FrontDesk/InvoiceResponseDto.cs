namespace HotelSystem.Shared.DTOs.FrontDesk;

public class InvoiceServiceItemDto
{
    public string RoomNumber { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal PriceAtTime { get; set; }
    public decimal SubTotal => Quantity * PriceAtTime;
}

public class InvoiceResponseDto
{
    public int InvoiceId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalRoomCharge { get; set; }
    public decimal TotalServiceCharge { get; set; }
    public decimal ExtraFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DepositPaid { get; set; }
    public decimal FinalAmountDue { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public List<InvoiceServiceItemDto> ServiceItems { get; set; } = new();
}
