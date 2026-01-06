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

            // Even parity covers first 8 bits (facility code)
            int evenParity = CalculateEvenParity(facilityBits);
            
            // Odd parity covers last 16 bits (card number)
            int oddParity = CalculateOddParity(cardBits);

            return evenParity + facilityBits + cardBits + oddParity;
        }

        /// <summary>
        /// Validates 26-bit Wiegand data by checking parity bits.
        /// Even parity covers first 8 bits (facility code).
        /// Odd parity covers last 16 bits (card number).
        /// </summary>
        /// <param name="wiegand26">26-bit Wiegand binary string</param>
        /// <returns>True if parity bits are valid</returns>
        public static bool Validate(string wiegand26)
        {
            if (string.IsNullOrEmpty(wiegand26) || wiegand26.Length != RFIDConfiguration.Wiegand.Wiegand26Length)
                return false;

            // Extract components
            // Bit 0: Even parity
            // Bits 1-8: Facility code (8 bits)
            // Bits 9-24: Card number (16 bits)
            // Bit 25: Odd parity
            int evenParity = wiegand26[0] - '0';
            string facilityBits = wiegand26.Substring(1, RFIDConfiguration.Wiegand.FacilityCodeBits);
            string cardBits = wiegand26.Substring(1 + RFIDConfiguration.Wiegand.FacilityCodeBits, 
                                                  RFIDConfiguration.Wiegand.CardNumberBits);
            int oddParity = wiegand26[RFIDConfiguration.Wiegand.Wiegand26Length - 1] - '0';

            // Validate even parity (covers first 8 bits: facility code)
            int calculatedEvenParity = CalculateEvenParity(facilityBits);
            
            // Validate odd parity (covers last 16 bits: card number)
            int calculatedOddParity = CalculateOddParity(cardBits);

            return evenParity == calculatedEvenParity && oddParity == calculatedOddParity;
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
