using System.Security.Cryptography;
using System.Text;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.IdentityAccessConsent.Application;

public sealed class IdentityAuthenticationHandlersTests
{
    private static readonly DateTimeOffset FixedNow = DateTimeOffset.Parse("2026-03-01T10:00:00Z");

    [Fact]
    public async Task Should_Issue_Totp_Challenge_And_Authenticate_When_Code_Is_Valid()
    {
        var userRepository = new InMemoryIdentityUserRepository();
        var challengeRepository = new InMemoryAuthenticationChallengeRepository();
        var passwordHasher = new Pbkdf2PasswordHasher();
        var totpProvider = new TotpProvider();
        var options = BuildOptions();
        var secretCipher = new AesSecretCipherService(options);
        var clock = new FixedSystemClock(FixedNow);

        var user = IdentityUser.Register(
            userId: "usr-001",
            username: "merchant.ops@bankng.test",
            passwordHash: passwordHasher.Hash("StrongPassword!123"),
            merchantId: "m-001",
            partnerId: null,
            emailAddress: "merchant.ops@bankng.test",
            phoneNumber: "+234800000001",
            createdAtUtc: clock.UtcNow);

        const string sharedSecret = "JBSWY3DPEHPK3PXP";
        user.StartTotpEnrollment(
            enrollmentId: "enr-001",
            encryptedSharedSecret: secretCipher.Encrypt(sharedSecret),
            expiresAtUtc: clock.UtcNow.AddMinutes(10),
            startedAtUtc: clock.UtcNow);
        user.ActivateTotpEnrollment("enr-001", clock.UtcNow);
        await userRepository.AddAsync(user, CancellationToken.None);

        var initiateHandler = new InitiateAuthenticationChallengeCommandHandler(
            userRepository,
            challengeRepository,
            passwordHasher,
            new SecureOtpCodeGenerator(),
            new NoopNotificationService(),
            new StructuredAuthenticationTokenService(),
            new InMemoryAuditSink(),
            clock,
            options);

        var initiateResult = await initiateHandler.Handle(
            new InitiateAuthenticationChallengeCommand(
                Username: "merchant.ops@bankng.test",
                Password: "StrongPassword!123",
                PreferredFactor: "Totp",
                DeviceFingerprint: "device-a",
                CorrelationId: "corr-001",
                CausationId: "caus-001",
                IdempotencyKey: "idem-001"),
            CancellationToken.None);

        initiateResult.RequiresMfa.Should().BeTrue();
        initiateResult.Factor.Should().Be(MfaFactorKind.Totp.ToString());
        initiateResult.ChallengeId.Should().NotBeNullOrWhiteSpace();

        var verifyHandler = new CompleteAuthenticationChallengeCommandHandler(
            userRepository,
            challengeRepository,
            totpProvider,
            secretCipher,
            new StructuredAuthenticationTokenService(),
            new InMemoryAuditSink(),
            clock,
            options);

        var currentCode = ComputeTotp(sharedSecret, clock.UtcNow, 30);
        var completionResult = await verifyHandler.Handle(
            new CompleteAuthenticationChallengeCommand(
                ChallengeId: initiateResult.ChallengeId,
                UserId: user.UserId,
                VerificationCode: currentCode,
                DeviceFingerprint: "device-a",
                RememberDevice: true,
                CorrelationId: "corr-002",
                CausationId: "caus-002",
                IdempotencyKey: "idem-002"),
            CancellationToken.None);

        completionResult.IsAuthenticated.Should().BeTrue();
        completionResult.AccessToken.Should().NotBeNullOrWhiteSpace();
        completionResult.Status.Should().Be(AuthenticationChallengeStatus.Succeeded.ToString());
    }

