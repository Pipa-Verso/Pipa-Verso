# -*- coding: utf-8 -*-
# T26 b31 — gera b31_fita/rodada_b31.sh a partir de b25_fita/rodada_b25.sh (SÓ LEITURA do b25): mesmas funções e guardas (trava,
# memória, save, md5 do começo, fechar/abrir o Unity, Play, tetos 420 s/340 s, desfazer no fim), SEM o custo das molduras, com a cadeia
# b31 -> lote -> fotos e a leitura do RESUMO/VEREDITO b31. Para em erro se uma marca do b25 não for achada (nada é gravado).
#   python gerar_rodada.py
import io, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); ORIGEM = os.path.join(AQUI, "..", "b25_fita", "rodada_b25.sh")
L = io.open(ORIGEM, encoding="utf-8", newline="").read().replace("\r\n", "\n").split("\n")


def idx(prefixo, de=0):
    for i in range(de, len(L)):
        if L[i].startswith(prefixo): return i
    print("ERRO: não achei a linha que começa com: " + prefixo); sys.exit(1)


def bloco(ini, fim, novo):
    """Troca as linhas [linha que começa com ini, linha que começa com fim) por novo."""
    a = idx(ini); b = idx(fim, a + 1); L[a:b] = novo.split("\n")


def linha(prefixo, novo):
    a = idx(prefixo); L[a:a + 1] = [] if novo is None else novo.split("\n")


CAB = r'''# 25/11/2026 (T26 b31) — VEZ DE 8 MIN NO UNITY, EM UM COMANDO: mede a fita da rabiola caída COM a correção b31 (raio medido na pele).
# Não deixa nada aplicado. Gerado por b31_fita/gerar_rodada.py a partir de @@ORIGEM@@ (mesmas funções e guardas).
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b31"; aceita também "T26"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b31_fita/rodada_b31.sh"
#   opções: --seco                 só imprime os comandos (as conferências de leitura rodam; nada é gravado, o Unity não é tocado)
#           --ensaio-copia PASTA   só a cadeia de aplicadores (aplicar -> desfazer -> md5) em PASTA, com --copia; sem Unity, sem trava.
#                                  PASTA tem de ter Pipa.cs, CaudaFisica.cs, PipaParede.cs e t26_teste.cs. Código 0 = md5 final = o do começo.
# PONTO DE PARTIDA EXIGIDO (o b31 --conferir recusa outro): CaudaFisica.cs ORIGINAL (f93e3085…) e t26_teste.cs d35f157f… (laço + corpo
#   já aplicados; Pipa.cs e PipaParede.cs não são tocados).
# O QUE FAZ: confere (trava, .PARAR_MEMORIA/.janela_blender, save 5e2f, livre) -> guarda os md5 do COMEÇO -> fecha o Unity se estiver
#   aberto -> aplica, cada um só depois do seu --conferir dar código 0:  b31_fita/aplicar.py (b19 fita + b31 num passo) -> b20/lote.py
#   -> b23_fotos/fotos.py  -> tools/.t26_lote.txt = "M teto=13000" (16 casos M; incluem w3_Mdesc e w1_M-45, os 2 em que a fita
#   ORIGINAL entra 36–38 mm) -> abre o Unity, Play, play leve, Vila, rodar.sh b31 60 -> espera o RESUMO (até 300 s) -> copia
#   medidas/b31_log.txt e b31_casos.csv para rodada_b31_resultados/ e registra RESUMO b31, VEREDITO b31 e os 2 casos
#   -> sai do Play, fecha o Unity pela janela e DESFAZ na ordem inversa (fotos, lote, b31) -> confere os md5 com os do COMEÇO.
# Se qualquer aplicador não casar, nada mais é aplicado, o que já entrou é desfeito e o Unity NÃO é aberto.
# Não mata processo; não apaga pasta; não grava o save. Com o Unity aberto NÃO desfaz (fica PENDENTE GRAVE, com os comandos).
# Fotos de perto: as do b23_fotos (production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/), uma série por caso M.'''

