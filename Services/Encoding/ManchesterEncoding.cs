using System;
using System.Text;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Encoding
{
    internal class ManchesterEncoding
    {
        /// <summary>
        /// Encodes a binary string into Manchester encoding.
        /// In Manchester encoding for T5577:
        /// - '1' is encoded as '10' (matches PowerShell reference implementation)
        /// - '0' is encoded as '01' (matches PowerShell reference implementation)
        /// </summary>
        /// <param name="bitString">Input binary string (e.g., "101001")</param>
        /// <returns>Manchester encoded binary string</returns>
        public static string Encode(string bitString)
        {
            if (string.IsNullOrEmpty(bitString))
            {
                throw new ArgumentException("Bit string cannot be null or empty", nameof(bitString));
            }

            // Validate that the input contains only '0' and '1'
            foreach (char c in bitString)
            {
                if (c != '0' && c != '1')
                {
                    throw new ArgumentException($"Bit string must contain only '0' and '1' characters. Invalid character: '{c}'", nameof(bitString));
                }
            }

            StringBuilder encoded = new StringBuilder(bitString.Length * 2);

            foreach (char bit in bitString)
            {
                if (bit == '1')
                {
                    encoded.Append("10");
                }
                else // bit == '0'
                {
                    encoded.Append("01");
                }
            }

            return encoded.ToString();
        }

        /// <summary>
        /// Decodes a Manchester encoded binary string back to the original binary string.
        /// </summary>
        /// <param name="manchesterBits">Manchester encoded binary string</param>
        /// <returns>Decoded binary string</returns>
        public static string Decode(string manchesterBits)
        {
            if (string.IsNullOrEmpty(manchesterBits))
            {
                throw new ArgumentException("Manchester bit string cannot be null or empty", nameof(manchesterBits));
            }

            if (manchesterBits.Length % 2 != 0)
            {
                throw new ArgumentException("Manchester encoded string must have an even length", nameof(manchesterBits));
            }

            StringBuilder decoded = new StringBuilder(manchesterBits.Length / 2);

            for (int i = 0; i < manchesterBits.Length; i += 2)
            {
                string pair = manchesterBits.Substring(i, 2);

                if (pair == "10")
                {
                    decoded.Append('1');
                }
                else if (pair == "01")
                {
                    decoded.Append('0');
                }
                else
                {
                    throw new ArgumentException($"Invalid Manchester encoding pair '{pair}' at position {i}. Valid pairs are '10' (for 1) or '01' (for 0)", nameof(manchesterBits));
                }
            }

            return decoded.ToString();
        }

        /// <summary>
        /// Encodes a byte array into Manchester encoding and returns as a binary string.
        /// </summary>
        /// <param name="bytes">Input byte array</param>
        /// <returns>Manchester encoded binary string</returns>
        public static string EncodeBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                throw new ArgumentException("Byte array cannot be null or empty", nameof(bytes));
            }

            StringBuilder bitString = new StringBuilder(bytes.Length * 8);

            foreach (byte b in bytes)
            {
                bitString.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
            }

            return Encode(bitString.ToString());
        }

        /// <summary>
        /// Decodes a Manchester encoded binary string and returns as a byte array.
        /// </summary>
        /// <param name="manchesterBits">Manchester encoded binary string</param>
        /// <returns>Decoded byte array</returns>
        public static byte[] DecodeToBytes(string manchesterBits)
        {
            string decoded = Decode(manchesterBits);

            if (decoded.Length % 8 != 0)
            {
                throw new ArgumentException("Decoded bit string length must be a multiple of 8 to convert to bytes", nameof(manchesterBits));
            }

            byte[] bytes = new byte[decoded.Length / 8];

            for (int i = 0; i < bytes.Length; i++)
            {
                string byteBits = decoded.Substring(i * 8, 8);
                bytes[i] = Convert.ToByte(byteBits, 2);
            }

            return bytes;
        }
    }
}
