using System.Security.Cryptography;
using System.Text;

namespace REPL.Api.Services;
public class DeviceSignatureService
{
    private readonly byte[] _aesKey;

    public DeviceSignatureService(IConfiguration configuration)
    {
        var key = configuration["DeviceAuthentication:AesKey"]
            ?? throw new InvalidOperationException("AES key not configured.");

        _aesKey = Encoding.UTF8.GetBytes(key);

        if (_aesKey.Length != 16)
            throw new InvalidOperationException(
                "AES key must be exactly 16 bytes for AES-128.");
    }

    public byte[] GenerateSignature(
        string deviceId,
        string productKey,
        long timestamp)
    {
        // Step 1: Construct plaintext
        string plaintext = $"{deviceId}{productKey}{timestamp}";

        byte[] plainBytes = Encoding.UTF8.GetBytes(plaintext);

        // Step 2: AES-128 ECB encryption
        using var aes = Aes.Create();

        aes.Key = _aesKey;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();

        byte[] encryptedBytes = encryptor.TransformFinalBlock(
            plainBytes, 0, plainBytes.Length);

        // Step 3: Return encrypted binary data
        return encryptedBytes;
    }

    public bool ValidateSignature(
        string deviceId,
        string productKey,
        long timestamp,
        string receivedSign)
    {
        try
        {
            byte[] expected = GenerateSignature(
                deviceId, productKey, timestamp);

            byte[] received = Convert.FromBase64String(receivedSign);

            Console.WriteLine($"Expected signature: {Convert.ToBase64String(expected)}");
            Console.WriteLine($"Received signature: {receivedSign}");

            return CryptographicOperations.FixedTimeEquals(
                expected, received);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}