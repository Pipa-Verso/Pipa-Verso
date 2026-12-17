"""plugins_ajuste — aplica e confere os ajustes da reengenharia (12/12/2026) nos hooks dos plugins instalados.

Os plugins vivem em ~/.claude/plugins/cache/<marketplace>/<plugin>/<versão>/. Claude Code não permite desligar
um hook isolado de um plugin sem desligar o plugin inteiro (e perder suas skills/agentes), então o ajuste é feito
no hooks.json do próprio plugin. Uma ATUALIZAÇÃO de plugin cria uma pasta de versão nova e desfaz o ajuste:
por isso o session-start.sh do projeto roda `--conferir --curto` e avisa quando algo voltou.

Uso:
  python tools/claude/plugins_ajuste.py --conferir          # relatório; exit 1 se algo pendente/não avaliado
  python tools/claude/plugins_ajuste.py --conferir --curto  # só imprime se houver pendência (para o SessionStart)
  python tools/claude/plugins_ajuste.py --aplicar           # idempotente; guarda o original na 1ª vez

Estados por ajuste: APLICADO · PENDENTE · NÃO AVALIADO (plugin ausente/desligado ou âncora mudou de versão).
"""
from __future__ import annotations

import argparse
import json
import os
import shutil
import sys

CL = os.path.join(os.path.expanduser("~"), ".claude")
BACKUP = os.path.join(CL, "backups", "plugins_ajuste")
AQUI = os.path.dirname(os.path.abspath(__file__))

# (plugin, tipo, dados, por quê)
AJUSTES = [
    ("godmode", "remover_evento", ["SessionStart", "UserPromptSubmit"],
     "injetava 'invoque uma skill antes de QUALQUER resposta' em toda sessão e todo pedido; as skills continuam "
     "disponíveis e são escolhidas pela descrição (roteamento do CLAUDE.md)"),
    ("operator-kit", "remover_comando", ["snapshot_rollback_gate.py"],
     "só lembrete de checklist em comando destrutivo; duplicado pelo operation_guard_portable (que bloqueia) e "
     "pelo deny do settings.json"),
    ("operator-kit", "remover_comando", ["fact_force_gate.py"],
     "aviso 'estabeleça 3 fatos' na 1ª edição de cada arquivo e no 1º comando destrutivo; burocracia por arquivo, "
     "não é barreira (só avisa) e repete o operation_guard"),
    ("operator-kit", "remover_comando", ["autoprompt_resume.py"],
     "3º mecanismo de continuidade no Stop; procura docs/plans/execution/00-STATE.md, que não existe aqui; a "
     "continuidade fica com active.md (CLAUDE.md) + handoff do continuity-kit"),
    ("claude-dev-kit", "remover_comando", ["secret_scan_on_write.py"],
     "cópia do secret_scan_on_write do operator-kit (mesmo código), que continua ativo"),
    ("continuity-kit", "trocar_comando", ["handoff_guard.py", "handoff_sem_bloqueio.py"],
     "handoff_guard bloqueava todo 1º Stop pedindo /pre-clear e tentava checkpoint git de ~20 s que nunca gravou; "
     "o invólucro grava o handoff automático sem bloquear e sem checkpoint"),
    ("lane-kit", "remendo_texto", ["hooks/_lane_io.py",
     "            except (FileExistsError, PermissionError) as exc:\n                if time.monotonic() > deadline:",
     "            except (FileExistsError, PermissionError) as exc:\n"
     "                try:  # plugins_ajuste: trava órfã (>30 s) de processo que morreu — mesmo padrão do lane_register\n"
     "                    if time.time() - os.stat(self.path).st_mtime > 30:\n"
     "                        os.rmdir(self.path)\n"
     "                        continue\n"
     "                except OSError:\n"
     "                    pass\n"
     "                if time.monotonic() > deadline:"],
     "trava .registry.lock órfã de 10/12 deixou todo heartbeat 2,3 s mais lento e o registro de sessões parado "
     "por 3 dias (lane_git_guard cego para as outras sessões)"),
]


def raiz_plugin(nome: str) -> str | None:
    try:
        with open(os.path.join(CL, "plugins", "installed_plugins.json"), encoding="utf-8") as f:
            inst = json.load(f)["plugins"]
        with open(os.path.join(CL, "settings.json"), encoding="utf-8") as f:
            ativos = json.load(f).get("enabledPlugins", {})
    except (OSError, ValueError, KeyError):
        return None
    for chave, lst in inst.items():
        if chave.split("@")[0] == nome and lst and ativos.get(chave, True):
            return lst[0]["installPath"]
    return None


def guardar_original(raiz: str, rel: str) -> None:
    destino = os.path.join(BACKUP, os.path.relpath(raiz, os.path.join(CL, "plugins", "cache")), rel)
    if not os.path.exists(destino):
        os.makedirs(os.path.dirname(destino), exist_ok=True)
        shutil.copy2(os.path.join(raiz, rel), destino)


def ler_json(p):
    with open(p, encoding="utf-8") as f:
        return json.load(f)


def gravar_json(p, d):
    tmp = p + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(d, f, ensure_ascii=False, indent=2)
        f.write("\n")
    os.replace(tmp, p)


