namespace HotelSystem.FrontDesk.Services;

public static class UserSession
{
    //public static string ApiBaseUrl { get; set; } = "https://localhost:7212";
    public static string ApiBaseUrl { get; set; } = "http://localhost:5000";
    public static string JwtToken { get; set; } = string.Empty;
    public static string FullName { get; set; } = string.Empty;
    public static string Email { get; set; } = string.Empty;
    public static string Role { get; set; } = string.Empty;

    public static void Clear()
    {
        JwtToken = string.Empty;
        FullName = string.Empty;
        Email = string.Empty;
        Role = string.Empty;
    }
}
