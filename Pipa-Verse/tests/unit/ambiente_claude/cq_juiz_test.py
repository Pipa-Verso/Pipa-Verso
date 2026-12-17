"""Testes do juiz de qualidade por risco (.claude/hooks/cq_juiz.py).

Rodar:  python -m unittest discover -s tests/unit/ambiente_claude -p "*_test.py" -v
Não chamam modelo nenhum: o caminho dos níveis 2/3 é exercitado com o `claude` fora do PATH,
o que tem de virar "NÃO AVALIADO" (nunca aprovação).
"""
import importlib.util
import json
import os
import subprocess
import sys
import tempfile
import unittest

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SCRIPT = os.path.join(RAIZ, ".claude", "hooks", "cq_juiz.py")
spec = importlib.util.spec_from_file_location("cq_juiz", SCRIPT)
cq = importlib.util.module_from_spec(spec)
spec.loader.exec_module(cq)
CFG = dict(cq.CONFIG_PADRAO)


def ch(nome, **entrada):
    return {"nome": nome, "entrada": entrada}


class ClassificacaoTest(unittest.TestCase):
    def test_conversa_sem_ferramenta_nivel0(self):
        self.assertEqual(cq.analisar([], [], "Oi, tudo certo.", CFG)["nivel"], 0)

    def test_so_leitura_nivel0(self):
        c = [ch("Read", file_path="a.py"), ch("Grep", pattern="x"), ch("Bash", command="cd x && git status --short")]
        self.assertEqual(cq.analisar(c, [], "O arquivo faz X.", CFG)["nivel"], 0)

    def test_so_leitura_mas_afirma_mudanca_nivel1(self):
        a = cq.analisar([ch("Read", file_path="a.py")], [], "Corrigi o bug no a.py.", CFG)
        self.assertEqual(a["nivel"], 1)
        self.assertTrue(a["afirma_mudanca"])

    def test_um_arquivo_comum_nivel1(self):
        self.assertEqual(cq.analisar([ch("Write", file_path="docs/x.md")], [], "", CFG)["nivel"], 1)

    def test_muitos_arquivos_nivel2(self):
        c = [ch("Edit", file_path=f"docs/{i}.md") for i in range(5)]
        self.assertEqual(cq.analisar(c, [], "", CFG)["nivel"], 2)

    def test_cs_no_assets_nivel2(self):
        c = [ch("Edit", file_path="PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs")]
        self.assertEqual(cq.analisar(c, [], "", CFG)["nivel"], 2)

    def test_delegacao_nivel2(self):
        self.assertEqual(cq.analisar([ch("Agent", prompt="faça X")], [], "", CFG)["nivel"], 2)

    def test_push_nivel3(self):
        self.assertEqual(cq.analisar([ch("Bash", command="git push origin main")], [], "", CFG)["nivel"], 3)

    def test_settings_nivel3(self):
        self.assertEqual(cq.analisar([ch("Edit", file_path=".claude/settings.json")], [], "", CFG)["nivel"], 3)

    def test_apagar_recursivo_nivel3(self):
        self.assertEqual(cq.analisar([ch("Bash", command="rm -r build_velha")], [], "", CFG)["nivel"], 3)

    def test_turno_enorme_nivel3(self):
        c = [ch("Read", file_path="a")] * 79 + [ch("Write", file_path="b.md")]
        self.assertEqual(cq.analisar(c, [], "", CFG)["nivel"], 3)


