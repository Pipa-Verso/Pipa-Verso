# 26/11/2026 (P04 SENTAR): liga no vaga_clipes.sh a altura do banco (AssentoNpc) e, no rodada9.sh, o registro do banco, o 3º despejo e a foto
# de lado. Rodar uma vez, da pasta p04_npcs. Trocas exatas; se já estiverem feitas, não repete.
import io


def edit(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read()
    for a, b in pares:
        if b in s:
            continue
        assert s.count(a) == 1, (f, a[:70], s.count(a))
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s)


a = 'cp sentar/Morador.cs "$S/Morador.cs"; cp sentar/CadeiraConferida.cs "$S/Mundo/CadeiraConferida.cs"; '
edit("sentar/vaga_clipes.sh", [(a, a + 'cp "$S/Mundo/AssentoNpc.cs" "antes/AssentoNpc_antes_banco_$(date +%Y-%m-%d_%H%M).cs"; python -I sentar/aplicar_banco.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: altura pela malha NÃO aplicada"; exit 1; }; ')])
a1 = 'for k in 1 2; do log "banco despejo $k: $(rs_arg p04_dump_sentado "${FASE}_banco_q$k Banco_passeio_012"'
a2 = '[ $s = 1 ] && fotolado banco "$nb" "45 -45 135 -135 0"'
edit("rodada9.sh", [
    (a1, 'log "registro banco: $(arg p04_registro "${FASE}_banco 20 $nb" 30 | cut -c1-120)"; for k in 1 2 3; do log "banco despejo $k: $(rs_arg p04_dump_sentado "${FASE}_banco_q$k Banco_passeio_012"'),
    (a2, '[ $s = 1 ] && fotolado banco "$nb" "90 -90 60 -60 45 -45"'),
])
print("vaga e rodada ligadas")
