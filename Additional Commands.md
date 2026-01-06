Two additional commands that have not been implemented:

get model:  0201090000ff00688efe
get serial: 0201090200ff00698bfe

Example:

Get model:
$tmp = (send-rfidcommand '0201090000ff00688efe' | select -expand responsebytes);[system.text.encoding]::utf8.GetString($tmp[5..($tmp.indexof(253) - 1)])
returns something like:
wCopy WBW106-IDIC V805N7G
