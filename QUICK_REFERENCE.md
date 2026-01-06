# ??? wCopyRFID Quick Reference Guide

## New File Locations

### Need to add a new cmdlet?
?? **Location:** `Cmdlets/`  
?? **Naming:** `[Verb][Noun]Command.cs` (e.g., `ReadRFIDCardCommand.cs`)  
?? **Inherit from:** `RFIDCmdletBase` in `Cmdlets/Base/`  
?? **Namespace:** `wCopyRFID.Cmdlets`

### Need device communication?
?? **Location:** `Services/Device/RFIDDeviceManager.cs`  
?? **Namespace:** `wCopyRFID.Services.Device`

### Need to encode Wiegand data?
?? **Location:** `Services/Encoding/Wiegand26Generator.cs`  
?? **Namespace:** `wCopyRFID.Services.Encoding`  
?? **Method:** `Wiegand26Generator.Generate(facilityCode, cardNumber)`

### Need to generate T5577 blocks?
?? **Location:** `Services/Encoding/T5577BlockGenerator.cs`  
?? **Namespace:** `wCopyRFID.Services.Encoding`  
?? **Method:** `T5577BlockGenerator.GenerateBlocks(facilityCode, cardNumber)`

### Need to decode card data?
?? **Location:** `Services/Decoding/RFIDDataDecoder.cs`  
?? **Namespace:** `wCopyRFID.Services.Decoding`

### Need to validate cards?
?? **Location:** `Services/Validation/CardValidationService.cs`  
?? **Namespace:** `wCopyRFID.Services.Validation`

### Need to generate write commands?
?? **Location:** `Services/Commands/T5577WriteCommandGenerator.cs`  
?? **Namespace:** `wCopyRFID.Services.Commands`

### Need checksum calculation?
?? **Location:** `Services/Commands/ChecksumCalculator.cs`  
?? **Namespace:** `wCopyRFID.Services.Commands`

### Need hex conversion?
?? **Location:** `Utilities/HexUtilities.cs`  
?? **Namespace:** `wCopyRFID.Utilities`

### Need configuration constants?
?? **Location:** `Utilities/RFIDConfiguration.cs`  
?? **Namespace:** `wCopyRFID.Utilities`

### Need data models?
?? **Location:** `Models/[Category]/`  
?? **Namespace:** `wCopyRFID.Models.[Category]`
- Card data: `Models/CardData/`
- Commands: `Models/Commands/`
- Responses: `Models/Responses/`

---

## Class Name Quick Reference

| Old Name | New Name | Location |
|----------|----------|----------|
| `_26BitWiegandT5577Generator` | `Wiegand26Generator` | `Services/Encoding/` |
| | `T5577BlockGenerator` | `Services/Encoding/` |
| `wCopyChecksum` | `ChecksumCalculator` | `Services/Commands/` |
| `wCopyWriteCommandGenerator` | `T5577WriteCommandGenerator` | `Services/Commands/` |
| `ReadCardData` | `ReadRFIDCardCommand` | `Cmdlets/` |
| `SendBeep` | `SendRFIDBeepCommand` | `Cmdlets/` |
| `SendCommand` | `SendRFIDCommandCommand` | `Cmdlets/` |
| `Write26BitCardCmdlet` | `WriteRFID26BitCardCommand` | `Cmdlets/` |

---

## Common Using Statements

### For Cmdlets:
```csharp
using System;
using System.Management.Automation;
using wCopyRFID.Cmdlets.Base;
using wCopyRFID.Services.Device;
using wCopyRFID.Services.Encoding;
using wCopyRFID.Services.Decoding;
using wCopyRFID.Services.Validation;
using wCopyRFID.Models.CardData;
using wCopyRFID.Utilities;
```

### For Services:
```csharp
using System;
using wCopyRFID.Models.CardData;
using wCopyRFID.Models.Commands;
using wCopyRFID.Utilities;
```

### For Models:
```csharp
using System;
using wCopyRFID.Utilities;  // If needed
```

---

## Folder Structure at a Glance

```
wCopyRFID/
??? ?? Cmdlets/           ? PowerShell commands
?   ??? Base/             ? Base classes
??? ?? Services/          ? Business logic
?   ??? Commands/         ? Command generation
?   ??? Decoding/         ? Data extraction
?   ??? Device/           ? HID communication
?   ??? Encoding/         ? Wiegand & T5577
?   ??? Validation/       ? Card validation
??? ?? Models/            ? Data structures
?   ??? CardData/         ? Card models
?   ??? Commands/         ? Command models
?   ??? Responses/        ? Response models
??? ?? Utilities/         ? Helpers & config
```

---

## Quick Commands

### Find a class:
- **Cmdlets** ? Look in `Cmdlets/`
- **Device stuff** ? Look in `Services/Device/`
- **Encoding** ? Look in `Services/Encoding/`
- **Validation** ? Look in `Services/Validation/`
- **Data models** ? Look in `Models/[Category]/`
- **Utilities** ? Look in `Utilities/`

### Add new functionality:
1. Determine category (Cmdlet, Service, Model, Utility)
2. Create file in appropriate folder
3. Use proper namespace
4. Add necessary using statements
5. Build and test!

---

## ?? Pro Tips

1. **All cmdlets** should inherit from `RFIDCmdletBase`
2. **All services** should be static or follow service pattern
3. **All models** are POCOs (plain objects)
4. **Configuration** goes in `RFIDConfiguration.cs`
5. **Namespace** should match folder structure

---

**Happy coding!** ??
