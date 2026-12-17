#!/bin/bash
# QQ 07/11: b11 inteira desacoplada (sincroniza, copia o WebSetoresCenas, lança a build, espera e mede; solta a trava da cópia no fim)
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming"
cd "$R/tools/web"
PYTHONIOENCODING=utf-8 python sincronizar.py > sincronizar_2026-11-07f.log 2>&1
cp WebSetoresCenas.cs "D:/Pipa Verse/PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs"
cp WebStreamingMip.cs "D:/Pipa Verse/PipaVerse-Web/Assets/WebOtimizar/Editor/WebStreamingMip.cs"
mv -f unity_Windows.log unity_Windows_b10.log 2>/dev/null
powershell -NoProfile -ExecutionPolicy Bypass -File lancar_Windows.ps1
sleep 60
bash "$Q/b11_tudo.sh"
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "b11 fim"
