@{
    # Module manifest for module 'wCopyRFID'
    RootModule = 'wCopyRFID.dll'
    ModuleVersion = '1.0.0'
    GUID = 'f6acf652-f594-4e45-8d52-99598078d604'
    Author = 'wCopy'
    CompanyName = 'Skryptek, LLC'
    Copyright = 'Copyright (c) 2026 Skryptek, LLC. All rights reserved.'
    Description = 'PowerShell module for reading and writing 26 bit RFID cards using an NSCCN wCopy device'
    PowerShellVersion = '5.1'
    DotNetFrameworkVersion = '4.5'
    CLRVersion = '4.0'
    
    # Cmdlets to export from this module
    CmdletsToExport = @(
        'Read-RFIDCard',
        'Send-RFIDBeep',
        'Send-RFIDCommand',
        'Write-RFIDCard'
    )
    
    # Variables to export from this module
    VariablesToExport = '*'
    
    # Aliases to export from this module
    AliasesToExport = @()
    
    # Private data to pass to the module specified in RootModule
    PrivateData = @{
        PSData = @{
            Tags = @('RFID', 'HID', 'USB', 'CardReader', 'T5577', 'Wiegand', 'AccessControl')
            LicenseUri = ''
            ProjectUri = 'https://github.com/huntsman95/wCopyRFID'
            IconUri = ''
            ReleaseNotes = @"
Version 1.0.0
- Read-RFIDCard: Read 26-bit Wiegand cards with validation
- Write-RFIDCard: Write facility code and card number to T5577 cards
- Send-RFIDBeep: Make the reader beep
- Send-RFIDCommand: Send custom commands to the device
"@
        }
    }
}
