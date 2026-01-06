namespace wCopyRFID.Models.CardData
{
    /// <summary>
    /// Represents the four data blocks for a T5577 RFID card.
    /// Contains the generated hex data for programming the card.
    /// </summary>
    public class T5577BlockData
    {
        /// <summary>
        /// Configuration block (Block 0).
        /// Contains chip configuration settings.
        /// </summary>
        public string Block0 { get; set; }

        /// <summary>
        /// Data block 1.
        /// Contains first portion of encoded card data.
        /// </summary>
        public string Block1 { get; set; }

        /// <summary>
        /// Data block 2.
        /// Contains second portion of encoded card data.
        /// </summary>
        public string Block2 { get; set; }

        /// <summary>
        /// Data block 3.
        /// Contains third portion of encoded card data.
        /// </summary>
        public string Block3 { get; set; }

        /// <summary>
        /// Input facility code used to generate this data.
        /// </summary>
        public int FacilityCode { get; set; }

        /// <summary>
        /// Input card number used to generate this data.
        /// </summary>
        public int CardNumber { get; set; }

        /// <summary>
        /// Generated 26-bit Wiegand data (with parity bits).
        /// </summary>
        public string Wiegand26 { get; set; }

        /// <summary>
        /// Complete 96-bit data string (preamble + Manchester encoded data).
        /// </summary>
        public string FullBitString { get; set; }

        /// <summary>
        /// Returns a formatted string representation of the block data.
        /// </summary>
        public override string ToString()
        {
            return $"Facility: {FacilityCode}, Card: {CardNumber}\n" +
                   $"Block 0: {Block0}\n" +
                   $"Block 1: {Block1}\n" +
                   $"Block 2: {Block2}\n" +
                   $"Block 3: {Block3}";
        }
    }
}
