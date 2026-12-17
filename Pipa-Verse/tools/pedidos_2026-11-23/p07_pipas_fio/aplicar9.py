# -*- coding: utf-8 -*-
"""P04_PELE_BRACO (25/11, decisão do coordenador): a correção do braço vale SÓ para os NPCs. O jogador continua com os originais.
Aplicar: (1) copia pipa_parado.anim / puxar_linha.anim para pipa_parado_npc.anim / puxar_linha_npc.anim (m_Name trocado) e abre o
braço esquerdo delas +X° (aplicar8b, NOMES_8B); (2) copia pose_empinar_lados.json para pose_empinar_lados_npc.json e abre o braço
esquerdo +Y° (aplicar8c, POSE_8C); (3) código: novo ClipesPipaNpc.cs; Personagem.Classificar (quem empina, empinaPipa) toca a cópia
"_npc" quando ela existe; PoseCalculadaGenies (fonte = EmpinarComoJogador) carrega a pose "_npc". Os nomes pedidos ("pipa_parado",
"puxar_linha", "pose_empinar_lados") continuam os mesmos em Rival/EmpinarComoJogador/Missao/CarretelNaMao — a troca é num ponto só.
Originais (clipes, pose, Jogador.cs, DigoNovoVisual) ficam com o md5 intacto.  --desfazer apaga as cópias e volta o código.
Uso: python aplicar9.py [--seco] [--desfazer] [--x=14] [--y=4]   (SÓ com a trava do Unity e a do código, fora do Play)"""
import os, sys, shutil, subprocess, datetime
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
AS = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"; AN = AS + "Resources/AnimacoesJogadorGenies/"; SC = AS + "Scripts/"
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
X_ = next((a.split("=")[1] for a in sys.argv if a.startswith("--x=")), "14"); Y_ = next((a.split("=")[1] for a in sys.argv if a.startswith("--y=")), "4")
EDITS = [
    (SC + "Personagem.cs",
     "            if (empinaPipa && ClipesPipa.Contains(nome) && porNome.ContainsKey(nome)) return nome;\n",
     "            if (empinaPipa && ClipesPipa.Contains(nome) && porNome.ContainsKey(nome))   // 25/11 (P04_PELE_BRACO): NPC toca a cópia de braço aberto\n"
     "                return ClipesPipaNpc.Ativo && porNome.ContainsKey(nome + ClipesPipaNpc.Sufixo) ? nome + ClipesPipaNpc.Sufixo : nome;\n"),
    (SC + "PoseCalculadaGenies.cs",
     "            var c = Carregar(jogador.PoseClipe);\n",
     "            var c = Carregar(jogador is EmpinarComoJogador ? ClipesPipaNpc.Pose(jogador.PoseClipe) : jogador.PoseClipe);   // 25/11 (P04_PELE_BRACO): pose de NPC\n"),
    (SC + "PoseCalculadaGenies.cs",
     "                c2 = Carregar(jogador.PoseClipe2);\n",
     "                c2 = Carregar(jogador is EmpinarComoJogador ? ClipesPipaNpc.Pose(jogador.PoseClipe2) : jogador.PoseClipe2);\n"),
]
def editar(f, de, para):
    raw = open(f, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    if t.count(de) != 1: print(f"NADA GRAVADO: âncora em {os.path.basename(f)} aparece {t.count(de)} vez(es)"); sys.exit(1)
    t = t.replace(de, para)
    if crlf: t = t.replace("\n", "\r\n")
    return t, bom
novos = [AN + "pipa_parado_npc.anim", AN + "puxar_linha_npc.anim", AS + "Resources/pose_empinar_lados_npc.json", SC + "ClipesPipaNpc.cs"]
# confere todas as âncoras antes de gravar qualquer coisa
pend = [(f, *editar(f, para if DESF else de, de if DESF else para)) for f, de, para in EDITS]
if SECO: print("[seco] âncoras ok:", ", ".join(os.path.basename(e[0]) for e in EDITS)); sys.exit(0)
os.makedirs(A, exist_ok=True)
for f in sorted(set(e[0] for e in EDITS)):   # cópia de antes de cada arquivo de código
    shutil.copy2(f, os.path.join(A, os.path.basename(f).replace(".cs", f"_antes_{'desfazer9' if DESF else 'aplicar9'}_{C}.cs")))
# edições em sequência, relendo o arquivo do disco a cada uma (duas no PoseCalculadaGenies)
for f, de, para in EDITS:
    raw = open(f, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    a, b = (para, de) if DESF else (de, para)
    if t.count(a) == 1: t = t.replace(a, b)
    if crlf: t = t.replace("\n", "\r\n")
    open(f, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
if DESF:
    for f in novos:
        for x in (f, f + ".meta"):
            if os.path.exists(x): shutil.copy2(x, os.path.join(A, os.path.basename(x) + f"_apagado_{C}")); os.remove(x)
    print("desfeito: cópias de NPC apagadas, código de volta"); sys.exit(0)
for nome in ("pipa_parado", "puxar_linha"):
    t = open(AN + nome + ".anim", encoding="utf-8", newline="").read().replace(f"m_Name: {nome}\n", f"m_Name: {nome}_npc\n", 1).replace(f"m_Name: {nome}\r\n", f"m_Name: {nome}_npc\r\n", 1)
    open(AN + nome + "_npc.anim", "w", encoding="utf-8", newline="").write(t)
shutil.copy2(AS + "Resources/pose_empinar_lados.json", AS + "Resources/pose_empinar_lados_npc.json")
shutil.copy2(os.path.join(AQ, "novo", "ClipesPipaNpc.cs"), SC + "ClipesPipaNpc.cs")
env = dict(os.environ, PYTHONIOENCODING="utf-8", NOMES_8B="pipa_parado_npc,puxar_linha_npc", POSE_8C=AS + "Resources/pose_empinar_lados_npc.json")
subprocess.run([sys.executable, os.path.join(AQ, "aplicar8b.py"), f"--graus={X_}"], env=env, check=True)
subprocess.run([sys.executable, os.path.join(AQ, "aplicar8c.py"), f"--graus={Y_}"], env=env, check=True)
print(f"aplicado: cópias de NPC (+{X_}° nos clipes, +{Y_}° na pose) e código (Personagem, PoseCalculadaGenies, ClipesPipaNpc)")
