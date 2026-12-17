# 26/11/2026 (ANDAR_NPCS): velocidade natural do "andar_jogador" no NPC medida no Play das 00:13 (jbn_L_agora.csv), no lugar da estimada.
#   Personagem.NaturalAndarNovoNpc: 1,955 -> 2,30 (m/s com o avatar na escala 1).
#   Medida: recuo do pé PLANTADO no mundo ÷ ritmo do clipe ÷ escala do corpo, em 16 NPCs: mediana 2,30 (1,94…2,50). Com 1,955 o clipe tocava ~15 %
#   rápido demais (o pé recuava a 0,79–1,02 m/s com o corpo a 0,80) — é o deslize de 0,17–0,21 m/s medido com a chave ligada.
#   Com --ligar também liga a chave (NpcAndarNovo = true). Sem --ligar só troca o número (a chave fica como está).
# DESFAZER SÓ AS MINHAS LINHAS: o --desfazer lê o Personagem.cs como está AGORA e troca de volta só o que este script trocou — o que outro agente
#   tiver gravado no arquivo depois (ex.: o ramo "cadeira_" do SENTAR) fica. A cópia datada em ../antes/ é só segurança; não é usada para devolver.
#   O que foi trocado fica anotado num marcador ao lado da cópia (se a chave foi ligada por este script, o desfazer a desliga).
# Só com a trava do Unity e o editor FECHADO. Uso: python -I aplicar_natural.py [--ligar] | --desfazer
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.join(AQUI, "..", "antes")
ARQ = os.path.join(S, "Personagem.cs"); COPIA = os.path.join(ANTES, "Personagem_2026-11-26_antes_natural_2m30.cs"); MARCA = COPIA + ".ligou"
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
NAT_VELHA = "public static float NaturalAndarNovoNpc = 1.955f;"
NAT_NOVA = "public static float NaturalAndarNovoNpc = 2.30f;   // 26/11: MEDIDA no NPC (era 1,955 estimada): recuo do pé plantado ÷ ritmo ÷ escala, mediana de 16 NPCs"
CH_OFF, CH_ON = "public static bool NpcAndarNovo = false;", "public static bool NpcAndarNovo = true;"


def ler():
    raw = open(ARQ, "rb").read(); t = raw.decode("utf-8-sig"); return t.replace(CRLF, LF), raw.startswith(BOM), CRLF in t


def gravar(s, bom, crlf):
    if crlf: s = s.replace(LF, CRLF)
    open(ARQ, "wb").write((BOM if bom else b"") + s.encode("utf-8"))


def troca(s, a, b):
    assert s.count(a) == 1, (s.count(a), a[:70]); return s.replace(a, b)


s, bom, crlf = ler()
if "--desfazer" in sys.argv:
    s = troca(s, NAT_NOVA, NAT_VELHA); ligou = os.path.exists(MARCA)
    if ligou: s = troca(s, CH_ON, CH_OFF)
    gravar(s, bom, crlf)
    if ligou: os.remove(MARCA)
    print("desfeito só nas linhas do patch: NaturalAndarNovoNpc = 1,955" + ("; NpcAndarNovo = false" if ligou else "")); sys.exit(0)
assert s.count(NAT_VELHA) == 1, s.count(NAT_VELHA)
if "--ligar" in sys.argv: assert s.count(CH_OFF) == 1, s.count(CH_OFF)
os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, COPIA)
s = troca(s, NAT_VELHA, NAT_NOVA)
if "--ligar" in sys.argv:
    s = troca(s, CH_OFF, CH_ON); open(MARCA, "w", encoding="utf-8").write("este script ligou NpcAndarNovo; o --desfazer desliga\n")
gravar(s, bom, crlf); print("aplicado: NaturalAndarNovoNpc = 2,30" + ("; NpcAndarNovo = true" if "--ligar" in sys.argv else ""))
