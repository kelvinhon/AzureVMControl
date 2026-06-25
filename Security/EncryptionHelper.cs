using System.Security.Cryptography;
using System.Text;

namespace AzureVMControl.Security;

/// <summary>
/// Wraps Windows DPAPI to protect secrets scoped to the current OS user.
/// Secrets are never stored in plain text — only the Base64-encoded cipher blob
/// is written to config.json.
/// </summary>
public static class EncryptionHelper
{
    // Additional entropy makes brute-force against the raw DPAPI blob harder.
    private static readonly byte[] s_entropy = "AzureVMControl-v1"u8.ToArray();

    /// <summary>Encrypts a plain-text string and returns a Base64 cipher blob.</summary>
    public static string Protect(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] cipherBytes = ProtectedData.Protect(plainBytes, s_entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(cipherBytes);
    }

    /// <summary>Decrypts a Base64 cipher blob produced by <see cref="Protect"/>.</summary>
    /// <exception cref="CryptographicException">
    /// Thrown when the blob was encrypted by a different user or is corrupt.
    /// Callers must handle this to avoid crashing on migrated/shared config files.
    /// </exception>
    public static string Unprotect(string cipherBase64)
    {
        if (string.IsNullOrEmpty(cipherBase64)) return string.Empty;
        byte[] cipherBytes = Convert.FromBase64String(cipherBase64);
        byte[] plainBytes = ProtectedData.Unprotect(cipherBytes, s_entropy, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
