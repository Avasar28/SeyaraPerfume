using Microsoft.AspNetCore.Identity;
using System;

namespace SeyaraPerfume.Helpers;

public static class PasswordHasher
{
    private static readonly PasswordHasher<string> Hasher = new();

    /// <summary>
    /// Hashes the raw password using standard PBKDF2 with salt.
    /// </summary>
    public static string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentNullException(nameof(password));

        return Hasher.HashPassword(string.Empty, password);
    }

    /// <summary>
    /// Verifies the provided password against a hashed password, with a fallback check for legacy plain-text passwords.
    /// </summary>
    public static bool VerifyHashedPassword(string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(providedPassword))
            return false;

        try
        {
            var result = Hasher.VerifyHashedPassword(string.Empty, hashedPassword, providedPassword);
            if (result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                return true;
            }
        }
        catch
        {
            // If the verification throws (e.g., if format is not a valid hash), handle as legacy plain text
        }

        // Legacy comparison for raw/seeded passwords
        return hashedPassword.Equals(providedPassword, StringComparison.Ordinal);
    }
}
