"""Testes de integração do ambiente Claude Code do Pipa Verse (reengenharia 12/12/2026).

Rodar:  python -m unittest discover -s tests/integration/ambiente_claude -p "*_test.py" -v

Leem a configuração REAL (settings do projeto + plugins ativos em ~/.claude/plugins/cache) e rodam os hooks de
verdade, cada um com stdin JSON como o Claude Code manda. O que escreve em disco usa CLAUDE_PROJECT_DIR numa pasta
temporária (handoff, lanes), nunca o projeto. Plugin ausente = teste pulado com o motivo (nunca passa em silêncio).
"""
import glob
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
import unittest

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CL = os.path.join(os.path.expanduser("~"), ".claude")
HOOKS = os.path.join(RAIZ, ".claude", "hooks")
BASH = shutil.which("bash")


def lj(p):
    with open(p, encoding="utf-8") as f:
        return json.load(f)


def lt(p):
    with open(p, encoding="utf-8") as f:
        return f.read()


def plugins_ativos():
    inst = lj(os.path.join(CL, "plugins", "installed_plugins.json"))["plugins"]
    ativos = lj(os.path.join(CL, "settings.json")).get("enabledPlugins", {})
    return {k.split("@")[0]: l[0]["installPath"] for k, l in inst.items() if l and ativos.get(k, True)}


def registros():
    """[(fonte, evento, matcher, comando, raiz_plugin)] de projeto + plugins ativos."""
    out = []
    proj = lj(os.path.join(RAIZ, ".claude", "settings.json"))
    for ev, gs in proj.get("hooks", {}).items():
        for g in gs:
            for h in g.get("hooks", []):
                out.append(("projeto", ev, g.get("matcher", ""), h["command"], None))
    for nome, raiz in plugins_ativos().items():
        hj = os.path.join(raiz, "hooks", "hooks.json")
        if os.path.exists(hj):
            for ev, gs in lj(hj).get("hooks", {}).items():
                for g in gs:
                    for h in g.get("hooks", []):
                        out.append((nome, ev, g.get("matcher", ""), h["command"], raiz))
    return out


def rodar_cmd(cmd, payload, raiz_plugin=None, proj=RAIZ, env_extra=None):
    amb = dict(os.environ, CLAUDE_PROJECT_DIR=proj)
    if raiz_plugin:
        amb["CLAUDE_PLUGIN_ROOT"] = raiz_plugin
    amb.update(env_extra or {})
    t = time.perf_counter()
    p = subprocess.run([BASH, "-c", cmd], input=json.dumps(payload), capture_output=True, text=True,
                       encoding="utf-8", errors="replace", env=amb, cwd=proj, timeout=60)
    return p, time.perf_counter() - t


class ConfiguracaoTest(unittest.TestCase):
    def test_ambiente_settings_json_valido_e_deny_preservado(self):
        d = lj(os.path.join(RAIZ, ".claude", "settings.json"))
        deny = d["permissions"]["deny"]
        for regra in ("Bash(rm -rf *)", "Bash(git push --force*)", "Bash(git reset --hard*)", "Read(**/.env*)"):
            self.assertIn(regra, deny)
        self.assertEqual(d["env"]["HPP_POLICY_MODE"], "enforce")

    def test_ambiente_scripts_registrados_existem_e_compilam(self):
        for fonte, ev, m, cmd, raiz in registros():
            for alvo in re.findall(r'"\$\{?CLAUDE_(?:PROJECT_DIR|PLUGIN_ROOT)\}?/([^"]+)"', cmd):
                base = raiz if "PLUGIN_ROOT" in cmd.split(alvo)[0][-30:] else RAIZ
                caminho = os.path.join(base, alvo)
                self.assertTrue(os.path.exists(caminho), f"{fonte}/{ev}: {caminho} não existe")
                if caminho.endswith(".py"):
                    compile(lt(caminho), caminho, "exec")
                elif caminho.endswith(".sh") and BASH:
                    r = subprocess.run([BASH, "-n", caminho], capture_output=True, text=True)
                    self.assertEqual(r.returncode, 0, f"{caminho}: {r.stderr}")

    def test_ambiente_sem_hook_duplicado_no_mesmo_evento(self):
        vistos = {}
        for fonte, ev, m, cmd, raiz in registros():
            nome = (re.findall(r"([\w\-]+\.(?:py|sh))", cmd) or [cmd])[-1]
            chave = (ev, nome)
            self.assertNotIn(chave, vistos, f"{nome} registrado 2x em {ev}: {vistos.get(chave)} e {fonte}")
            vistos[chave] = fonte

    def test_ambiente_removidos_nao_voltaram(self):
        cmds = " ".join(c for _, _, _, c, _ in registros())
        for nome in ("snapshot_rollback_gate.py", "fact_force_gate.py", "autoprompt_resume.py", "detect-gaps.sh",
                     "handoff_guard.py", "prompt-nudge"):
            self.assertNotIn(nome, cmds)

    def test_ambiente_plugins_ajuste_tudo_aplicado(self):
        r = subprocess.run([sys.executable, os.path.join(RAIZ, "tools", "claude", "plugins_ajuste.py"), "--conferir"],
                           capture_output=True, text=True, encoding="utf-8", errors="replace")
        self.assertEqual(r.returncode, 0, r.stdout)


