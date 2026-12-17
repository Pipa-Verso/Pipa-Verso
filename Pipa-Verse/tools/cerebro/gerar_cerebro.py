"""Gera o CÉREBRO do Pipa Verse a partir de tudo o que o Claude sabe do projeto.

Fontes (sempre lidas de novo, então o cérebro nunca fica desatualizado):
  - memória do Claude (~/.claude/projects/D--Pipa-Verse-Pipa-Verse/memory/*.md)
  - CLAUDE.md (LEI DO EDUARDO)
  - a última tools/AGENTES_REGRAS_*.md

Saídas em .claude/cerebro/:
  - LEIS.md      todas as regras/correções do Eduardo (memórias 'feedback'), completas
  - PROJETO.md   índice de tudo o que existe no jogo (memórias 'project'/'reference'/'user')
                 com o caminho de cada arquivo para leitura completa sob demanda
  - CEREBRO.md   página de entrada: o que é o jogo + como usar os dois acima

Uso: python tools/cerebro/gerar_cerebro.py   (o juiz do controle de qualidade roda sozinho
quando a memória muda).
"""
from __future__ import annotations

import datetime as _dt
import glob
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
MEMORIA = os.path.join(os.path.expanduser("~"), ".claude", "projects", "D--Pipa-Verse-Pipa-Verse", "memory")
SAIDA = os.path.join(RAIZ, ".claude", "cerebro")


def ler(caminho: str) -> str:
    with open(caminho, encoding="utf-8", errors="replace") as f:
        return f.read()


def frontmatter(texto: str) -> tuple[dict, str]:
    """Separa o cabeçalho YAML simples (name/description/type) do corpo."""
    meta: dict = {}
    m = re.match(r"^---\s*\n(.*?)\n---\s*\n?(.*)$", texto, re.S)
    if not m:
        return meta, texto
    for linha in m.group(1).splitlines():
        chave = re.match(r"^\s*(name|description|type)\s*:\s*(.*)$", linha)
        if chave:
            meta[chave.group(1)] = chave.group(2).strip().strip('"')
    return meta, m.group(2).strip()


def ordem_do_indice() -> list[str]:
    """Ordem dos arquivos como aparece no MEMORY.md (a ordem que o Eduardo vê)."""
    idx = os.path.join(MEMORIA, "MEMORY.md")
    if not os.path.exists(idx):
        return []
    return re.findall(r"\]\(([^)]+\.md)\)", ler(idx))


def lei_do_claude_md() -> str:
    texto = ler(os.path.join(RAIZ, "CLAUDE.md"))
    m = re.search(r"(## LEI DO EDUARDO.*)", texto, re.S)
    return m.group(1).strip() if m else ""


def regras_agentes() -> tuple[str, str]:
    arquivos = sorted(glob.glob(os.path.join(RAIZ, "tools", "AGENTES_REGRAS_*.md")), key=os.path.getmtime)
    if not arquivos:
        return "", ""
    return os.path.relpath(arquivos[-1], RAIZ).replace("\\", "/"), ler(arquivos[-1]).strip()


def gerar() -> dict:
    os.makedirs(SAIDA, exist_ok=True)
    arquivos = {os.path.basename(p): p for p in glob.glob(os.path.join(MEMORIA, "*.md")) if not p.endswith("MEMORY.md")}
    ordem = [a for a in ordem_do_indice() if a in arquivos] + sorted(a for a in arquivos if a not in ordem_do_indice())

    leis, projeto = [], []
    for nome in ordem:
        meta, corpo = frontmatter(ler(arquivos[nome]))
        tipo = meta.get("type", "project")
        item = (nome, meta.get("name", nome[:-3]), meta.get("description", ""), corpo)
        (leis if tipo == "feedback" else projeto).append((tipo,) + item)

    agora = _dt.datetime.now().strftime("%d/%m/%Y %H:%M")
    regras_nome, regras_txt = regras_agentes()

    # ---- LEIS.md -----------------------------------------------------------------
    partes = [
        f"# LEIS DO PIPA VERSE — tudo o que o Eduardo mandou e corrigiu\n\nGerado em {agora} por "
        "tools/cerebro/gerar_cerebro.py. NÃO editar à mão: a fonte é a memória do Claude.\n",
        "## 1. LEI DO EDUARDO (CLAUDE.md)\n\n" + lei_do_claude_md(),
        f"## 2. Regras dos agentes ({regras_nome})\n\n" + regras_txt if regras_txt else "",
        "## 3. Correções e leis guardadas na memória (todas, completas)\n",
    ]
    for _, nome, titulo, desc, corpo in leis:
        partes.append(f"### {titulo}  \n`{nome}` — {desc}\n\n{corpo}\n")
    with open(os.path.join(SAIDA, "LEIS.md"), "w", encoding="utf-8") as f:
        f.write("\n\n".join(p for p in partes if p))

    # ---- PROJETO.md --------------------------------------------------------------
    linhas = [
        f"# PROJETO PIPA VERSE — índice de tudo o que existe\n\nGerado em {agora}. Cada linha aponta para o "
        f"arquivo completo em `{MEMORIA}` (ler quando a tarefa tocar naquele assunto).\n",
    ]
    for tipo in ("user", "reference", "project"):
        grupo = [p for p in projeto if p[0] == tipo]
        if not grupo:
            continue
        linhas.append({"user": "## Quem é o Eduardo", "reference": "## Referências e ferramentas",
                       "project": "## Sistemas, conteúdo e estado do jogo"}[tipo])
        for _, nome, titulo, desc, _corpo in grupo:
            linhas.append(f"- **{titulo}** (`{nome}`) — {desc}")
        linhas.append("")
    with open(os.path.join(SAIDA, "PROJETO.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(linhas))

    # ---- CEREBRO.md --------------------------------------------------------------
    visao = ""
    for p in projeto:
        if p[1] == "pipa-verse-overview.md":
            visao = p[4]
    usuario = "\n\n".join(p[4] for p in projeto if p[0] == "user")
    with open(os.path.join(SAIDA, "CEREBRO.md"), "w", encoding="utf-8") as f:
        f.write(
            f"# CÉREBRO DO PIPA VERSE\n\nGerado em {agora}. {len(leis)} leis/correções, {len(projeto)} memórias de "
            "projeto.\n\n- `LEIS.md`: tudo o que é PROIBIDO ou OBRIGATÓRIO (ler inteiro antes de julgar)\n"
            "- `PROJETO.md`: índice de cada sistema/asset/ferramenta, com o arquivo da memória completo\n"
            "- `production/session-state/active.md`: o checkpoint da sessão atual\n\n"
            f"## O jogo\n\n{visao}\n\n## O Eduardo\n\n{usuario}\n"
        )
    return {"leis": len(leis), "projeto": len(projeto), "saida": SAIDA}


def precisa_regenerar() -> bool:
    alvo = os.path.join(SAIDA, "LEIS.md")
    if not os.path.exists(alvo):
        return True
    t = os.path.getmtime(alvo)
    fontes = glob.glob(os.path.join(MEMORIA, "*.md")) + [os.path.join(RAIZ, "CLAUDE.md")] + \
        glob.glob(os.path.join(RAIZ, "tools", "AGENTES_REGRAS_*.md"))
    return any(os.path.getmtime(p) > t for p in fontes if os.path.exists(p))


if __name__ == "__main__":
    if "--se-mudou" in sys.argv and not precisa_regenerar():
        sys.exit(0)
    r = gerar()
    print(f"Cérebro gerado: {r['leis']} leis, {r['projeto']} memórias de projeto -> {r['saida']}")
