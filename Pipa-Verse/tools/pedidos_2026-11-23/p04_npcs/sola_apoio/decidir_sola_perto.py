# 26/11/2026 (P04 SOLA DO APOIO): DECISAO da distancia da faixa inteira da sola, depois do Play (editor FECHADO, trava na mao).
# Uso: python -I decidir_sola_perto.py <tag> [--so-dizer]
# Le no medidas/rodada2.log as duas linhas "custo (Vila, faixa ate 20 m)" e "custo (Vila, faixa para todos)" do Play <tag> (p04_custo_sola.cs:
# "por quadro ...: X ms") e o veredito do Malandro em medidas/sola_apoio_<tag>_vilafaixa.csv.
# Regra do coordenador (26/11 04:45): se o total com a faixa para todos ficar <= 0,5 ms por quadro na Vila E o Malandro der -1...+8 mm,
# a faixa passa a valer para todos (SOLA_PERTO_M = 60) - grava em Avatar/PesNoChaoNpc.cs com copia datada; senao NAO muda nada e diz o numero.
# Nunca DIMINUI a distancia sozinho (abaixo de 20 m o Digo, medido a 17 m, voltaria a -6 mm): isso fica para decisao de quem manda.
import sys, os, re, csv, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__)); M = os.path.join(AQUI, "..", "medidas")
ALVO = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
TAG = sys.argv[1]; SO_DIZER = "--so-dizer" in sys.argv
ANTES = "public static float SOLA_PERTO_M = 20f, SOLA_FAIXA = 0.02f;"
DEPOIS = "public static float SOLA_PERTO_M = 60f, SOLA_FAIXA = 0.02f;   // 26/11 (decidir_sola_perto.py): faixa inteira para todo NPC medido; custo <= 0,5 ms por quadro na Vila"


def ms(rotulo):
    achado = None
    for l in open(os.path.join(M, "rodada2.log"), encoding="utf-8", errors="replace"):
        if rotulo in l:
            m = re.search(r"por quadro[^:]*: ([0-9]+[.,][0-9]+) ms", l)
            if m:
                achado = float(m.group(1).replace(",", "."))
    return achado


c20, c60 = ms("custo (Vila, faixa ate 20 m)"), ms("custo (Vila, faixa para todos)")
mal = None
p = os.path.join(M, f"sola_apoio_{TAG}_vilafaixa.csv")
if os.path.exists(p):
    for r in csv.DictReader(open(p, encoding="utf-8"), delimiter=";"):
        if r["nome"].startswith("Malandro"):
            mal = (r["apoio_min_mm"], r["apoio_max_mm"], r["quadros_apoio"], r["clipe"], r["veredito"])
print(f"DECISAO da faixa da sola ({TAG}): custo na Vila com a faixa ate 20 m = {c20} ms por quadro; para todos = {c60} ms por quadro; Malandro com a faixa para todos = {mal}")
if c60 is None or mal is None:
    print("  NAO MUDO NADA: falta o custo ou a medida do Malandro com a faixa para todos.")
    sys.exit(0)
if c60 <= 0.5 and mal[4] == "dentro":
    if SO_DIZER:
        print("  CABE (<= 0,5 ms) e o Malandro ficou dentro: a faixa pode valer para todos (SOLA_PERTO_M = 60). --so-dizer: nada gravado.")
        sys.exit(0)
    s = open(ALVO, encoding="utf-8", newline="").read()
    if s.count(ANTES) != 1:
        print("  CABE, mas o trecho do SOLA_PERTO_M nao esta como esperado: NADA gravado.")
        sys.exit(1)
    shutil.copy2(ALVO, os.path.join(AQUI, "..", "antes", f"PesNoChaoNpc_{datetime.datetime.now():%Y-%m-%d_%H%M%S}_antes_sola_perto_60.cs"))
    open(ALVO, "w", encoding="utf-8", newline="").write(s.replace(ANTES, DEPOIS))
    print("  APLICADO: SOLA_PERTO_M = 60 (faixa inteira para todos). Falta compilar e medir com esse valor fixo.")
else:
    print(f"  NAO MUDO NADA: {'passa de 0,5 ms por quadro' if c60 > 0.5 else 'cabe'}; Malandro {mal[4]}. A faixa continua ate 20 m"
          + (f" (com 20 m ja sao {c20} ms por quadro: tambem acima de 0,5)." if c20 is not None and c20 > 0.5 else "."))