def comandos(d):
    for ev, grupos in d.get("hooks", {}).items():
        for g in grupos:
            for h in g.get("hooks", []):
                yield ev, h.get("command", "")


def avaliar(aj, aplicar: bool) -> tuple[str, str]:
    plugin, tipo, dados, _ = aj
    raiz = raiz_plugin(plugin)
    if not raiz:
        return "NÃO AVALIADO", "plugin ausente ou desligado"
    if tipo == "remendo_texto":
        rel, antes, depois = dados
        p = os.path.join(raiz, rel)
        try:
            with open(p, encoding="utf-8") as f:
                txt = f.read()
        except OSError as e:
            return "NÃO AVALIADO", f"não li {rel}: {e}"
        if depois in txt:
            return "APLICADO", rel
        if antes not in txt:
            return "NÃO AVALIADO", f"âncora não encontrada em {rel} (versão nova do plugin?)"
        if not aplicar:
            return "PENDENTE", rel
        guardar_original(raiz, rel)
        with open(p, "w", encoding="utf-8", newline="") as f:
            f.write(txt.replace(antes, depois, 1))
        return "APLICADO", rel + " (agora)"

    hj = os.path.join(raiz, "hooks", "hooks.json")
    try:
        d = ler_json(hj)
    except (OSError, ValueError) as e:
        return "NÃO AVALIADO", f"hooks.json ilegível: {e}"
    if tipo == "remover_evento":
        presentes = [ev for ev in dados if ev in d.get("hooks", {})]
        if not presentes:
            return "APLICADO", "eventos " + ", ".join(dados) + " ausentes"
        if not aplicar:
            return "PENDENTE", "eventos ainda registrados: " + ", ".join(presentes)
        guardar_original(raiz, os.path.join("hooks", "hooks.json"))
        for ev in presentes:
            d["hooks"].pop(ev)
        gravar_json(hj, d)
        return "APLICADO", "removidos: " + ", ".join(presentes) + " (agora)"
    if tipo == "remover_comando":
        alvo = dados[0]
        if not any(alvo in c for _, c in comandos(d)):
            return "APLICADO", f"{alvo} fora do hooks.json"
        if not aplicar:
            return "PENDENTE", f"{alvo} ainda registrado"
        guardar_original(raiz, os.path.join("hooks", "hooks.json"))
        for ev in list(d.get("hooks", {})):
            grupos = []
            for g in d["hooks"][ev]:
                g["hooks"] = [h for h in g.get("hooks", []) if alvo not in h.get("command", "")]
                if g["hooks"]:
                    grupos.append(g)
            if grupos:
                d["hooks"][ev] = grupos
            else:
                d["hooks"].pop(ev)
        gravar_json(hj, d)
        return "APLICADO", f"{alvo} removido (agora)"
    if tipo == "trocar_comando":
        velho, novo = dados
        fonte = os.path.join(AQUI, novo)
        destino = os.path.join(raiz, "hooks", novo)
        copia_ok = os.path.exists(destino) and open(fonte, "rb").read() == open(destino, "rb").read()
        tem_velho = any(velho in c for _, c in comandos(d))
        if not tem_velho and copia_ok:
            return "APLICADO", f"{velho} → {novo}"
        if not aplicar:
            return "PENDENTE", (f"{velho} ainda registrado" if tem_velho else f"{novo} desatualizado no plugin")
        guardar_original(raiz, os.path.join("hooks", "hooks.json"))
        shutil.copy2(fonte, destino)
        for ev, grupos in d.get("hooks", {}).items():
            for g in grupos:
                for h in g.get("hooks", []):
                    h["command"] = h.get("command", "").replace(velho, novo)
        gravar_json(hj, d)
        return "APLICADO", f"{velho} → {novo} (agora)"
    return "NÃO AVALIADO", f"tipo desconhecido {tipo}"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--aplicar", action="store_true")
    ap.add_argument("--conferir", action="store_true")
    ap.add_argument("--curto", action="store_true")
    a = ap.parse_args()
    for s in (sys.stdout, sys.stderr):
        try:
            s.reconfigure(encoding="utf-8")
        except (AttributeError, ValueError):
            pass
    linhas, ruins = [], 0
    for aj in AJUSTES:
        estado, detalhe = avaliar(aj, aplicar=a.aplicar)
        if estado != "APLICADO":
            ruins += 1
        linhas.append(f"[{estado}] {aj[0]}: {detalhe}" + ("" if a.curto else f"\n      por quê: {aj[3]}"))
    if a.curto:
        if ruins:
            print(f"⚠ plugins_ajuste: {ruins} ajuste(s) da reengenharia não estão ativos (atualização de plugin?). "
                  "Rode: python tools/claude/plugins_ajuste.py --aplicar")
            print("\n".join(l for l in linhas if not l.startswith("[APLICADO]")))
    else:
        print("\n".join(linhas))
        print(f"\n{len(AJUSTES) - ruins}/{len(AJUSTES)} aplicados")
    return 1 if ruins else 0


if __name__ == "__main__":
    sys.exit(main())
