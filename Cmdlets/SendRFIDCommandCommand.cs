using System;
using System.Management.Automation;
using wCopyRFID.Cmdlets.Base;
using wCopyRFID.Utilities;

namespace wCopyRFID.Cmdlets
{
    [Cmdlet(VerbsCommunications.Send, "RFIDCommand")]
    [OutputType(typeof(RFIDCommandResult))]
    public class SendRFIDCommandCommand : RFIDCmdletBase
    {
        [Parameter(
            Mandatory = true,
            Position = 0,
            ValueFromPipeline = true,
            HelpMessage = "HID command to send as hex string (e.g., '02010c7800ff006a01000808fe')")]
        public string Command { get; set; }

        [Parameter(
            Mandatory = false,
            HelpMessage = "Wait for a response from the device (default: true)")]
        public bool WaitForResponse { get; set; } = true;

        protected override string CmdletName => "RFID command operation";

        protected override void BeginProcessing()
        {
            base.BeginProcessing();
            WriteVerbose($"Command: {Command}");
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

                // Send command
                var response = SendCommand(Command, WaitForResponse);

                if (!response.Success)
                {
                    return;
                }

                // Create result object
                var result = new RFIDCommandResult
                {
                    DeviceManufacturer = DeviceManager.Manufacturer,
                    DeviceProduct = DeviceManager.ProductName,
                    VendorId = VendorId,
                    ProductId = ProductId,
                    CommandSent = Command,
                    CommandBytes = HexUtilities.HexStringToByteArray(Command),
                    Success = true,
                    ResponseReceived = response.ResponseReceived,
                    ResponseLength = response.ResponseLength,
                    ResponseHex = response.ResponseHex,
                    ResponseBytes = response.ResponseBytes ?? new byte[0]
                };

                WriteObject(result);
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "RFIDCommandError",
                    ErrorCategory.NotSpecified,
                    null));
            }
        }
    }

    public class RFIDCommandResult
    {
        public string DeviceManufacturer { get; set; }
        public string DeviceProduct { get; set; }
        public int VendorId { get; set; }
        public int ProductId { get; set; }
        public string CommandSent { get; set; }
        public byte[] CommandBytes { get; set; }
        public bool Success { get; set; }
        public bool ResponseReceived { get; set; }
        public int ResponseLength { get; set; }
        public string ResponseHex { get; set; }
        public byte[] ResponseBytes { get; set; }

        public override string ToString()
        {
            if (ResponseReceived)
            {
                return $"Command sent successfully. Response: {ResponseLength} bytes";
            }
            else
            {
                return "Command sent successfully. No response received.";
            }
        }
    }
}
