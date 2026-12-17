# Agente RR (06/11/2026): build so de scripts da copia Web para D:\Pipa Verse\RR_medir\Windows_rr (separado do terminal)
$log = 'D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-06\RR_memoria\unity_rr_so_scripts.log'
$args = '-batchmode -quit -buildTarget Win64 -projectPath "D:\Pipa Verse\PipaVerse-Web" -executeMethod PipaVerse.Web.RRSoScripts.Windows -logFile "' + $log + '"'
$p = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList $args -PassThru
"lancado pid " + $p.Id
