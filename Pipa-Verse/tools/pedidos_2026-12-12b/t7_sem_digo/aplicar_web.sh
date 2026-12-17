#!/bin/bash
# T7 / F1 — iguala a cópia PipaVerse-Web à fonte nos arquivos tocados (sem compilar): copia os .cs/.json escritos, apaga os mesmos
# arquivos/pastas, move a foto_equipe. Trava tools/.trava_unity_web. Confere tudo com cmp no fim.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t7_sem_digo"; TRW="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity_web"
F="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; W="D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse"
grep -q "^apagado Scripts/Historia/FolhasNoVento.cs" "$T/aplicado.txt" || { echo "RODE O passo3.sh NA FONTE ANTES"; exit 1; }
mkdir "$TRW" 2>/dev/null || { echo "TRAVA WEB OCUPADA: $(cat "$TRW/dono.txt" 2>/dev/null)"; exit 1; }
echo "t7 sem Digo (pedidos_2026-12-12b) $(date '+%F %T') igualar copia web" > "$TRW/dono.txt"
cd "$T"; : > aplicado_web.txt; erros=0
# Cenas da cópia (ReeloCity dividida + WebGerado/Setores/Cenas) NÃO são mexidas aqui (ordem do coordenador): a build as refaz da fonte
# já limpa (WebSetoresCenas.RestaurarCena + Dividir, chamados por WebOtimizar.Windows). Por isso o FolhasNoVento.cs FICA na cópia até
# a build regerar as cenas (as WebGerado ainda usam o GUID e7d4caf798984494b7918341f478eebd).
G=e7d4caf798984494b7918341f478eebd; WA="D:/Pipa Verse/PipaVerse-Web/Assets"
while IFS= read -r l; do
  case "$l" in "escrito Scripts/JogoQuarto.cs")   # a cópia fica com o VentoAtual enquanto tiver o FolhasNoVento.cs (senão não compila)
    cp "$T/antes/passo3/JogoQuarto.cs" "$W/Scripts/JogoQuarto.cs"
    cmp -s "$T/antes/passo3/JogoQuarto.cs" "$W/Scripts/JogoQuarto.cs" && echo "igual Scripts/JogoQuarto.cs (versão com VentoAtual, até a build)" >> aplicado_web.txt || { echo "DIFERENTE Scripts/JogoQuarto.cs" >> aplicado_web.txt; erros=1; }
    continue ;; esac
  case "$l" in *Historia/FolhasNoVento.cs*) echo "mantido na cópia até a build: Scripts/Historia/FolhasNoVento.cs" >> aplicado_web.txt; continue ;; esac
  acao="${l%% *}"; resto="${l#* }"; rel="${resto%% (+.meta)}"
  case "$acao" in
    escrito) mkdir -p "$W/$(dirname "$rel")"; cp "$F/$rel" "$W/$rel"; [ -f "$F/$rel.meta" ] && cp "$F/$rel.meta" "$W/$rel.meta"
             cmp -s "$F/$rel" "$W/$rel" && echo "igual $rel" >> aplicado_web.txt || { echo "DIFERENTE $rel" >> aplicado_web.txt; erros=1; } ;;
    apagado) rm -rf "$W/$rel" "$W/$rel.meta"; [ -e "$W/$rel" ] && { echo "AINDA EXISTE $rel" >> aplicado_web.txt; erros=1; } || echo "apagado $rel" >> aplicado_web.txt ;;
    movido)  mkdir -p "$W/Resources/Quarto"; [ -f "$W/Resources/Prologo/foto_equipe.png" ] && mv "$W/Resources/Prologo/foto_equipe.png" "$W/Resources/Prologo/foto_equipe.png.meta" "$W/Resources/Quarto/"
             cmp -s "$F/Resources/Quarto/foto_equipe.png" "$W/Resources/Quarto/foto_equipe.png" && echo "igual Resources/Quarto/foto_equipe.png" >> aplicado_web.txt || { echo "DIFERENTE foto_equipe" >> aplicado_web.txt; erros=1; } ;;
  esac
done < <(tr -d "\r" < aplicado.txt)
rm -rf "$W/Resources/Prologo" "$W/Resources/Prologo.meta"
# arquivos .cs novos: os .meta que o Unity gerou na fonte
for f in Historia/Carteira.cs JogoAjudantes.cs JogoDigoPraca.cs JogoQuarto.cs; do [ -f "$F/Scripts/$f.meta" ] && cp "$F/Scripts/$f.meta" "$W/Scripts/$f.meta"; done
[ -f "$F/Resources/Quarto.meta" ] && cp "$F/Resources/Quarto.meta" "$W/Resources/Quarto.meta"
# só registro (F2/F3: conferir depois da build): cenas da cópia que ainda têm objeto de capítulo ou o FolhasNoVento
for c in $(cd "$WA" && grep -rl --include=*.unity "m_Name: Cap[12]_\|$G" PipaVerse WebGerado 2>/dev/null); do echo "cena da cópia a regerar na build: $c" >> aplicado_web.txt; done
rm -f "$TRW/dono.txt"; rmdir "$TRW"
echo "WEB: $(grep -c '^igual' aplicado_web.txt) iguais, $(grep -c '^apagado' aplicado_web.txt) apagados, erros=$erros"