class ConferenciaLocalTest(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp()

    def arq(self, nome, texto):
        p = os.path.join(self.tmp, nome)
        with open(p, "w", encoding="utf-8") as f:
            f.write(texto)
        return p

    def local(self, arquivos, final="", resultados=()):
        a = cq.analisar([ch("Write", file_path=p) for p in arquivos], [], final, CFG)
        return cq.nivel1(a, list(resultados), final, self.tmp)

    def test_python_com_erro_bloqueia(self):
        r = self.local([self.arq("x.py", "def f(:\n  pass\n")])
        self.assertTrue(r["bloqueios"])

    def test_json_valido_conferido(self):
        r = self.local([self.arq("x.json", '{"a": 1}')])
        self.assertFalse(r["bloqueios"])
        self.assertIn("sintaxe x.json", r["conferido"])

    def test_cs_declarado_nao_conferido(self):
        r = self.local([self.arq("X.cs", "class X {}")])
        self.assertTrue(any("X.cs" in n for n in r["nao_conferido"]))

    def test_commit_inexistente_bloqueia(self):
        r = self.local([], final="Feito no commit deadbeefdeadbeef.")
        self.assertTrue(any("deadbeefdeadbeef" in b for b in r["bloqueios"]))

    def test_teste_sem_prova_vira_suspeita(self):
        r = self.local([], final="Todos os testes passaram.", resultados=[{"texto": "nada aqui", "erro": False}])
        self.assertTrue(r["suspeitas"])

    def test_teste_com_prova_conferido(self):
        r = self.local([], final="Todos os testes passaram.",
                       resultados=[{"texto": "Ran 12 tests in 0.1s\n\nOK", "erro": False}])
        self.assertFalse(r["suspeitas"])

    def test_arquivo_sumiu_vira_suspeita(self):
        r = self.local([os.path.join(self.tmp, "nao_existe.md")])
        self.assertTrue(r["suspeitas"])


class HookPontaAPontaTest(unittest.TestCase):
    """Roda o hook como o Claude Code roda: stdin JSON, stdout JSON, exit 0."""

    def setUp(self):
        self.proj = tempfile.mkdtemp()
        self.transcript = os.path.join(self.proj, "t.jsonl")

    def escrever_turno(self, chamadas, final, pedido="Corrija o arquivo."):
        linhas = [{"type": "user", "origin": {"kind": "human"}, "message": {"content": pedido}}]
        for i, (nome, entrada) in enumerate(chamadas):
            linhas.append({"type": "assistant", "message": {"content": [
                {"type": "tool_use", "id": f"t{i}", "name": nome, "input": entrada}]}})
            linhas.append({"type": "user", "message": {"content": [
                {"type": "tool_result", "tool_use_id": f"t{i}", "content": "ok"}]}})
        linhas.append({"type": "assistant", "message": {"content": [{"type": "text", "text": final}]}})
        with open(self.transcript, "w", encoding="utf-8") as f:
            f.write("\n".join(json.dumps(l) for l in linhas))

    def rodar(self, evento="Stop", agente=None):
        entrada = {"hook_event_name": evento, "session_id": "teste", "transcript_path": self.transcript}
        if agente:
            entrada.update(agent_id=agente, agent_transcript_path=self.transcript)
        amb = dict(os.environ, CLAUDE_PROJECT_DIR=self.proj, PATH=os.path.dirname(sys.executable))
        amb.pop("CQ_JUIZ", None)
        p = subprocess.run([sys.executable, SCRIPT], input=json.dumps(entrada), capture_output=True, text=True,
                           env=amb, timeout=60, encoding="utf-8")
        self.assertEqual(p.returncode, 0, p.stderr)
        return json.loads(p.stdout) if p.stdout.strip() else {}

    def test_conversa_nao_gera_nada(self):
        self.escrever_turno([("Read", {"file_path": "x"})], "Explicação.")
        self.assertEqual(self.rodar(), {})

    def test_erro_de_sintaxe_bloqueia_e_anti_laco_libera(self):
        p = os.path.join(self.proj, "quebrado.py")
        with open(p, "w") as f:
            f.write("def f(:\n")
        self.escrever_turno([("Write", {"file_path": p})], "Pronto.")
        r1 = self.rodar()
        self.assertEqual(r1.get("decision"), "block")
        r2 = self.rodar()  # nada mudou: reaproveita, sem modelo
        self.assertEqual(r2.get("decision"), "block")
        self.rodar()
        r4 = self.rodar()  # passou do limite de 3 bloqueios seguidos
        self.assertNotIn("decision", r4)
        self.assertIn("liberado", r4.get("systemMessage", ""))

    def test_mudanca_pequena_ok_nivel1_sem_modelo(self):
        p = os.path.join(self.proj, "ok.json")
        with open(p, "w") as f:
            f.write("{}")
        self.escrever_turno([("Write", {"file_path": p})], "Ajustei o ok.json.")
        r = self.rodar()
        self.assertIn("nível 1", r.get("systemMessage", ""))
        self.assertNotIn("decision", r)

    def test_nivel2_sem_juiz_vira_nao_avaliado_nunca_aprovado(self):
        self.escrever_turno([("Edit", {"file_path": "Assets/X.cs"})], "Alterei o X.cs.")
        r = self.rodar()
        self.assertIn("NÃO AVALIADO", r.get("systemMessage", ""))
        self.assertNotIn("decision", r)

    def test_subagente_fica_no_nivel1(self):
        p = os.path.join(self.proj, "A.cs")
        with open(p, "w") as f:
            f.write("class A {}")
        self.escrever_turno([("Edit", {"file_path": p})], "Alterei o A.cs.")
        r = self.rodar("SubagentStop", agente="ag1")
        self.assertIn("nível 1", r.get("systemMessage", ""))

    def test_metricas_registradas(self):
        self.escrever_turno([], "oi")
        self.rodar()
        with open(os.path.join(self.proj, "production", "qa", "controle", "metricas.jsonl"), encoding="utf-8") as f:
            ultima = json.loads(f.read().splitlines()[-1])
        self.assertEqual(ultima["nivel"], 0)


if __name__ == "__main__":
    unittest.main()
