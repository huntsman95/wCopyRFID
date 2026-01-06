using wCopyRFID.Utilities;

namespace wCopyRFID.Models.Responses
{
    /// <summary>
    /// Represents a response from the RFID device.
    /// </summary>
    public class DeviceResponse
    {
        /// <summary>
        /// Gets or sets whether the operation was successful.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets whether a response was received from the device.
        /// </summary>
        public bool ResponseReceived { get; set; }

        /// <summary>
        /// Gets or sets the response bytes.
        /// </summary>
        public byte[] ResponseBytes { get; set; }

        /// <summary>
        /// Gets or sets the length of the response.
        /// </summary>
        public int ResponseLength { get; set; }

        /// <summary>
        /// Gets the response as a hex string.
        /// </summary>
        public string ResponseHex => ResponseBytes != null && ResponseBytes.Length > 0
            ? HexUtilities.ByteArrayToHexStringWithSpaces(ResponseBytes)
            : string.Empty;
    }
}
