using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.IO.Compression;
using System.Text;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Microsoft.Extensions.Options;
using Net.Codecrete.QrCodeGenerator;
using Org.BouncyCastle.Bcpg;
using Org.BouncyCastle.Bcpg.OpenPgp;
using Org.BouncyCastle.Security;
using QRCoder;
using System.Drawing;
using System.ComponentModel.DataAnnotations;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Security;

public interface IPgpEncryptionService
{
    Task<string> EncryptAsync(string plaintext, string publicKeyArmored, CancellationToken cancellationToken);
    Task<string> DecryptAsync(string armoredCiphertext, string privateKeyArmored, string privateKeyPassphrase, CancellationToken cancellationToken);
}

public interface IHashingService
{
    string Sha256(string value);
}

public interface IDigitalSignatureService
{
    byte[] Sign(byte[] payload, X509Certificate2 certificate);
    bool Verify(byte[] payload, byte[] signature, X509Certificate2 certificate);
}

public interface IQrCodeService
{
    byte[] GeneratePng(string payload);
    byte[] GenerateTransactionQR(string ticketId);
}

public interface IMtlsCertificateProvider
{
    Task<X509Certificate2?> GetClientCertificateAsync(CancellationToken cancellationToken);
    bool IsTrustedClientThumbprint(string thumbprint);
}

public sealed class PgpEncryptionService : IPgpEncryptionService
{
    public async Task<string> EncryptAsync(string plaintext, string publicKeyArmored, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            throw new ArgumentException("Plaintext is required.", nameof(plaintext));
        }

        if (string.IsNullOrWhiteSpace(publicKeyArmored))
        {
            throw new ArgumentException("Public key is required.", nameof(publicKeyArmored));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var encryptionKey = ReadEncryptionPublicKey(publicKeyArmored);
        var compressedBuffer = new MemoryStream();
        var compressedGenerator = new PgpCompressedDataGenerator(CompressionAlgorithmTag.Zip);
        await using (var compressedStream = compressedGenerator.Open(compressedBuffer))
        {
            var literalDataGenerator = new PgpLiteralDataGenerator();
            await using var literalStream = literalDataGenerator.Open(
                compressedStream,
                PgpLiteralData.Binary,
                PgpLiteralData.Console,
                plainBytes.Length,
                DateTime.UtcNow);
            await literalStream.WriteAsync(plainBytes, cancellationToken);
        }

        var compressedBytes = compressedBuffer.ToArray();
        var armoredBuffer = new MemoryStream();

        using (var armoredStream = new ArmoredOutputStream(armoredBuffer))
        {
            var encryptedDataGenerator = new PgpEncryptedDataGenerator(SymmetricKeyAlgorithmTag.Aes256, true, new SecureRandom());
            encryptedDataGenerator.AddMethod(encryptionKey);

            await using var encryptedStream = encryptedDataGenerator.Open(armoredStream, compressedBytes.Length);
            await encryptedStream.WriteAsync(compressedBytes, cancellationToken);
        }

        return Encoding.UTF8.GetString(armoredBuffer.ToArray());
    }

    public async Task<string> DecryptAsync(string armoredCiphertext, string privateKeyArmored, string privateKeyPassphrase, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(armoredCiphertext))
        {
            throw new ArgumentException("Ciphertext is required.", nameof(armoredCiphertext));
        }

        if (string.IsNullOrWhiteSpace(privateKeyArmored))
        {
            throw new ArgumentException("Private key is required.", nameof(privateKeyArmored));
        }

        if (privateKeyPassphrase is null)
        {
            throw new ArgumentNullException(nameof(privateKeyPassphrase));
        }

        cancellationToken.ThrowIfCancellationRequested();

        using var encryptedInput = new MemoryStream(Encoding.UTF8.GetBytes(armoredCiphertext));
        using var decoderStream = PgpUtilities.GetDecoderStream(encryptedInput);

        var pgpFactory = new PgpObjectFactory(decoderStream);
        var firstObject = pgpFactory.NextPgpObject();
        var encryptedDataList = firstObject as PgpEncryptedDataList ?? pgpFactory.NextPgpObject() as PgpEncryptedDataList;

        if (encryptedDataList is null)
        {
            throw new InvalidOperationException("No OpenPGP encrypted data block found.");
        }

        PgpPublicKeyEncryptedData? publicKeyEncryptedData = null;
        foreach (PgpEncryptedData encryptedData in encryptedDataList.GetEncryptedDataObjects())
        {
            if (encryptedData is PgpPublicKeyEncryptedData candidate)
            {
                publicKeyEncryptedData = candidate;
                break;
            }
        }

        if (publicKeyEncryptedData is null)
        {
            throw new InvalidOperationException("No public-key encrypted OpenPGP payload found.");
        }

