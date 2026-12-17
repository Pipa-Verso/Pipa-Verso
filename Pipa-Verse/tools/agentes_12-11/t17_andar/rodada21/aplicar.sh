#!/bin/bash
# t17 rodada21 — fora do Play, COM a trava do Unity. Ordem: PLAY 1 (bash prova.sh) → este aplicar → PLAY 2 (bash prova.sh de novo).
#  (a) pipa na mão: grava no Resources/perseguicao_pipa.json SÓ maoPipaCima/maoPipaCostas de rodada21/correr/pipa_giro_play.json
#      (o menor giro com folga ≥ 5 mm em TODOS os quadros dos 3 moradores medidos no PLAY 1). Sem o arquivo: pula (avisa).
#  (b) PesNoChao.cs (aplicar_r21.py, 2 trechos, IK relativo): pé apoiado sobe na hora no degrau; os 2 pés no piso absoluto nos 0,35 s
#      do começo do andar.
# Uso: bash aplicar.sh   |   bash aplicar.sh desfazer
set -u
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t17_andar/rodada21; CS=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/perseguicao_pipa.json
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity (tools/.trava_unity) antes — nada feito"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
esperar() { for i in $(seq 1 45); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && [ $i -gt 1 ] && return 0; sleep 4; done; return 1; }
compilar() { n0=$(wc -l < "$L"); bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'; esperar || echo "AVISO: compilação demorou"
  ERR=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); echo "erros CS: $(echo -n "$ERR" | grep -c 'error CS')"; [ -z "$ERR" ] || { echo "$ERR" | head -10; return 1; }; }
mkdir -p agentes_12-11/travas "$D/antes"
mkdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null || { echo "trava do PesNoChao.cs ocupada — nada feito"; exit 4; }
trap 'rmdir agentes_12-11/travas/PesNoChao.cs 2>/dev/null' EXIT
if [ "${1:-}" = "desfazer" ]; then
  [ -f "$D/antes/PesNoChao.cs" ] && cp "$D/antes/PesNoChao.cs" "$CS"; [ -f "$D/antes/perseguicao_pipa.json" ] && cp "$D/antes/perseguicao_pipa.json" "$J"; compilar; echo "DESFEITO"; exit 0
fi
python -I "$D/aplicar_r21.py" testar || { echo "PesNoChao.cs mudou ou já aplicado — nada feito"; exit 3; }
cp "$CS" "$D/antes/PesNoChao.cs"; cp "$J" "$D/antes/perseguicao_pipa.json"; echo "cópias de antes: $D/antes/"
# (a) pipa
G=$D/correr/pipa_giro_play.json
if [ -f "$G" ]; then
  python -I - "$G" "$J" <<'PYEOF' || { echo "(a) json NÃO gravado — devolvendo"; cp "$D/antes/perseguicao_pipa.json" "$J"; }
import sys, json, re, io
g = json.load(open(sys.argv[1], encoding="utf-8")); p = sys.argv[2]; t = io.open(p, encoding="utf-8", newline="").read()
for campo in ("maoPipaCima", "maoPipaCostas"):
    v = g[campo]; rx = re.compile(r'("' + campo + r'"\s*:\s*\{\s*"x"\s*:\s*)[-0-9.eE]+(\s*,\s*"y"\s*:\s*)[-0-9.eE]+(\s*,\s*"z"\s*:\s*)[-0-9.eE]+')
    if len(rx.findall(t)) != 1: print("campo", campo, "não achado 1 vez"); sys.exit(2)
    t = rx.sub(lambda m: m.group(1) + "%.6f" % v[0] + m.group(2) + "%.6f" % v[1] + m.group(3) + "%.6f" % v[2], t)
io.open(p, "w", encoding="utf-8", newline="").write(t); print("(a) pipa gravada:", g["giro"], "folga", g["folga_mm"], "mm")
PYEOF
else echo "(a) AVISO: sem $G (o PLAY 1 não achou giro ou não rodou) — pipa não mexida"; fi
# (b) PesNoChao
python -I "$D/aplicar_r21.py" || exit 5
python -I agentes_12-11/nevoa_altura/compilar.py "$CS" || { echo "não compila fora — devolvendo"; cp "$D/antes/PesNoChao.cs" "$CS"; exit 6; }
if ! compilar; then echo "ERRO CS — devolvendo"; cp "$D/antes/PesNoChao.cs" "$CS"; compilar; exit 6; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t17 rodada21 $(date +%H:%M): pipa (3 moradores) + pé apoiado no degrau/entrada do andar. Próximo: PLAY 2 → bash $D/prova.sh"
