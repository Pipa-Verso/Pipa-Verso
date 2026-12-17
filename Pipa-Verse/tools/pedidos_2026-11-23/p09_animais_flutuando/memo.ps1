# P09 (26/11): memória livre e os 6 maiores processos, numa linha (usado pelo play11.sh antes do play_on)
$livre = [math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB, 2)
$maiores = (Get-Process | Sort-Object WorkingSet64 -Descending | Select-Object -First 6 | ForEach-Object { $_.Name + ' ' + [math]::Round($_.WorkingSet64 / 1MB) }) -join ', '
Write-Output ("livre " + $livre + " GB | " + $maiores)
