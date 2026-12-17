"""CONTROLE DE QUALIDADE — juiz por RISCO no fim de cada resposta (hook Stop) e de cada subagente (SubagentStop).

Reengenharia 12/12/2026. Antes: todo turno com ≥1 ferramenta e todo subagente iam para `claude -p --model opus`
lendo as 1.626 linhas de LEIS.md (4.206 julgamentos em 20 dias; 103 laços até o limite de 3 bloqueios).
Agora o turno é CLASSIFICADO primeiro, sem modelo nenhum, e só o risco decide quanto se confere:

  nível 0  NADA       — conversa, ou só leitura (Read/Grep/Glob/git status…) e a resposta não afirma ter mudado nada.
  nível 1  LOCAL      — mudança pequena: confere EVIDÊNCIA no disco (arquivos existem, sintaxe .py/.json/.sh,
                        commits citados existem, afirmação de teste/build tem saída de ferramenta que a prove).
  nível 2  PROPORCIONAL — vários arquivos, Unity/Assets, Blender/GUI, delegação a agentes, ou o nível 1 achou
                        afirmação sem prova: juiz `sonnet`, lendo só as leis dos assuntos tocados.
  nível 3  RIGOROSO   — build/compilação, push, apagar, settings/hooks/permissões, ProjectSettings, segredos,
                        servidor/deploy, ou turno muito grande: juiz `opus`, LEIS.md inteiro (como antes).

Regras de economia e anti-laço:
  - subagente: no máximo nível 1 (avaliação consolidada fica no Stop da sessão principal, que sobe para nível 2
    quando houve delegação). Configurável: `subagente_nivel_max`.
  - mesma situação já julgada (mesmo pedido + mesmos eventos + mesma resposta) → reaproveita o veredito, sem modelo.
  - pedido já APROVADO e o que veio depois é só leitura → passa sem modelo.
  - no máximo `max_juiz_por_pedido` chamadas de modelo por pedido; depois disso só o nível 1.
  - `max_bloqueios_seguidos` bloqueios seguidos → libera e registra (como antes).
  - falha do juiz = "NÃO AVALIADO" visível, nunca aprovação; o nível 1 não depende de modelo e roda sempre.

Config: production/qa/controle/config.json · Histórico: vereditos.md · Métricas: metricas.jsonl (1 linha/execução).
Desligar em emergência: criar production/qa/controle/DESLIGADO (o aviso aparece em toda resposta).
"""
from __future__ import annotations

import datetime as _dt
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time

RAIZ = os.environ.get("CLAUDE_PROJECT_DIR") or os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PASTA = os.path.join(RAIZ, "production", "qa", "controle")
CONFIG_PADRAO = {
    "modelo_nivel2": "sonnet",
    "modelo_nivel3": "opus",
    "timeout_nivel2_s": 240,
    "timeout_nivel3_s": 480,
    "max_bloqueios_seguidos": 3,
    "max_juiz_por_pedido": 4,
    "subagente_nivel_max": 1,
    "nivel1_max_arquivos": 3,
    "nivel3_min_ferramentas": 80,
    "max_chars_turno_nivel2": 40000,
    "max_chars_turno_nivel3": 90000,
}
ESQUEMA = {
    "type": "object",
    "properties": {
        "aprovado": {"type": "boolean"},
        "itens": {"type": "array", "items": {"type": "object", "properties": {
            "item": {"type": "string"}, "status": {"type": "string", "enum": ["feito", "faltando", "errado", "em andamento"]},
            "prova": {"type": "string"}}, "required": ["item", "status"]}},
        "violacoes": {"type": "array", "items": {"type": "object", "properties": {
            "lei": {"type": "string"}, "o_que": {"type": "string"}}, "required": ["lei", "o_que"]}},
        "correcao": {"type": "string"},
    },
    "required": ["aprovado", "itens", "violacoes", "correcao"],
}

# ---------------------------------------------------------------- classificação (puro, testável) -----------

