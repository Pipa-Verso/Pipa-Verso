# Uma vez: estende o aplicar12.py (laço) com a parte "fora da malha / destino inalcançável / toda espera tem prazo" (25/11, coordenador).
import os, shutil, datetime
AQ = os.path.dirname(os.path.abspath(__file__)); f = os.path.join(AQ, "aplicar12.py")
shutil.copy2(f, os.path.join(AQ, "antes", "aplicar12_v1_" + datetime.datetime.now().strftime("%H%M") + ".py"))
s = open(f, encoding="utf-8").read()
def troca(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)
# Rival: saída final de toda espera
troca('''  "        public System.Action<Rival> AoForaDoLugar;\\n"),''',
      '''  "        public System.Action<Rival> AoForaDoLugar;\\n"
  "        /// <summary>25/11 (P07): saída final — depois de 3 tentativas de lugar, o próximo lance passa sem a guarda (nunca espera sem prazo).</summary>\\n"
  "        public bool LiberarLance;\\n"),''')
troca('''  "        {\\n"
  "            var h = hand; h.y = 0f;\\n"''',
      '''  "        {\\n"
  "            if (LiberarLance) { LiberarLance = false; return true; }\\n"
  "            var h = hand; h.y = 0f;\\n"''')
troca('''  "            public bool levando; public float levandoT;\\n"),''', '''  "            public bool levando; public float levandoT; public int levandoTent;\\n"),''')
# Missao: LevarAoLugar/MudarPosto/ChegouAoLugar novos (busca em anel, tentativas, saída final)
i = s.index('  "        void LevarAoLugar(Rival bot)\\n"'); j = s.index('  "        void ReplanejarLongeDoFio(Rival bot, Vector3 gancho)\\n"),')
s = s[:i] + open(os.path.join(AQ, "novo", "missao_lugar.txt"), encoding="utf-8").read() + s[j:]
# PersonagemMovel
i = s.index("def aplicar(f, edits):")
s = s[:i] + open(os.path.join(AQ, "novo", "movel_edits.txt"), encoding="utf-8").read() + "\n" + s[i:]
troca('''res = [(caminho("Rival.cs"),) + aplicar(caminho("Rival.cs"), RIVAL), (caminho("Demo/Missao.cs"),) + aplicar(caminho("Demo/Missao.cs"), MISSAO)]''',
      '''res = [(caminho("Rival.cs"),) + aplicar(caminho("Rival.cs"), RIVAL), (caminho("Demo/Missao.cs"),) + aplicar(caminho("Demo/Missao.cs"), MISSAO), (caminho("Demo/PersonagemMovel.cs"),) + aplicar(caminho("Demo/PersonagemMovel.cs"), MOVEL)]''')
troca('print("[seco] âncoras ok (Rival.cs, Missao.cs)")', 'print("[seco] âncoras ok (Rival.cs, Missao.cs, PersonagemMovel.cs)")')
open(f, "w", encoding="utf-8").write(s)
print("aplicar12.py estendido")
