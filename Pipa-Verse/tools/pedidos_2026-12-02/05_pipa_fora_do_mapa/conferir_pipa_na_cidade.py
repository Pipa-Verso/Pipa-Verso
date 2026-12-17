# -*- coding: utf-8 -*-
"""
Conferência contra regressão do item 05 (02/12/2026): "Toda vez que alguém corta a minha pipa ela vai parar fora do mapa".
Lê só o código (sem Unity, sem Play) e REPROVA (código de saída 1) se a proteção sumir ou for desfeita:
  1. PipaNaCidade.cs existe e tem SegurarAvoadaNaCidade (segura x/z na caixa da cidade e pousa se passou do chão) e PousoNaCidade
     (dentro de bairro + NavMesh + caminho a pé, senão chão alcançável mais perto).
  2. Pipa.PassoCortada chama SegurarAvoadaNaCidade() depois de mover e PousoNaCidade() no pouso.
  3. Os bairros da PipaNaCidade são OS MESMOS do Editor/NavMeshBairros.cs (se um bairro mudar lá e não aqui, reprova).
  4. A pipa do jogador continua com o dono padrão "Você" (Jogo.cs cria sem owner) e a cópia do item 07 copia o owner.
  5. O "escorrega 40 m" antigo do JogoDemo não voltou para a pipa do jogador.
Uso: python tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/conferir_pipa_na_cidade.py
"""
import os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
S = os.environ.get("CONF05_SCRIPTS") or os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")  # CONF05_SCRIPTS: testar a conferência numa cópia
ED = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Editor")
falhas = []


def ler(p):
    with open(p, encoding="utf-8-sig") as f:
        return f.read()


def corpo(texto, assinatura):
    i = texto.find(assinatura)
    if i < 0:
        return None
    j = texto.find("{", i)
    n = 0
    for k in range(j, len(texto)):
        if texto[k] == "{":
            n += 1
        elif texto[k] == "}":
            n -= 1
            if n == 0:
                return texto[j:k + 1]
    return None


pnc_p = os.path.join(S, "PipaNaCidade.cs")
if not os.path.exists(pnc_p):
    falhas.append("PipaNaCidade.cs não existe")
    pnc = ""
else:
    pnc = ler(pnc_p)

# 1. corpo das funções
seg = corpo(pnc, "void SegurarAvoadaNaCidade()") or ""
for trecho in ("position.x = c.x", "position.x = c.y", "position.z = c.z", "position.z = c.w", "CidadeVolta", "CidadeYMin", "PousoNaCidade()"):
    if trecho not in seg:
        falhas.append(f"SegurarAvoadaNaCidade sem '{trecho}'")
pouso = corpo(pnc, "void PousoNaCidade()") or ""
for trecho in ("Alcancavel(position", "NaCaixaCidade(position", "ChaoAlcancavel.PontoAPe", "PousarNaCidadeEm"):
    if trecho not in pouso:
        falhas.append(f"PousoNaCidade sem '{trecho}'")
alc = corpo(pnc, "static bool Alcancavel(") or ""
for trecho in ("DentroDaCidade(p)", "AguaMundo.Nivel", "NavMesh.SamplePosition", "ChaoAlcancavel.TemCaminho"):
    if trecho not in alc:
        falhas.append(f"Alcancavel sem '{trecho}'")
if 'DONO_JOGADOR = "Você"' not in pnc or "owner == DONO_JOGADOR" not in pnc:
    falhas.append("PipaNaCidade não reconhece mais a pipa do jogador pelo dono \"Você\"")

# 2. PassoCortada
pipa = ler(os.path.join(S, "Pipa.cs"))
pc = corpo(pipa, "void PassoCortada(float dt)") or ""
if not pc:
    falhas.append("Pipa.PassoCortada não encontrado")
else:
    i_mov = pc.find("position += velocity * dt;")
    i_seg = pc.find("SegurarAvoadaNaCidade();")
    if i_seg < 0 or i_mov < 0 or i_seg < i_mov:
        falhas.append("PassoCortada não chama SegurarAvoadaNaCidade() depois de mover")
    if not re.search(r"if \(Colidir\(true\)\)\s*\{\s*state = EstadoPipa\.Perdida;\s*PousoNaCidade\(\);", pc):
        falhas.append("PassoCortada não chama PousoNaCidade() no pouso")

# 3. bairros iguais aos do NavMeshBairros
nmb = ler(os.path.join(ED, "NavMeshBairros.cs"))
bloco = corpo(nmb, "Bairros = new Dictionary") or ""
num = r"(-?\d+(?:\.\d+)?)f"
ed = sorted(set(re.findall(r"new Vector3\(" + num + r",\s*0f,\s*" + num + r"\),\s*new Vector2\(" + num + r",\s*" + num + r"\)", bloco)))
bloco2 = pnc[pnc.find("BairrosCidade ="):pnc.find("};", pnc.find("BairrosCidade ="))] if "BairrosCidade =" in pnc else ""
rt = sorted(set(re.findall(r"new Vector2\(" + num + r",\s*" + num + r"\),\s*new Vector2\(" + num + r",\s*" + num + r"\)", bloco2)))
if not ed:
    falhas.append("não li os bairros do NavMeshBairros.cs")
elif [tuple(map(float, t)) for t in ed] != [tuple(map(float, t)) for t in rt]:
    falhas.append(f"bairros diferentes: NavMeshBairros {ed} x PipaNaCidade {rt}")

# 4. dono da pipa do jogador
jogo = ler(os.path.join(S, "Jogo.cs"))
m = re.search(r"pipa = new Pipa\(vento, [^;]*;", jogo)
if not m:
    falhas.append("Jogo.cs: criação da pipa do jogador não encontrada")
elif "owner" in m.group(0) and '"Você"' not in m.group(0):
    falhas.append("Jogo.cs: a pipa do jogador ganhou outro dono (a proteção não vale mais para ela)")
if 'public string owner = "Você";' not in pipa:
    falhas.append("Pipa.owner deixou de ter o padrão \"Você\"")
lc = corpo(pipa, "public Pipa LargarCaida()")
if lc is not None and "owner = owner" not in lc:
    falhas.append("LargarCaida (item 07) não copia mais o dono: a cópia sairia da proteção")

# 5. bloco antigo não volta
demo = ler(os.path.join(S, "JogoDemo.cs"))
if re.search(r"pipa\.MoverPara\(\s*chao\.position", demo):
    falhas.append("JogoDemo.cs: o escorrega antigo (NavMesh 40 m, sem borda da cidade) voltou para a pipa do jogador")

if falhas:
    print("REPROVADO — item 05 (pipa cortada fora do mapa):")
    for f in falhas:
        print("  -", f)
    sys.exit(1)
print("OK — item 05: a pipa cortada do jogador fica na cidade (avoada presa na caixa, pouso só em chão alcançável a pé); "
      f"{len(rt)} bairros iguais ao NavMeshBairros.")
