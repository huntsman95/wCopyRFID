using System;
using System.Text;

namespace wCopyRFID.Utilities
{
    /// <summary>
    /// Utility methods for converting between hexadecimal strings and byte arrays.
    /// Consolidates hex conversion logic used throughout the RFID system.
    /// </summary>
    internal static class HexUtilities
    {
        /// <summary>
        /// Converts a hexadecimal string to a byte array.
        /// Supports various separator formats: spaces, hyphens, colons, or no separator.
        /// </summary>
        /// <param name="hex">Hex string (e.g., "02010c" or "02 01 0c" or "02-01-0c")</param>
        /// <returns>Byte array representation of the hex string</returns>
        /// <exception cref="ArgumentException">Thrown when hex string is invalid</exception>
        public static byte[] HexStringToByteArray(string hex)
        {
            if (string.IsNullOrEmpty(hex))
            {
                throw new ArgumentException("Hex string cannot be null or empty", nameof(hex));
            }

            // Remove any whitespace, dashes, or colons
            hex = hex.Replace(" ", "")
                     .Replace("-", "")
                     .Replace(":", "")
                     .Replace("\t", "")
                     .Replace("\n", "")
                     .Replace("\r", "");

            if (hex.Length % 2 != 0)
            {
                throw new ArgumentException("Hex string must have an even length", nameof(hex));
            }

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                string hexByte = hex.Substring(i * 2, 2);
                try
                {
                    bytes[i] = Convert.ToByte(hexByte, 16);
                }
                catch (FormatException)
                {
                    throw new ArgumentException($"Invalid hex value '{hexByte}' at position {i * 2}", nameof(hex));
                }
            }

            return bytes;
        }

        /// <summary>
        /// Converts a byte array to a hexadecimal string.
        /// </summary>
        /// <param name="bytes">Byte array to convert</param>
        /// <param name="separator">Optional separator between bytes (default: no separator)</param>
        /// <returns>Hex string representation</returns>
        /// <exception cref="ArgumentException">Thrown when byte array is null or empty</exception>
        public static string ByteArrayToHexString(byte[] bytes, string separator = "")
        {
            if (bytes == null || bytes.Length == 0)
            {
                throw new ArgumentException("Byte array cannot be null or empty", nameof(bytes));
            }

            if (string.IsNullOrEmpty(separator))
            {
                // Fast path for no separator
                return BitConverter.ToString(bytes).Replace("-", "");
            }
            else
            {
                return BitConverter.ToString(bytes).Replace("-", separator);
            }
        }

        /// <summary>
        /// Converts a byte array to a hexadecimal string with space separators.
        /// </summary>
        /// <param name="bytes">Byte array to convert</param>
        /// <returns>Hex string with spaces (e.g., "02 01 0C")</returns>
        public static string ByteArrayToHexStringWithSpaces(byte[] bytes)
        {
            return ByteArrayToHexString(bytes, " ");
        }

        /// <summary>
        /// Validates that a string contains only valid hexadecimal characters.
        /// Allows separators: space, hyphen, colon.
        /// </summary>
        /// <param name="hex">String to validate</param>
        /// <returns>True if valid hex string, false otherwise</returns>
        public static bool IsValidHexString(string hex)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return false;
            }

            // Remove valid separators
            string cleaned = hex.Replace(" ", "")
                               .Replace("-", "")
                               .Replace(":", "")
                               .Replace("\t", "");

            // Must have even length
            if (cleaned.Length % 2 != 0)
            {
                return false;
            }

            // Check each character is valid hex
            foreach (char c in cleaned)
            {
                if (!IsHexChar(c))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks if a character is a valid hexadecimal digit (0-9, A-F, a-f).
        /// </summary>
        /// <param name="c">Character to check</param>
        /// <returns>True if valid hex character</returns>
        private static bool IsHexChar(char c)
        {
            return (c >= '0' && c <= '9') ||
                   (c >= 'A' && c <= 'F') ||
                   (c >= 'a' && c <= 'f');
        }

        /// <summary>
        /// Converts a portion of a byte array to a hex string.
        /// </summary>
        /// <param name="bytes">Source byte array</param>
        /// <param name="offset">Starting offset</param>
        /// <param name="length">Number of bytes to convert</param>
        /// <param name="separator">Optional separator between bytes</param>
        /// <returns>Hex string representation</returns>
        public static string ByteArrayToHexString(byte[] bytes, int offset, int length, string separator = "")
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (offset < 0 || offset >= bytes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            if (length < 0 || offset + length > bytes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            if (length == 0)
            {
                return string.Empty;
            }

            byte[] subset = new byte[length];
            Array.Copy(bytes, offset, subset, 0, length);

            return ByteArrayToHexString(subset, separator);
        }

        /// <summary>
        /// Formats a hex string with consistent spacing for display.
        /// </summary>
        /// <param name="hex">Hex string to format</param>
        /// <param name="bytesPerGroup">Number of bytes per group (default: 0 = no grouping)</param>
        /// <param name="groupSeparator">Separator between groups (default: "  ")</param>
        /// <returns>Formatted hex string</returns>
        public static string FormatHexString(string hex, int bytesPerGroup = 0, string groupSeparator = "  ")
        {
            // Clean the input
            string cleaned = hex.Replace(" ", "")
                               .Replace("-", "")
                               .Replace(":", "");

            if (bytesPerGroup <= 0)
            {
                // Just add spaces between bytes
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < cleaned.Length; i += 2)
                {
                    if (i > 0)
                    {
                        sb.Append(" ");
                    }
                    sb.Append(cleaned.Substring(i, 2));
                }
                return sb.ToString();
            }
            else
            {
                // Add spaces between bytes and group separators
                StringBuilder sb = new StringBuilder();
                int byteCount = 0;

                for (int i = 0; i < cleaned.Length; i += 2)
                {
                    if (i > 0)
                    {
                        if (byteCount % bytesPerGroup == 0)
                        {
                            sb.Append(groupSeparator);
                        }
                        else
                        {
                            sb.Append(" ");
                        }
                    }

                    sb.Append(cleaned.Substring(i, 2));
                    byteCount++;
                }

                return sb.ToString();
            }
        }
    }
}
