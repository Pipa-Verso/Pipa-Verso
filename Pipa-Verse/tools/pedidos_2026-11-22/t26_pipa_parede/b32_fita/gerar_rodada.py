# -*- coding: utf-8 -*-
# T26 b32 — gera b32_fita/rodada_b32.sh a partir de b31_fita/rodada_b31.sh (SÓ LEITURA do b31): mesmas funções e guardas (trava,
# memória, save, md5 do começo, fechar/abrir o Unity, Play, tetos 420 s/340 s, 16 casos M, desfazer no fim). Muda só:
#   - a cadeia de aplicadores: b32_fita/coleta_aplicar.py (SÓ TESTE; o jogo fica ORIGINAL) -> b20/lote.py   (sem fotos: o
#     b23_fotos/fotos.py recusa por cima da coleta — confere o md5 de uma faixa que a coleta muda — e a coleta não precisa de foto);
#   - copia também medidas/b32_b32_coleta.txt para rodada_b32_resultados/ e lê "RESUMO b32 coleta" / "VEREDITO b32 coleta".
# Para em erro se uma marca do b31 não for achada (nada é gravado).     python gerar_rodada.py
import io, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); ORIGEM = os.path.join(AQUI, "..", "b31_fita", "rodada_b31.sh")
L = io.open(ORIGEM, encoding="utf-8", newline="").read().replace("\r\n", "\n").split("\n")


def idx(prefixo, de=0):
    for i in range(de, len(L)):
        if L[i].startswith(prefixo): return i
    print("ERRO: não achei a linha que começa com: " + prefixo); sys.exit(1)


def troca(velho, novo, vezes=None):
    n = sum(l.count(velho) for l in L)
    if n == 0 or (vezes is not None and n != vezes): print("ERRO: \"%s\" aparece %d vez(es)%s" % (velho, n, "" if vezes is None else " (esperado %d)" % vezes)); sys.exit(1)
    for i in range(len(L)): L[i] = L[i].replace(velho, novo)


# 1. a cadeia: sem fotos
del L[idx("  passo fotos b23_fotos/fotos.py")]
del L[idx('    echo "    + python b23_fotos/fotos.py --conferir')]
troca("PILHA=(b31 lote fotos)", "PILHA=(b31 lote)", 1)
troca(" b31_fita/base/CaudaFisica_b19_fita.cs b31_fita/base/t26_teste_b19_fita.cs", "", 1)
troca("b31_fita/aplicar.py", "b32_fita/coleta_aplicar.py")
# 2. o arquivo da coleta vai junto com o log
a = idx('      cp "$PP/medidas/${TAG}_log.txt" "$RES/${TAG}_log.txt"')
L[a] += '; cp "$PP/medidas/${TAG}_b32_coleta.txt" "$RES/${TAG}_b32_coleta.txt" 2>/dev/null'
# 3. a leitura do log
a = idx("# leitura do log:"); b = idx("  return 0", a)
L[a:b] = r'''# leitura do log (b32, SÓ COLETA): por malha de cauda "<caso> b32 COLETA: ..."; no fim "RESUMO b32 coleta" e "VEREDITO b32 coleta"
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
  l=$(grep -m1 "^RESUMO b19 penetração" "$L" | tr -d '\r' | cut -c1-400); [ -n "$l" ] && nota "jogo ORIGINAL nesta rodada — $l"
  nota "DEPOIS da rodada (fora do Unity, sem trava): python b32_fita/sim.py --coleta rodada_b32_resultados/${TAG}_b32_coleta.txt"
  grep -q "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" 2>/dev/null && nota "teste: $(grep -m1 "TESTE NÃO INICIADO\|ATENÇÃO\|TEMPO MÁXIMO" "$L" | cut -c1-300)"
  [ "$N_OSSO" = "0" ] && nota "NENHUMA linha \"b32 COLETA:\": a coleta não gravou (ver o log: caso M não pousou, erro no Play, ou o teste não começou)"'''.split("\n")
# 4. nomes
troca("casos M com linha de pouso", "malhas de cauda coletadas")
troca("b31", "b32")
L[1:1] = ["# 25/11/2026 (T26 b32) — RODADA DE COLETA: o jogo fica ORIGINAL (nenhum arquivo de Assets é tocado); só o teste ganha a coleta",
          "# (b32_fita/coleta_aplicar.py) que grava a pele, a pose dos ossos, o apoio e as faces ao lado em medidas/b32_b32_coleta.txt para o",
          "# simulador b32_fita/sim.py. Gerado por b32_fita/gerar_rodada.py a partir de b31_fita/rodada_b31.sh; os comentários abaixo que falam",
          "# de \"correção\"/\"raio medido\" vêm do b31 e NÃO valem aqui: esta rodada não corrige nada, só mede."]
io.open(os.path.join(AQUI, "rodada_b32.sh"), "w", encoding="utf-8", newline="\n").write("\n".join(L))
print("gravado rodada_b32.sh (%d linhas) a partir de %s" % (len(L), os.path.normpath(ORIGEM)))
