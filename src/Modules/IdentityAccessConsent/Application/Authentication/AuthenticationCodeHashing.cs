using System.Security.Cryptography;
using System.Text;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

internal static class AuthenticationCodeHashing
{
    public static string HashOtpCode(string userId, string challengeId, string otpCode)
    {
        return Compute($"{userId}|{challengeId}|{otpCode}");
    }

    public static string HashRecoveryCode(string userId, string recoveryCode)
    {
        return Compute($"{userId}|recovery|{recoveryCode}");
    }

    public static string HashTrustedDevice(string userId, string? deviceFingerprint)
    {
        if (string.IsNullOrWhiteSpace(deviceFingerprint))
        {
            return string.Empty;
        }

        return Compute($"{userId}|device|{deviceFingerprint}");
    }

    public static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static string Compute(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
