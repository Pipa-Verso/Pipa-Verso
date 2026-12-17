# 26/11/2026 (P04 SENTAR): junta na minha cópia o que OUTRO agente deixou em Assets desde o HEAD, para a cópia não apagar o trabalho dele.
# Uso: python -I juntar_outros.py <caminho relativo em Scripts> <cópia minha> <saída>
# Compara HEAD x Assets (linhas, sem olhar o fim de linha). Cada trecho trocado por ele é procurado na minha cópia pelo texto de antes (com uma
# linha de contexto de cada lado quando o trecho é só inserção) e trocado; se o trecho não existir uma única vez, sai 1 sem gravar (aí é à mão).
import difflib, io, subprocess, sys

REPO = "D:/Pipa Verse/Pipa-Verse"
rel, minha, saida = sys.argv[1], sys.argv[2], sys.argv[3]
caminho = "PipaVerse-Unity63/Assets/PipaVerse/Scripts/" + rel


def linhas(texto):
    return texto.replace("\r\n", "\n").split("\n")


REV = sys.argv[4] if len(sys.argv) > 4 else "HEAD"   # a versão de onde a minha cópia saiu
head = linhas(subprocess.run(["git", "-C", REPO, "show", REV + ":" + caminho], capture_output=True).stdout.decode("utf-8-sig"))
assets = linhas(io.open(REPO + "/" + caminho, encoding="utf-8-sig", newline="").read())
bruto = io.open(minha, encoding="utf-8", newline="").read()
bom = bruto.startswith("\ufeff")
crlf = "\r\n" in bruto
meu = linhas(bruto.lstrip("\ufeff"))

trocas = 0
for tag, i1, i2, j1, j2 in reversed(difflib.SequenceMatcher(None, head, assets, autojunk=False).get_opcodes()):
    if tag == "equal":
        continue
    a0, a1 = (i1, i2) if i2 > i1 else (max(0, i1 - 1), min(len(head), i1 + 1))   # inserção pura: usa a linha de antes e a de depois
    velho = head[a0:a1]
    novo = head[a0:i1] + assets[j1:j2] + head[i2:a1]
    achados = [k for k in range(len(meu) - len(velho) + 1) if meu[k:k + len(velho)] == velho]
    if len(achados) != 1:
        print(f"{rel}: a mudança de outro agente (linhas {i1 + 1}-{i2} do HEAD) aparece {len(achados)} vez(es) na minha cópia — NÃO juntei")
        sys.exit(1)
    k = achados[0]
    meu[k:k + len(velho)] = novo
    trocas += 1

texto = "\n".join(meu)
if crlf:
    texto = texto.replace("\n", "\r\n")
io.open(saida, "w", encoding="utf-8", newline="").write(("\ufeff" if bom else "") + texto)
print(f"{rel}: {'Assets igual ao HEAD' if trocas == 0 else str(trocas) + ' trecho(s) de outro agente juntado(s)'}")
