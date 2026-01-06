using System.Text;
using wCopyRFID.Models.CardData;

namespace wCopyRFID.Models.Commands
{
    /// <summary>
    /// Represents the complete set of write commands for a T5577 card.
    /// Commands are in the order they should be written to the card.
    /// </summary>
    public class T5577WriteCommands
    {
        /// <summary>
        /// Write command for Block 1 (first data block).
        /// </summary>
        public string Block1Command { get; set; }

        /// <summary>
        /// Write command for Block 2 (second data block).
        /// </summary>
        public string Block2Command { get; set; }

        /// <summary>
        /// Write command for Block 3 (third data block).
        /// </summary>
        public string Block3Command { get; set; }

        /// <summary>
        /// Write command for Block 0 (configuration block - write this last).
        /// </summary>
        public string Block0Command { get; set; }

        /// <summary>
        /// Facility code used to generate these commands.
        /// </summary>
        public int FacilityCode { get; set; }

        /// <summary>
        /// Card number used to generate these commands.
        /// </summary>
        public int CardNumber { get; set; }

        /// <summary>
        /// The underlying T5577BlockData used to generate these commands.
        /// </summary>
        public T5577BlockData BlockData { get; set; }

        /// <summary>
        /// Gets all write commands in the order they should be sent to the device.
        /// Order: Block 1, Block 2, Block 3, Block 0 (config last).
        /// </summary>
        /// <returns>Array of write commands in write order</returns>
        public string[] GetCommandsInWriteOrder()
        {
            return new string[]
            {
                Block1Command,
                Block2Command,
                Block3Command,
                Block0Command
            };
        }

        /// <summary>
        /// Returns a formatted string representation of all write commands.
        /// </summary>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"T5577 Write Commands for FC:{FacilityCode}, CN:{CardNumber}");
            sb.AppendLine($"Block 1: {Block1Command}");
            sb.AppendLine($"Block 2: {Block2Command}");
            sb.AppendLine($"Block 3: {Block3Command}");
            sb.AppendLine($"Block 0: {Block0Command}");
            return sb.ToString();
        }
    }
}