        var privateKey = ExtractPrivateKey(privateKeyArmored, publicKeyEncryptedData.KeyId, privateKeyPassphrase);
        using var clearDataStream = publicKeyEncryptedData.GetDataStream(privateKey);
        var plainFactory = new PgpObjectFactory(clearDataStream);
        var message = plainFactory.NextPgpObject();

        if (message is PgpCompressedData compressedData)
        {
            using var compressedStream = compressedData.GetDataStream();
            var compressedFactory = new PgpObjectFactory(compressedStream);
            message = compressedFactory.NextPgpObject();
        }

        if (message is not PgpLiteralData literalData)
        {
            throw new InvalidOperationException("Unsupported OpenPGP message format.");
        }

        using var literalStream = literalData.GetInputStream();
        using var reader = new StreamReader(literalStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        var plaintext = await reader.ReadToEndAsync();

        cancellationToken.ThrowIfCancellationRequested();
        return plaintext;
    }

    private static PgpPublicKey ReadEncryptionPublicKey(string armoredPublicKey)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(armoredPublicKey));
        using var decoder = PgpUtilities.GetDecoderStream(input);

        var publicKeyBundle = new PgpPublicKeyRingBundle(decoder);
        foreach (PgpPublicKeyRing keyRing in publicKeyBundle.GetKeyRings())
        {
            foreach (PgpPublicKey publicKey in keyRing.GetPublicKeys())
            {
                if (publicKey.IsEncryptionKey)
                {
                    return publicKey;
                }
            }
        }

        throw new InvalidOperationException("No encryption key found in the supplied public key material.");
    }

    private static PgpPrivateKey ExtractPrivateKey(string armoredPrivateKey, long keyId, string passphrase)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(armoredPrivateKey));
        using var decoder = PgpUtilities.GetDecoderStream(input);

        var secretKeyBundle = new PgpSecretKeyRingBundle(decoder);
        var secretKey = secretKeyBundle.GetSecretKey(keyId)
            ?? throw new InvalidOperationException("Matching private key for payload key id was not found.");

        return secretKey.ExtractPrivateKey(passphrase.ToCharArray());
    }
}

public sealed class Sha256HashingService : IHashingService
{
    public string Sha256(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}

public sealed class RsaDigitalSignatureService : IDigitalSignatureService
{
    public byte[] Sign(byte[] payload, X509Certificate2 certificate)
    {
        using var rsa = certificate.GetRSAPrivateKey() ?? throw new InvalidOperationException("No RSA private key present");
        return rsa.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    public bool Verify(byte[] payload, byte[] signature, X509Certificate2 certificate)
    {
        using var rsa = certificate.GetRSAPublicKey() ?? throw new InvalidOperationException("No RSA public key present");
        return rsa.VerifyData(payload, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
}

public sealed class QrCodeService : IQrCodeService
{
    public byte[] GeneratePng(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("QR payload is required.", nameof(payload));
        }

        var qrCode = QrCode.EncodeText(payload, QrCode.Ecc.Medium);
        return QrCodePngRenderer.Render(qrCode, pixelsPerModule: 12, borderModules: 4);
    }

    public byte[] GenerateTransactionQR(string ticketId)
    {
        // 1. Define the Payload (The Ticket URL)
        string payload = $"https://api.spykhertech.com/v1/tickets/{ticketId}";

        // 2. Initialize the Generator
        using QRCodeGenerator qrGenerator = new QRCodeGenerator();

        // 3. Create the Data (Setting ECC to Level H for Enterprise reliability)
        using QRCodeData qrCodeData = qrGenerator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.H);

        // 4. Render as a PNG (using PngByteQRCode for cross-platform/Linux support)
        using PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(20); // 20 pixels per module
    }

    //public async Task<ValidationResult> VerifyQrTicket(string ticketId)
    //{
    //    // 1. Fetch from Redis (The Fast Path)
    //    var ticket = await _cache.GetAsync<QrTicket>(ticketId);

    //    if (ticket == null)
    //    {
    //        // 2. Fallback or Log: Check CosmosDB to see if it expired or was already used
    //        var auditRecord = await _db.GetTicketAudit(ticketId);
    //        return ValidationResult.ExpiredOrInvalid;
    //    }

    //    // 3. Security Check: Is the scanning user the intended recipient?
    //    // 4. Business Logic: Is the merchant account still active?

    //    return ValidationResult.Success(ticket.TransactionData);
    //}
}


internal static class QrCodePngRenderer
{
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly byte[] IhdrChunkType = Encoding.ASCII.GetBytes("IHDR");
    private static readonly byte[] IdatChunkType = Encoding.ASCII.GetBytes("IDAT");
    private static readonly byte[] IendChunkType = Encoding.ASCII.GetBytes("IEND");