    [Fact]
    public async Task Should_Lock_User_After_Configured_Invalid_Credential_Attempts()
    {
        var userRepository = new InMemoryIdentityUserRepository();
        var challengeRepository = new InMemoryAuthenticationChallengeRepository();
        var passwordHasher = new Pbkdf2PasswordHasher();
        var options = BuildOptions();
        var clock = new FixedSystemClock(FixedNow);

        var user = IdentityUser.Register(
            userId: "usr-002",
            username: "risk.ops@bankng.test",
            passwordHash: passwordHasher.Hash("StrongPassword!456"),
            merchantId: null,
            partnerId: "p-001",
            emailAddress: "risk.ops@bankng.test",
            phoneNumber: "+234800000002",
            createdAtUtc: clock.UtcNow);
        await userRepository.AddAsync(user, CancellationToken.None);

        var handler = new InitiateAuthenticationChallengeCommandHandler(
            userRepository,
            challengeRepository,
            passwordHasher,
            new SecureOtpCodeGenerator(),
            new NoopNotificationService(),
            new StructuredAuthenticationTokenService(),
            new InMemoryAuditSink(),
            clock,
            options);

        for (var attempt = 0; attempt < options.Value.LockoutThreshold; attempt++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                handler.Handle(
                    new InitiateAuthenticationChallengeCommand(
                        Username: user.Username,
                        Password: "wrong-password",
                        PreferredFactor: null,
                        DeviceFingerprint: null,
                        CorrelationId: $"corr-{attempt}",
                        CausationId: $"caus-{attempt}",
                        IdempotencyKey: $"idem-{attempt}"),
                    CancellationToken.None));
        }

        var reloaded = await userRepository.GetByUserIdAsync(user.UserId, CancellationToken.None);
        reloaded.Should().NotBeNull();
        reloaded!.IsLocked(clock.UtcNow).Should().BeTrue();
    }

    private static IOptions<IdentityAuthenticationOptions> BuildOptions()
    {
        return Options.Create(new IdentityAuthenticationOptions
        {
            OtpDigits = 6,
            ChallengeTtlSeconds = 300,
            MaxChallengeAttempts = 5,
            LockoutThreshold = 5,
            LockoutDurationMinutes = 15,
            TrustedDeviceDays = 30,
            TotpTimeStepSeconds = 30,
            TotpAllowedDriftWindows = 1,
            TotpEnrollmentTtlMinutes = 10,
            RecoveryCodeLength = 10,
            RecoveryCodeCount = 10,
            TotpIssuer = "AOOSpykherTech.OpenBankingNG",
            TotpSecretEncryptionKeyBase64 = "MDEyMzQ1Njc4OUFCQ0RFRjAxMjM0NTY3ODlBQkNERUY="
        });
    }

    private static string ComputeTotp(string base32Secret, DateTimeOffset nowUtc, int timestepSeconds)
    {
        var key = DecodeBase32(base32Secret);
        var counter = nowUtc.ToUnixTimeSeconds() / timestepSeconds;

        Span<byte> counterBytes = stackalloc byte[8];
        for (var index = 7; index >= 0; index--)
        {
            counterBytes[index] = (byte)(counter & 0xff);
            counter >>= 8;
        }

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes.ToArray());
        var offset = hash[^1] & 0x0f;
        var binaryCode = ((hash[offset] & 0x7f) << 24)
            | ((hash[offset + 1] & 0xff) << 16)
            | ((hash[offset + 2] & 0xff) << 8)
            | (hash[offset + 3] & 0xff);

        return (binaryCode % 1_000_000).ToString("D6");
    }

    private static byte[] DecodeBase32(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var normalized = input.Trim().TrimEnd('=').ToUpperInvariant();
        var result = new List<byte>(normalized.Length * 5 / 8);
        var bitBuffer = 0;
        var bitsInBuffer = 0;

        foreach (var ch in normalized)
        {
            var value = alphabet.IndexOf(ch);
            if (value < 0)
            {
                throw new FormatException("Invalid Base32 character.");
            }

            bitBuffer = (bitBuffer << 5) | value;
            bitsInBuffer += 5;
            if (bitsInBuffer >= 8)
            {
                result.Add((byte)((bitBuffer >> (bitsInBuffer - 8)) & 0xff));
                bitsInBuffer -= 8;
            }
        }

        return result.ToArray();
    }

    private sealed class FixedSystemClock : ISystemClock
    {
        public FixedSystemClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class NoopNotificationService : IMfaNotificationService
    {
        public Task SendChallengeCodeAsync(
            IdentityUser user,
            MfaFactorKind factorKind,
            string code,
            string correlationId,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryAuditSink : IAuthenticationAuditSink
    {
        public Task WriteAsync(AuthenticationAuditEntry auditEntry, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
