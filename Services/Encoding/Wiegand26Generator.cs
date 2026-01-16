using System;
using System.Linq;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Encoding
{
    /// <summary>
    /// Generates and validates 26-bit Wiegand format data.
    /// Handles parity calculation for HID H10301 format.
    /// </summary>
    public static class Wiegand26Generator
    {
        /// <summary>
        /// Generates a 26-bit Wiegand string with parity bits from facility code and card number.
        /// Format: [Even Parity][Facility Code 8 bits][Card Number 16 bits][Odd Parity]
        /// Even parity covers the first 13 bits (bits 0-12).
        /// Odd parity covers the last 13 bits (bits 13-25).
        /// </summary>
        /// <param name="facilityCode">Facility code (0-255)</param>
        /// <param name="cardNumber">Card number (0-65535)</param>
        /// <returns>26-bit Wiegand binary string</returns>
        public static string Generate(int facilityCode, int cardNumber)
        {
            // Validate inputs
            if (facilityCode < RFIDConfiguration.Wiegand.MinFacilityCode || 
                facilityCode > RFIDConfiguration.Wiegand.MaxFacilityCode)
            {
                throw new ArgumentOutOfRangeException(nameof(facilityCode), 
                    $"Facility code must be between {RFIDConfiguration.Wiegand.MinFacilityCode} and {RFIDConfiguration.Wiegand.MaxFacilityCode}");
            }
            if (cardNumber < RFIDConfiguration.Wiegand.MinCardNumber || 
                cardNumber > RFIDConfiguration.Wiegand.MaxCardNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(cardNumber), 
                    $"Card number must be between {RFIDConfiguration.Wiegand.MinCardNumber} and {RFIDConfiguration.Wiegand.MaxCardNumber}");
            }

            string facilityBits = Convert.ToString(facilityCode, 2).PadLeft(RFIDConfiguration.Wiegand.FacilityCodeBits, '0');
            string cardBits = Convert.ToString(cardNumber, 2).PadLeft(RFIDConfiguration.Wiegand.CardNumberBits, '0');

            // Combine facility and card bits (without parity bits yet)
            string dataWithoutParity = facilityBits + cardBits;

            // Even parity covers first 13 bits: bit 0 (even parity) + bits 1-12 (facility + first 4 bits of card)
            // We need to calculate parity for bits 1-12, then the even parity bit makes the total count even
            string first12Bits = dataWithoutParity.Substring(0, 12);
            int evenParity = CalculateEvenParity(first12Bits);

            // Odd parity covers last 13 bits: bits 13-24 (last 12 bits of card) + bit 25 (odd parity)
            // We need to calculate parity for bits 13-24, then the odd parity bit makes the total count odd
            string last12Bits = dataWithoutParity.Substring(12, 12);
            int oddParity = CalculateOddParity(last12Bits);

            return evenParity + facilityBits + cardBits + oddParity;
        }

        /// <summary>
        /// Validates 26-bit Wiegand data by checking parity bits.
        /// Even parity covers first 13 bits (bits 0-12).
        /// Odd parity covers last 13 bits (bits 13-25).
        /// </summary>
        /// <param name="wiegand26">26-bit Wiegand binary string</param>
        /// <returns>True if parity bits are valid</returns>
        public static bool Validate(string wiegand26)
        {
            if (string.IsNullOrEmpty(wiegand26) || wiegand26.Length != RFIDConfiguration.Wiegand.Wiegand26Length)
                return false;

            // Extract components
            // Bit 0: Even parity
            // Bits 1-12: First 12 data bits (8-bit facility code + first 4 bits of card number)
            // Bits 13-24: Last 12 data bits (last 12 bits of card number)
            // Bit 25: Odd parity
            
            // For even parity: count all 1s in bits 0-12, should be even
            string first13Bits = wiegand26.Substring(0, 13);
            int evenBitCount = first13Bits.Count(c => c == '1');
            bool evenParityValid = (evenBitCount % 2 == 0);
            
            // For odd parity: count all 1s in bits 13-25, should be odd
            string last13Bits = wiegand26.Substring(13, 13);
            int oddBitCount = last13Bits.Count(c => c == '1');
            bool oddParityValid = (oddBitCount % 2 == 1);

            return evenParityValid && oddParityValid;
        }

        /// <summary>
        /// Calculates even parity bit.
        /// Returns 0 if count of 1s is even, 1 if odd (to make total count even).
        /// </summary>
        /// <param name="bits">Binary string to calculate parity for</param>
        /// <returns>Even parity bit (0 or 1)</returns>
        private static int CalculateEvenParity(string bits)
        {
            int count = bits.Count(c => c == '1');
            return count % 2; // Return 1 if odd (need to add 1 to make even), 0 if even
        }

        /// <summary>
        /// Calculates odd parity bit.
        /// Returns 0 if count of 1s is odd, 1 if even (to make total count odd).
        /// </summary>
        /// <param name="bits">Binary string to calculate parity for</param>
        /// <returns>Odd parity bit (0 or 1)</returns>
        private static int CalculateOddParity(string bits)
        {
            int count = bits.Count(c => c == '1');
            return 1 - (count % 2); // Return 0 if odd (total already odd), 1 if even (need to make odd)
        }
    }
}
