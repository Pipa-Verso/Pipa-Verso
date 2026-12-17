# 26/11/2026 (P04 SENTAR): o medidor da cadeira passa a olhar tambem o BRACO e o ENCOSTO (faces horizontais acima do tampo), nao so o tampo.
# Medido no despejo q3 do sentare1 (sentar/onde_entra.py): Morador sentado com 45 vertices da MAO na peca do braco da cadeira, 124-163 mm acima
# do tampo. Com isto, mao/antebraco ate 5 cm abaixo de uma face de cima do braco sobe pelo braco (PesNoChaoNpc.maoSobe) o que foi medido e fica
# pousada EM CIMA do braco da cadeira (os clipes cadeira_* do jogador ja trazem a mao nessa altura).
# Tambem troca os limiares da altura pelos tirados do CLIPE (sentar/medir_offline.py): cadeira_sentar com o corpo sobre o assento a partir de 78 %;
# cadeira_levantar saindo de cima do assento aos 24 %.
# Uso: python -I aplicar_apoio.py <CadeiraConferida.cs da variante> <Morador.cs da variante>
import io, sys


def edit(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    for a, b in pares:
        if b in s:
            continue
        assert s.count(a) == 1, (f, a[:80], s.count(a))
        s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)


edit(sys.argv[1], [
    ("                g.ta.Clear(); g.ta.AddRange(a2); g.tb.Clear(); g.tb.AddRange(b2); g.tc.Clear(); g.tc.AddRange(c2);\n",
     "                // braço e encosto: as faces horizontais ACIMA da faixa do tampo (poucas dezenas; consulta direta, sem grade)\n"
     "                for (int t = 0; t < g.ta.Count; t++)\n"
     "                {\n"
     "                    float cy = (g.ta[t].y + g.tb[t].y + g.tc[t].y) / 3f; if (cy - g.assento <= FAIXA_TAMPO) continue;\n"
     "                    g.aa.Add(g.ta[t]); g.ab.Add(g.tb[t]); g.ac.Add(g.tc[t]);\n"
     "                }\n"
     "                g.ta.Clear(); g.ta.AddRange(a2); g.tb.Clear(); g.tb.AddRange(b2); g.tc.Clear(); g.tc.AddRange(c2);\n"),
    ("            /// <summary>Altura do tampo (a mais alta) na vertical de (x, z), no espaço do pivô; false fora do tampo.</summary>\n",
     "            readonly List<Vector3> aa = new List<Vector3>(), ab = new List<Vector3>(), ac = new List<Vector3>();\n\n"
     "            /// <summary>Quanto (m) o ponto (x, y, z) está ABAIXO de uma face de cima do braço/encosto na mesma vertical, até <paramref name=\"max\"/>; false se não está.</summary>\n"
     "            public bool Apoio(float x, float y, float z, float max, out float fundo)\n"
     "            {\n"
     "                fundo = 0f;\n"
     "                for (int t = 0; t < aa.Count; t++)\n"
     "                {\n"
     "                    Vector3 a = aa[t], b = ab[t], c = ac[t];\n"
     "                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;\n"
     "                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;\n"
     "                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;\n"
     "                    float f = l1 * a.y + l2 * b.y + l3 * c.y - y; if (f > fundo && f <= max) fundo = f;\n"
     "                }\n"
     "                return fundo > 0f;\n"
     "            }\n\n"
     "            /// <summary>Altura do tampo (a mais alta) na vertical de (x, z), no espaço do pivô; false fora do tampo.</summary>\n"),
    ("                    var l = braco[i]; if (!g.Tampo(l.x, l.z, out float topo)) continue;\n",
     "                    var l = braco[i];\n"
     "                    // braço/encosto da cadeira: mão ou antebraço até APOIO_MAX abaixo de uma face de cima sobe para ficar pousado em cima dela\n"
     "                    if (g.Apoio(l.x, l.y + dl.y, l.z, APOIO_MAX, out float ap) && ap + FOLGA > mao[lado[i]]) mao[lado[i]] = ap + FOLGA;\n"
     "                    if (!g.Tampo(l.x, l.z, out float topo)) continue;\n"),
    ("        /// <summary>Antes da medida na malha: osso do quadril a esta fração da perna acima do tampo.</summary>\n",
     "        /// <summary>m abaixo de uma face de cima do braço/encosto até onde a mão conta como atravessando a peça (acima disso ela está só embaixo do braço).</summary>\n"
     "        public static float APOIO_MAX = 0.05f;\n"
     "        /// <summary>Antes da medida na malha: osso do quadril a esta fração da perna acima do tampo.</summary>\n"),
])
edit(sys.argv[2], [
    ("        public static float CADEIRA_DESCE_DE = 0.55f, CADEIRA_SOBE_ATE = 0.45f;\n",
     "        // medidos no clipe (sentar/medir_offline.py): cadeira_sentar tem o corpo sobre o assento a partir de 78 %; cadeira_levantar sai de cima aos 24 %\n"
     "        public static float CADEIRA_DESCE_DE = 0.78f, CADEIRA_SOBE_ATE = 0.24f;\n"),
])
print("braço/encosto no medidor e limiares do clipe aplicados")