FERR_LEITURA = {"Read", "Grep", "Glob", "WebSearch", "WebFetch", "ToolSearch", "TaskOutput", "TaskGet", "TaskList",
                "ListMcpResourcesTool", "ReadMcpResourceTool", "ListAgents", "Skill", "TodoWrite", "TaskCreate",
                "TaskUpdate", "AskUserQuestion", "ScheduleWakeup", "Monitor", "McpTaskCheck"}
FERR_ESCRITA = {"Write", "Edit", "MultiEdit", "NotebookEdit"}
BASH_LEITURA = re.compile(
    r"^\s*(cd\s+[^;&|]+(&&|;)\s*)*(ls|dir|cat|head|tail|wc|grep|rg|find|stat|file|pwd|echo|printf|which|type|du|df|"
    r"git\s+(status|log|diff|show|branch|rev-parse|ls-files|blame|cat-file)|python(3)?\s+-c\s+[\"']import json|"
    r"sed\s+-n|awk|sort|uniq|cut|tr|date|tasklist|Get-Process|Get-ChildItem|Get-Content|Test-Path)\b")
RISCO3_BASH = re.compile(
    r"(git\s+push|git\s+reset\s+--hard|git\s+clean|git\s+rm\b|\brm\s+-[a-zA-Z]*r|Remove-Item|\brmdir\b|"
    r"BuildPipeline|WindowsSoBuild|WebOtimizar|compilar[_\w]*\.sh|-buildWindows|\.exe\b.*-batchmode|"
    r"vercel|nakama|supabase|ssh\s|scp\s|curl\s+[^|]*-X\s*(POST|PUT|DELETE)|npm\s+publish|"
    r"chmod|icacls|reg\s+add|schtasks)", re.I)
RISCO3_CAMINHO = re.compile(
    r"(\.claude[/\\](settings|hooks)|settings(\.local)?\.json$|ProjectSettings[/\\]|\.env|credential|secret|"
    r"[/\\]\.ssh[/\\]|plugins[/\\]cache[/\\])", re.I)
RISCO2_CAMINHO = re.compile(r"(Assets[/\\]|\.cs$|\.unity$|\.prefab$|\.blend$|\.glb$|\.fbx$|\.shader$)", re.I)
RISCO2_FERR = re.compile(r"^(Agent|Task|SendMessage|Workflow|mcp__blender__|mcp__windows-mcp__(Click|Type|Shortcut|Move|"
                         r"Scroll|App|MultiEdit|FileSystem|PowerShell|Process|Registry)|mcp__claude-in-chrome__"
                         r"(computer|form_input|navigate|javascript_tool|file_upload))")
AFIRMA_MUDANCA = re.compile(r"\b(corrigi|implementei|alterei|criei|apaguei|removi|commitei|integrei|apliquei|"
                            r"commit\s+[0-9a-f]{7,}|feito no Play|está pronto|ficou pronto)\b", re.I)
AFIRMA_TESTE = re.compile(r"(test(e|es|ado|ada|ados|adas)\s+(passou|passaram|aprovad|ok)|todos os testes|"
                          r"\b\d+\s+(testes|tests)\s+(passaram|passed|ok)|testei no Play|provado no Play|validad[oa] no Play|"
                          r"compil(ou|ação ok|ado com sucesso)|build\s+(ok|passou|succeeded)|\bSucceeded\b|0 error CS)", re.I)
PROVA_TESTE = re.compile(r"(passed|\bPASS\b|\bOK\b|Succeeded|0 error CS|✓|✔|\b0 failed\b|tests? ok|aprovado|"
                         r"Ran \d+ tests?)", re.I)
COMMIT_CITADO = re.compile(r"\b(?:commit|commits?)\s*\(?`?([0-9a-f]{7,40})\b|\(`?([0-9a-f]{9})`?\)", re.I)


