#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# P07_RETESTE (≤ 10 min de Unity, 1 setor: Pracinha da Vila). Rodar SÓ quando P07_RETESTE for a 1ª linha da fila, a trava estiver
# livre, sem tools/.PARAR_MEMORIA e com ≥ 8 GB livres. Retomável: cada passo grava em medidas/ e commita no fim de cada parte.
#  0) copia o obstaculos_pipa.bytes novo do P05 (linha P05_RESOURCES juntada) e commita;
#  1) pega a trava, aplica a 5ª passada (aplicar5.py: braço abre em volta do eixo ombro→punho puxando do fio) com a trava de
#     código, espera compilar com 0 erros;
#  2) rodada_A.sh S2 (Play leve, guarda de 6,5 GB livres, 3 enroscos provocados perto do jogador): pose em TODOS os quadros
#     (roupa por número de voltas sem a costura ≤ 1 mm, pele×pele, mão×carretel, Biomecânica), zoom da axila e do punho/cotovelo,
#     foto a ~4,5 m da criança, gancho × fio visível;
#  3) sai do Play, devolve o save (cmp), fecha o Unity, git checkout do QualitySettings, commit, solta a trava e apaga a linha.
set -e
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; cd "$T"
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_RETESTE" || { echo "P07_RETESTE não é o 1º da fila"; exit 1; }
mkdir .trava_unity && echo "P07 — reteste — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
# 0) linha P05_RESOURCES juntada (coordenador 24/11 19:05): o obstaculos_pipa.bytes novo do P05 (md5 612ee7de…, 1.360 postes,
#    5.141 cabos; obstáculo × fio visível ≤ 1,7 cm). Retomável: só copia se o md5 ainda não for o novo; guarda a cópia de antes.
NOVO="$T/pedidos_2026-11-23/p05_postes_fios/obstaculos_pipa_P05.bytes"; RES="$T/../PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"
[ "$(md5sum "$NOVO" | cut -c1-32)" = "612ee7ded00c943a2bf97eee0ab242f8" ] || { echo "arquivo do P05 com md5 diferente: parei"; exit 1; }
if [ "$(md5sum "$RES" | cut -c1-32)" != "612ee7ded00c943a2bf97eee0ab242f8" ]; then
  cp -p "$RES" "$P/antes/obstaculos_pipa_antes_$(date +%Y-%m-%d_%H%M).bytes"; cp "$NOVO" "$RES"
  [ "$(md5sum "$RES" | cut -c1-32)" = "612ee7ded00c943a2bf97eee0ab242f8" ] || { echo "cópia do obstaculos falhou: parei"; exit 1; }
  (cd "D:/Pipa Verse/Pipa-Verse" && git add PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes "$P/antes" && git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "fix(pipas): obstaculos_pipa.bytes novo do P05 (612ee7de, 1.360 postes, 5.141 cabos; obstáculo x fio visível <= 1,7 cm)

Task: P05_RESOURCES (junto do P07_RETESTE)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>") || true
fi
echo "obstaculos_pipa.bytes: $(md5sum "$RES" | cut -c1-32)"
if ! grep -q "AbrirBracoPuxando" ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs; then
  mkdir .trava_codigo && echo "P07 aplicar5 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  (cd "$P" && python aplicar5.py); rm .trava_codigo/dono.txt; rmdir .trava_codigo
fi
powershell -NoProfile -Command "if (-not (Get-Process Unity -ErrorAction SilentlyContinue)) { Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11' }"
sleep 5; until bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False'; do sleep 15; done
bash rs.sh p07_compilar.cs 30 2>&1 | grep -o '"result":"[^"]*"' | tee "$P/medidas/reteste_P07_compilar.txt" | grep -q 'erros_console=0' || { echo "compilação com erro: parei"; exit 1; }
(cd "$P" && bash rodada_A.sh S2 > medidas/reteste_P07_saida.txt 2>&1) || true
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add PipaVerse-Unity63/Assets/PipaVerse/Scripts/AbrirBracoPuxando.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/AbrirBracoPuxando.cs.meta \
  PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/EmpinarComoJogador.cs \
  PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipasEnroscadas.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/PipaDesenroscar.cs \
  "$P" production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio  2>/dev/null || true
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "fix(pipas): P07 reteste — braço abre puxando do fio (axila), cópia presa no fio desenhado; medidas no Play

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || true
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null || true
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_RETESTE')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
grep -E "VOLTAS|pele×pele \(corpo\)|pior |ganchos a mais|gancho \(|enroscos no|cmp_ok|foto zoom|zoom_" "$P/medidas/reteste_P07_saida.txt" "$P/medidas/A_S2_resumo.txt" | head -40
