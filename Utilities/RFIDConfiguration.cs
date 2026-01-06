using System;

namespace wCopyRFID.Utilities
{
    /// <summary>
    /// Central configuration for RFID device operations.
    /// Contains default values, constants, and command strings used throughout the system.
    /// </summary>
    internal static class RFIDConfiguration
    {
        /// <summary>
        /// Default Vendor ID for the RFID reader (WinBond Electronics).
        /// </summary>
        public const int DefaultVendorId = 0x0416;

        /// <summary>
        /// Default Product ID for the RFID reader.
        /// </summary>
        public const int DefaultProductId = 0xB030;

        /// <summary>
        /// Default timeout in milliseconds for HID operations.
        /// </summary>
        public const int DefaultTimeoutMs = 5000;

        /// <summary>
        /// Default number of retry attempts for operations.
        /// </summary>
        public const int DefaultRetryCount = 3;

        /// <summary>
        /// Default delay in milliseconds between write commands.
        /// </summary>
        public const int DefaultWriteDelayMs = 50;

        /// <summary>
        /// Default delay in milliseconds between beep commands.
        /// </summary>
        public const int DefaultBeepDelayMs = 200;

        /// <summary>
        /// Default delay before verification read after write operation.
        /// </summary>
        public const int DefaultVerifyDelayMs = 1000;

        /// <summary>
        /// Delay in milliseconds before retry attempts.
        /// </summary>
        public const int RetryDelayMs = 500;

        /// <summary>
        /// Small delay between validation retry attempts.
        /// </summary>
        public const int ValidationRetryDelayMs = 100;

        /// <summary>
        /// T5577 block write command prefixes (without leading 02 and trailing checksum+fe).
        /// </summary>
        public static class BlockPrefixes
        {
            public const string Block0 = "01165e03ff0066001e48e80100120000";
            public const string Block1 = "01165203ff0066001e48e80100120001";
            public const string Block2 = "01165603ff0066001e48e80100120002";
            public const string Block3 = "01165a03ff0066001e48e80100120003";
        }

        /// <summary>
        /// Pre-defined HID commands for common operations.
        /// </summary>
        public static class Commands
        {
            /// <summary>
            /// Command to read RFID card data.
            /// </summary>
            public const string ReadCard = "02010c7800ff006a01000808fe";

            /// <summary>
            /// Command to make the device beep.
            /// </summary>
            public const string Beep = "02010f5200ff004050040501010102fe";

            /// <summary>
            /// Command to get device model information.
            /// </summary>
            public const string GetModel = "0201090000ff00688efe";

            /// <summary>
            /// Command to get device serial number.
            /// </summary>
            public const string GetSerial = "0201090200ff00698bfe";
        }

        /// <summary>
        /// Response patterns for device communication.
        /// </summary>
        public static class ResponsePatterns
        {
            /// <summary>
            /// Byte pattern that indicates no card is detected on the reader.
            /// Pattern: 00 02 07 79 00 00 7D FD
            /// </summary>
            public static readonly byte[] NoCardDetected = new byte[] { 0x00, 0x02, 0x07, 0x79, 0x00, 0x00, 0x7D, 0xFD };
        }

        /// <summary>
        /// T5577 RFID card configuration constants.
        /// </summary>
        public static class T5577
        {
            /// <summary>
            /// Configuration block data (Block 0) for HID H10301 format.
            /// </summary>
            public const string ConfigBlock = "00107060";

            /// <summary>
            /// Preamble bits for card data transmission.
            /// </summary>
            public const string Preamble = "00011101";

            /// <summary>
            /// Format/OEM code prepended before Wiegand data.
            /// </summary>
            public const string FormatCode = "000000100000000001";

            /// <summary>
            /// Expected length of full bit string (preamble + Manchester encoded data).
            /// </summary>
            public const int FullBitStringLength = 96;

            /// <summary>
            /// Total length of complete 128-bit card data.
            /// </summary>
            public const int TotalBitLength = 128;
        }

        /// <summary>
        /// Wiegand format constants.
        /// </summary>
        public static class Wiegand
        {
            /// <summary>
            /// Length of 26-bit Wiegand data.
            /// </summary>
            public const int Wiegand26Length = 26;

            /// <summary>
            /// HID H10301 format indicator bit pattern.
            /// </summary>
            public const string H10301FormatIndicator = "00000000001";

            /// <summary>
            /// Start position of format indicator in bit string.
            /// </summary>
            public const int FormatIndicatorStart = 48;

            /// <summary>
            /// Length of format indicator.
            /// </summary>
            public const int FormatIndicatorLength = 11;

            /// <summary>
            /// Start position of Wiegand data in bit string.
            /// </summary>
            public const int WiegandDataStart = 70;

            /// <summary>
            /// Minimum bit string length required for decoding.
            /// </summary>
            public const int MinimumBitStringLength = 96;

            /// <summary>
            /// Number of bits for facility code (excluding parity).
            /// </summary>
            public const int FacilityCodeBits = 8;

            /// <summary>
            /// Number of bits for card number (excluding parity).
            /// </summary>
            public const int CardNumberBits = 16;

            /// <summary>
            /// Minimum facility code value.
            /// </summary>
            public const int MinFacilityCode = 0;

            /// <summary>
            /// Maximum facility code value.
            /// </summary>
            public const int MaxFacilityCode = 255;

            /// <summary>
            /// Minimum card number value.
            /// </summary>
            public const int MinCardNumber = 0;

            /// <summary>
            /// Maximum card number value.
            /// </summary>
            public const int MaxCardNumber = 65535;
        }

        /// <summary>
        /// Protocol constants for device communication.
        /// </summary>
        public static class Protocol
        {
            /// <summary>
            /// Command start byte.
            /// </summary>
            public const byte StartByte = 0x02;

            /// <summary>
            /// Command end byte.
            /// </summary>
            public const byte EndByte = 0xFE;

            /// <summary>
            /// Data terminator byte in responses.
            /// </summary>
            public const byte TerminatorByte = 0xFD;

            /// <summary>
            /// Suffix appended for checksum calculation.
            /// </summary>
            public const string ChecksumSuffix = "00fe";
        }
    }
}