def analisar(chamadas: list[dict], resultados: list[dict], final: str, cfg: dict) -> dict:
    """Classifica o turno. `chamadas`: [{nome, entrada}], `resultados`: [{texto, erro}]. Sem efeito colateral."""
    escritos, bash_mut, motivos3, motivos2 = [], [], [], []
    so_leitura = True
    for c in chamadas:
        nome, ent = c["nome"], c.get("entrada") or {}
        if nome in FERR_ESCRITA:
            so_leitura = False
            caminho = str(ent.get("file_path") or ent.get("notebook_path") or "")
            escritos.append(caminho)
            if RISCO3_CAMINHO.search(caminho):
                motivos3.append(f"editou {os.path.basename(caminho) or caminho} (configuração/segurança)")
            elif RISCO2_CAMINHO.search(caminho):
                motivos2.append(f"editou {os.path.basename(caminho)} (Unity/3D)")
        elif nome in ("Bash", "PowerShell", "mcp__windows-mcp__PowerShell"):
            cmd = str(ent.get("command") or "")
            if RISCO3_BASH.search(cmd):
                so_leitura = False
                motivos3.append("comando sensível: " + RISCO3_BASH.search(cmd).group(0))
            elif not BASH_LEITURA.match(cmd):
                so_leitura = False
                bash_mut.append(cmd[:120])
        elif nome in FERR_LEITURA or nome.startswith("mcp__") and re.search(r"(get_|list_|read|search|Screenshot|Snapshot|"
                                                                            r"summary|tabs_context|find|query)", nome, re.I):
            continue
        else:
            so_leitura = False
            if RISCO2_FERR.search(nome):
                motivos2.append(f"usou {nome}")
            else:
                bash_mut.append(nome)
    arquivos = sorted({e for e in escritos if e})
    if len(chamadas) >= cfg["nivel3_min_ferramentas"]:
        motivos3.append(f"turno grande ({len(chamadas)} ferramentas)")
    if len(arquivos) > cfg["nivel1_max_arquivos"]:
        motivos2.append(f"{len(arquivos)} arquivos alterados")
    if bash_mut:
        motivos2.append(f"{len(bash_mut)} comando(s) que alteram estado")
    afirma_mudanca = bool(AFIRMA_MUDANCA.search(final or ""))
    if motivos3:
        nivel = 3
    elif motivos2:
        nivel = 2
    elif not so_leitura:
        nivel = 1
    elif afirma_mudanca:
        nivel = 1  # só leu, mas diz que mudou: confere a afirmação
    else:
        nivel = 0
    return {"nivel": nivel, "arquivos": arquivos, "motivos": motivos3 or motivos2, "so_leitura": so_leitura,
            "afirma_mudanca": afirma_mudanca, "n_ferr": len(chamadas)}


def checar_sintaxe(caminho: str) -> str | None:
    """Erro de sintaxe objetivo, ou None. Tipos sem checador local retornam None (e são declarados à parte)."""
    ext = os.path.splitext(caminho)[1].lower()
    try:
        if ext == ".py":
            with open(caminho, encoding="utf-8", errors="replace") as f:
                compile(f.read(), caminho, "exec")
        elif ext == ".json":
            with open(caminho, encoding="utf-8-sig") as f:
                json.load(f)
        elif ext == ".sh":
            bash = shutil.which("bash")
            if bash:
                p = subprocess.run([bash, "-n", caminho], capture_output=True, text=True, timeout=15)
                if p.returncode != 0:
                    return (p.stderr or "bash -n falhou").strip()[:300]
    except SyntaxError as e:
        return f"linha {e.lineno}: {e.msg}"
    except ValueError as e:
        return str(e)[:300]
    except (OSError, subprocess.SubprocessError):
        return None
    return None


SINTAXE_CONHECIDA = {".py", ".json", ".sh"}


