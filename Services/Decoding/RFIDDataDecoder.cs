using System;
using System.Text;
using wCopyRFID.Services.Device;
using wCopyRFID.Services.Encoding;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Decoding
{
    /// <summary>
    /// Provides methods for decoding RFID card data from raw responses.
    /// Consolidates data extraction and Wiegand decoding logic.
    /// </summary>
    internal static class RFIDDataDecoder
    {
        /// <summary>
        /// Extracts raw RFID data from a device response.
        /// Skips leading null bytes and finds the terminator byte.
        /// </summary>
        /// <param name="response">Response buffer from device</param>
        /// <param name="length">Length of valid data in response</param>
        /// <returns>Extracted raw data</returns>
        public static byte[] ExtractRawData(byte[] response, int length)
        {
            if (response == null || length <= 0)
            {
                return new byte[0];
            }

            // Find the start of actual data (skip leading 00 if present)
            int startIndex = 0;
            if (length > 0 && response[0] == 0x00)
            {
                startIndex = 1;
            }

            // Find the FD terminator
            int endIndex = -1;
            for (int i = startIndex; i < length; i++)
            {
                if (response[i] == RFIDConfiguration.Protocol.TerminatorByte)
                {
                    endIndex = i;
                    break;
                }
            }

            if (endIndex == -1)
            {
                endIndex = length - 1;
            }

            int dataLength = endIndex - startIndex + 1;
            byte[] rawData = new byte[dataLength];
            Array.Copy(response, startIndex, rawData, 0, dataLength);

            return rawData;
        }

        /// <summary>
        /// Converts a byte array to a binary string representation.
        /// Each byte is converted to 8 bits.
        /// </summary>
        /// <param name="bytes">Bytes to convert</param>
        /// <returns>Binary string (e.g., "10101010")</returns>
        public static string BytesToBitString(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(bytes.Length * 8);
            foreach (byte b in bytes)
            {
                sb.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Decodes 26-bit Wiegand data from a bit string.
        /// Extracts facility code, card number, and the full 26-bit Wiegand sequence.
        /// </summary>
        /// <param name="bitString">Binary string containing card data</param>
        /// <param name="logCallback">Optional callback for logging</param>
        /// <returns>Tuple of (facilityCode, cardNumber, wiegandBits)</returns>
        public static Tuple<int, int, string> DecodeWiegand26(string bitString, Action<string> logCallback = null)
        {
            if (string.IsNullOrEmpty(bitString) || bitString.Length < RFIDConfiguration.Wiegand.MinimumBitStringLength)
            {
                logCallback?.Invoke($"Bit string too short: {bitString?.Length ?? 0} bits (need at least {RFIDConfiguration.Wiegand.MinimumBitStringLength})");
                return Tuple.Create(0, 0, "");
            }

            // Check HID H10301 format indicator
            if (bitString.Length >= RFIDConfiguration.Wiegand.FormatIndicatorStart + RFIDConfiguration.Wiegand.FormatIndicatorLength)
            {
                string formatBits = bitString.Substring(
                    RFIDConfiguration.Wiegand.FormatIndicatorStart,
                    RFIDConfiguration.Wiegand.FormatIndicatorLength);

                logCallback?.Invoke($"Format indicator bits ({RFIDConfiguration.Wiegand.FormatIndicatorStart}-{RFIDConfiguration.Wiegand.FormatIndicatorStart + RFIDConfiguration.Wiegand.FormatIndicatorLength - 1}): {formatBits}");

                if (formatBits == RFIDConfiguration.Wiegand.H10301FormatIndicator)
                {
                    logCallback?.Invoke("Format check: Valid HID H10301 26-bit Wiegand format");
                }
                else
                {
                    logCallback?.Invoke($"Format check: Not HID H10301 format (expected '{RFIDConfiguration.Wiegand.H10301FormatIndicator}', got '{formatBits}')");
                }
            }

            // Extract the 26-bit Wiegand sequence from positions 70-95
            string wiegandBits = bitString.Substring(
                RFIDConfiguration.Wiegand.WiegandDataStart,
                RFIDConfiguration.Wiegand.Wiegand26Length);

            logCallback?.Invoke($"Extracted Wiegand bits ({RFIDConfiguration.Wiegand.WiegandDataStart}-{RFIDConfiguration.Wiegand.WiegandDataStart + RFIDConfiguration.Wiegand.Wiegand26Length - 1}): {wiegandBits}");

            // Extract facility code (bits 1-8) and card number (bits 9-24)
            // Bit 0 is even parity, bits 1-8 are facility code, bits 9-24 are card number, bit 25 is odd parity
            string facilityBits = wiegandBits.Substring(1, RFIDConfiguration.Wiegand.FacilityCodeBits);
            string cardBits = wiegandBits.Substring(
                1 + RFIDConfiguration.Wiegand.FacilityCodeBits,
                RFIDConfiguration.Wiegand.CardNumberBits);

            logCallback?.Invoke($"Facility bits: {facilityBits}");
            logCallback?.Invoke($"Card bits: {cardBits}");

            int facilityCode = Convert.ToInt32(facilityBits, 2);
            int cardNumber = Convert.ToInt32(cardBits, 2);

            return Tuple.Create(facilityCode, cardNumber, wiegandBits);
        }

        /// <summary>
        /// Checks if a response indicates no card is detected.
        /// Uses the pattern from RFIDConfiguration.
        /// </summary>
        /// <param name="response">Response bytes</param>
        /// <param name="length">Length of response</param>
        /// <returns>True if no card detected</returns>
        public static bool IsNoCardResponse(byte[] response, int length)
        {
            return RFIDDeviceManager.IsNoCardResponse(response, length);
        }

        /// <summary>
        /// Extracts the format indicator from a bit string.
        /// </summary>
        /// <param name="bitString">Binary string containing card data</param>
        /// <returns>Format indicator string, or empty if bit string is too short</returns>
        public static string GetFormatIndicator(string bitString)
        {
            if (string.IsNullOrEmpty(bitString) ||
                bitString.Length < RFIDConfiguration.Wiegand.FormatIndicatorStart + RFIDConfiguration.Wiegand.FormatIndicatorLength)
            {
                return string.Empty;
            }

            return bitString.Substring(
                RFIDConfiguration.Wiegand.FormatIndicatorStart,
                RFIDConfiguration.Wiegand.FormatIndicatorLength);
        }

        /// <summary>
        /// Checks if a format indicator represents HID H10301 format.
        /// </summary>
        /// <param name="formatIndicator">Format indicator string</param>
        /// <returns>True if H10301 format</returns>
        public static bool IsH10301Format(string formatIndicator)
        {
            return formatIndicator == RFIDConfiguration.Wiegand.H10301FormatIndicator;
        }

        /// <summary>
        /// Decodes RFID card data from raw response bytes.
        /// Performs full extraction and decoding in one operation.
        /// </summary>
        /// <param name="response">Response buffer from device</param>
        /// <param name="length">Length of valid data in response</param>
        /// <param name="logCallback">Optional callback for logging</param>
        /// <returns>Decoded card information</returns>
        public static DecodedCardData DecodeCardData(byte[] response, int length, Action<string> logCallback = null)
        {
            var result = new DecodedCardData();

            // Check for no card response
            if (IsNoCardResponse(response, length))
            {
                result.NoCardDetected = true;
                logCallback?.Invoke("No card detected response received");
                return result;
            }

            // Extract raw data
            result.RawData = ExtractRawData(response, length);
            result.RawDataHex = HexUtilities.ByteArrayToHexStringWithSpaces(result.RawData);
            logCallback?.Invoke($"Raw RFID data: {result.RawDataHex}");

            // Convert to bit string
            result.BitString = BytesToBitString(result.RawData);
            logCallback?.Invoke($"Bit string: {result.BitString}");

            // Get format indicator
            result.FormatIndicator = GetFormatIndicator(result.BitString);
            result.IsH10301Format = IsH10301Format(result.FormatIndicator);

            // Decode Wiegand data
            var wiegandData = DecodeWiegand26(result.BitString, logCallback);
            result.FacilityCode = wiegandData.Item1;
            result.CardNumber = wiegandData.Item2;
            result.WiegandBitString = wiegandData.Item3;

            // Validate parity
            result.WiegandParityValid = Wiegand26Generator.Validate(result.WiegandBitString);

            result.Success = true;
            return result;
        }
    }

    /// <summary>
    /// Represents decoded RFID card data.
    /// </summary>
    internal class DecodedCardData
    {
        public bool Success { get; set; }
        public bool NoCardDetected { get; set; }
        public byte[] RawData { get; set; }
        public string RawDataHex { get; set; }
        public string BitString { get; set; }
        public string FormatIndicator { get; set; }
        public bool IsH10301Format { get; set; }
        public int FacilityCode { get; set; }
        public int CardNumber { get; set; }
        public string WiegandBitString { get; set; }
        public bool WiegandParityValid { get; set; }

        public bool IsValid => Success && !NoCardDetected && IsH10301Format && WiegandParityValid;
    }
}
