# -*- coding: utf-8 -*-
# T26 b33 — gera as duas etapas que abrem o Unity, a partir de b31_fita/rodada_b31.sh (SÓ LEITURA): mesmas funções e guardas (trava,
# .PARAR_MEMORIA, save, md5 do começo, fechar/abrir o Unity, Play, 16 casos M, desfazer no fim com md5). rodada_b33.sh chama as duas.
#   etapa_C.sh  COLETA: b32_fita/coleta_aplicar.py (só teste; jogo ORIGINAL) -> lote. Teste "b33c". Tetos 340 s / 270 s de Play.
#   etapa_P.sh  PATCH:  b33_fita/aplicar.py (jogo + teste, num passo) -> lote -> fotos. Teste "b33". Tetos 420 s / 340 s de Play.
# Nas duas: trava "RODADA_b33" ou "T26"; começa só com mais de 10 GB livres e, com o editor RECÉM-ABERTO, só entra no Play com
# 10 GB livres ou mais; sai do Play aos 6,5 GB livres (LIVRE_MIN, já era assim no b31).
# Para em erro se uma marca do b31 não for achada (nada é gravado).     python gerar_rodada.py
import io, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); ORIGEM = os.path.join(AQUI, "..", "b31_fita", "rodada_b31.sh")
BRUTO = io.open(ORIGEM, encoding="utf-8", newline="").read().replace("\r\n", "\n").split("\n")

GUARDA = r'''# 25/11/2026 (b33): com o editor RECÉM-ABERTO, só entra no Play com LIVRE_PLAY GB livres ou mais (pedido do coordenador: 10, não 12)
LIVRE_PLAY=10
livre_ok_play() {
  [ $SECO = 1 ] && { echo "    (com o editor aberto: só entra no Play com >= $LIVRE_PLAY GB livres; sai do Play aos $LIVRE_MIN GB)"; return 0; }
  local l; l=$(livre)
  if [ -n "$l" ] && menor_igual "$l" "$LIVRE_PLAY" && [ "$l" != "$LIVRE_PLAY" ]; then nota "NÃO ENTREI NO PLAY: com o editor aberto há $l GB livres (< $LIVRE_PLAY GB)"; log "GUARDA: $l GB livres com o editor aberto (< $LIVRE_PLAY): não entro no Play"; return 1; fi
  log "editor aberto: $l GB livres (>= $LIVRE_PLAY): entro no Play"; return 0
}'''

CONTAR_C = r'''# leitura do log (etapa C, SÓ COLETA): por malha de cauda "<caso> b32 COLETA: ..."; no fim "RESUMO b32 coleta" e "VEREDITO b32 coleta"
contar() {
  local L="$RES/${TAG}_log.txt" C="$RES/${TAG}_b32_coleta.txt" l
  [ -f "$L" ] || { nota "SEM LOG: medidas/${TAG}_log.txt não existe (o teste não gravou nada)"; return 0; }
  MEDIU=1; N_OSSO=$(grep -c " b32 COLETA: " "$L")
  nota "teste $TAG: $(grep -c . "$L") linhas no log; malhas de cauda coletadas (linhas \"b32 COLETA:\"): $N_OSSO (esperado >= 16); erros da coleta: $(grep -c "b32 COLETA ERRO" "$L")"
  if [ -f "$C" ]; then nota "arquivo da coleta: $(grep -c . "$C") linhas — $(grep -c '^V;' "$C") vértices, $(grep -c '^OSSO;' "$C") ossos, $(grep -c '^AMOSTRA;' "$C") amostras do apoio, $(grep -c '^LADO;' "$C") faces ao lado"
  else nota "arquivo da coleta NÃO EXISTE (medidas/${TAG}_b32_coleta.txt): o teste não chegou ao fim"; fi
  grep "b23 setores:\|^RESUMO\|^VEREDITO\|^fim:" "$L" 2>/dev/null | tr -d '\r' | cut -c1-600 | while read -r l; do log "  $l"; done
  l=$(grep -m1 "^RESUMO b32 coleta" "$L" | tr -d '\r' | cut -c1-700); if [ -n "$l" ]; then nota "$l"; else nota "SEM a linha \"RESUMO b32 coleta\" no log"; fi
  l=$(grep -m1 "^VEREDITO b32 coleta" "$L" | tr -d '\r' | cut -c1-300); if [ -n "$l" ]; then nota "$l"; else nota "SEM VEREDITO b32 coleta no log (o teste não chegou ao resumo)"; fi
  l=$(grep -m1 "^RESUMO b19 penetração" "$L" | tr -d '\r' | cut -c1-400); [ -n "$l" ] && nota "jogo ORIGINAL nesta etapa — $l"
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b32 COLETA:\": a coleta não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"'''

