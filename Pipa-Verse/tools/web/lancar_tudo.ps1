# Lança o Unity da cópia Web SEPARADO do terminal (a limpeza de memória do Claude Code não derruba o build junto)
$log = 'D:\Pipa Verse\Pipa-Verse\tools\web\unity_tudo.log'
$args = '-batchmode -quit -buildTarget WebGL -projectPath "D:\Pipa Verse\PipaVerse-Web" -executeMethod PipaVerse.Web.WebOtimizar.Tudo -logFile "' + $log + '"'
$p = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList $args -PassThru
"lançado pid " + $p.Id
