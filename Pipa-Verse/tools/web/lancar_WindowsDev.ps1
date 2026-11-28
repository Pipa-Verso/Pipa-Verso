# 31/10/2026: build de DESENVOLVIMENTO da cópia (Build/WindowsDev), só para gravar o perfil de CPU do .exe com o Profiler.
# Usa a cena da cópia já otimizada pelo último lancar_Windows.ps1 (BuildWindows.GerarDev).
$log = 'D:\Pipa Verse\Pipa-Verse\tools\web\unity_WindowsDev.log'
$args = '-batchmode -quit -buildTarget Win64 -projectPath "D:\Pipa Verse\PipaVerse-Web" -executeMethod PipaVerse.EditorTools.BuildWindows.GerarDev -logFile "' + $log + '"'
$p = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList $args -PassThru
"lançado pid " + $p.Id
