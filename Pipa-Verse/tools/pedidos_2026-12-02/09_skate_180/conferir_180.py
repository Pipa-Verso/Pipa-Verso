# -*- coding: utf-8 -*-
"""Item 09 (02/12/2026) - conferencia contra regressao do 180 no skate (le o codigo, nao mede geometria).
Reprova se:
  1) o giro do corpo do GIROS (gv.w) voltar a ser aplicado no clipe ASSADO (o clipe aprovado ja gira o corpo no quadril:
     girava duas vezes e o corpo "voltava" no fim);
  2) o fim do pouso voltar a deixar o skatista em fakie depois de um 180 de corpo (sem a meia-volta visivel).
  3) os clipes aprovados fs_180/bs_180/bigspin mudarem (hash).
Uso: python tools/pedidos_2026-12-02/09_skate_180/conferir_180.py
"""
import hashlib, os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SK = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "Skate.cs")
RES = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources")
HASHES = {  # clipes aprovados (sha1 em 02/12/2026) - nao podem mudar
    "skate_mn_fs_180.json": "f62df8cdeb714a1c60a990c272712321fbd2e300",
    "skate_mn_bs_180.json": "dd70fe16181935efc77797862545de1654bb5167",
    "skate_mn_bigspin.json": "dab73c0f3d78b4bac82805147a68f03e58ab8ec9",
    "pose_skate_mn_fs_180.json": "fe5968026dc45caf5e843b0b8108443ba6279229",
    "pose_skate_mn_bs_180.json": "6c57fb4bf86b03787bda2290eecde15d5ccd662a",
    "pose_skate_mn_bigspin.json": "f6d9b6d49ec198aaaccbfe49f70b4ee437c123cb",
}
falhas = []
src = open(SK, encoding="utf-8").read()

# 1) gv.w so para clipe nao assado
m = re.search(r"if\s*\(([^)]*)Mathf\.Abs\(gv\.w\)\s*>\s*1f\)\s*rotCorpo\s*=\s*Quaternion\.AngleAxis\(gv\.w", src)
if not m or "!c.assado" not in m.group(0):
    falhas.append("giro do corpo (gv.w) aplicado sem conferir !c.assado - o 180 gira duas vezes")

# 2) fim do pouso: corpo de frente para o rumo
mb = re.search(r"case Anim\.Pouso:\s*\{", src)
bloco = src[mb.start():mb.start() + 3000] if mb else ""
if "VIRA_CORPO_180" not in bloco:
    falhas.append("fim do pouso sem a marca VIRA_CORPO_180 (meia-volta do corpo depois do 180)")
if re.search(r"if\s*\(Mathf\.Abs\(gv\.w\)\s*>\s*1f\)\s*fakie\s*=\s*!fakie", bloco):
    falhas.append("fim do pouso voltou a alternar fakie depois do 180 (corpo fica de costas para o rumo)")

# 3) clipes aprovados intactos
for nome, h in HASHES.items():
    p = os.path.join(RES, nome)
    if hashlib.sha1(open(p, "rb").read()).hexdigest() != h:
        falhas.append("clipe aprovado alterado: " + nome)

print("CONFERENCIA 180:", "OK" if not falhas else "REPROVADA")
for f in falhas:
    print(" -", f)
sys.exit(1 if falhas else 0)