APLICAR = r'''aplicar_cadeia() {
  local o
  if [ $SECO = 1 ]; then
    o=$(py b31_fita/aplicar.py --conferir 2>&1); echo "    (b31 --conferir de AGORA: código $? — $(ult "$o"))"
    echo "    + python b31_fita/aplicar.py --conferir && python b31_fita/aplicar.py --aplicar   (CaudaFisica.cs original + t26_teste.cs d35f157f -> b19 fita + b31, num passo)"
    echo "    + python b20/lote.py --conferir && python b20/lote.py --aplicar"
    echo "    + python b23_fotos/fotos.py --conferir && python b23_fotos/fotos.py --aplicar"
    echo "    (qualquer --conferir diferente de 0: para, desfaz o que entrou e NÃO abre o Unity)"
    PILHA=(b31 lote fotos); return 0; fi
  passo b31 b31_fita/aplicar.py || return 1
  passo lote b20/lote.py || return 1
  passo fotos b23_fotos/fotos.py || return 1
}
desfazer_cadeia() {   # ordem inversa; para no primeiro que falhar (os de baixo não desfazem por cima de arquivo que mudou depois)
  local i nome o c s n=${#PILHA[@]}
  [ $n -gt 0 ] || { log "nada a desfazer (esta chamada não aplicou nada)"; return 0; }
  log "desfazendo o que esta chamada aplicou, na ordem inversa de [${PILHA[*]}]$( [ $ENSAIO = 1 ] || echo ', Unity fechado')"
  for (( i = n - 1; i >= 0; i-- )); do nome=${PILHA[i]}
    case $nome in b31) s=b31_fita/aplicar.py;; fotos) s=b23_fotos/fotos.py;; lote) s=b20/lote.py;; *) s="";; esac
    if [ $SECO = 1 ]; then echo "    + python $s --desfazer"; unset 'PILHA[i]'; continue; fi
    o=$(py "$s" --desfazer 2>&1); c=$?
    if [ $c != 0 ]; then PEND=1; nota "PENDENTE GRAVE: --desfazer de $nome FALHOU (código $c: $(ult "$o")). Ficaram aplicados: [${PILHA[*]}]. Com o Unity fechado, --desfazer na ordem inversa: b23_fotos/fotos.py, b20/lote.py, b31_fita/aplicar.py"; return 1; fi
    log "  desfeito $nome: $(ult "$o")"; unset 'PILHA[i]'
  done
  PILHA=()
}'''

CONTAR = r'''# leitura do log: por caso M, linhas "<caso> b31 ALTO ...", "<caso> b31 PENDURADO ..." e "<caso> b31 pouso: ..."; no fim "RESUMO b31 fita" e "VEREDITO b31"
contar() {
  local L="$RES/${TAG}_log.txt" l k
  [ -f "$L" ] || { nota "SEM LOG: medidas/${TAG}_log.txt não existe (o teste não gravou nada)"; return 0; }
  MEDIU=1; N_OSSO=$(grep -c " b31 pouso: " "$L")
  nota "teste $TAG: $(grep -c . "$L") linhas no log; RESUMO b31 $(grep -q "^RESUMO b31" "$L" && echo sim || echo "NÃO (resta $(resta_play)s de Play, $(resta)s de total)"); casos M com linha de pouso: $N_OSSO (esperado 16); ossos ALTOS listados: $(grep -c " b31 ALTO " "$L"); PENDURADOS listados: $(grep -c " b31 PENDURADO " "$L")"
  grep "b23 setores:\|^RESUMO\|^VEREDITO\|^fim:" "$L" 2>/dev/null | tr -d '\r' | cut -c1-600 | while read -r l; do log "  $l"; done
  l=$(grep -m1 "^RESUMO b31" "$L" | tr -d '\r' | cut -c1-600); [ -n "$l" ] && nota "$l"
  l=$(grep -m1 "^RESUMO b31 caminho novo" "$L" | tr -d '\r' | cut -c1-700); if [ -n "$l" ]; then nota "$l"; else nota "SEM a linha \"RESUMO b31 caminho novo\" no log"; fi
  nota "ossos com raio MEDIDO na pele, por caso: $(grep " b31 pouso: " "$L" | tr -d '\r' | sed 's/^ *\([^ ]*\) b31 pouso:.*MEDIDO na pele: \([0-9]*\).*/\1=\2/' | tr '\n' ' ')"
  l=$(grep -m1 "^VEREDITO b31" "$L" | tr -d '\r' | cut -c1-300); if [ -n "$l" ]; then nota "$l"; else nota "SEM VEREDITO b31 no log (o teste não chegou ao resumo)"; fi
  for k in w3_Mdesc w1_M-45; do
    nota "caso em que a fita ORIGINAL entra — $k: $(grep -m1 "^  $k: " "$L" | tr -d '\r' | sed 's/.*penetração/penetração/' | cut -c1-260) | $(grep -m1 " $k b31 pouso: " "$L" | tr -d '\r' | sed 's/.* b31 //' | cut -c1-200)"
  done
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b31 pouso\": a medida não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"
  return 0
}'''