CONTAR_P = r'''# leitura do log (etapa P, b33): por caso M "<caso> b33 na hora da medida", "<caso> b33 pouso:", "<caso> b33 medida"; no fim
# "RESUMO b33 regra", "RESUMO b33 medida", "RESUMO b33 custo" e "VEREDITO b33: PASSA / NÃO PASSA / REGRA NÃO AGIU"
contar() {
  local L="$RES/${TAG}_log.txt" l k
  [ -f "$L" ] || { nota "SEM LOG: medidas/${TAG}_log.txt não existe (o teste não gravou nada)"; return 0; }
  MEDIU=1; N_OSSO=$(grep -c " b33 pouso: " "$L")
  nota "teste $TAG: $(grep -c . "$L") linhas no log; casos M com linha \"b33 pouso\": $N_OSSO (esperado 16); já dormindo na hora da medida: $(grep -c " b33 na hora da medida: dormindo: sim" "$L"); erros b33: $(grep -c " b33 ERRO" "$L")"
  grep "b23 setores:\|^RESUMO\|^VEREDITO\|^fim:" "$L" 2>/dev/null | tr -d '\r' | cut -c1-700 | while read -r l; do log "  $l"; done
  for k in "RESUMO b33 regra" "RESUMO b33 medida" "RESUMO b33 custo" "RESUMO b19 penetração"; do
    l=$(grep -m1 "^$k" "$L" | tr -d '\r' | cut -c1-700); if [ -n "$l" ]; then nota "$l"; else nota "SEM a linha \"$k\" no log"; fi
  done
  l=$(grep -m1 "^VEREDITO b33" "$L" | tr -d '\r' | cut -c1-400); if [ -n "$l" ]; then nota "$l"; else nota "SEM VEREDITO b33 no log (o teste não chegou ao resumo)"; fi
  for k in w3_Mdesc w1_M-45; do
    nota "caso em que a fita ORIGINAL entra — $k: $(grep -m1 "^  $k: " "$L" | tr -d '\r' | sed 's/.*penetração/penetração/' | cut -c1-260) | $(grep -m1 " $k b33 pouso: " "$L" | tr -d '\r' | sed 's/.* b33 pouso: //' | cut -c1-260)"
  done
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b33 pouso\": a medida não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"'''


def gerar(nome, coleta):
    L = list(BRUTO)

    def idx(prefixo, de=0):
        for i in range(de, len(L)):
            if L[i].startswith(prefixo): return i
        print("ERRO (%s): não achei a linha que começa com: %s" % (nome, prefixo)); sys.exit(1)

    def troca(velho, novo, vezes=None):
        n = sum(l.count(velho) for l in L)
        if n == 0 or (vezes is not None and n != vezes): print("ERRO (%s): \"%s\" aparece %d vez(es)%s" % (nome, velho, n, "" if vezes is None else " (esperado %d)" % vezes)); sys.exit(1)
        for i in range(len(L)): L[i] = L[i].replace(velho, novo)

    troca(" b31_fita/base/CaudaFisica_b19_fita.cs b31_fita/base/t26_teste_b19_fita.cs", "", 1)
    if coleta:
        del L[idx("  passo fotos b23_fotos/fotos.py")]
        del L[idx('    echo "    + python b23_fotos/fotos.py --conferir')]
        troca("PILHA=(b31 lote fotos)", "PILHA=(b31 lote)", 1)
        troca("b31_fita/aplicar.py", "b32_fita/coleta_aplicar.py")
        a = idx('      cp "$PP/medidas/${TAG}_log.txt" "$RES/${TAG}_log.txt"')
        L[a] += '; cp "$PP/medidas/${TAG}_b32_coleta.txt" "$RES/${TAG}_b32_coleta.txt" 2>/dev/null'
        troca("TETO_TOTAL=420 ", "TETO_TOTAL=340 ", 1); troca("TETO_PLAY=340 ", "TETO_PLAY=270 ", 1); troca("ESPERA_RESUMO=300 ", "ESPERA_RESUMO=230 ", 1)
    else:
        troca("b31_fita/aplicar.py", "b33_fita/aplicar.py")
    troca("LIVRE_ABRIR=9 ", "LIVRE_ABRIR=10", 1)
    troca("  if abrir_unity && entrar_play; then", "  if abrir_unity && livre_ok_play && entrar_play; then", 1)
    a = idx("# leitura do log:"); b = idx("  return 0", a)
    L[a:b] = GUARDA.split("\n") + (CONTAR_C if coleta else CONTAR_P).split("\n")
    troca("casos M com linha de pouso", "malhas de cauda coletadas" if coleta else "casos M com linha \"b33 pouso\"")
    troca("b31", "b33")
    troca("TAG=b33", "TAG=b33c" if coleta else "TAG=b33", 1)
    cab = ["# 25/11/2026 (T26 b33) — ETAPA %s da rodada_b33.sh. Gerado por b33_fita/gerar_rodada.py a partir de b31_fita/rodada_b31.sh; os" % ("C (COLETA: o jogo fica ORIGINAL, só o teste ganha a coleta b32)" if coleta else "P (PATCH: pouso geométrico b33 no jogo + medida no teste)"),
           "# comentários abaixo que falam de \"raio medido\"/b19 vêm do b31 e NÃO valem aqui. Trava: \"RODADA_b33\" ou \"T26\". Não rodar direto:",
           "# use rodada_b33.sh (ou as opções --so-coleta / --so-patch dela)."]
    L[1:1] = cab
    io.open(os.path.join(AQUI, nome), "w", encoding="utf-8", newline="\n").write("\n".join(L))
    print("gravado %s (%d linhas)" % (nome, len(L)))


gerar("etapa_C.sh", True)
gerar("etapa_P.sh", False)
