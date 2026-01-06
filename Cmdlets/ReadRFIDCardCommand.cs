using System;
using System.Management.Automation;
using wCopyRFID.Cmdlets.Base;
using wCopyRFID.Services.Decoding;
using wCopyRFID.Services.Validation;
using wCopyRFID.Utilities;

namespace wCopyRFID.Cmdlets
{
    [Cmdlet(VerbsCommunications.Read, "RFIDCard")]
    [OutputType(typeof(RFIDCardData))]
    public class ReadRFIDCardCommand : RFIDCmdletBase
    {
        [Parameter(
            Mandatory = false,
            HelpMessage = "HID command to send as hex string (default: 02010c7800ff006a01000808fe)")]
        public string Command { get; set; } = RFIDConfiguration.Commands.ReadCard;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Number of retry attempts if validation fails (default: 3)")]
        [ValidateRange(1, 10)]
        public int RetryCount { get; set; } = RFIDConfiguration.DefaultRetryCount;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Skip format and parity validation checks")]
        public SwitchParameter SkipValidation { get; set; }

        protected override string CmdletName => "RFID card read operation";

        protected override void BeginProcessing()
        {
            base.BeginProcessing();
            WriteVerbose($"Retry count: {RetryCount}");
            WriteVerbose($"Skip validation: {SkipValidation}");
        }

        protected override void ProcessRecord()
        {
            try
            {
                // Initialize device
                if (!InitializeDevice())
                {
                    return;
                }

                RFIDCardData result = null;
                int attemptNumber = 0;
                bool validationPassed = false;

                // Retry loop
                while (attemptNumber < RetryCount && !validationPassed)
                {
                    attemptNumber++;

                    if (attemptNumber > 1)
                    {
                        WriteVerbose($"Retry attempt {attemptNumber} of {RetryCount}...");
                    }

                    // Send read command
                    var response = SendCommand(Command, true);

                    if (!response.Success)
                    {
                        if (attemptNumber >= RetryCount)
                        {
                            return;
                        }
                        continue;
                    }

                    // Decode card data
                    var decodedData = RFIDDataDecoder.DecodeCardData(
                        response.ResponseBytes,
                        response.ResponseLength,
                        WriteVerbose);

                    if (decodedData.NoCardDetected)
                    {
                        WriteError(new ErrorRecord(
                            new InvalidOperationException("No RFID card detected. Please place a card on the reader and try again."),
                            "NoCardDetected",
                            ErrorCategory.ResourceUnavailable,
                            null));
                        return;
                    }

                    if (!decodedData.Success)
                    {
                        if (attemptNumber >= RetryCount)
                        {
                            WriteError(new ErrorRecord(
                                new InvalidOperationException("Failed to decode card data after all retry attempts"),
                                "DecodeFailed",
                                ErrorCategory.ReadError,
                                null));
                            return;
                        }
                        continue;
                    }

                    // Create result object
                    result = new RFIDCardData
                    {
                        DeviceManufacturer = DeviceManager.Manufacturer,
                        DeviceProduct = DeviceManager.ProductName,
                        VendorId = VendorId,
                        ProductId = ProductId,
                        ResponseLength = response.ResponseLength,
                        ResponseHex = response.ResponseHex,
                        ResponseBytes = response.ResponseBytes,
                        RawDataHex = decodedData.RawDataHex,
                        BitString = decodedData.BitString,
                        FormatIndicator = decodedData.FormatIndicator,
                        IsH10301Format = decodedData.IsH10301Format,
                        FacilityCode = decodedData.FacilityCode,
                        CardNumber = decodedData.CardNumber,
                        WiegandBitString = decodedData.WiegandBitString,
                        WiegandParityValid = decodedData.WiegandParityValid,
                        AttemptNumber = attemptNumber,
                        TotalAttempts = RetryCount
                    };

                    // Validate
                    var validationResult = CardValidationService.ValidateWithRetry(
                        decodedData,
                        SkipValidation,
                        attemptNumber,
                        RetryCount,
                        WriteVerbose,
                        WriteWarning);

                    result.ValidationPassed = validationResult.ValidationPassed;
                    validationPassed = validationResult.ValidationPassed || SkipValidation;

                    if (!validationPassed && attemptNumber < RetryCount)
                    {
                        System.Threading.Thread.Sleep(RFIDConfiguration.ValidationRetryDelayMs);
                    }
                }

                // Check final result
                if (result == null)
                {
                    WriteError(new ErrorRecord(
                        new InvalidOperationException("Failed to read card data after all retry attempts"),
                        "ReadFailed",
                        ErrorCategory.ReadError,
                        null));
                    return;
                }

                // If validation failed after all retries and not skipped, throw error
                if (!SkipValidation && !validationPassed)
                {
                    string errorDetails = CardValidationService.CreateValidationErrorMessage(
                        new CardValidationResult
                        {
                            FormatValid = result.IsH10301Format,
                            ParityValid = result.WiegandParityValid
                        },
                        result.FormatIndicator,
                        RetryCount);

                    WriteError(new ErrorRecord(
                        new InvalidOperationException(errorDetails),
                        "ValidationFailed",
                        ErrorCategory.InvalidData,
                        result));

                    // Still output the result for debugging
                    WriteObject(result);
                    return;
                }

                // Success
                if (attemptNumber > 1)
                {
                    WriteVerbose($"Card read successful after {attemptNumber} attempt(s)");
                }
                else
                {
                    WriteVerbose("Card read successful on first attempt");
                }

                WriteObject(result);
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "RFIDReadError",
                    ErrorCategory.NotSpecified,
                    null));
            }
        }
    }

    public class RFIDCardData
    {
        public string DeviceManufacturer { get; set; }
        public string DeviceProduct { get; set; }
        public int VendorId { get; set; }
        public int ProductId { get; set; }
        public int ResponseLength { get; set; }
        public string ResponseHex { get; set; }
        public byte[] ResponseBytes { get; set; }
        public string RawDataHex { get; set; }
        public string BitString { get; set; }
        public string FormatIndicator { get; set; }
        public bool IsH10301Format { get; set; }
        public int FacilityCode { get; set; }
        public int CardNumber { get; set; }
        public string WiegandBitString { get; set; }
        public bool WiegandParityValid { get; set; }
        public bool ValidationPassed { get; set; }
        public int AttemptNumber { get; set; }
        public int TotalAttempts { get; set; }

        public override string ToString()
        {
            string status = ValidationPassed ? "✓" : "⚠";
            string formatStatus = IsH10301Format ? "HID H10301" : "Unknown Format";
            string parityStatus = WiegandParityValid ? "Valid Parity" : "Invalid Parity";

            if (AttemptNumber > 1)
            {
                return $"{status} {formatStatus}, {parityStatus} - FC: {FacilityCode}, CN: {CardNumber} (Attempt {AttemptNumber}/{TotalAttempts})";
            }
            else
            {
                return $"{status} {formatStatus}, {parityStatus} - FC: {FacilityCode}, CN: {CardNumber}";
            }
        }
    }
}
