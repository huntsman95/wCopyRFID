# wCopyRFID

A PowerShell module for reading and writing 26-bit Wiegand RFID cards using an NSCCN wCopy device.

[![License](https://img.shields.io/badge/license-Copyright-blue.svg)](LICENSE)
[![PowerShell](https://img.shields.io/badge/PowerShell-5.1%2B-blue.svg)](https://github.com/PowerShell/PowerShell)
[![.NET Standard](https://img.shields.io/badge/.NET%20Standard-2.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet-standard)

## Features

- **Read RFID Cards**: Read 26-bit Wiegand format cards (HID H10301) with automatic validation
- **Write RFID Cards**: Write facility codes and card numbers to T5577 compatible cards
- **Device Control**: Send beep commands and custom HID commands to the reader
- **Validation**: Built-in parity checking and format validation with retry logic
- **Verification**: Optional read-back verification when writing cards

## Requirements

- Windows PowerShell 5.1 or PowerShell Core 7+
- .NET Framework 4.5 or later
- NSCCN wCopy RFID reader device (USB HID device, default VID: 0x0416, PID: 0xB030)
- T5577 compatible RFID cards for writing operations

## Installation

### Option 1: Install from Release

1. Download the latest release from the [Releases page](https://github.com/huntsman95/wCopyRFID/releases)
2. Extract the ZIP file to a PowerShell modules directory:
   - User modules: `$HOME\Documents\PowerShell\Modules\wCopyRFID`
   - System modules: `C:\Program Files\PowerShell\Modules\wCopyRFID`
3. Import the module:

```powershell
Import-Module wCopyRFID
```

### Option 2: Build from Source

1. Clone the repository:

```powershell
git clone https://github.com/huntsman95/wCopyRFID.git
cd wCopyRFID
```

2. Build the project:

```powershell
dotnet build -c Release
```

3. The compiled module will be in `bin\Release\netstandard2.0\`

4. Import the module:

```powershell
Import-Module .\bin\Release\netstandard2.0\wCopyRFID.psd1
```

## Usage

### Reading RFID Cards

Read a card and display the facility code and card number:

```powershell
# Basic read
$card = Read-RFIDCard
Write-Host "Facility Code: $($card.FacilityCode)"
Write-Host "Card Number: $($card.CardNumber)"

# Read with verbose output
Read-RFIDCard -Verbose

# Read with custom retry count
Read-RFIDCard -RetryCount 5

# Read without validation (useful for debugging)
Read-RFIDCard -SkipValidation
```

**Output Example:**
```
? HID H10301, Valid Parity - FC: 123, CN: 45678
```

### Writing RFID Cards

Write a facility code and card number to a T5577 card:

```powershell
# Basic write
Write-RFIDCard -FacilityCode 123 -CardNumber 45678

# Write with verification
Write-RFIDCard -FacilityCode 123 -CardNumber 45678 -Verify

# Write without Block 0 (configuration block)
Write-RFIDCard -FacilityCode 123 -CardNumber 45678 -SkipBlock0

# Write with custom delays
Write-RFIDCard -FacilityCode 123 -CardNumber 45678 -DelayMs 100 -Verify -VerifyDelayMs 2000
```

**Important Notes:**
- Always use T5577 compatible cards for writing
- The `-Verify` parameter is recommended to ensure successful writes
- Facility codes range from 0-255
- Card numbers range from 0-65535

### Device Control

Make the reader beep:

```powershell
# Single beep
Send-RFIDBeep

# Multiple beeps
Send-RFIDBeep -Count 3 -DelayMs 500

# Custom beep command
Send-RFIDBeep -Command "02010f5200ff004050040501010102fe"
```

Send custom HID commands:

```powershell
# Send a custom command
Send-RFIDCommand -Command "02010c7800ff006a01000808fe"

# Send with custom device IDs
Send-RFIDCommand -Command "02010c7800ff006a01000808fe" -VendorId 0x0416 -ProductId 0xB030
```

## Cmdlet Reference

### Read-RFIDCard

Reads a 26-bit Wiegand RFID card from the reader.

**Parameters:**
- `-Command` (string): HID command to send (default: read command)
- `-RetryCount` (int): Number of retry attempts if validation fails (default: 3, range: 1-10)
- `-SkipValidation` (switch): Skip format and parity validation checks
- `-VendorId` (int): USB Vendor ID (default: 0x0416)
- `-ProductId` (int): USB Product ID (default: 0xB030)
- `-Verbose` (switch): Display detailed operation information

**Returns:** `RFIDCardData` object with card information

**Properties:**
- `FacilityCode`: The card's facility code (0-255)
- `CardNumber`: The card's number (0-65535)
- `IsH10301Format`: Whether the card uses HID H10301 format
- `WiegandParityValid`: Whether parity checks passed
- `ValidationPassed`: Overall validation result
- `RawDataHex`: Raw data from the device
- `BitString`: Binary representation of card data

### Write-RFIDCard

Writes 26-bit Wiegand data to a T5577 RFID card.

**Parameters:**
- `-FacilityCode` (int, required): Facility code to write (0-255)
- `-CardNumber` (int, required): Card number to write (0-65535)
- `-VendorId` (int): USB Vendor ID (default: 0x0416)
- `-ProductId` (int): USB Product ID (default: 0xB030)
- `-TimeoutMs` (int): Timeout for HID operations (default: 5000)
- `-DelayMs` (int): Delay between write commands (default: 50, range: 0-5000)
- `-SkipBlock0` (switch): Skip writing the configuration block
- `-Verify` (switch): Read back the card to verify the write
- `-VerifyDelayMs` (int): Delay before verification read (default: 1000, range: 100-10000)
- `-VerifyRetryCount` (int): Retry attempts for verification (default: 3, range: 1-10)
- `-Verbose` (switch): Display detailed operation information

**Returns:** `Write26BitCardResult` object with write operation details

**Properties:**
- `FacilityCode`: Facility code written
- `CardNumber`: Card number written
- `Success`: Whether all blocks were written successfully
- `TotalBlocks`: Total number of blocks written
- `SuccessfulBlocks`: Number of successful block writes
- `VerificationAttempted`: Whether verification was attempted
- `VerificationPassed`: Whether verification succeeded
- `BlockResults`: Array of individual block write results

### Send-RFIDBeep

Makes the RFID reader emit beep sounds.

**Parameters:**
- `-Command` (string): HID beep command (default: beep command)
- `-Count` (int): Number of beeps (default: 1, range: 1-20)
- `-DelayMs` (int): Delay between beeps (default: 200, range: 0-5000)
- `-VendorId` (int): USB Vendor ID (default: 0x0416)
- `-ProductId` (int): USB Product ID (default: 0xB030)
- `-Verbose` (switch): Display detailed operation information

**Returns:** `RFIDBeepResult` object

### Send-RFIDCommand

Sends a custom HID command to the RFID reader.

**Parameters:**
- `-Command` (string, required): HID command as hex string
- `-VendorId` (int): USB Vendor ID (default: 0x0416)
- `-ProductId` (int): USB Product ID (default: 0xB030)
- `-TimeoutMs` (int): Timeout for HID operations (default: 5000)
- `-Verbose` (switch): Display detailed operation information

**Returns:** `DeviceResponse` object with command result

## Examples

### Example 1: Read and Clone a Card

```powershell
# Read the source card
$sourceCard = Read-RFIDCard -Verbose
Write-Host "Read card: FC=$($sourceCard.FacilityCode), CN=$($sourceCard.CardNumber)"

# Place a blank T5577 card on the reader
Write-Host "Place blank card on reader and press Enter..."
Read-Host

# Write to the new card with verification
$result = Write-RFIDCard -FacilityCode $sourceCard.FacilityCode -CardNumber $sourceCard.CardNumber -Verify -Verbose

if ($result.VerificationPassed) {
    Write-Host "Card cloned successfully!" -ForegroundColor Green
    Send-RFIDBeep -Count 2
} else {
    Write-Host "Card clone failed!" -ForegroundColor Red
    Send-RFIDBeep -Count 5 -DelayMs 100
}
```

### Example 2: Batch Write Cards

```powershell
$cards = @(
    @{ FC = 100; CN = 1001 },
    @{ FC = 100; CN = 1002 },
    @{ FC = 100; CN = 1003 }
)

foreach ($card in $cards) {
    Write-Host "`nPlace blank card on reader for FC=$($card.FC), CN=$($card.CN)"
    Read-Host "Press Enter when ready..."
    
    $result = Write-RFIDCard -FacilityCode $card.FC -CardNumber $card.CN -Verify -Verbose
    
    if ($result.VerificationPassed) {
        Write-Host "Success!" -ForegroundColor Green
    } else {
        Write-Host "Failed!" -ForegroundColor Red
    }
}
```

### Example 3: Validate Card Inventory

```powershell
$expectedCards = @(
    @{ FC = 123; CN = 1001; Owner = "John Doe" },
    @{ FC = 123; CN = 1002; Owner = "Jane Smith" },
    @{ FC = 123; CN = 1003; Owner = "Bob Johnson" }
)

foreach ($expected in $expectedCards) {
    Write-Host "`n$($expected.Owner) - Place card on reader..."
    Read-Host "Press Enter when ready..."
    
    $card = Read-RFIDCard
    
    if ($card.FacilityCode -eq $expected.FC -and $card.CardNumber -eq $expected.CN) {
        Write-Host "? VALID: $($expected.Owner)" -ForegroundColor Green
        Send-RFIDBeep
    } else {
        Write-Host "? INVALID: Expected FC=$($expected.FC) CN=$($expected.CN), Got FC=$($card.FacilityCode) CN=$($card.CardNumber)" -ForegroundColor Red
        Send-RFIDBeep -Count 3 -DelayMs 100
    }
}
```

## Technical Details

### Card Format

This module works with 26-bit Wiegand format cards, specifically HID H10301:

- **Total bits**: 26
- **Even parity bit**: 1 bit (bit 0)
- **Facility code**: 8 bits (bits 1-8)
- **Card number**: 16 bits (bits 9-24)
- **Odd parity bit**: 1 bit (bit 25)

### T5577 Configuration

When writing cards, the module configures T5577 blocks as follows:

- **Block 0**: Configuration block (RF/50, Manchester encoding, modulation)
- **Block 1**: Manchester encoded Wiegand data (bits 0-31)
- **Block 2**: Manchester encoded Wiegand data (bits 32-63)
- **Block 3**: Manchester encoded Wiegand data (bits 64-95)

### Manchester Encoding

The module uses Manchester encoding for T5577 cards:
- Binary `0` ? `10`
- Binary `1` ? `01`

This doubles the bit count, so 26-bit Wiegand data becomes 52 bits after encoding, plus padding to fill 96 bits across three blocks.

## Troubleshooting

### Device Not Found

If you get a "RFID reader not found" error:

1. Verify the device is connected via USB
2. Check Device Manager for the device (should appear as HID device)
3. Try specifying custom VendorId and ProductId:

```powershell
Read-RFIDCard -VendorId 0x0416 -ProductId 0xB030 -Verbose
```

### No Card Detected

If you get "No RFID card detected":

1. Ensure the card is placed flat on the reader
2. Try repositioning the card
3. Check if the card is compatible (125kHz cards for reading, T5577 for writing)
4. Increase retry count: `Read-RFIDCard -RetryCount 10`

### Validation Failed

If card validation fails:

1. Try reading with increased retries: `Read-RFIDCard -RetryCount 5`
2. Use `-SkipValidation` to see raw data: `Read-RFIDCard -SkipValidation -Verbose`
3. Ensure the card is in proper format (26-bit Wiegand)
4. Check for physical damage to the card

### Write Failed

If card writing fails:

1. Verify you're using T5577 compatible cards
2. Increase delays: `Write-RFIDCard -FacilityCode 123 -CardNumber 456 -DelayMs 200`
3. Try writing without Block 0: `Write-RFIDCard -FacilityCode 123 -CardNumber 456 -SkipBlock0`
4. Always use `-Verify` to confirm writes: `Write-RFIDCard -FacilityCode 123 -CardNumber 456 -Verify`

## Architecture

The module is organized into the following components:

```
wCopyRFID/
??? Cmdlets/              # PowerShell cmdlet implementations
?   ??? Base/            # Base classes for cmdlets
?   ??? ReadRFIDCardCommand.cs
?   ??? WriteRFIDCardCommand.cs
?   ??? SendRFIDBeepCommand.cs
?   ??? SendRFIDCommandCommand.cs
??? Services/            # Core business logic
?   ??? Commands/        # Command generation and validation
?   ??? Decoding/        # Card data decoding
?   ??? Device/          # USB HID device management
?   ??? Encoding/        # Wiegand and Manchester encoding
?   ??? Validation/      # Card validation logic
??? Models/              # Data models
?   ??? CardData/        # Card-related models
?   ??? Commands/        # Command models
?   ??? Responses/       # Response models
??? Utilities/           # Helper utilities
??? wCopyRFID.psd1      # PowerShell module manifest
```

## Dependencies

- **HidSharp** (2.1.0): USB HID device communication
- **System.Management.Automation**: PowerShell cmdlet framework

## Contributing

Contributions are welcome! Please follow these guidelines:

1. Fork the repository
2. Create a feature branch: `git checkout -b feature-name`
3. Make your changes with clear commit messages
4. Test your changes thoroughly
5. Submit a pull request

### Development Setup

1. Install Visual Studio 2019 or later with .NET development workload
2. Clone the repository
3. Open `wCopyRFID.csproj` in Visual Studio
4. Build the solution
5. Import the module for testing:

```powershell
Import-Module .\bin\Debug\netstandard2.0\wCopyRFID.psd1 -Force
```

## License

Copyright (c) 2026 Skryptek, LLC. All rights reserved.

## Acknowledgments

- NSCCN for the wCopy RFID reader hardware
- HidSharp library for USB HID communication

## Support

For issues, questions, or contributions:
- GitHub Issues: [https://github.com/huntsman95/wCopyRFID/issues](https://github.com/huntsman95/wCopyRFID/issues)
- Project URL: [https://github.com/huntsman95/wCopyRFID](https://github.com/huntsman95/wCopyRFID)

## Version History

### Version 1.0.0
- Initial release
- `Read-RFIDCard`: Read 26-bit Wiegand cards with validation
- `Write-RFIDCard`: Write facility code and card number to T5577 cards
- `Send-RFIDBeep`: Make the reader beep
- `Send-RFIDCommand`: Send custom commands to the device
- Built-in retry logic and validation
- Optional write verification
- Comprehensive error handling and verbose logging
