# Vigia do coordenador (23/11): só MEDE e registra; nunca fecha nada. Alerta = arquivo ALERTA.txt.
$log = 'D:\Pipa Verse\Pipa-Verse\tools\.vigia_recursos.log'; $al = 'D:\Pipa Verse\Pipa-Verse\tools\vigia_coordenador\ALERTA.txt'
while ($true) {
  try {
    $o = Get-CimInstance Win32_OperatingSystem
    $livre = [math]::Round($o.FreePhysicalMemory/1MB,1)
    $commit = [math]::Round(($o.TotalVirtualMemorySize-$o.FreeVirtualMemory)/1MB,1)
    $cpu = (Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
    $g = (& nvidia-smi --query-gpu=temperature.gpu,memory.used --format=csv,noheader,nounits 2>$null) -replace ' ',''
    $u = Get-Process Unity -EA SilentlyContinue | Sort WS -Desc | Select -First 1
    $ug = if ($u) { [math]::Round($u.WS/1GB,1) } else { 0 }
    $l = "{0} livre={1}GB commit={2}GB cpu={3}% gpu(temp,MB)={4} unity={5}GB" -f (Get-Date -f HH:mm:ss),$livre,$commit,$cpu,$g,$ug
    Add-Content $log $l
    $t = [int](($g -split ',')[0])
    if ($livre -lt 6 -or $t -ge 85) { Add-Content $al $l }
  } catch { Add-Content $log ("{0} erro {1}" -f (Get-Date -f HH:mm:ss), $_) }
  Start-Sleep 20
}
