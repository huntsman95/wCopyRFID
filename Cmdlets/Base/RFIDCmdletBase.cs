using System;
using System.Management.Automation;
using wCopyRFID.Models.Responses;
using wCopyRFID.Services.Device;
using wCopyRFID.Utilities;

namespace wCopyRFID.Cmdlets.Base
{
    /// <summary>
    /// Base class for all RFID PowerShell cmdlets.
    /// Provides common functionality for device connection and parameter handling.
    /// </summary>
    public abstract class RFIDCmdletBase : PSCmdlet, IDisposable
    {
        private bool _disposed;

        /// <summary>
        /// Vendor ID of the RFID reader.
        /// </summary>
        [Parameter(
            Mandatory = false,
            HelpMessage = "Vendor ID of the RFID reader (default: 0x0416)")]
        public int VendorId { get; set; } = RFIDConfiguration.DefaultVendorId;

        /// <summary>
        /// Product ID of the RFID reader.
        /// </summary>
        [Parameter(
            Mandatory = false,
            HelpMessage = "Product ID of the RFID reader (default: 0xB030)")]
        public int ProductId { get; set; } = RFIDConfiguration.DefaultProductId;

        /// <summary>
        /// Timeout in milliseconds for HID operations.
        /// </summary>
        [Parameter(
            Mandatory = false,
            HelpMessage = "Timeout in milliseconds for HID operations (default: 5000)")]
        public int TimeoutMs { get; set; } = RFIDConfiguration.DefaultTimeoutMs;

        /// <summary>
        /// Gets the device manager instance.
        /// </summary>
        protected RFIDDeviceManager DeviceManager { get; private set; }

        /// <summary>
        /// Gets the name of the cmdlet for logging purposes.
        /// </summary>
        protected virtual string CmdletName => GetType().Name;

        /// <summary>
        /// Called at the beginning of pipeline processing.
        /// </summary>
        protected override void BeginProcessing()
        {
            WriteVerbose($"Starting {CmdletName}");
            WriteVerbose($"VID: 0x{VendorId:X4}, PID: 0x{ProductId:X4}");
            WriteVerbose($"Timeout: {TimeoutMs}ms");
        }

        /// <summary>
        /// Initializes and connects to the RFID device.
        /// </summary>
        /// <returns>True if device was successfully initialized and connected</returns>
        protected bool InitializeDevice()
        {
            try
            {
                DeviceManager = new RFIDDeviceManager(VendorId, ProductId, TimeoutMs);
                
                if (!DeviceManager.TryOpenDevice(WriteVerbose))
                {
                    WriteError(new ErrorRecord(
                        new InvalidOperationException($"RFID reader not found (VID: 0x{VendorId:X4}, PID: 0x{ProductId:X4})"),
                        "DeviceNotFound",
                        ErrorCategory.ResourceUnavailable,
                        null));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "DeviceInitializationError",
                    ErrorCategory.NotSpecified,
                    null));
                return false;
            }
        }

        /// <summary>
        /// Sends a command to the device using hex string.
        /// </summary>
        /// <param name="commandHex">Command as hex string</param>
        /// <param name="waitForResponse">Whether to wait for response</param>
        /// <returns>Device response</returns>
        protected DeviceResponse SendCommand(string commandHex, bool waitForResponse = true)
        {
            if (DeviceManager == null || !DeviceManager.IsConnected)
            {
                WriteError(new ErrorRecord(
                    new InvalidOperationException("Device not connected"),
                    "DeviceNotConnected",
                    ErrorCategory.ResourceUnavailable,
                    null));
                return new DeviceResponse { Success = false };
            }

            try
            {
                byte[] commandBytes = HexUtilities.HexStringToByteArray(commandHex);
                WriteVerbose($"Sending command: {commandHex} ({commandBytes.Length} bytes)");

                return DeviceManager.SendCommandAndReadResponse(commandBytes, waitForResponse, WriteVerbose);
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(
                    ex,
                    "CommandSendError",
                    ErrorCategory.WriteError,
                    commandHex));
                return new DeviceResponse { Success = false };
            }
        }

        /// <summary>
        /// Called at the end of pipeline processing.
        /// </summary>
        protected override void EndProcessing()
        {
            WriteVerbose($"{CmdletName} completed.");
            Dispose();
        }

        /// <summary>
        /// Called when the cmdlet is stopped.
        /// </summary>
        protected override void StopProcessing()
        {
            base.StopProcessing();
            Dispose();
        }

        /// <summary>
        /// Disposes of resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes of resources.
        /// </summary>
        /// <param name="disposing">True if disposing managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    DeviceManager?.Dispose();
                    DeviceManager = null;
                }

                _disposed = true;
            }
        }
    }
}
