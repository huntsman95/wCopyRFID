using System;
using wCopyRFID.Services.Decoding;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Validation
{
    /// <summary>
    /// Provides validation services for RFID card data.
    /// Consolidates format and parity validation logic.
    /// </summary>
    internal static class CardValidationService
    {
        /// <summary>
        /// Validates RFID card data including format and parity checks.
        /// </summary>
        /// <param name="decodedData">Decoded card data to validate</param>
        /// <param name="skipValidation">Whether to skip validation checks</param>
        /// <param name="writeVerbose">Callback for verbose messages</param>
        /// <param name="writeWarning">Callback for warning messages</param>
        /// <returns>Validation result</returns>
        public static CardValidationResult Validate(
            DecodedCardData decodedData,
            bool skipValidation,
            Action<string> writeVerbose,
            Action<string> writeWarning)
        {
            var result = new CardValidationResult();

            if (skipValidation)
            {
                writeVerbose?.Invoke("Validation skipped by user request.");
                result.ValidationPassed = true;
                result.ValidationSkipped = true;
                return result;
            }

            // Validate format
            result.FormatValid = decodedData.IsH10301Format;
            if (!result.FormatValid)
            {
                writeWarning?.Invoke($"Card format is not HID H10301 (expected '{RFIDConfiguration.Wiegand.H10301FormatIndicator}', got '{decodedData.FormatIndicator}')");
            }
            else
            {
                writeVerbose?.Invoke("Format validation PASSED - HID H10301 detected");
            }

            // Validate parity
            result.ParityValid = decodedData.WiegandParityValid;
            if (!result.ParityValid)
            {
                writeWarning?.Invoke("Wiegand parity validation FAILED");
            }
            else
            {
                writeVerbose?.Invoke("Wiegand parity validation PASSED");
            }

            // Both must pass
            result.ValidationPassed = result.FormatValid && result.ParityValid;

            if (result.ValidationPassed)
            {
                writeVerbose?.Invoke("All validation checks PASSED");
            }

            return result;
        }

        /// <summary>
        /// Validates RFID card data with retry logic.
        /// </summary>
        /// <param name="decodedData">Decoded card data to validate</param>
        /// <param name="skipValidation">Whether to skip validation checks</param>
        /// <param name="attemptNumber">Current attempt number</param>
        /// <param name="maxAttempts">Maximum number of attempts</param>
        /// <param name="writeVerbose">Callback for verbose messages</param>
        /// <param name="writeWarning">Callback for warning messages</param>
        /// <returns>Validation result</returns>
        public static CardValidationResult ValidateWithRetry(
            DecodedCardData decodedData,
            bool skipValidation,
            int attemptNumber,
            int maxAttempts,
            Action<string> writeVerbose,
            Action<string> writeWarning)
        {
            var result = Validate(decodedData, skipValidation, writeVerbose, writeWarning);

            if (!result.ValidationPassed && !skipValidation && attemptNumber < maxAttempts)
            {
                writeVerbose?.Invoke($"Attempt {attemptNumber}: Validation failed, will retry...");
            }
            else if (result.ValidationPassed && attemptNumber > 1)
            {
                writeVerbose?.Invoke($"Validation succeeded on attempt {attemptNumber}");
            }

            return result;
        }

        /// <summary>
        /// Validates written card data against expected values.
        /// </summary>
        /// <param name="readData">Data read from card</param>
        /// <param name="expectedFacilityCode">Expected facility code</param>
        /// <param name="expectedCardNumber">Expected card number</param>
        /// <param name="writeVerbose">Callback for verbose messages</param>
        /// <param name="writeWarning">Callback for warning messages</param>
        /// <returns>Verification result</returns>
        public static VerificationResult VerifyWrittenCard(
            DecodedCardData readData,
            int expectedFacilityCode,
            int expectedCardNumber,
            Action<string> writeVerbose,
            Action<string> writeWarning)
        {
            if (readData == null || !readData.Success)
            {
                writeWarning?.Invoke("Unable to read card for verification");
                return new VerificationResult
                {
                    VerificationPassed = false,
                    ErrorMessage = "Failed to read card data"
                };
            }

            var result = new VerificationResult
            {
                FacilityCodeMatches = readData.FacilityCode == expectedFacilityCode,
                CardNumberMatches = readData.CardNumber == expectedCardNumber,
                FormatValid = readData.IsH10301Format,
                ParityValid = readData.WiegandParityValid
            };

            result.VerificationPassed = result.FacilityCodeMatches &&
                                       result.CardNumberMatches &&
                                       result.FormatValid &&
                                       result.ParityValid;

            if (result.VerificationPassed)
            {
                writeVerbose?.Invoke("Verification PASSED - Card data matches written values");
                writeVerbose?.Invoke($"  Facility Code: {readData.FacilityCode} (matches)");
                writeVerbose?.Invoke($"  Card Number: {readData.CardNumber} (matches)");
                writeVerbose?.Invoke("  Format: HID H10301 (valid)");
                writeVerbose?.Invoke("  Parity: Valid");
            }
            else
            {
                writeWarning?.Invoke("Verification FAILED - Card data does not match written values");

                if (!result.FacilityCodeMatches)
                {
                    writeWarning?.Invoke($"  Facility Code mismatch: Expected {expectedFacilityCode}, Got {readData.FacilityCode}");
                }
                if (!result.CardNumberMatches)
                {
                    writeWarning?.Invoke($"  Card Number mismatch: Expected {expectedCardNumber}, Got {readData.CardNumber}");
                }
                if (!result.FormatValid)
                {
                    writeWarning?.Invoke($"  Format invalid: Not HID H10301 (got '{readData.FormatIndicator}')");
                }
                if (!result.ParityValid)
                {
                    writeWarning?.Invoke("  Parity check failed");
                }
            }

            return result;
        }

        /// <summary>
        /// Creates a detailed error message for validation failures.
        /// </summary>
        /// <param name="result">Validation result</param>
        /// <param name="formatIndicator">Format indicator from card</param>
        /// <param name="retryCount">Number of retry attempts</param>
        /// <returns>Error message</returns>
        public static string CreateValidationErrorMessage(
            CardValidationResult result,
            string formatIndicator,
            int retryCount)
        {
            var parts = new System.Collections.Generic.List<string>();

            if (!result.FormatValid)
            {
                parts.Add($"Card format is not HID H10301 (got format indicator: '{formatIndicator}').");
            }

            if (!result.ParityValid)
            {
                parts.Add("Wiegand parity check failed.");
            }

            parts.Add($"Validation failed after {retryCount} attempt(s). Use -SkipValidation to bypass these checks.");

            return string.Join(" ", parts);
        }
    }

    /// <summary>
    /// Result of card validation.
    /// </summary>
    internal class CardValidationResult
    {
        /// <summary>
        /// Gets or sets whether validation was passed.
        /// </summary>
        public bool ValidationPassed { get; set; }

        /// <summary>
        /// Gets or sets whether validation was skipped.
        /// </summary>
        public bool ValidationSkipped { get; set; }

        /// <summary>
        /// Gets or sets whether format validation passed.
        /// </summary>
        public bool FormatValid { get; set; }

        /// <summary>
        /// Gets or sets whether parity validation passed.
        /// </summary>
        public bool ParityValid { get; set; }

        /// <summary>
        /// Gets or sets an error message if validation failed.
        /// </summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Result of verifying written card data.
    /// </summary>
    internal class VerificationResult
    {
        /// <summary>
        /// Gets or sets whether verification passed.
        /// </summary>
        public bool VerificationPassed { get; set; }

        /// <summary>
        /// Gets or sets whether facility code matches expected value.
        /// </summary>
        public bool FacilityCodeMatches { get; set; }

        /// <summary>
        /// Gets or sets whether card number matches expected value.
        /// </summary>
        public bool CardNumberMatches { get; set; }

        /// <summary>
        /// Gets or sets whether format is valid.
        /// </summary>
        public bool FormatValid { get; set; }

        /// <summary>
        /// Gets or sets whether parity is valid.
        /// </summary>
        public bool ParityValid { get; set; }

        /// <summary>
        /// Gets or sets an error message if verification failed.
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
