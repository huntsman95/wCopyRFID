using System;
using wCopyRFID.Models.CardData;
using wCopyRFID.Services.Encoding;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Encoding
{
    /// <summary>
    /// Generates T5577 chip-specific block data from Wiegand data.
    /// Handles Manchester encoding and block data formatting for T5577 cards.
    /// </summary>
    public static class T5577BlockGenerator
    {
        /// <summary>
        /// Generates T5577 block data from facility code and card number.
        /// </summary>
        /// <param name="facilityCode">Facility code (0-255)</param>
        /// <param name="cardNumber">Card number (0-65535)</param>
        /// <returns>T5577BlockData containing all 4 blocks as hex strings</returns>
        public static T5577BlockData GenerateBlocks(int facilityCode, int cardNumber)
        {
            // Generate 26-bit Wiegand
            string wiegandBinary = Wiegand26Generator.Generate(facilityCode, cardNumber);
            
            // Prepend format/OEM code and Manchester encode
            string prependedBinary = RFIDConfiguration.T5577.FormatCode + wiegandBinary;
            string prependedManchesterEncoded = ManchesterEncoding.Encode(prependedBinary);
            
            // Create final 128-bit binary string
            // Config block (32 bits) + Preamble (8 bits) + Manchester encoded data (88 bits)
            string configBlockBits = "0000000000010000011100000110000000011101";
            string finalBinary = configBlockBits + prependedManchesterEncoded;
            
            // Convert to hex blocks
            string[] hexBlocks = ConvertToHexBlocks(finalBinary);
            
            // Store preamble + Manchester for FullBitString (96 bits)
            string fullBitString = RFIDConfiguration.T5577.Preamble + prependedManchesterEncoded;
            
            return new T5577BlockData
            {
                Block0 = hexBlocks[0],
                Block1 = hexBlocks[1],
                Block2 = hexBlocks[2],
                Block3 = hexBlocks[3],
                FacilityCode = facilityCode,
                CardNumber = cardNumber,
                Wiegand26 = wiegandBinary,
                FullBitString = fullBitString
            };
        }

        /// <summary>
        /// Converts a 128-bit binary string to four 32-bit hex blocks.
        /// </summary>
        /// <param name="binary">128-bit binary string</param>
        /// <returns>Array of 4 hex block strings</returns>
        private static string[] ConvertToHexBlocks(string binary)
        {
            if (binary == null || binary.Length != RFIDConfiguration.T5577.TotalBitLength)
            {
                throw new ArgumentException($"Binary string must be exactly {RFIDConfiguration.T5577.TotalBitLength} bits", nameof(binary));
            }

            string[] hexBlocks = new string[4];
            
            for (int i = 0; i < 4; i++)
            {
                string chunk = binary.Substring(i * 32, 32);
                uint value = Convert.ToUInt32(chunk, 2);
                hexBlocks[i] = value.ToString("X8");
            }
            
            return hexBlocks;
        }
    }
}
