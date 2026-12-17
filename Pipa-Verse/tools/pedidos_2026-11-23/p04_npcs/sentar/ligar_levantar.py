# 26/11/2026 (P04 SENTAR v3): liga o v3_banco_levantar.py no seco.sh e no vaga_clipes.sh (3 arquivos a mais: AgendaNpc, OcupanteCenario,
# RecolherNoite), com cópia datada em antes/ e devolução ao HEAD se o Play não chegar ao fim. Rodar uma vez, da pasta p04_npcs.
import io


def editar(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read()
    for a, b in pares:
        if b in s:
            continue
        assert s.count(a) == 1, (f, a[:80], s.count(a))
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s)


editar("sentar/seco.sh", [
    ('cp "$S/Mundo/AssentoNpc.cs" "$S/Personagem.cs" "$S/Avatar/PesNoChaoNpc.cs" "$D/" || exit 1',
     'cp "$S/Mundo/AssentoNpc.cs" "$S/Personagem.cs" "$S/Avatar/PesNoChaoNpc.cs" "$S/Mundo/AgendaNpc.cs" "$S/GTA4/Populacao/OcupanteCenario.cs" "$S/Mundo/RecolherNoite.cs" "$D/" || exit 1'),
    ('python -I sentar/v3_banco.py "$D/AssentoNpc.cs" > /dev/null || exit 1',
     'python -I sentar/v3_banco.py "$D/AssentoNpc.cs" > /dev/null || exit 1\npython -I sentar/v3_banco_levantar.py "$D/AssentoNpc.cs" "$D/AgendaNpc.cs" "$D/OcupanteCenario.cs" "$D/RecolherNoite.cs" > /dev/null || exit 1'),
])
editar("sentar/vaga_clipes.sh", [
    ('python -I sentar/v3_banco.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: medida única NÃO aplicada"; exit 1; }; ',
     'python -I sentar/v3_banco.py "$S/Mundo/AssentoNpc.cs" || { log "AssentoNpc: medida única NÃO aplicada"; exit 1; }; '
     'for x in Mundo/AgendaNpc.cs GTA4/Populacao/OcupanteCenario.cs Mundo/RecolherNoite.cs; do cp "$S/$x" "antes/$(basename "$x" .cs)_antes_levantar_$(date +%Y-%m-%d_%H%M).cs"; done; '
     'python -I sentar/v3_banco_levantar.py "$S/Mundo/AssentoNpc.cs" "$S/Mundo/AgendaNpc.cs" "$S/GTA4/Populacao/OcupanteCenario.cs" "$S/Mundo/RecolherNoite.cs" || { log "levantar com passo NÃO aplicado"; exit 1; }; '),
    ('git checkout -- $P/Morador.cs $P/Mundo/CadeiraConferida.cs $P/Mundo/AssentoNpc.cs $P/Personagem.cs $P/Avatar/PesNoChaoNpc.cs )',
     'git checkout -- $P/Morador.cs $P/Mundo/CadeiraConferida.cs $P/Mundo/AssentoNpc.cs $P/Personagem.cs $P/Avatar/PesNoChaoNpc.cs $P/Mundo/AgendaNpc.cs $P/GTA4/Populacao/OcupanteCenario.cs $P/Mundo/RecolherNoite.cs )'),
])
print("levantar ligado no seco e na vaga")
