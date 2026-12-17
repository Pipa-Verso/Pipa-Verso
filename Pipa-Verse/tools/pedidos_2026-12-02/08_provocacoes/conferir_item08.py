"""
02/12/2026 (item 08): conferência contra regressão das provocações a pé (roda a pé, modo "ape"). Lê o código (sem Unity).
Reprova (exit 1) se: o bloco antigo dos gestos 1–9 voltar; uma provocação puder aparecer sem o clipe; o Q/E a pé deixar de ser
"falar"/"interagir" perto de morador/interação; a roda a pé tirar o "Q falar" (EsporteTeclas.Manobras); faltar ícone.
Uso: python -I tools/pedidos_2026-12-02/08_provocacoes/conferir_item08.py
"""
import os
import re
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
S = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")
R = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources")
IDS = ["prov_lingua", "prov_passinho", "prov_vem", "prov_rir_apontando", "prov_bater_peito", "prov_nem_ai", "prov_sambinha", "prov_cade"]


def ler(rel):
    with open(os.path.join(S, rel), encoding="utf-8-sig") as f:
        return f.read()


falhas = []


def conf(ok, msg):
    print(("OK    " if ok else "FALHA ") + msg)
    if not ok:
        falhas.append(msg)


jogo = ler("Jogo.cs")
conf("string[] emotes" not in jogo and "Key.Digit9" not in jogo, "Jogo.cs: bloco antigo dos gestos 1–9 (sem clipe) apagado")

roda = ler(os.path.join("Historia", "RodaApe.cs"))
conf(all(f'P("{i}"' in roda for i in IDS), "RodaApe.cs: as 8 provocações do lote 1")
conf('Resources.Load<AnimationClip>(PASTA_CLIPES + id)' in roda and 'PASTA_CLIPES = "AnimacoesJogadorGenies/"' in roda,
     "RodaApe.Disponivel: só com o clipe Resources/AnimacoesJogadorGenies/<id>")
conf(re.search(r"public static Manobra De\(string id\)\s*\{[^}]*Disponivel\(id\)", roda, re.S) is not None, "RodaApe.De: provocação sem clipe = null")

jm = ler("JogoManobras.cs")
conf("RodaApe.Disponiveis(colecaoApe)" in jm, "JogoManobras.ColecaoApe: provocações só com clipe")
conf("static Manobra DadosNaRoda(string id) => RodaApe.De(id)" in jm, "JogoManobras.DadosNaRoda via RodaApe (skate + provocações)")
conf('if (SkateNaBag) colecaoApe.Add("skate")' in jm, "item 14: skate da bag continua na roda a pé")
conf('EsporteTeclas.Manobras = modo != null && modo != "ape"' in jm, "a pé o Q falar e o J/K da luta continuam (item 14)")
conf("qDoMorador && TeclasVagas[i] == Key.Q" in jm and "VidaNpc.MoradorOuveQ" in jm, "a pé, perto de morador o Q é falar (não provoca)")
conf("if (eDaAcao && TeclasVagas[i] == Key.E) continue;" in jm and 'return modo == "pipa" || modo == "ape";' in jm,
     "a pé, com \"E ação\" o E é interagir (não provoca)")
conf("if (RodaApe.EhProvocacao(id)) { Provocar(id); return; }" in jm and "jogador.emote = id;" in jm, "tecla da roda toca a provocação (Jogador.emote)")
conf('if (pedalar != null && pedalar.Ativo) return "bike";' in jm and 'if (RodaApeVisivel()) return "ape";' in jm
     and jm.index('return "bike"') < jm.index('return "ape"') and jm.index('return "pipa"') < jm.index('return "ape"'),
     "bike/skate/pipa continuam ganhando da roda a pé")

vida = ler(os.path.join("Mundo", "VidaNpc.cs"))
conf("MoradorOuveQAte = Time.time" in vida and "!EsporteTeclas.Manobras && dist < 2.8f" in vida, "VidaNpc: Q falar intacto + aviso para a roda")

jog = ler("Jogador.cs")
conf("m.ClipeReal != emote" in jog and "speed > 0.3f || !grounded || kite != AcaoPipa.Nenhuma || done" in jog,
     "Jogador: provocação acaba no fim do clipe, sem clipe acaba na hora, e para ao andar/pular/pipa")

bag = ler(os.path.join("Demo", "InventarioManobrasBag.cs"))
conf('"m_ape"' in bag and 'AbasBag[i] != "m_ape" || RodaApe.AlgumaDisponivel()' in bag, "bag: aba Provocações só com provocação pronta")
conf("if (RodaApe.Disponivel(m.id)) provs.Add(m)" in bag, "bag: só provocações com clipe")
inv = ler(os.path.join("Demo", "Inventario.cs"))
conf(inv.count("EhProvocacaoBag(it)") >= 5, "Inventario: cartão, etiqueta, detalhe e prévia das provocações")

for i in IDS:
    p = os.path.join(R, "Manobras", f"ape_{i}.png")
    ok = os.path.isfile(p) and os.path.isfile(p + ".meta")
    if ok:
        with open(p + ".meta", encoding="utf-8") as f:
            ok = "textureCompression: 0" in f.read()
    conf(ok, f"ícone Resources/Manobras/ape_{i}.png (+ .meta sem compressão)")

clipes = [i for i in IDS if os.path.isfile(os.path.join(R, "AnimacoesJogadorGenies", i + ".anim"))]
print(f"INFO  clipes já no projeto: {len(clipes)}/8 {clipes} (sem clipe a provocação fica escondida)")

print("APROVADO" if not falhas else f"REPROVADO ({len(falhas)})")
sys.exit(1 if falhas else 0)
