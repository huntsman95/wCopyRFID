using System;
using System.Management.Automation;
using System.Threading;
using wCopyRFID.Cmdlets.Base;
using wCopyRFID.Utilities;

namespace wCopyRFID.Cmdlets
{
    [Cmdlet(VerbsCommunications.Send, "RFIDBeep")]
    [OutputType(typeof(RFIDBeepResult))]
    public class SendRFIDBeepCommand : RFIDCmdletBase
    {
        [Parameter(
            Mandatory = false,
            HelpMessage = "HID beep command to send as hex string (default: 02010f5200ff004050040501010102fe)")]
        public string Command { get; set; } = RFIDConfiguration.Commands.Beep;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Number of times to beep (default: 1)")]
        [ValidateRange(1, 20)]
        public int Count { get; set; } = 1;

        [Parameter(
            Mandatory = false,
            HelpMessage = "Delay in milliseconds between beeps (default: 200)")]
        [ValidateRange(0, 5000)]
        public int DelayMs { get; set; } = RFIDConfiguration.DefaultBeepDelayMs;

        protected override string CmdletName => "RFID beep command";

        protected override void BeginProcessing()
        {
            base.BeginProcessing();
            WriteVerbose($"Beep count: {Count}, Delay: {DelayMs}ms");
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

                // Prepare command bytes
                byte[] commandBytes = HexUtilities.HexStringToByteArray(Command);
                int totalResponseLength = 0;
                int successfulBeeps = 0;

                // Send beeps with delay
                for (int i = 0; i < Count; i++)
                {
                    WriteVerbose($"Sending beep {i + 1} of {Count}: {Command} ({commandBytes.Length} bytes)");

                    try
                    {
                        if (DeviceManager.SendCommand(commandBytes, WriteVerbose))
                        {
                            successfulBeeps++;
                            WriteVerbose($"Beep {i + 1} sent successfully.");

                            // Try to read response (if any)
                            byte[] responseBuffer = new byte[DeviceManager.MaxInputReportLength];
                            int bytesRead = DeviceManager.ReadResponse(responseBuffer, WriteVerbose);

                            if (bytesRead > 0)
                            {
                                totalResponseLength += bytesRead;
                            }
                        }

                        // Add delay between beeps (except after the last one)
                        if (i < Count - 1 && DelayMs > 0)
                        {
                            WriteVerbose($"Waiting {DelayMs}ms before next beep...");
                            Thread.Sleep(DelayMs);
                        }
                    }
                    catch (Exception ex)
                    {
                        WriteWarning($"Failed to send beep {i + 1}: {ex.Message}");
                    }
                }

                // Create output object
                var result = new RFIDBeepResult
                {
                    DeviceManufacturer = DeviceManager.Manufacturer,
                    DeviceProduct = DeviceManager.ProductName,
                    VendorId = VendorId,
                    ProductId = ProductId,
                    CommandSent = Command,
                    Success = successfulBeeps > 0,
                    BeepCount = Count,
                    SuccessfulBeeps = successfulBeeps,
                    DelayMs = DelayMs,
                    ResponseLength = totalResponseLength,
                    ResponseHex = "",
                    ResponseBytes = new byte[0]
                };

                WriteObject(result);
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "RFIDBeepError",
                    ErrorCategory.NotSpecified,
                    null));
            }
        }
    }

    public class RFIDBeepResult
    {
        public string DeviceManufacturer { get; set; }
        public string DeviceProduct { get; set; }
        public int VendorId { get; set; }
        public int ProductId { get; set; }
        public string CommandSent { get; set; }
        public bool Success { get; set; }
        public int BeepCount { get; set; }
        public int SuccessfulBeeps { get; set; }
        public int DelayMs { get; set; }
        public int ResponseLength { get; set; }
        public string ResponseHex { get; set; }
        public byte[] ResponseBytes { get; set; }

        public override string ToString()
        {
            return $"Sent {SuccessfulBeeps} of {BeepCount} beeps successfully to {DeviceManufacturer} {DeviceProduct}";
        }
    }
}