    public static byte[] Render(QrCode qrCode, int pixelsPerModule, int borderModules)
    {
        var moduleCount = qrCode.Size;
        var imageSize = (moduleCount + (borderModules * 2)) * pixelsPerModule;
        var rawScanlines = BuildScanlines(qrCode, imageSize, pixelsPerModule, borderModules);
        var compressedData = Deflate(rawScanlines);

        using var output = new MemoryStream();
        output.Write(PngSignature, 0, PngSignature.Length);
        WriteIhdrChunk(output, imageSize, imageSize);
        WriteChunk(output, IdatChunkType, compressedData);
        WriteChunk(output, IendChunkType, []);

        return output.ToArray();
    }

    private static byte[] BuildScanlines(QrCode qrCode, int imageSize, int pixelsPerModule, int borderModules)
    {
        var scanlines = new byte[imageSize * (imageSize + 1)];

        for (var y = 0; y < imageSize; y++)
        {
            var rowOffset = y * (imageSize + 1);
            scanlines[rowOffset] = 0;

            for (var x = 0; x < imageSize; x++)
            {
                var moduleX = (x / pixelsPerModule) - borderModules;
                var moduleY = (y / pixelsPerModule) - borderModules;

                var isDark = moduleX >= 0
                    && moduleX < qrCode.Size
                    && moduleY >= 0
                    && moduleY < qrCode.Size
                    && qrCode.GetModule(moduleX, moduleY);

                scanlines[rowOffset + x + 1] = isDark ? (byte)0 : (byte)255;
            }
        }

        return scanlines;
    }

    private static byte[] Deflate(byte[] data)
    {
        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(data, 0, data.Length);
        }

        return buffer.ToArray();
    }

    private static void WriteIhdrChunk(Stream output, int width, int height)
    {
        var ihdr = new byte[13];
        WriteUInt32BigEndian(ihdr, 0, (uint)width);
        WriteUInt32BigEndian(ihdr, 4, (uint)height);
        ihdr[8] = 8;
        ihdr[9] = 0;
        ihdr[10] = 0;
        ihdr[11] = 0;
        ihdr[12] = 0;

        WriteChunk(output, IhdrChunkType, ihdr);
    }

    private static void WriteChunk(Stream output, byte[] chunkType, byte[] chunkData)
    {
        WriteUInt32BigEndian(output, (uint)chunkData.Length);
        output.Write(chunkType, 0, chunkType.Length);
        if (chunkData.Length > 0)
        {
            output.Write(chunkData, 0, chunkData.Length);
        }

        var crc = Crc32.Compute(chunkType, chunkData);
        WriteUInt32BigEndian(output, crc);
    }

    private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static void WriteUInt32BigEndian(Stream output, uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        bytes[0] = (byte)(value >> 24);
        bytes[1] = (byte)(value >> 16);
        bytes[2] = (byte)(value >> 8);
        bytes[3] = (byte)value;
        output.Write(bytes);
    }
}

internal static class Crc32
{
    private static readonly uint[] Table = InitializeTable();

    public static uint Compute(byte[] chunkType, byte[] chunkData)
    {
        var crc = 0xFFFFFFFFu;
        crc = Update(crc, chunkType);
        crc = Update(crc, chunkData);
        return ~crc;
    }

    private static uint Update(uint crc, byte[] data)
    {
        for (var i = 0; i < data.Length; i++)
        {
            crc = Table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    private static uint[] InitializeTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            var value = i;
            for (var bit = 0; bit < 8; bit++)
            {
                value = (value & 1) == 1 ? 0xEDB88320u ^ (value >> 1) : value >> 1;
            }

            table[i] = value;
        }

        return table;
    }
}

public sealed class MtlsCertificateProvider : IMtlsCertificateProvider
{
    private readonly IKeyVaultSecretProvider _secrets;
    private readonly MtlsOptions _options;

    public MtlsCertificateProvider(IKeyVaultSecretProvider secrets, IOptions<MtlsOptions> options)
    {
        _secrets = secrets;
        _options = options.Value;
    }

    public async Task<X509Certificate2?> GetClientCertificateAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ClientCertificateSecretName))
        {
            return null;
        }

        var pfxBase64 = await _secrets.GetSecretAsync(_options.ClientCertificateSecretName, cancellationToken);
        if (string.IsNullOrWhiteSpace(pfxBase64))
        {
            return null;
        }

        var password = string.IsNullOrWhiteSpace(_options.ClientCertificatePasswordSecretName)
            ? string.Empty
            : await _secrets.GetSecretAsync(_options.ClientCertificatePasswordSecretName, cancellationToken) ?? string.Empty;

        var pfxBytes = Convert.FromBase64String(pfxBase64);
        return X509CertificateLoader.LoadPkcs12(
            pfxBytes,
            password,
            X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
    }

    public bool IsTrustedClientThumbprint(string thumbprint)
    {
        return _options.TrustedClientThumbprints.Any(x => x.Equals(thumbprint, StringComparison.OrdinalIgnoreCase));
    }
}