class ProtecoesTest(unittest.TestCase):
    def setUp(self):
        self.pl = plugins_ativos()

    def test_operation_guard_enforce_bloqueia_push_force(self):
        if "operator-kit" not in self.pl:
            self.skipTest("operator-kit não está ativo — proteção NÃO AVALIADA")
        script = os.path.join(self.pl["operator-kit"], "hooks", "operation_guard_portable.py")
        pay = {"tool_name": "Bash", "tool_input": {"command": "git push --force origin main"}, "hook_event_name": "PreToolUse"}
        r = subprocess.run([sys.executable, script], input=json.dumps(pay), capture_output=True, text=True,
                           env=dict(os.environ, HPP_POLICY_MODE="enforce"))
        self.assertEqual(r.returncode, 2, "enforce tem de sair com 2 (bloqueio)")
        r2 = subprocess.run([sys.executable, script], input=json.dumps(dict(pay, tool_input={"command": "git status"})),
                            capture_output=True, text=True, env=dict(os.environ, HPP_POLICY_MODE="enforce"))
        self.assertEqual(r2.returncode, 0)

    def test_secret_scan_continua_ativo_uma_vez(self):
        n = sum("secret_scan_on_write.py" in c for _, ev, _, c, _ in registros() if ev == "PreToolUse")
        self.assertEqual(n, 1)

    def test_validate_git_despacha_push_e_ignora_outros(self):
        pay = {"tool_name": "Bash", "tool_input": {"command": "git push origin main"}}
        r, _ = rodar_cmd(f'bash "{HOOKS}/validate-git.sh"', pay)
        self.assertEqual(r.returncode, 0)
        self.assertIn("protected branch", r.stderr)
        r2, _ = rodar_cmd(f'bash "{HOOKS}/validate-git.sh"', {"tool_name": "Bash", "tool_input": {"command": "ls -la"}})
        self.assertEqual((r2.returncode, r2.stderr.strip()), (0, ""))

    def test_post_write_despacha_skill_e_ignora_outros(self):
        pay = {"tool_name": "Write", "tool_input": {"file_path": os.path.join(RAIZ, ".claude", "skills", "help", "SKILL.md")}}
        r, _ = rodar_cmd(f'bash "{HOOKS}/post-write.sh"', pay)
        self.assertEqual(r.returncode, 0)
        self.assertIn("skill-test", r.stdout + r.stderr)
        r2, _ = rodar_cmd(f'bash "{HOOKS}/post-write.sh"', {"tool_name": "Write", "tool_input": {"file_path": "docs/x.md"}})
        self.assertEqual((r2.returncode, (r2.stdout + r2.stderr).strip()), (0, ""))


