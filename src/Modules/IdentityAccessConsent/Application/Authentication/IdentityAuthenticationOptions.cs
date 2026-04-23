using System.ComponentModel.DataAnnotations;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed class IdentityAuthenticationOptions
{
    [Range(4, 10)]
    public int OtpDigits { get; set; } = 6;

    [Range(30, 900)]
    public int ChallengeTtlSeconds { get; set; } = 300;

    [Range(1, 10)]
    public int MaxChallengeAttempts { get; set; } = 5;

    [Range(3, 15)]
    public int LockoutThreshold { get; set; } = 5;

    [Range(1, 120)]
    public int LockoutDurationMinutes { get; set; } = 15;

    [Range(1, 365)]
    public int TrustedDeviceDays { get; set; } = 30;

    [Range(15, 120)]
    public int TotpTimeStepSeconds { get; set; } = 30;

    [Range(0, 5)]
    public int TotpAllowedDriftWindows { get; set; } = 1;

    [Range(5, 60)]
    public int TotpEnrollmentTtlMinutes { get; set; } = 10;

    [Range(4, 32)]
    public int RecoveryCodeLength { get; set; } = 10;

    [Range(5, 20)]
    public int RecoveryCodeCount { get; set; } = 10;

    [Required]
    public string TotpIssuer { get; set; } = "AOOSpykherTech.OpenBankingNG";

    [Required]
    public string TotpSecretEncryptionKeyBase64 { get; set; } = "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY=";
}
