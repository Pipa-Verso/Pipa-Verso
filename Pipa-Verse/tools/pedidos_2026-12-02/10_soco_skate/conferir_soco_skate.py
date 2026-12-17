# -*- coding: utf-8 -*-
"""Conferência contra regressão do item 10 (lote 02/12/2026): soco em cima do skate.
Lê o código (não mede geometria) e REPROVA se o soco no skate voltar a ser bloqueado ou se o golpe no skate passar a mexer
nas pernas/no referencial do skate. Uso: python conferir_soco_skate.py  (sai 1 se reprovar)."""
import os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
S = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")


def ler(n):
    return open(os.path.join(S, n), encoding="utf-8-sig").read()


falhas = []
jogo, golpes, pose, jog = ler("Jogo.cs"), ler("Golpes.cs"), ler("PoseCalculadaGenies.cs"), ler("Jogador.cs")

# 1) clique esquerdo: o bloco que chama golpesClique.Bater() não pode excluir o skate ativo
m = re.search(r"if \(jogador != null[^;]*?golpesClique\)\s*golpesClique\.Bater\(\);", jogo, re.S)
if not m:
    falhas.append("Jogo.cs: bloco do clique esquerdo (golpesClique.Bater) não encontrado")
elif "!(skate != null && skate.Ativo)" in m.group(0):
    falhas.append("Jogo.cs: o clique de soco voltou a excluir o skate")
elif "skate.EmManobra" not in m.group(0):
    falhas.append("Jogo.cs: o clique de soco no skate não respeita manobra (EmManobra)")

# 2) G / X no skate
if "skate.Ativo && !skate.EmManobra))) gs.Socar()" not in jogo:
    falhas.append("Jogo.cs: G/X no skate não chama mais Golpes.Socar()")

# 3) Golpes: modo skate só no tronco (PoseTronco), sem PoseCena/congelado/facing no caminho do skate
ini = golpes.find("bool ProximoSkate()")
fim = golpes.find("void TerminarSkate()")
if ini < 0 or fim < 0:
    falhas.append("Golpes.cs: modo skate (ProximoSkate/TerminarSkate) sumiu")
else:
    bloco = golpes[ini:golpes.find("}", golpes.find("j.FimPoseTronco()", fim)) + 1]
    for proibido in ("j.PoseCena(", "j.congelado", "j.poseFixa", "j.facing =", "j.PesoPernas", "cc.Move", "Aproximar("):
        if proibido in bloco:
            falhas.append("Golpes.cs: o soco no skate mexe em " + proibido + " (pernas/referencial são do skate)")
    if "j.PoseTronco(" not in bloco:
        falhas.append("Golpes.cs: o soco no skate não usa Jogador.PoseTronco")
if "return soco && ProximoSkate();" not in golpes:
    falhas.append("Golpes.cs: Proximo() não desvia para o soco no skate")
if "if (EmSkate()) return false;" not in golpes:
    falhas.append("Golpes.cs: Apanhar() no skate voltaria a trocar a pose do skate pelo cambalear")

# 4) PoseCalculadaGenies: o tronco é aplicado antes do ajuste da sola, nos dois ramos, e nunca em quadril/pernas
if pose.count("AplicarTronco(c);   // 02/12 item 10") != 2:
    falhas.append("PoseCalculadaGenies.cs: AplicarTronco não está nos dois ramos do LateUpdate")
if "RestaurarTronco();   // 02/12 item 10" not in pose:
    falhas.append("PoseCalculadaGenies.cs: fim da pose de cena não devolve os ossos que só o golpe mexia (torção presa)")
for m in re.finditer(r"AplicarTronco\(c\);[^\n]*\n\s*AfastarPunhosDoRosto\(\);[^\n]*\n\s*(\S+)", pose):
    if not m.group(1).startswith("DepoisDaPose"):
        falhas.append("PoseCalculadaGenies.cs: AplicarTronco + AfastarPunhosDoRosto devem vir logo antes de DepoisDaPose (sola do skate depois)")
if "if (g.perna[i] || g.alvo[i] == null" not in pose:
    falhas.append("PoseCalculadaGenies.cs: AplicarTronco deixou de pular quadril/pernas")
if pose.count("AfastarPunhosDoRosto();   // 02/12 item 10") != 2:
    falhas.append("PoseCalculadaGenies.cs: o punho da guarda voltaria a entrar no rosto (AfastarPunhosDoRosto fora dos dois ramos)")
if "PUNHO_LONGE_DO_ROSTO = true" not in pose or "COTOVELO_MAX = 145f" not in pose:
    falhas.append("PoseCalculadaGenies.cs: folga punho × rosto desligada ou cotovelo sem o limite de 145°")
if "IFontePoseTronco" not in jog:
    falhas.append("Jogador.cs: Jogador não é mais IFontePoseTronco")
for chave in ("void LimitarAducaoOmbro(", "static void GiroUmeroECotovelo(", "void RepartirTorcao(", "OMBRO_ADUCAO_MAX = 30f", "UMERO_GIRO_MAX = 45f"):
    if chave not in pose:
        falhas.append("PoseCalculadaGenies.cs: sumiu " + chave + " (limites de ombro/cotovelo/torção da correção)")

# 5) conferência de juntas da mistura COMPLETA no editor (tools/ue/rs/i10_juntas_soco.cs, fora do Play): tem de estar aprovada e ser
#    mais nova que o PoseCalculadaGenies.cs (código mexido depois = rodar de novo com a trava do Unity)
saida = os.path.join(os.path.dirname(os.path.abspath(__file__)), "saida_conferir_juntas.txt")
if not os.path.exists(saida):
    falhas.append("saida_conferir_juntas.txt não existe: rode tools/ue/rs/i10_juntas_soco.cs (fora do Play, com a trava)")
else:
    txt = open(saida, encoding="utf-8").read()
    if "COM a correção do punho (como no jogo) = 0;" not in txt or "APROVADO" not in txt.splitlines()[-1]:
        falhas.append("conferência de juntas (mistura completa) NÃO aprovada: ver saida_conferir_juntas.txt")
    if os.path.getmtime(saida) < os.path.getmtime(os.path.join(S, "PoseCalculadaGenies.cs")):
        falhas.append("saida_conferir_juntas.txt é mais velha que o PoseCalculadaGenies.cs: rode i10_juntas_soco.cs de novo")

if falhas:
    print("REPROVADO — soco no skate (item 10):")
    for f in falhas:
        print(" -", f)
    sys.exit(1)
print("APROVADO — soco no skate: clique/G liberados fora de manobra, só tronco e braços, pernas e referencial do skate intactos.")