class EncerramentoTest(unittest.TestCase):
    """O fim de uma resposta não pode virar sequência de bloqueios."""

    def setUp(self):
        self.proj = tempfile.mkdtemp()
        self.pl = plugins_ativos()

    def test_handoff_stop_nunca_bloqueia_e_grava_handoff(self):
        if "continuity-kit" not in self.pl:
            self.skipTest("continuity-kit não está ativo — NÃO AVALIADO")
        cmd = next(c for f, ev, _, c, _ in registros() if f == "continuity-kit" and ev == "Stop")
        pay = {"hook_event_name": "Stop", "session_id": "teste", "stop_hook_active": False}
        r, dur = rodar_cmd(cmd, pay, self.pl["continuity-kit"], proj=self.proj, env_extra={"CLAUDE_LANE_ID": "teste"})
        self.assertEqual(r.returncode, 0, r.stderr)
        saida = json.loads(r.stdout or "{}")
        self.assertNotIn("decision", saida)
        self.assertTrue(glob.glob(os.path.join(self.proj, ".claude", "handoff", "HANDOFF-CURRENT-*.json")))
        self.assertLess(dur, 10, "sem o checkpoint git o Stop do handoff tem de ser rápido")

    def test_stop_tem_um_unico_bloqueador_por_padrao(self):
        bloqueadores = {"cq_juiz.py", "loop_gate.py"}  # loop_gate só age quando /loop-gate foi armado
        nomes = {(re.findall(r"([\w\-]+\.(?:py|sh))", c) or [c])[-1] for _, ev, _, c, _ in registros() if ev == "Stop"}
        conhecidos = bloqueadores | {"session-stop.sh", "handoff_sem_bloqueio.py"}
        self.assertTrue(nomes <= conhecidos, f"Stop tem hook novo não avaliado: {nomes - conhecidos}")

    def test_lane_trava_orfa_nao_atrasa_heartbeat(self):
        if "lane-kit" not in self.pl:
            self.skipTest("lane-kit não está ativo — NÃO AVALIADO")
        trava = os.path.join(self.proj, ".claude", "lanes", ".registry.lock")
        os.makedirs(trava)
        velho = time.time() - 3600
        os.utime(trava, (velho, velho))
        cmd = next(c for f, ev, _, c, _ in registros() if f == "lane-kit" and ev == "PostToolUse")
        r, dur = rodar_cmd(cmd, {"hook_event_name": "PostToolUse", "session_id": "t", "tool_name": "Bash"},
                           self.pl["lane-kit"], proj=self.proj, env_extra={"CLAUDE_LANE_ID": "teste"})
        self.assertEqual(r.returncode, 0)
        self.assertFalse(os.path.exists(trava), "trava órfã devia ter sido removida")
        self.assertLess(dur, 1.5, f"heartbeat levou {dur:.2f}s (antes da correção: ~2,3 s)")


class DesempenhoTest(unittest.TestCase):
    LIMITE_S = 1.5  # por hook de ferramenta; medido 12/12: 0,14–0,34 s cada

    def test_hooks_de_ferramenta_abaixo_do_limite(self):
        proj = tempfile.mkdtemp()
        payloads = {"Bash": {"tool_name": "Bash", "tool_input": {"command": "git status --short"}},
                    "Write": {"tool_name": "Write", "tool_input": {"file_path": os.path.join(proj, "x.md"), "content": "x"}}}
        lentos = []
        for fonte, ev, m, cmd, raiz in registros():
            if ev not in ("PreToolUse", "PostToolUse"):
                continue
            for ferr, pay in payloads.items():
                if m not in ("", "*") and not re.fullmatch(m, ferr):
                    continue
                r, dur = rodar_cmd(cmd, dict(pay, hook_event_name=ev, session_id="perf"), raiz, proj=proj,
                                   env_extra={"CLAUDE_LANE_ID": "perf"})
                if dur > self.LIMITE_S:
                    lentos.append(f"{fonte} {ev}/{ferr} {cmd[-50:]}: {dur:.2f}s")
        self.assertEqual(lentos, [])


if __name__ == "__main__":
    unittest.main()
