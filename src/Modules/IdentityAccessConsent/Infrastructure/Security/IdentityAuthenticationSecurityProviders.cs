using System.Security.Cryptography;
using System.Text;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 120_000;
    private const string FormatMarker = "pbkdf2-sha512";

    public string Hash(string plaintext)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            throw new ArgumentException("Password must be provided.", nameof(plaintext));
        }

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(plaintext, salt, Iterations, HashAlgorithmName.SHA512, KeySize);
        return $"{FormatMarker}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public bool Verify(string plaintext, string hash)
    {
        if (string.IsNullOrWhiteSpace(plaintext) || string.IsNullOrWhiteSpace(hash))
        {
            return false;
        }

        var segments = hash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 4 || !string.Equals(segments[0], FormatMarker, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!int.TryParse(segments[1], out var iterations))
        {
            return false;
        }

        byte[] salt;
        byte[] expectedKey;
        try
        {
            salt = Convert.FromBase64String(segments[2]);
            expectedKey = Convert.FromBase64String(segments[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        var derivedKey = Rfc2898DeriveBytes.Pbkdf2(plaintext, salt, iterations, HashAlgorithmName.SHA512, expectedKey.Length);
        return CryptographicOperations.FixedTimeEquals(derivedKey, expectedKey);
    }
}

public sealed class TotpProvider : ITotpProvider
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string GenerateSharedSecret()
    {
        return Base32Encode(RandomNumberGenerator.GetBytes(20));
    }

    public string BuildProvisioningUri(string issuer, string accountName, string sharedSecret)
    {
        var escapedIssuer = Uri.EscapeDataString(issuer);
        var escapedAccount = Uri.EscapeDataString(accountName);
        return $"otpauth://totp/{escapedIssuer}:{escapedAccount}?secret={sharedSecret}&issuer={escapedIssuer}&algorithm=SHA1&digits=6&period=30";
    }

    public bool ValidateCode(string sharedSecret, string code, DateTimeOffset utcNow, int allowedDriftWindows, int timestepSeconds)
    {
        if (string.IsNullOrWhiteSpace(sharedSecret) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (code.Any(ch => !char.IsDigit(ch)))
        {
            return false;
        }

        var key = Base32Decode(sharedSecret);
        var currentCounter = utcNow.ToUnixTimeSeconds() / timestepSeconds;

        for (var drift = -allowedDriftWindows; drift <= allowedDriftWindows; drift++)
        {
            var candidate = GenerateCodeForCounter(key, currentCounter + drift);
            if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(code)))
            {
                return true;
            }
        }

        return false;
    }

    private static string GenerateCodeForCounter(byte[] key, long counter)
    {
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
        var otp = binaryCode % 1_000_000;
        return otp.ToString("D6");
    }

    private static string Base32Encode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return string.Empty;
        }

        var output = new StringBuilder((int)Math.Ceiling(data.Length / 5d) * 8);
        var bitBuffer = 0;
        var bitsInBuffer = 0;

        foreach (var dataByte in data)
        {
            bitBuffer = (bitBuffer << 8) | dataByte;
            bitsInBuffer += 8;

            while (bitsInBuffer >= 5)
            {
                var index = (bitBuffer >> (bitsInBuffer - 5)) & 0x1f;
                output.Append(Base32Alphabet[index]);
                bitsInBuffer -= 5;
            }
        }

        if (bitsInBuffer > 0)
        {
            var index = (bitBuffer << (5 - bitsInBuffer)) & 0x1f;
            output.Append(Base32Alphabet[index]);
        }

        return output.ToString();
    }

    private static byte[] Base32Decode(string text)
    {
        var normalized = text.Trim().TrimEnd('=').ToUpperInvariant();
        var output = new List<byte>(normalized.Length * 5 / 8);
        var bitBuffer = 0;
        var bitsInBuffer = 0;

        foreach (var ch in normalized)
        {
            var value = Base32Alphabet.IndexOf(ch);
            if (value < 0)
            {
                throw new FormatException("Invalid Base32 character in secret.");
            }

            bitBuffer = (bitBuffer << 5) | value;
            bitsInBuffer += 5;

            if (bitsInBuffer >= 8)
            {
                output.Add((byte)((bitBuffer >> (bitsInBuffer - 8)) & 0xff));
                bitsInBuffer -= 8;
            }
        }

        return output.ToArray();
    }
}

public sealed class AesSecretCipherService : ISecretCipherService
{
    private readonly byte[] _encryptionKey;

    public AesSecretCipherService(IOptions<IdentityAuthenticationOptions> options)
    {
        var encodedKey = options.Value.TotpSecretEncryptionKeyBase64;
        _encryptionKey = Convert.FromBase64String(encodedKey);
        if (_encryptionKey.Length is not (16 or 24 or 32))
        {
            throw new InvalidOperationException("IdentityAuthentication:TotpSecretEncryptionKeyBase64 must decode to 16, 24, or 32 bytes.");
        }
    }

    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            throw new ArgumentException("Plaintext is required.", nameof(plaintext));
        }

        var nonce = RandomNumberGenerator.GetBytes(12);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = new byte[plaintextBytes.Length];
        var tag = new byte[16];

        using (var aes = new AesGcm(_encryptionKey, 16))
        {
            aes.Encrypt(nonce, plaintextBytes, cipherBytes, tag);
        }

        var envelope = new byte[nonce.Length + tag.Length + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, envelope, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, envelope, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipherBytes, 0, envelope, nonce.Length + tag.Length, cipherBytes.Length);
        return Convert.ToBase64String(envelope);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new ArgumentException("Ciphertext is required.", nameof(cipherText));
        }

        var envelope = Convert.FromBase64String(cipherText);
        if (envelope.Length < 29)
        {
            throw new InvalidOperationException("Ciphertext payload is invalid.");
        }

        var nonce = new byte[12];
        var tag = new byte[16];
        var cipherBytes = new byte[envelope.Length - nonce.Length - tag.Length];

        Buffer.BlockCopy(envelope, 0, nonce, 0, nonce.Length);
        Buffer.BlockCopy(envelope, nonce.Length, tag, 0, tag.Length);
        Buffer.BlockCopy(envelope, nonce.Length + tag.Length, cipherBytes, 0, cipherBytes.Length);

        var plaintextBytes = new byte[cipherBytes.Length];
        using (var aes = new AesGcm(_encryptionKey, 16))
        {
            aes.Decrypt(nonce, cipherBytes, tag, plaintextBytes);
        }

        return Encoding.UTF8.GetString(plaintextBytes);
    }
}

public sealed class SecureOtpCodeGenerator : IOtpCodeGenerator
{
    private const string RecoveryAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string GenerateNumericCode(int digits)
    {
        if (digits < 4 || digits > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(digits), "OTP digits must be between 4 and 10.");
        }

        Span<char> buffer = stackalloc char[digits];
        Span<byte> random = stackalloc byte[digits];
        RandomNumberGenerator.Fill(random);

        for (var index = 0; index < digits; index++)
        {
            buffer[index] = (char)('0' + (random[index] % 10));
        }

        return new string(buffer);
    }

    public string GenerateRecoveryCode(int length)
    {
        if (length < 4 || length > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Recovery code length must be between 4 and 32.");
        }

        var random = RandomNumberGenerator.GetBytes(length);
        Span<char> chars = stackalloc char[length];
        for (var index = 0; index < length; index++)
        {
            chars[index] = RecoveryAlphabet[random[index] % RecoveryAlphabet.Length];
        }

        return new string(chars);
    }
}
