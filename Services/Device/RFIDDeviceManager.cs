using System;
using System.Linq;
using HidSharp;
using wCopyRFID.Models.Responses;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Device
{
    /// <summary>
    /// Manages RFID device discovery, connection, and lifecycle.
    /// Consolidates device communication logic used across all cmdlets.
    /// </summary>
    public class RFIDDeviceManager : IDisposable
    {
        private readonly int _vendorId;
        private readonly int _productId;
        private readonly int _defaultTimeoutMs;
        private HidDevice _device;
        private HidStream _stream;
        private bool _disposed;

        /// <summary>
        /// Gets the connected HID device.
        /// </summary>
        public HidDevice Device => _device;

        /// <summary>
        /// Gets the HID stream for device communication.
        /// </summary>
        public HidStream Stream => _stream;

        /// <summary>
        /// Gets whether the device is currently connected and open.
        /// </summary>
        public bool IsConnected => _device != null && _stream != null && !_disposed;

        /// <summary>
        /// Gets the device manufacturer name.
        /// </summary>
        public string Manufacturer => _device?.GetManufacturer() ?? "Unknown";

        /// <summary>
        /// Gets the device product name.
        /// </summary>
        public string ProductName => _device?.GetProductName() ?? "Unknown";

        /// <summary>
        /// Gets the maximum input report length for the device.
        /// </summary>
        public int MaxInputReportLength => _device?.GetMaxInputReportLength() ?? 0;

        /// <summary>
        /// Gets the maximum output report length for the device.
        /// </summary>
        public int MaxOutputReportLength => _device?.GetMaxOutputReportLength() ?? 0;

        /// <summary>
        /// Initializes a new instance of the RFIDDeviceManager.
        /// </summary>
        /// <param name="vendorId">Vendor ID of the RFID reader</param>
        /// <param name="productId">Product ID of the RFID reader</param>
        /// <param name="defaultTimeoutMs">Default timeout for HID operations</param>
        public RFIDDeviceManager(
            int vendorId = RFIDConfiguration.DefaultVendorId,
            int productId = RFIDConfiguration.DefaultProductId,
            int defaultTimeoutMs = RFIDConfiguration.DefaultTimeoutMs)
        {
            _vendorId = vendorId;
            _productId = productId;
            _defaultTimeoutMs = defaultTimeoutMs;
        }

        /// <summary>
        /// Attempts to find and open the RFID device.
        /// </summary>
        /// <param name="logCallback">Optional callback for logging messages</param>
        /// <returns>True if device was opened successfully, false otherwise</returns>
        public bool TryOpenDevice(Action<string> logCallback = null)
        {
            try
            {
                logCallback?.Invoke($"Searching for HID device (VID: 0x{_vendorId:X4}, PID: 0x{_productId:X4})...");

                // Find the device
                _device = DeviceList.Local.GetHidDevices(_vendorId, _productId).FirstOrDefault();

                if (_device == null)
                {
                    logCallback?.Invoke($"RFID reader not found (VID: 0x{_vendorId:X4}, PID: 0x{_productId:X4})");
                    return false;
                }

                logCallback?.Invoke($"Device found: {Manufacturer} - {ProductName}");

                // Try to open the device
                if (!_device.TryOpen(out _stream))
                {
                    logCallback?.Invoke("Failed to open RFID reader");
                    _device = null;
                    return false;
                }

                // Configure default timeouts
                ConfigureTimeouts(_defaultTimeoutMs, _defaultTimeoutMs);

                logCallback?.Invoke("Device opened successfully.");
                logCallback?.Invoke($"Max Input Report Length: {MaxInputReportLength}");
                logCallback?.Invoke($"Max Output Report Length: {MaxOutputReportLength}");

                return true;
            }
            catch (Exception ex)
            {
                logCallback?.Invoke($"Error opening device: {ex.Message}");
                _device = null;
                _stream = null;
                return false;
            }
        }

        /// <summary>
        /// Configures read and write timeouts for the device stream.
        /// </summary>
        /// <param name="readTimeoutMs">Read timeout in milliseconds</param>
        /// <param name="writeTimeoutMs">Write timeout in milliseconds</param>
        public void ConfigureTimeouts(int readTimeoutMs, int writeTimeoutMs)
        {
            if (_stream != null)
            {
                _stream.ReadTimeout = readTimeoutMs;
                _stream.WriteTimeout = writeTimeoutMs;
            }
        }

        /// <summary>
        /// Sends a command to the device.
        /// </summary>
        /// <param name="commandBytes">Command bytes to send</param>
        /// <param name="logCallback">Optional callback for logging</param>
        /// <returns>True if command was sent successfully</returns>
        public bool SendCommand(byte[] commandBytes, Action<string> logCallback = null)
        {
            if (!IsConnected)
            {
                logCallback?.Invoke("Device is not connected");
                return false;
            }

            try
            {
                _stream.Write(commandBytes, 0, commandBytes.Length);
                logCallback?.Invoke($"Command sent successfully ({commandBytes.Length} bytes)");
                return true;
            }
            catch (Exception ex)
            {
                logCallback?.Invoke($"Error sending command: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Reads a response from the device.
        /// </summary>
        /// <param name="buffer">Buffer to read into</param>
        /// <param name="logCallback">Optional callback for logging</param>
        /// <returns>Number of bytes read, or -1 on error</returns>
        public int ReadResponse(byte[] buffer, Action<string> logCallback = null)
        {
            if (!IsConnected)
            {
                logCallback?.Invoke("Device is not connected");
                return -1;
            }

            try
            {
                int bytesRead = _stream.Read(buffer, 0, buffer.Length);
                logCallback?.Invoke($"Received response: {bytesRead} bytes");
                return bytesRead;
            }
            catch (TimeoutException)
            {
                logCallback?.Invoke("No response received (timeout)");
                return 0;
            }
            catch (Exception ex)
            {
                logCallback?.Invoke($"Error reading response: {ex.Message}");
                return -1;
            }
        }

        /// <summary>
        /// Sends a command and reads the response.
        /// </summary>
        /// <param name="commandBytes">Command bytes to send</param>
        /// <param name="waitForResponse">Whether to wait for a response</param>
        /// <param name="logCallback">Optional callback for logging</param>
        /// <returns>Response data, or null if no response or error</returns>
        public DeviceResponse SendCommandAndReadResponse(
            byte[] commandBytes,
            bool waitForResponse = true,
            Action<string> logCallback = null)
        {
            if (!SendCommand(commandBytes, logCallback))
            {
                return new DeviceResponse { Success = false };
            }

            if (!waitForResponse)
            {
                return new DeviceResponse
                {
                    Success = true,
                    ResponseReceived = false
                };
            }

            byte[] buffer = new byte[MaxInputReportLength];
            int bytesRead = ReadResponse(buffer, logCallback);

            if (bytesRead < 0)
            {
                return new DeviceResponse { Success = false };
            }

            if (bytesRead == 0)
            {
                return new DeviceResponse
                {
                    Success = true,
                    ResponseReceived = false
                };
            }

            byte[] responseData = new byte[bytesRead];
            Array.Copy(buffer, responseData, bytesRead);

            return new DeviceResponse
            {
                Success = true,
                ResponseReceived = true,
                ResponseBytes = responseData,
                ResponseLength = bytesRead
            };
        }

        /// <summary>
        /// Checks if a response indicates no card is detected.
        /// </summary>
        /// <param name="response">Response bytes</param>
        /// <param name="length">Length of response</param>
        /// <returns>True if no card detected pattern is found</returns>
        public static bool IsNoCardResponse(byte[] response, int length)
        {
            if (response == null || length < RFIDConfiguration.ResponsePatterns.NoCardDetected.Length)
            {
                return false;
            }

            var pattern = RFIDConfiguration.ResponsePatterns.NoCardDetected;
            for (int i = 0; i < pattern.Length; i++)
            {
                if (response[i] != pattern[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Disposes of device resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes of device resources.
        /// </summary>
        /// <param name="disposing">True if disposing managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _stream?.Dispose();
                    _stream = null;
                    _device = null;
                }

                _disposed = true;
            }
        }
    }
}
