#!/bin/bash
# Espera a trava do Unity ficar livre, aplica a logo v3 no Unity63 (2 imagens + caixa 600x400 na tela de carregamento) e commita (sem push).
cd "/d/Pipa Verse" || exit 1
T=Pipa-Verse/tools/.trava_unity; LOG=Pipa-Verse/tools/logo_2026-12-07/vigia_unity_v3.log
B=Pipa-Verse/tools/logo_2026-12-07/v2_antes_v3; U=Pipa-Verse/PipaVerse-Unity63/Assets
for i in $(seq 1 1440); do
  if mkdir "$T" 2>/dev/null; then
    echo "logo v3 — sessão logo 07/12 $(date +%H:%M)" > "$T/dono.txt"
    {
      python Pipa-Verse/tools/logo_2026-12-07/aplicar_logo_v3.py $U/PipaVerse/Resources/TelaInicial/logo.png $U/WebGLTemplates/PipaVerse/logo.png
      f=$U/PipaVerse/Scripts/Demo/TelaCarregando.cs; cp "$f" "$B/Unity63__TelaCarregando.cs"
      sed -i 's/UIUtil.Ancorar(logo, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(450, 300));/UIUtil.Ancorar(logo, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(600, 400));   \/\/ 07\/12: logo maior (pedido do Eduardo)/' "$f"
      grep -n "600, 400" "$f"
    } > "$LOG" 2>&1
    rm -f "$T/dono.txt"; rmdir "$T"
    cd Pipa-Verse
    F="PipaVerse-Unity63/Assets/PipaVerse/Resources/TelaInicial/logo.png PipaVerse-Unity63/Assets/WebGLTemplates/PipaVerse/logo.png PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/TelaCarregando.cs tools/logo_2026-12-07/v2_antes_v3"
    git add -f -- $F && git commit -q -m "feat(logo): logo v3 (pipa na frente) no Unity63, maior: menu, carregamento 600x400 e página web

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- $F
    echo "APLICADO $(date +%H:%M) commit $(git log -1 --format=%h)"; cat "../$LOG"; exit 0
  fi
  sleep 30
done
echo "TRAVA NAO LIBEROU EM 12h"
