using System;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Commands
{
    /// <summary>
    /// Provides checksum calculation and validation for RFID command packets.
    /// </summary>
    internal class ChecksumCalculator
    {
        /// <summary>
        /// Calculates the checksum for a hex packet string.
        /// The checksum is calculated as: 255 - (sum of all bytes % 256)
        /// </summary>
        /// <param name="packet">Hex string packet (e.g., "02010c7800ff006a010008")</param>
        /// <returns>Checksum as a 2-character hex string (e.g., "08")</returns>
        public static string GetPacketCheckSum(string packet)
        {
            if (string.IsNullOrEmpty(packet))
            {
                throw new ArgumentException("Packet cannot be null or empty", nameof(packet));
            }

            // Remove any spaces or hyphens from the hex string
            packet = packet.Replace(" ", "").Replace("-", "");

            // Ensure the packet ends with "00fe" as per the PowerShell logic
            if (!packet.EndsWith(RFIDConfiguration.Protocol.ChecksumSuffix, StringComparison.OrdinalIgnoreCase))
            {
                packet = packet + RFIDConfiguration.Protocol.ChecksumSuffix;
            }

            // Validate hex string length is even
            if (packet.Length % 2 != 0)
            {
                throw new ArgumentException("Hex packet string must have an even length", nameof(packet));
            }

            // Convert hex string to byte array and calculate sum
            int sum = 0;
            for (int i = 0; i < packet.Length; i += 2)
            {
                string hexByte = packet.Substring(i, 2);
                
                try
                {
                    byte byteValue = Convert.ToByte(hexByte, 16);
                    sum += byteValue;
                }
                catch (FormatException)
                {
                    throw new ArgumentException($"Invalid hex value '{hexByte}' at position {i}", nameof(packet));
                }
            }

            // Calculate checksum: 255 - (sum % 256)
            int checksum = 255 - (sum % 256);

            // Return as 2-character hex string with leading zero if needed
            return checksum.ToString("X2");
        }

        /// <summary>
        /// Converts a hex string to a byte array.
        /// </summary>
        /// <param name="hexString">Hex string (e.g., "02010c")</param>
        /// <returns>Byte array</returns>
        public static byte[] HexStringToByteArray(string hexString)
        {
            return HexUtilities.HexStringToByteArray(hexString);
        }

        /// <summary>
        /// Converts a byte array to a hex string.
        /// </summary>
        /// <param name="bytes">Byte array</param>
        /// <param name="separator">Optional separator between bytes (default: "")</param>
        /// <returns>Hex string representation</returns>
        public static string ByteArrayToHexString(byte[] bytes, string separator = "")
        {
            return HexUtilities.ByteArrayToHexString(bytes, separator);
        }

        /// <summary>
        /// Validates that a packet has the correct checksum.
        /// </summary>
        /// <param name="packet">Complete hex packet including checksum at the end</param>
        /// <returns>True if checksum is valid, false otherwise</returns>
        public static bool ValidateChecksum(string packet)
        {
            if (string.IsNullOrEmpty(packet))
            {
                throw new ArgumentException("Packet cannot be null or empty", nameof(packet));
            }

            packet = packet.Replace(" ", "").Replace("-", "");

            if (packet.Length < 2)
            {
                return false;
            }

            // Extract the last byte as the provided checksum
            string providedChecksum = packet.Substring(packet.Length - 2);

            // Get the packet without the checksum
            string packetWithoutChecksum = packet.Substring(0, packet.Length - 2);

            // Calculate the expected checksum
            string calculatedChecksum = GetPacketCheckSum(packetWithoutChecksum);

            return string.Equals(providedChecksum, calculatedChecksum, StringComparison.OrdinalIgnoreCase);
        }
    }
}