# 1. cabeçalho e constantes
a = 1; b = idx("TETO_TOTAL="); L[a:b] = CAB.split("\n")
linha("TETO_TOTAL=", "TETO_TOTAL=420        # s do começo do script até entrar no fechamento (a vez é de 8 min = 480 s)")
linha("TETO_PLAY=", "TETO_PLAY=340         # s de Play")
linha("ESPERA_CUSTO=", None); linha("RESERVA_FITA=", None)
linha("LOTE=", 'LOTE="M teto=13000"   # só os casos M (fita): 16 casos, com w3_Mdesc e w1_M-45 (os 2 em que a fita original entra)')
linha("TAG=", "TAG=b31")
# 2. sem o custo das molduras
bloco("# custo de física das molduras", "md5_de() {", "")
linha("    custo_molduras", None)
linha("for f in b25_fita/t26_molduras_custo.cs", None)
# 3. cadeia de aplicadores
linha('PILHA=(); B19P=""', "PILHA=()")
linha("# PILHA = o que ESTA chamada aplicou", "# PILHA = o que ESTA chamada aplicou, na ordem (b31 lote fotos).")
bloco("aplicar_cadeia() {", "conferir_md5_fim() {", APLICAR)
# 4. leitura do log
bloco("# contagem: uma linha", "LOTE_POSTO=0", CONTAR)
# 5. linhas soltas
linha('log "estimativa (tempos medidos', 'log "estimativa (tempos medidos em 24–25/11): aplicar 5 s + abrir/compilar 60 s + entrar no Play 99 s + play leve/Vila 25 s + teste dos 16 casos M ~75 s + sair/fechar/desfazer 20 s = ~285 s (4 min 45 s) de 480 s"')
linha("for f in b19/aplicar.py b19_corpo/aplicar.py", 'for f in b31_fita/aplicar.py b31_fita/base/CaudaFisica_b19_fita.cs b31_fita/base/t26_teste_b19_fita.cs b20/lote.py b23_fotos/fotos.py rodar.sh b20/t26_play_leve.cs; do [ -f "$PP/$f" ] || falta="$falta falta $f;"; done')
linha('    if [ $SECO = 1 ]; then echo "    + cp medidas/${TAG}_log.txt medidas/${TAG}_casos.csv', '    if [ $SECO = 1 ]; then echo "    + cp medidas/${TAG}_log.txt medidas/${TAG}_casos.csv rodada_b31_resultados/ ; registra RESUMO b31, VEREDITO b31 e os casos w3_Mdesc e w1_M-45"; else')
linha('  nota "PENDENTE GRAVE: o Unity não fechou', '  nota "PENDENTE GRAVE: o Unity não fechou — NÃO desfaço com ele aberto. Ficaram aplicados: [${PILHA[*]}]. Com ele fechado, --desfazer na ordem inversa: b23_fotos/fotos.py, b20/lote.py, b31_fita/aplicar.py"')
linha('  log "== RESUMO RODADA_b25:', '  log "== RESUMO RODADA_b31: total $(agora)s, Play ${PLAY_USADO}s | mediu: $( [ $MEDIU = 1 ] && echo "sim ($N_OSSO casos M com linha de pouso)" || echo NÃO) | pendência: $( [ $PEND = 1 ] && echo SIM || echo não)$RESUMO"')
s = "\n".join(L)
for de, para in (("rodada_b25_resultados", "rodada_b31_resultados"), ("RODADA_b25", "RODADA_b31"), ("rodada_b25.sh", "rodada_b31.sh"), ("; b19 --partes $B19P]", "]"),
                 ("(só MEDIDA da fita:", "(fita com a correção b31:")):
    s = s.replace(de, para)
sobra = [l for l in s.split("\n") if any(x in l for x in ("b25", "B19P", "b19/aplicar", "b19_corpo", "custo_molduras", "CUSTO_MEDIU", "ESPERA_CUSTO", "RESERVA_FITA", "DiagOssos"))]
if sobra:
    print("ERRO: sobraram %d linhas do b25 (nada gravado):" % len(sobra))
    for l in sobra: print("   " + l[:220])
    sys.exit(1)
s = s.replace("@@ORIGEM@@", "b25_fita/rodada_" + "b25.sh")
io.open(os.path.join(AQUI, "rodada_b31.sh"), "w", encoding="utf-8", newline="\n").write(s)
print("gerado rodada_b31.sh: %d linhas" % len(s.split("\n")))
