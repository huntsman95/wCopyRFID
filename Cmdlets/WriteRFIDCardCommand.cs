using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Text;
using System.Threading;
using HidSharp;
using wCopyRFID.Models.CardData;
using wCopyRFID.Models.Commands;
using wCopyRFID.Services.Commands;
using wCopyRFID.Services.Encoding;

namespace wCopyRFID.Cmdlets
{
    /// <summary>
    /// PowerShell cmdlet to write 26-bit Wiegand data to a T5577 RFID card.
    /// </summary>
    [Cmdlet(VerbsCommunications.Write, "RFIDCard")]
    [OutputType(typeof(Write26BitCardResult))]
    public class Write26BitCardCmdlet : PSCmdlet
    {
        [Parameter(
            Mandatory = true,
            Position = 0,
            HelpMessage = "Facility code (0-255)")]
        [ValidateRange(0, 255)]
        public int FacilityCode { get; set; }

        [Parameter(
            Mandatory = true,
            Position = 1,
            HelpMessage = "Card number (0-65535)")]
        [ValidateRange(0, 65535)]
        public int CardNumber { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Vendor ID of the RFID reader (default: 0x0416)")]
        public int VendorId { get; set; } = 0x0416;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Product ID of the RFID reader (default: 0xB030)")]
        public int ProductId { get; set; } = 0xB030;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Timeout in milliseconds for HID operations (default: 5000)")]
        public int TimeoutMs { get; set; } = 5000;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Delay in milliseconds between write commands (default: 50)")]
        [ValidateRange(0, 5000)]
        public int DelayMs { get; set; } = 50;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Skip writing Block 0 (configuration block)")]
        public SwitchParameter SkipBlock0 { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Validate written card by reading it back")]
        public SwitchParameter Verify { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Delay in milliseconds before reading card for verification (default: 1000)")]
        [ValidateRange(100, 10000)]
        public int VerifyDelayMs { get; set; } = 1000;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Number of retry attempts for verification read (default: 3)")]
        [ValidateRange(1, 10)]
        public int VerifyRetryCount { get; set; } = 3;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Read command to use for verification (default: 02010c7800ff006a01000808fe)")]
        public string VerifyReadCommand { get; set; } = "02010c7800ff006a01000808fe";

        protected override void BeginProcessing()
        {
            WriteVerbose($"Starting 26-bit Wiegand card write operation");
            WriteVerbose($"Facility Code: {FacilityCode}");
            WriteVerbose($"Card Number: {CardNumber}");
            WriteVerbose($"VID: 0x{VendorId:X4}, PID: 0x{ProductId:X4}");
            WriteVerbose($"Delay between commands: {DelayMs}ms");
            if (Verify)
            {
                WriteVerbose($"Verification enabled: Delay={VerifyDelayMs}ms, Retries={VerifyRetryCount}");
            }
        }

        protected override void ProcessRecord()
        {
            try
            {
                // Step 1: Generate write commands
                WriteVerbose("Generating write commands...");
                T5577WriteCommands commands = T5577WriteCommandGenerator.Generate26BitWiegandWriteCommands(
                    FacilityCode, CardNumber);

                WriteVerbose($"Commands generated successfully:");
                WriteVerbose($"  Block 1: {commands.Block1Command}");
                WriteVerbose($"  Block 2: {commands.Block2Command}");
                WriteVerbose($"  Block 3: {commands.Block3Command}");
                WriteVerbose($"  Block 0: {commands.Block0Command}");

                // Step 2: Validate all commands
                WriteVerbose("Validating commands...");
                if (!T5577WriteCommandGenerator.ValidateWriteCommand(commands.Block1Command) ||
                    !T5577WriteCommandGenerator.ValidateWriteCommand(commands.Block2Command) ||
                    !T5577WriteCommandGenerator.ValidateWriteCommand(commands.Block3Command) ||
                    !T5577WriteCommandGenerator.ValidateWriteCommand(commands.Block0Command))
                {
                    WriteError(new ErrorRecord(
                        new InvalidOperationException("Generated commands failed validation"),
                        "CommandValidationFailed",
                        ErrorCategory.InvalidData,
                        null));
                    return;
                }
                WriteVerbose("All commands validated successfully.");

                // Step 3: Find and open device
                WriteVerbose($"Searching for HID device (VID: 0x{VendorId:X4}, PID: 0x{ProductId:X4})...");
                var device = DeviceList.Local.GetHidDevices(VendorId, ProductId).FirstOrDefault();

                if (device == null)
                {
                    WriteError(new ErrorRecord(
                        new InvalidOperationException($"RFID reader not found (VID: 0x{VendorId:X4}, PID: 0x{ProductId:X4})"),
                        "DeviceNotFound",
                        ErrorCategory.ResourceUnavailable,
                        null));
                    return;
                }

                WriteVerbose($"Device found: {device.GetManufacturer()} - {device.GetProductName()}");

                HidStream stream;
                if (!device.TryOpen(out stream))
                {
                    WriteError(new ErrorRecord(
                        new InvalidOperationException("Failed to open RFID reader"),
                        "DeviceOpenFailed",
                        ErrorCategory.ResourceUnavailable,
                        device));
                    return;
                }

                using (stream)
                {
                    stream.ReadTimeout = TimeoutMs;
                    stream.WriteTimeout = TimeoutMs;

                    WriteVerbose("Device opened successfully.");

                    // Step 4: Send commands in order with delays
                    string[] commandsInOrder = commands.GetCommandsInWriteOrder();
                    string[] blockNames = { "Block 1", "Block 2", "Block 3", "Block 0 (Config)" };
                    List<BlockWriteResult> blockResults = new List<BlockWriteResult>();

                    for (int i = 0; i < commandsInOrder.Length; i++)
                    {
                        // Skip Block 0 if requested
                        if (i == 3 && SkipBlock0)
                        {
                            WriteVerbose("Skipping Block 0 (configuration) as requested.");
                            continue;
                        }

                        string commandHex = commandsInOrder[i];
                        string blockName = blockNames[i];

                        WriteVerbose($"Writing {blockName}...");
                        WriteVerbose($"  Command: {commandHex}");

                        // Convert hex to bytes
                        byte[] commandBytes = HexStringToByteArray(commandHex);

                        // Send command
                        try
                        {
                            stream.Write(commandBytes, 0, commandBytes.Length);
                            WriteVerbose($"  {blockName} command sent successfully.");

                            // Try to read response
                            byte[] response = new byte[device.GetMaxInputReportLength()];
                            try
                            {
                                int bytesRead = stream.Read(response, 0, response.Length);
                                string responseHex = BitConverter.ToString(response, 0, bytesRead).Replace("-", " ");
                                WriteVerbose($"  Response: {responseHex}");

                                blockResults.Add(new BlockWriteResult
                                {
                                    BlockName = blockName,
                                    Command = commandHex,
                                    Success = true,
                                    ResponseReceived = true,
                                    ResponseHex = responseHex
                                });
                            }
                            catch (TimeoutException)
                            {
                                WriteVerbose($"  No response received (timeout).");
                                blockResults.Add(new BlockWriteResult
                                {
                                    BlockName = blockName,
                                    Command = commandHex,
                                    Success = true,
                                    ResponseReceived = false,
                                    ResponseHex = ""
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            WriteError(new ErrorRecord(
                                ex,
                                $"Block{i}WriteFailed",
                                ErrorCategory.WriteError,
                                commandHex));

                            blockResults.Add(new BlockWriteResult
                            {
                                BlockName = blockName,
                                Command = commandHex,
                                Success = false,
                                ResponseReceived = false,
                                ResponseHex = "",
                                ErrorMessage = ex.Message
                            });

                            // Don't continue if a block write fails
                            break;
                        }

                        // Delay before next command (except after last command)
                        if (i < commandsInOrder.Length - 1)
                        {
                            WriteVerbose($"Waiting {DelayMs}ms before next command...");
                            Thread.Sleep(DelayMs);
                        }
                    }

                    // Step 5: Create and return result
                    var result = new Write26BitCardResult
                    {
                        DeviceManufacturer = device.GetManufacturer(),
                        DeviceProduct = device.GetProductName(),
                        VendorId = VendorId,
                        ProductId = ProductId,
                        FacilityCode = FacilityCode,
                        CardNumber = CardNumber,
                        BlockData = commands.BlockData,
                        BlockResults = blockResults.ToArray(),
                        Success = blockResults.All(b => b.Success),
                        TotalBlocks = blockResults.Count,
                        SuccessfulBlocks = blockResults.Count(b => b.Success)
                    };

                    if (result.Success)
                    {
                        WriteVerbose($"Card written successfully! FC:{FacilityCode}, CN:{CardNumber}");
                        
                        // Step 6: Verify written data if requested
                        if (Verify)
                        {
                            WriteVerbose($"Waiting {VerifyDelayMs}ms before verification read...");
                            Thread.Sleep(VerifyDelayMs);
                            
                            WriteVerbose("Reading card for verification...");
                            RFIDCardData readData = PerformVerificationRead(stream, device);
                            
                            if (readData != null)
                            {
                                result.VerificationAttempted = true;
                                result.VerificationData = readData;
                                
                                // Check if data matches
                                bool facilityCodeMatches = readData.FacilityCode == FacilityCode;
                                bool cardNumberMatches = readData.CardNumber == CardNumber;
                                bool formatValid = readData.IsH10301Format;
                                bool parityValid = readData.WiegandParityValid;
                                
                                result.VerificationPassed = facilityCodeMatches && cardNumberMatches && formatValid && parityValid;
                                
                                if (result.VerificationPassed)
                                {
                                    WriteVerbose("Verification PASSED - Card data matches written values");
                                    WriteVerbose($"  Facility Code: {readData.FacilityCode} (matches)");
                                    WriteVerbose($"  Card Number: {readData.CardNumber} (matches)");
                                    WriteVerbose($"  Format: HID H10301 (valid)");
                                    WriteVerbose($"  Parity: Valid");
                                }
                                else
                                {
                                    WriteWarning("Verification FAILED - Card data does not match written values");
                                    
                                    if (!facilityCodeMatches)
                                    {
                                        WriteWarning($"  Facility Code mismatch: Expected {FacilityCode}, Got {readData.FacilityCode}");
                                    }
                                    if (!cardNumberMatches)
                                    {
                                        WriteWarning($"  Card Number mismatch: Expected {CardNumber}, Got {readData.CardNumber}");
                                    }
                                    if (!formatValid)
                                    {
                                        WriteWarning($"  Format invalid: Not HID H10301 (got '{readData.FormatIndicator}')");
                                    }
                                    if (!parityValid)
                                    {
                                        WriteWarning("  Parity check failed");
                                    }
                                    
                                    result.Success = false;
                                }
                            }
                            else
                            {
                                result.VerificationAttempted = true;
                                result.VerificationPassed = false;
                                result.Success = false;
                                WriteWarning("Verification failed - Unable to read card after write");
                            }
                        }
                    }
                    else
                    {
                        WriteWarning($"Card write completed with errors. {result.SuccessfulBlocks}/{result.TotalBlocks} blocks written.");
                    }

                    WriteObject(result);
                }
            }
            catch (ArgumentOutOfRangeException ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "InvalidInput",
                    ErrorCategory.InvalidArgument,
                    null));
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "RFIDWriteError",
                    ErrorCategory.NotSpecified,
                    null));
            }
        }

        protected override void EndProcessing()
        {
            WriteVerbose("26-bit Wiegand card write operation completed.");
        }

        private byte[] HexStringToByteArray(String hex)
        {
            // Remove any whitespace, dashes, or colons
            hex = hex.Replace(" ", "").Replace("-", "").Replace(":", "");

            if (hex.Length % 2 != 0)
                throw new ArgumentException("Hex string must have an even length");

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return bytes;
        }

        private RFIDCardData PerformVerificationRead(HidStream stream, HidDevice device)
        {
            RFIDCardData result = null;
            int attemptNumber = 0;

            while (attemptNumber < VerifyRetryCount && result == null)
            {
                attemptNumber++;
                
                if (attemptNumber > 1)
                {
                    WriteVerbose($"Verification retry attempt {attemptNumber} of {VerifyRetryCount}...");
                }

                try
                {
                    // Send read command
                    byte[] commandBytes = HexStringToByteArray(VerifyReadCommand);
                    stream.Write(commandBytes, 0, commandBytes.Length);
                    WriteVerbose($"Read command sent for verification (attempt {attemptNumber})");

                    // Read response
                    byte[] response = new byte[device.GetMaxInputReportLength()];
                    int bytesRead = stream.Read(response, 0, response.Length);
                    WriteVerbose($"Received response: {bytesRead} bytes");

                    // Check for "no card detected" response
                    if (IsNoCardResponse(response, bytesRead))
                    {
                        WriteVerbose("No card detected during verification read");
                        if (attemptNumber < VerifyRetryCount)
                        {
                            Thread.Sleep(500); // Wait before retry
                        }
                        continue;
                    }

                    // Extract and decode card data
                    byte[] rawData = ExtractRawData(response, bytesRead);
                    string bitString = BytesToBitString(rawData);

                    // Check format indicator
                    bool isH10301Format = false;
                    string formatIndicator = "";
                    if (bitString.Length >= 59)
                    {
                        formatIndicator = bitString.Substring(48, 11);
                        isH10301Format = (formatIndicator == "00000000001");
                    }

                    var wiegandData = DecodeWiegand26(bitString);
                    int facilityCode = wiegandData.Item1;
                    int cardNumber = wiegandData.Item2;
                    string wiegandBitString = wiegandData.Item3;

                    // Validate parity
                    bool wiegandParityValid = Wiegand26Generator.Validate(wiegandBitString);

                    result = new RFIDCardData
                    {
                        DeviceManufacturer = device.GetManufacturer(),
                        DeviceProduct = device.GetProductName(),
                        VendorId = VendorId,
                        ProductId = ProductId,
                        ResponseLength = bytesRead,
                        ResponseHex = BitConverter.ToString(response, 0, bytesRead).Replace("-", " "),
                        ResponseBytes = new byte[bytesRead],
                        RawDataHex = BitConverter.ToString(rawData).Replace("-", " "),
                        BitString = bitString,
                        FormatIndicator = formatIndicator,
                        IsH10301Format = isH10301Format,
                        FacilityCode = facilityCode,
                        CardNumber = cardNumber,
                        WiegandBitString = wiegandBitString,
                        WiegandParityValid = wiegandParityValid,
                        ValidationPassed = (isH10301Format && wiegandParityValid),
                        AttemptNumber = attemptNumber,
                        TotalAttempts = VerifyRetryCount
                    };

                    Array.Copy(response, result.ResponseBytes, bytesRead);
                    
                    WriteVerbose($"Card read successful: FC={facilityCode}, CN={cardNumber}, Format={formatIndicator}, ParityValid={wiegandParityValid}");
                }
                catch (TimeoutException)
                {
                    WriteVerbose($"Verification read timeout (attempt {attemptNumber}/{VerifyRetryCount})");
                    if (attemptNumber < VerifyRetryCount)
                    {
                        Thread.Sleep(500); // Wait before retry
                    }
                }
                catch (Exception ex)
                {
                    WriteVerbose($"Verification read error (attempt {attemptNumber}/{VerifyRetryCount}): {ex.Message}");
                    if (attemptNumber < VerifyRetryCount)
                    {
                        Thread.Sleep(500); // Wait before retry
                    }
                }
            }

            return result;
        }

        private bool IsNoCardResponse(byte[] response, int length)
        {
            if (length < 8)
                return false;

            return (response[0] == 0x00 &&
                    response[1] == 0x02 &&
                    response[2] == 0x07 &&
                    response[3] == 0x79 &&
                    response[4] == 0x00 &&
                    response[5] == 0x00 &&
                    response[6] == 0x7D &&
                    response[7] == 0xFD);
        }

        private byte[] ExtractRawData(byte[] response, int length)
        {
            int startIndex = 0;
            if (length > 0 && response[0] == 0x00)
                startIndex = 1;

            int endIndex = -1;
            for (int i = startIndex; i < length; i++)
            {
                if (response[i] == 0xFD)
                {
                    endIndex = i;
                    break;
                }
            }

            if (endIndex == -1)
                endIndex = length - 1;

            int dataLength = endIndex - startIndex + 1;
            byte[] rawData = new byte[dataLength];
            Array.Copy(response, startIndex, rawData, 0, dataLength);

            return rawData;
        }

        private string BytesToBitString(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
            {
                sb.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
            }
            return sb.ToString();
        }

        private Tuple<int, int, string> DecodeWiegand26(string bitString)
        {
            if (bitString.Length < 96)
            {
                return Tuple.Create(0, 0, "");
            }

            string wiegandBits = bitString.Substring(70, 26);
            string facilityBits = wiegandBits.Substring(1, 8);
            string cardBits = wiegandBits.Substring(9, 16);

            int facilityCode = Convert.ToInt32(facilityBits, 2);
            int cardNumber = Convert.ToInt32(cardBits, 2);

            return Tuple.Create(facilityCode, cardNumber, wiegandBits);
        }
    }

    /// <summary>
    /// Result of writing a single block to the card.
    /// </summary>
    public class BlockWriteResult
    {
        public string BlockName { get; set; }
        public string Command { get; set; }
        public bool Success { get; set; }
        public bool ResponseReceived { get; set; }
        public string ResponseHex { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            if (Success)
            {
                return $"{BlockName}: Success";
            }
            else
            {
                return $"{BlockName}: Failed - {ErrorMessage}";
            }
        }
    }

    /// <summary>
    /// Result of writing a 26-bit Wiegand card.
    /// </summary>
    public class Write26BitCardResult
    {
        public string DeviceManufacturer { get; set; }
        public string DeviceProduct { get; set; }
        public int VendorId { get; set; }
        public int ProductId { get; set; }
        public int FacilityCode { get; set; }
        public int CardNumber { get; set; }
        public T5577BlockData BlockData { get; set; }
        public BlockWriteResult[] BlockResults { get; set; }
        public bool Success { get; set; }
        public int TotalBlocks { get; set; }
        public int SuccessfulBlocks { get; set; }
        public bool VerificationAttempted { get; set; }
        public bool VerificationPassed { get; set; }
        public RFIDCardData VerificationData { get; set; }

        public override string ToString()
        {
            if (VerificationAttempted)
            {
                if (Success && VerificationPassed)
                {
                    return $"Card written and verified successfully: FC={FacilityCode}, CN={CardNumber} ({SuccessfulBlocks}/{TotalBlocks} blocks)";
                }
                else if (Success && !VerificationPassed)
                {
                    return $"Card written but verification failed: FC={FacilityCode}, CN={CardNumber} ({SuccessfulBlocks}/{TotalBlocks} blocks)";
                }
                else
                {
                    return $"Card write failed: FC={FacilityCode}, CN={CardNumber} ({SuccessfulBlocks}/{TotalBlocks} blocks successful)";
                }
            }
            else
            {
                if (Success)
                {
                    return $"Card written successfully: FC={FacilityCode}, CN={CardNumber} ({SuccessfulBlocks}/{TotalBlocks} blocks)";
                }
                else
                {
                    return $"Card write failed: FC={FacilityCode}, CN={CardNumber} ({SuccessfulBlocks}/{TotalBlocks} blocks successful)";
                }
            }
        }
    }
}
