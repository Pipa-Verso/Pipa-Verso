#!/bin/bash
# t17 rodada18 — fora do Play, COM a trava do Unity:
#  (a) PIPA NA MÃO: tools/ue/rs/t17_pipa_giro18.cs "gravar" (cena de prévia, clipe morador_correr_pipa regerado, avatar Genies_Jogador):
#      mede a folga pipa × corpo com o JSON de hoje e procura o MENOR giro da pipa em volta da ponta presa (a partir da pega do Blender)
#      com folga ≥ 5 mm em TODOS os quadros; grava só maoPipaCima/maoPipaCostas no Resources/perseguicao_pipa.json (só se achar).
#  (b) DESLIZE da corrida com a pipa: CorredorPipa.cs (aplicar_r18.py, 3 trechos): o balanço lateral do quadril do clipe volta ao corpo
#      (o pé apoiado escorregava 3 cm de lado). 0 error CS obrigatório.
# Uso: bash aplicar.sh        |   bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada18; CS=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Perseguicao/CorredorPipa.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/perseguicao_pipa.json
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() { n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }; }
mkdir -p agentes_12-11/travas "$D/antes"
mkdir agentes_12-11/travas/CorredorPipa.cs 2>/dev/null || { echo "trava do CorredorPipa.cs ocupada — nada feito"; exit 4; }
trap 'rmdir agentes_12-11/travas/CorredorPipa.cs 2>/dev/null' EXIT
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/CorredorPipa.cs" ] && cp "$D/antes/CorredorPipa.cs" "$CS"; [ -f "$D/antes/perseguicao_pipa.json" ] && cp "$D/antes/perseguicao_pipa.json" "$J"
  compilar; echo "DESFEITO (CorredorPipa.cs e perseguicao_pipa.json de antes/)"; exit 0
fi
python -I "$D/aplicar_r18.py" testar || { echo "CorredorPipa.cs mudou ou já aplicado — nada feito"; exit 3; }
cp "$CS" "$D/antes/CorredorPipa.cs"; cp "$J" "$D/antes/perseguicao_pipa.json"; echo "cópias de antes: $D/antes/"
# (a) pipa
sed -e 's#"@MODO@"#"gravar"#' ue/rs/t17_pipa_giro18.cs > ue/rs/t17_pipa_giro18_gravar.cs
bash rs.sh t17_pipa_giro18_gravar.cs 900 | grep -o "T17_PIPA=[^\"]*" | head -1
cat "$D/pipa_giro.txt"
grep -q "^T17_PIPA=OK gravado" "$D/pipa_giro.txt" && echo "(a) pipa: gravada" || { echo "(a) pipa: NÃO gravada — json de antes"; cp "$D/antes/perseguicao_pipa.json" "$J"; }
# (b) CorredorPipa
python -I "$D/aplicar_r18.py" || exit 5
python -I agentes_12-11/nevoa_altura/compilar.py "$CS" || { echo "não compila fora — devolvendo"; cp "$D/antes/CorredorPipa.cs" "$CS"; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; cp "$D/antes/CorredorPipa.cs" "$CS"; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada18 $(date +%H:%M): balanço do quadril na corrida com a pipa (CorredorPipa) + pipa na mão ($(grep -o '^T17_PIPA=[A-Z]*' "$D/pipa_giro.txt")). Prova: bash $D/prova.sh (Play da cidade)"
