namespace RideSharing.Shared;

/// <summary>
/// Phase 4: Security configuration and utilities
/// </summary>
public class SecurityConfig
{
    /// <summary>
    /// JWT Authentication settings
    /// </summary>
    public class JwtSettings
    {
        public string SecretKey { get; set; } = "super-secret-key-change-in-production";
        public string Issuer { get; set; } = "ridesharing-api";
        public string Audience { get; set; } = "ridesharing-users";
        public int ExpirationMinutes { get; set; } = 60;
    }

    /// <summary>
    /// Authorization roles for RBAC
    /// </summary>
    public static class Roles
    {
        public const string Admin = "admin";
        public const string Rider = "rider";
        public const string Driver = "driver";
        public const string Support = "support";
        public const string Analytics = "analytics";
    }

    /// <summary>
    /// Claim types for JWT tokens
    /// </summary>
    public static class ClaimTypes
    {
        public const string UserId = "sub";
        public const string UserType = "user_type";
        public const string Email = "email";
        public const string Role = "role";
        public const string Permissions = "permissions";
    }

    /// <summary>
    /// API permissions for granular access control
    /// </summary>
    public static class Permissions
    {
        // Rider permissions
        public const string RequestRide = "request_ride";
        public const string CancelRide = "cancel_ride";
        public const string ViewRideHistory = "view_ride_history";

        // Driver permissions
        public const string AcceptRide = "accept_ride";
        public const string UpdateLocation = "update_location";
        public const string CompleteRide = "complete_ride";

        // Admin permissions
        public const string ManageUsers = "manage_users";
        public const string ViewAnalytics = "view_analytics";
        public const string ManagePricing = "manage_pricing";
    }
}

/// <summary>
/// Phase 4: Data encryption utilities
/// </summary>
public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

/// <summary>
/// Phase 4: PII (Personally Identifiable Information) masking
/// </summary>
public class PiiMasking
{
    public static string MaskPhoneNumber(string phone)
    {
        if (string.IsNullOrEmpty(phone) || phone.Length < 4)
            return "****";
        return "***" + phone.Substring(phone.Length - 4);
    }

    public static string MaskEmail(string email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            return "****";
        var parts = email.Split("@");
        var name = parts[0];
        return name.Length > 2 ? name[0] + "***" + name.Last() + "@" + parts[1] : "****@" + parts[1];
    }

    public static string MaskLocation(double latitude, double longitude)
    {
        // Round to 2 decimal places (~1km precision) to avoid exact location leakage
        return $"{Math.Round(latitude, 2)}, {Math.Round(longitude, 2)}";
    }
}
