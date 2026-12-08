param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9.,_\\-]+$')][string]$Server
)
$ErrorActionPreference = 'Stop'
if ((Get-TimeZone).BaseUtcOffset.TotalHours -ne 7) {
    throw 'Chon mui gio UTC+07:00 tren may chay task.'
}
$sqlcmd = (Get-Command sqlcmd.exe -ErrorAction Stop).Source
& $sqlcmd -S $Server -E -C -b -d AirlineBooking -Q "IF OBJECT_ID('dbo.usp_HuyPhieuQuaHan','P') IS NULL THROW 50110, 'Procedure missing', 1;"
if ($LASTEXITCODE -ne 0) { throw 'Kiem tra ket noi va buoc cai procedure.' }
$action = New-ScheduledTaskAction -Execute $sqlcmd -Argument ('-S "{0}" -E -C -I -b -d AirlineBooking -Q "EXEC dbo.usp_HuyPhieuQuaHan;"' -f $Server)
$trigger = New-ScheduledTaskTrigger -Daily -At '00:00'
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -MultipleInstances IgnoreNew -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 5) -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
# S4U uses this Windows identity without storing a password. Use a local SQL instance.
$user = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType S4U
Register-ScheduledTask -TaskName 'SE104-HuyPhieuQuaHan' -Action $action -Trigger $trigger -Settings $settings -Principal $principal