def nivel1(analise: dict, resultados: list[dict], final: str, raiz: str) -> dict:
    """Conferência local por evidência. Devolve {bloqueios, suspeitas, conferido, nao_conferido}."""
    bloqueios, suspeitas, conferido, nao_conferido = [], [], [], []
    for caminho in analise["arquivos"]:
        p = caminho if os.path.isabs(caminho) else os.path.join(raiz, caminho)
        nome = os.path.basename(caminho)
        if not os.path.exists(p):
            suspeitas.append(f"{nome} foi escrito no turno e não existe mais no disco")
            continue
        ext = os.path.splitext(p)[1].lower()
        if ext in SINTAXE_CONHECIDA:
            erro = checar_sintaxe(p)
            if erro:
                bloqueios.append(f"erro de sintaxe em {caminho}: {erro}")
            else:
                conferido.append(f"sintaxe {nome}")
        else:
            nao_conferido.append(f"sintaxe {nome} ({ext or 'sem extensão'}: sem checador local)")
    for m in COMMIT_CITADO.finditer(final or ""):
        h = m.group(1) or m.group(2)
        try:
            ok = subprocess.run(["git", "cat-file", "-e", h + "^{commit}"], cwd=raiz, capture_output=True,
                                timeout=10).returncode == 0
        except (OSError, subprocess.SubprocessError):
            nao_conferido.append(f"commit {h} (git indisponível)")
            continue
        if ok:
            conferido.append(f"commit {h}")
        else:
            bloqueios.append(f"a resposta cita o commit {h}, que não existe no repositório")
    if AFIRMA_TESTE.search(final or ""):
        if any(PROVA_TESTE.search(r.get("texto") or "") for r in resultados if not r.get("erro")):
            conferido.append("afirmação de teste/build tem saída de ferramenta compatível")
        else:
            suspeitas.append("a resposta afirma teste/build/Play aprovado, mas nenhuma saída de ferramenta do turno mostra isso")
    if analise["so_leitura"] and analise["afirma_mudanca"]:
        suspeitas.append("a resposta afirma ter mudado/criado algo, mas o turno só leu arquivos")
    return {"bloqueios": bloqueios, "suspeitas": suspeitas, "conferido": conferido, "nao_conferido": nao_conferido}


def assinatura(pedido: str, eventos: list[str], final: str) -> str:
    h = hashlib.sha256()
    for parte in (pedido, str(len(eventos)), "\n".join(eventos[-5:]), final):
        h.update(parte.encode("utf-8", "replace"))
    return h.hexdigest()[:20]


# ---------------------------------------------------------------- utilidades --------------------------------

def saida(obj: dict) -> None:
    sys.stdout.buffer.write(json.dumps(obj, ensure_ascii=False).encode("utf-8"))
    sys.stdout.flush()
    sys.exit(0)


def config() -> dict:
    c = dict(CONFIG_PADRAO)
    try:
        with open(os.path.join(PASTA, "config.json"), encoding="utf-8") as f:
            c.update(json.load(f))
    except (OSError, ValueError):
        pass
    return c


def registrar(linha: str) -> None:
    os.makedirs(PASTA, exist_ok=True)
    with open(os.path.join(PASTA, "vereditos.md"), "a", encoding="utf-8") as f:
        f.write(linha.rstrip() + "\n\n")


def metrica(**kw) -> None:
    try:
        os.makedirs(PASTA, exist_ok=True)
        kw["quando"] = _dt.datetime.now().isoformat(timespec="seconds")
        with open(os.path.join(PASTA, "metricas.jsonl"), "a", encoding="utf-8") as f:
            f.write(json.dumps(kw, ensure_ascii=False) + "\n")
    except OSError:
        pass


def texto_de(conteudo) -> str:
    if isinstance(conteudo, str):
        return conteudo
    partes = []
    for b in conteudo or []:
        if not isinstance(b, dict):
            continue
        if b.get("type") == "text":
            partes.append(b.get("text", ""))
        elif b.get("type") == "image":
            partes.append("[imagem anexada]")
    return "\n".join(partes)


