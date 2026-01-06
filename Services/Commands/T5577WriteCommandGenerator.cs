using System;
using System.Collections.Generic;
using System.Text;
using wCopyRFID.Models.CardData;
using wCopyRFID.Models.Commands;
using wCopyRFID.Services.Encoding;
using wCopyRFID.Utilities;

namespace wCopyRFID.Services.Commands
{
    /// <summary>
    /// Generates write commands for T5577 RFID cards with proper checksums.
    /// </summary>
    internal class T5577WriteCommandGenerator
    {
        /// <summary>
        /// Generates complete write commands for all 4 T5577 blocks from facility code and card number.
        /// Commands are returned in the order they should be written: Block 1, Block 2, Block 3, Block 0.
        /// </summary>
        /// <param name="facilityCode">Facility code (0-255)</param>
        /// <param name="cardNumber">Card number (0-65535)</param>
        /// <returns>T5577WriteCommands object containing all 4 write commands</returns>
        public static T5577WriteCommands Generate26BitWiegandWriteCommands(int facilityCode, int cardNumber)
        {
            // Step 1: Generate T5577 block data using the block generator
            T5577BlockData blockData = T5577BlockGenerator.GenerateBlocks(facilityCode, cardNumber);

            // Step 2: Generate write commands for each block
            string block1Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block1, blockData.Block1);
            string block2Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block2, blockData.Block2);
            string block3Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block3, blockData.Block3);
            string block0Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block0, blockData.Block0);

            return new T5577WriteCommands
            {
                Block1Command = block1Command,
                Block2Command = block2Command,
                Block3Command = block3Command,
                Block0Command = block0Command,
                FacilityCode = facilityCode,
                CardNumber = cardNumber,
                BlockData = blockData
            };
        }

        /// <summary>
        /// Generates a single write command for a block with checksum.
        /// Format: 02 + prefix + blockHex + checksum + fe
        /// The checksum is calculated on: 02 + prefix + blockHex
        /// </summary>
        /// <param name="prefix">Block command prefix (e.g., "01165203ff0066001e48e80100120001")</param>
        /// <param name="blockHex">Block data as hex string (e.g., "1D555955")</param>
        /// <returns>Complete write command with checksum</returns>
        private static string GenerateBlockWriteCommand(string prefix, string blockHex)
        {
            // Build the packet for checksum calculation: 02 + prefix + blockHex
            string packetForChecksum = $"{RFIDConfiguration.Protocol.StartByte:X2}" + prefix + blockHex;

            // Calculate checksum (the function will add 00fe internally)
            string checksum = ChecksumCalculator.GetPacketCheckSum(packetForChecksum);

            // Build complete command: 02 + prefix + blockHex + checksum + fe
            return packetForChecksum + checksum + $"{RFIDConfiguration.Protocol.EndByte:X2}";
        }

        /// <summary>
        /// Generates write commands from pre-generated T5577BlockData.
        /// Useful when you already have block data and just need the write commands.
        /// </summary>
        /// <param name="blockData">Pre-generated T5577BlockData</param>
        /// <returns>T5577WriteCommands object containing all 4 write commands</returns>
        public static T5577WriteCommands GenerateWriteCommandsFromBlockData(T5577BlockData blockData)
        {
            if (blockData == null)
            {
                throw new ArgumentNullException(nameof(blockData));
            }

            // Validate block data
            if (string.IsNullOrEmpty(blockData.Block0) || 
                string.IsNullOrEmpty(blockData.Block1) || 
                string.IsNullOrEmpty(blockData.Block2) || 
                string.IsNullOrEmpty(blockData.Block3))
            {
                throw new ArgumentException("Block data contains null or empty blocks", nameof(blockData));
            }

            // Generate write commands for each block
            string block1Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block1, blockData.Block1);
            string block2Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block2, blockData.Block2);
            string block3Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block3, blockData.Block3);
            string block0Command = GenerateBlockWriteCommand(RFIDConfiguration.BlockPrefixes.Block0, blockData.Block0);

            return new T5577WriteCommands
            {
                Block1Command = block1Command,
                Block2Command = block2Command,
                Block3Command = block3Command,
                Block0Command = block0Command,
                FacilityCode = blockData.FacilityCode,
                CardNumber = blockData.CardNumber,
                BlockData = blockData
            };
        }

        /// <summary>
        /// Generates a custom write command for a specific block number with custom data.
        /// </summary>
        /// <param name="blockNumber">Block number (0-3)</param>
        /// <param name="blockHex">Block data as hex string (8 characters)</param>
        /// <returns>Complete write command with checksum</returns>
        public static string GenerateCustomBlockWriteCommand(int blockNumber, string blockHex)
        {
            if (blockNumber < 0 || blockNumber > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(blockNumber), "Block number must be 0-3");
            }

            if (string.IsNullOrEmpty(blockHex))
            {
                throw new ArgumentException("Block hex data cannot be null or empty", nameof(blockHex));
            }

            // Remove any spaces or hyphens
            blockHex = blockHex.Replace(" ", "").Replace("-", "");

            if (blockHex.Length != 8)
            {
                throw new ArgumentException("Block hex data must be 8 characters (4 bytes)", nameof(blockHex));
            }

            // Get the appropriate prefix for the block number
            string prefix;
            switch (blockNumber)
            {
                case 0:
                    prefix = RFIDConfiguration.BlockPrefixes.Block0;
                    break;
                case 1:
                    prefix = RFIDConfiguration.BlockPrefixes.Block1;
                    break;
                case 2:
                    prefix = RFIDConfiguration.BlockPrefixes.Block2;
                    break;
                case 3:
                    prefix = RFIDConfiguration.BlockPrefixes.Block3;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(blockNumber));
            }

            return GenerateBlockWriteCommand(prefix, blockHex);
        }

        /// <summary>
        /// Validates a write command by checking its checksum.
        /// </summary>
        /// <param name="writeCommand">Complete write command to validate</param>
        /// <returns>True if checksum is valid, false otherwise</returns>
        public static bool ValidateWriteCommand(string writeCommand)
        {
            if (string.IsNullOrEmpty(writeCommand))
            {
                return false;
            }

            // Remove spaces and hyphens
            writeCommand = writeCommand.Replace(" ", "").Replace("-", "");

            // Command should start with 02 and end with fe
            if (!writeCommand.StartsWith($"{RFIDConfiguration.Protocol.StartByte:X2}", StringComparison.OrdinalIgnoreCase) ||
                !writeCommand.EndsWith($"{RFIDConfiguration.Protocol.EndByte:X2}", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Remove the trailing fe (keep the 02 prefix for checksum validation)
            string commandWithoutSuffix = writeCommand.Substring(0, writeCommand.Length - 2);

            // Extract the last 2 characters before 'fe' as the checksum
            if (commandWithoutSuffix.Length < 2)
            {
                return false;
            }

            string providedChecksum = commandWithoutSuffix.Substring(commandWithoutSuffix.Length - 2);
            string packetWithoutChecksum = commandWithoutSuffix.Substring(0, commandWithoutSuffix.Length - 2);

            // Calculate expected checksum
            string calculatedChecksum = ChecksumCalculator.GetPacketCheckSum(packetWithoutChecksum);

            return string.Equals(providedChecksum, calculatedChecksum, StringComparison.OrdinalIgnoreCase);
        }
    }
}