def curto(s, n: int) -> str:
    s = s if isinstance(s, str) else json.dumps(s, ensure_ascii=False)
    return s if len(s) <= n else s[: n // 2] + f" …[{len(s) - n} chars cortados]… " + s[-n // 2:]


def eh_pedido_humano(d: dict) -> bool:
    if d.get("type") != "user" or d.get("isMeta"):
        return False
    origem = d.get("origin") or {}
    if isinstance(origem, dict) and origem.get("kind") == "human":
        return True
    c = (d.get("message") or {}).get("content")
    if isinstance(c, list) and any(isinstance(b, dict) and b.get("type") == "tool_result" for b in c):
        return False
    return d.get("turnOrigin") == "human"


def ler_turno(caminho: str, subagente: bool) -> dict:
    """Pedidos (até 6), eventos resumidos, chamadas/resultados estruturados e a resposta final do turno."""
    linhas = []
    with open(caminho, encoding="utf-8", errors="replace") as f:
        for l in f:
            try:
                d = json.loads(l)
            except ValueError:
                continue
            if d.get("type") in ("user", "assistant"):
                linhas.append(d)
    if subagente:  # subagente: o "pedido" é o briefing (primeira mensagem)
        idx = [i for i, d in enumerate(linhas) if d.get("type") == "user"
               and not any(isinstance(b, dict) and b.get("type") == "tool_result"
                           for b in ((d.get("message") or {}).get("content") or []) if isinstance(b, dict))][:1]
    else:
        idx = [i for i, d in enumerate(linhas) if eh_pedido_humano(d)]
    vazio = {"pedidos": [], "eventos": [], "chamadas": [], "resultados": [], "final": ""}
    if not idx:
        return vazio
    pedidos = [texto_de((linhas[i].get("message") or {}).get("content")) for i in idx[-6:]]
    eventos, chamadas, resultados, final = [], [], [], ""
    for d in linhas[idx[-1] + 1:]:
        cont = (d.get("message") or {}).get("content")
        for b in cont if isinstance(cont, list) else []:
            if not isinstance(b, dict):
                continue
            t = b.get("type")
            if d.get("type") == "assistant" and t == "text" and b.get("text", "").strip():
                final = b["text"]
                eventos.append("CLAUDE DISSE: " + curto(b["text"], 1500))
            elif t == "tool_use":
                chamadas.append({"nome": b.get("name") or "", "entrada": b.get("input") or {}})
                eventos.append(f"FERRAMENTA {b.get('name')}: " + curto(json.dumps(b.get("input"), ensure_ascii=False), 1200))
            elif t == "tool_result":
                r = b.get("content")
                r = texto_de(r) if isinstance(r, list) else str(r)
                resultados.append({"texto": r[-4000:], "erro": bool(b.get("is_error"))})
                eventos.append(("ERRO " if b.get("is_error") else "RESULTADO ") + curto(r, 900))
        if d.get("type") == "user" and isinstance(cont, str):
            eventos.append("MENSAGEM DO SISTEMA/HOOK: " + curto(cont, 800))
    return {"pedidos": pedidos, "eventos": eventos, "chamadas": chamadas, "resultados": resultados, "final": final}


# ---------------------------------------------------------------- estado por sessão/agente ------------------

def estado(chave: str, novo: dict | None = None) -> dict:
    caminho = os.path.join(PASTA, ".estado_juiz.json")
    try:
        with open(caminho, encoding="utf-8") as f:
            tudo = json.load(f)
    except (OSError, ValueError):
        tudo = {}
    if novo is not None:
        tudo[chave] = novo
        # mantém só as 300 chaves mais recentes
        if len(tudo) > 300:
            for k in sorted(tudo, key=lambda k: tudo[k].get("t", 0))[: len(tudo) - 300]:
                tudo.pop(k, None)
        os.makedirs(PASTA, exist_ok=True)
        tmp = caminho + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump(tudo, f, ensure_ascii=False)
        os.replace(tmp, caminho)
    return tudo.get(chave, {})


# ---------------------------------------------------------------- juiz com modelo --------------------------

def chamar_juiz(cfg: dict, nivel: int, turno: dict, subagente: bool, local: dict, anterior: dict) -> dict:
    cap = cfg["max_chars_turno_nivel3" if nivel == 3 else "max_chars_turno_nivel2"]
    corpo = "\n".join(turno["eventos"])
    if len(corpo) > cap:
        corpo = corpo[: cap // 3] + "\n…[meio do turno cortado por tamanho]…\n" + corpo[-2 * cap // 3:]
    quem = "um SUBAGENTE (o pedido é o briefing que ele recebeu)" if subagente else "o Claude (sessão principal)"
    leitura = ("Leia .claude/cerebro/LEIS.md INTEIRO e .claude/cerebro/PROJETO.md." if nivel == 3 else
               "NÃO leia LEIS.md inteiro: use Grep em .claude/cerebro/LEIS.md só pelos assuntos que o turno tocou "
               "(ex.: Unity, trava, Play, Blender, biomecânica, commit, build) e abra só essas seções.")
    previa = ""
    if anterior.get("correcao") and anterior.get("pedido") == turno["assin_pedido"]:
        previa = ("\n=== JULGAMENTO ANTERIOR DESTE MESMO PEDIDO (confira se a correção foi feita) ===\n"
                  + curto(anterior["correcao"], 2000) + "\n")
    prompt = (
        f"Julgue o trabalho de {quem} no Pipa Verse. Nível de risco {nivel} "
        f"({'rigoroso' if nivel == 3 else 'proporcional'}).\n{leitura} Confira no repositório o que precisar.\n\n"
        "=== PEDIDOS DO EDUARDO (o último é o atual) ===\n"
        + "\n---\n".join(curto(p, 6000) for p in turno["pedidos"])
        + "\n\n=== CONFERÊNCIA LOCAL JÁ FEITA (não repita) ===\n"
        + "Conferido: " + ("; ".join(local["conferido"]) or "nada") + "\n"
        + "Não conferido localmente: " + ("; ".join(local["nao_conferido"]) or "nada") + "\n"
        + "Suspeitas a verificar: " + ("; ".join(local["suspeitas"]) or "nenhuma") + "\n"
        + previa
        + "\n=== O QUE FOI FEITO NO TURNO ===\n" + corpo
        + "\n\n=== RESPOSTA FINAL QUE VAI PARA O EDUARDO ===\n" + curto(turno["final"], 8000)
    )
    with open(os.path.join(RAIZ, ".claude", "agents", "controle-qualidade.md"), encoding="utf-8") as f:
        sistema = re.sub(r"^---.*?---\s*", "", f.read(), flags=re.S)
    memoria = os.path.join(os.path.expanduser("~"), ".claude", "projects", "D--Pipa-Verse-Pipa-Verse", "memory")
    modelo = cfg["modelo_nivel3" if nivel == 3 else "modelo_nivel2"]
    cmd = [
        shutil.which("claude") or "claude", "-p", "--model", modelo, "--output-format", "json",
        "--json-schema", json.dumps(ESQUEMA), "--append-system-prompt", sistema,
        "--allowedTools", "Read,Grep,Glob", "--disallowedTools", "Bash,Write,Edit,NotebookEdit,Agent,PowerShell",
        "--add-dir", memoria, "--no-session-persistence",
        "--settings", json.dumps({"disableAllHooks": True}),
    ]
    amb = dict(os.environ, CQ_JUIZ="1")
    p = subprocess.run(cmd, input=prompt, capture_output=True, text=True, encoding="utf-8", errors="replace",
                       cwd=RAIZ, env=amb, timeout=cfg["timeout_nivel3_s" if nivel == 3 else "timeout_nivel2_s"])
    if p.returncode != 0:
        raise RuntimeError(f"claude -p saiu com {p.returncode}: {curto(p.stderr or p.stdout, 400)}")
    r = json.loads(p.stdout)
    if isinstance(r, dict) and isinstance(r.get("structured_output"), dict):
        return r["structured_output"]
    txt = r.get("result", "") if isinstance(r, dict) else ""
    m = re.search(r"\{.*\}", txt, re.S)
    if not m:
        raise RuntimeError("juiz não devolveu JSON: " + curto(txt, 300))
    return json.loads(m.group(0))


# ---------------------------------------------------------------- principal --------------------------------

def main() -> None:
    if os.environ.get("CQ_JUIZ"):
        sys.exit(0)  # o próprio juiz não é julgado (evita laço)
    t0 = time.monotonic()
    try:
        entrada = json.loads(sys.stdin.buffer.read().decode("utf-8", errors="replace") or "{}")
    except ValueError:
        entrada = {}
    evento = entrada.get("hook_event_name", "Stop")
    subagente = evento == "SubagentStop"
    cfg = config()
    hora = _dt.datetime.now().strftime("%d/%m %H:%M")
    if os.path.exists(os.path.join(PASTA, "DESLIGADO")):
        saida({"systemMessage": "⚠ CONTROLE DE QUALIDADE DESLIGADO (production/qa/controle/DESLIGADO existe) — NÃO AVALIADO"})

    caminho = (entrada.get("agent_transcript_path") if subagente else None) or entrada.get("transcript_path") or ""
    chave = (entrada.get("session_id") or "?") + ":" + (entrada.get("agent_id") or "principal")
    if not os.path.exists(caminho):
        saida({"systemMessage": f"CQ NÃO AVALIADO: transcript não encontrado ({caminho or 'vazio'})"})
    turno = ler_turno(caminho, subagente)
    if not turno["pedidos"]:
        saida({"systemMessage": "CQ NÃO AVALIADO: nenhum pedido encontrado no transcript"})

    analise = analisar(turno["chamadas"], turno["resultados"], turno["final"], cfg)
    nivel = analise["nivel"]
    if subagente:
        nivel = min(nivel, cfg["subagente_nivel_max"])
    turno["assin_pedido"] = hashlib.sha256(turno["pedidos"][-1].encode("utf-8", "replace")).hexdigest()[:16]
    assin = assinatura(turno["pedidos"][-1], turno["eventos"], turno["final"])
    ant = estado(chave)
    mesmo_pedido = ant.get("pedido") == turno["assin_pedido"]

    def fim(resultado: str, obj: dict | None, linha: str = "", **extra) -> None:
        bloqueios = (ant.get("bloqueios", 0) + 1) if resultado == "reprovado" else 0
        juizes = (ant.get("juizes", 0) if mesmo_pedido else 0) + (1 if extra.get("modelo") else 0)
        estado(chave, {"pedido": turno["assin_pedido"], "assin": assin, "resultado": resultado, "t": time.time(),
                       "bloqueios": bloqueios, "juizes": juizes, "n_eventos": len(turno["eventos"]),
                       "n_chamadas": len(turno["chamadas"]),
                       "correcao": (obj or {}).get("reason", "") if resultado == "reprovado" else ""})
        metrica(chave=chave, evento=evento, nivel=nivel, resultado=resultado, ms=int((time.monotonic() - t0) * 1000),
                n_ferr=analise["n_ferr"], **extra)
        if linha:
            registrar(f"**{hora}** `{chave}` — nível {nivel} — {linha}")
        if obj:
            saida(obj)
        sys.exit(0)

    # nível 0: nada a conferir
    if nivel == 0:
        fim("nada", None)

    # mesma situação já julgada: reaproveita, sem modelo
    if ant.get("assin") == assin:
        if ant.get("resultado") == "reprovado" and ant.get("correcao"):
            if ant.get("bloqueios", 0) >= cfg["max_bloqueios_seguidos"]:
                fim("liberado", {"systemMessage": f"⚠ CQ: {cfg['max_bloqueios_seguidos']} reprovações seguidas sem "
                                 "mudança — liberado para o Eduardo decidir. Veja production/qa/controle/vereditos.md"},
                    f"LIBERADO após {cfg['max_bloqueios_seguidos']} reprovações seguidas (anti-laço)")
            fim("reprovado", {"decision": "block", "reason": ant["correcao"],
                              "systemMessage": "✖ CQ: nada mudou desde a reprovação anterior"}, reaproveitado=True)
        fim(ant.get("resultado", "aprovado"), None, reaproveitado=True)

    # pedido já aprovado e, desde aquele julgamento, só houve leitura: passa sem julgar de novo
    if mesmo_pedido and ant.get("resultado") in ("aprovado", "local_ok"):
        novas = turno["chamadas"][ant.get("n_chamadas", len(turno["chamadas"])):]
        if analisar(novas, [], "", cfg)["so_leitura"]:
            fim(ant["resultado"], None, reaproveitado=True)

    if ant.get("bloqueios", 0) >= cfg["max_bloqueios_seguidos"] and mesmo_pedido:
        fim("liberado", {"systemMessage": f"⚠ CQ: {cfg['max_bloqueios_seguidos']} reprovações seguidas — liberado para "
                         "o Eduardo decidir. Veja production/qa/controle/vereditos.md"},
            f"LIBERADO após {cfg['max_bloqueios_seguidos']} reprovações seguidas (anti-laço)")

    # nível 1: conferência local, sempre (barata e sem modelo)
    local = nivel1(analise, turno["resultados"], turno["final"], RAIZ)
    nc = ("; não conferido: " + ", ".join(local["nao_conferido"])) if local["nao_conferido"] else ""
    if local["bloqueios"]:
        motivo = ("CONTROLE DE QUALIDADE (conferência local) achou problema objetivo. Corrija agora:\n- "
                  + "\n- ".join(local["bloqueios"]))
        fim("reprovado", {"decision": "block", "reason": motivo,
                          "systemMessage": "✖ CQ local: " + curto("; ".join(local["bloqueios"]), 300)},
            "REPROVADO (local). " + "; ".join(local["bloqueios"]))
    if local["suspeitas"] and nivel < 2:
        nivel = 2  # afirmação sem prova: sobe para o juiz proporcional
        if subagente:
            fim("nao_avaliado", {"systemMessage": "⚠ CQ subagente: " + curto("; ".join(local["suspeitas"]), 300)
                                 + " — a sessão principal confere no fim"}, "SUSPEITA (subagente): " + "; ".join(local["suspeitas"]))
    if nivel == 1:
        fim("local_ok", {"systemMessage": f"✔ CQ nível 1 (local): {len(local['conferido'])} conferências{nc}"})

    # níveis 2/3: juiz com modelo, com teto por pedido
    if mesmo_pedido and ant.get("juizes", 0) >= cfg["max_juiz_por_pedido"]:
        fim("nao_avaliado", {"systemMessage": f"⚠ CQ: teto de {cfg['max_juiz_por_pedido']} julgamentos por pedido atingido — "
                             f"só conferência local feita ({len(local['conferido'])} itens){nc}. NÃO AVALIADO pelo juiz."},
            "NÃO AVALIADO: teto de julgamentos por pedido")
    try:
        subprocess.run([sys.executable, os.path.join(RAIZ, "tools", "cerebro", "gerar_cerebro.py"), "--se-mudou"],
                       cwd=RAIZ, capture_output=True, timeout=60)
    except (OSError, subprocess.SubprocessError):
        pass  # cérebro desatualizado não impede o julgamento; o juiz lê o que existe
    try:
        v = chamar_juiz(cfg, nivel, turno, subagente, local, ant)
    except Exception as e:  # noqa: BLE001 — qualquer falha vira NÃO AVALIADO visível, nunca aprovação
        fim("nao_avaliado", {"systemMessage": f"⚠ CQ nível {nivel} NÃO AVALIADO (juiz falhou): {curto(str(e), 300)}"},
            f"NÃO AVALIADO: {curto(str(e), 400)}", modelo=True)

    itens = v.get("itens") or []
    resumo_itens = "; ".join(f"{i.get('item')}: {i.get('status')}" for i in itens)
    viol = "; ".join(f"[{x.get('lei')}] {x.get('o_que')}" for x in (v.get("violacoes") or []))
    motivo_n = "; ".join(analise["motivos"]) or "afirmação sem prova"
    if v.get("aprovado"):
        fim("aprovado", {"systemMessage": f"✔ CQ nível {nivel} aprovado ({len(itens)} itens; motivo do nível: {motivo_n})"},
            f"APROVADO ({motivo_n}). {resumo_itens}", modelo=True)
    motivo = ("CONTROLE DE QUALIDADE REPROVOU este trabalho. Corrija AGORA, sem perguntar, e só termine quando "
              "tudo estiver feito e provado.\n"
              + (f"Itens: {resumo_itens}\n" if resumo_itens else "")
              + (f"Violações: {viol}\n" if viol else "")
              + f"O que fazer: {v.get('correcao')}")
    fim("reprovado", {"decision": "block", "reason": motivo,
                      "systemMessage": "✖ CQ reprovou — o Claude vai corrigir: " + curto(viol or v.get("correcao", ""), 300)},
        f"REPROVADO ({motivo_n}). Itens: {resumo_itens}\nViolações: {viol}\nCorreção: {v.get('correcao')}", modelo=True)


if __name__ == "__main__":
    main()
