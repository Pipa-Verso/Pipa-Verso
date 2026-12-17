# 26/11/2026 (P04 SENTAR, pes de quem senta): sola a <= 8 mm de um apoio, sem escalar a cadeira e sem Blender.
# ESCOLHA: apoio de pes gerado por codigo (um caixote baixo sob os pes), e nao "baixar a raiz": a pelve tem de ficar no tampo, que esta a 0,443 m
# do chao, e a sola medida fica +85...+164 mm no ar (sentar/medir_offline.py); baixar o corpo poria a pelve dentro do tampo.
# Quando a medida do sentado congela, o medidor ja assou a malha: guarda o vertice mais baixo dos pes (com o deslocamento final) e o centro deles;
# o Morador cria UMA vez um cubo sem colisor com o topo 2 mm abaixo dessa sola. Sola a menos de 8 mm do chao: sem apoio.
# Uso: python -I aplicar_apoio_pes.py <CadeiraConferida.cs da variante> <Morador.cs da variante>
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
    ("                    else if (n.Contains(\"Hand\") || n.Contains(\"ForeArm\")) reg[i] = (byte)(n.StartsWith(\"Left\") ? 2 : 3);\n",
     "                    else if (n.Contains(\"Hand\") || n.Contains(\"ForeArm\")) reg[i] = (byte)(n.StartsWith(\"Left\") ? 2 : 3);\n"
     "                    else if (n.Contains(\"Foot\") || n.Contains(\"Toe\")) reg[i] = 4;   // pés: para o apoio de pés\n"),
    ("            float falta = float.NegativeInfinity; int pel = 0; var braco = new List<Vector3>(); var lado = new List<int>();\n",
     "            float falta = float.NegativeInfinity; int pel = 0; var braco = new List<Vector3>(); var lado = new List<int>();\n"
     "            float solaY = float.PositiveInfinity; Vector3 somaPe = Vector3.zero; int nPe = 0;\n"),
    ("                    if (reg[b0] != 1) { braco.Add(l); lado.Add(reg[b0] - 2); continue; }\n",
     "                    if (reg[b0] == 4) { var wp = M.MultiplyPoint3x4(vs[i]); if (wp.y < solaY) solaY = wp.y; somaPe += wp; nPe++; continue; }\n"
     "                    if (reg[b0] != 1) { braco.Add(l); lado.Add(reg[b0] - 2); continue; }\n"),
    ("            dl.y = falta + FOLGA;\n",
     "            dl.y = falta + FOLGA;\n"
     "            // sola dos pés (mundo) como fica DEPOIS do deslocamento, e o centro deles: para o apoio de pés do Morador\n"
     "            var dw = pv.TransformVector(dl);\n"
     "            SolaY = nPe > 0 ? solaY + dw.y : float.NaN; SolaCentro = nPe > 0 ? somaPe / nPe + dw : Vector3.zero;\n"),
    ("        static Mesh bake;\n",
     "        /// <summary>Da última medida na malha (<see cref=\"Resolver\"/>): y (mundo) do vértice mais baixo dos pés já com o deslocamento, e o centro dos pés. NaN sem pés.</summary>\n"
     "        public static float SolaY = float.NaN; public static Vector3 SolaCentro;\n\n"
     "        static Mesh bake;\n"),
])
edit(sys.argv[2], [
    ("                        if (pronto || sentarPassos >= SENTAR_PASSOS_MAX) sentarResolvido = true;\n",
     "                        if (pronto || sentarPassos >= SENTAR_PASSOS_MAX) sentarResolvido = true;\n"
     "                        if (sentarResolvido) ApoioDosPes();\n"),
    ("        string Componentes()\n",
     "        /// <summary>26/11/2026 (P04 SENTAR): pés de quem senta apoiados (LEI do contato ≤ 8 mm) sem escalar a cadeira: um apoio baixo, gerado por\n"
     "        /// código, com o topo APOIO_PES_FOLGA abaixo da sola medida na malha. Largura e fundo do apoio em metros.</summary>\n"
     "        public static bool APOIO_PES = true;\n"
     "        public static float APOIO_PES_FOLGA = 0.002f, APOIO_PES_LARGURA = 0.36f, APOIO_PES_FUNDO = 0.30f, APOIO_PES_MIN = 0.008f;\n"
     "        GameObject apoioPes;\n\n"
     "        void ApoioDosPes()\n"
     "        {\n"
     "            if (!APOIO_PES || float.IsNaN(CadeiraConferida.SolaY)) return;\n"
     "            float h = CadeiraConferida.SolaY - APOIO_PES_FOLGA - basePos.y;\n"
     "            if (h < APOIO_PES_MIN) { if (apoioPes != null) apoioPes.SetActive(false); return; }   // a sola já está no chão\n"
     "            if (apoioPes == null)\n"
     "            {\n"
     "                apoioPes = GameObject.CreatePrimitive(PrimitiveType.Cube); apoioPes.name = \"ApoioPes_\" + name;\n"
     "                var col = apoioPes.GetComponent<Collider>(); if (col != null) Destroy(col);\n"
     "                apoioPes.transform.SetParent(transform.parent, true);\n"
     "                var rd = apoioPes.GetComponent<Renderer>(); if (rd != null) rd.material.color = new Color(0.36f, 0.25f, 0.16f);\n"
     "            }\n"
     "            apoioPes.SetActive(true);\n"
     "            var c = CadeiraConferida.SolaCentro;\n"
     "            apoioPes.transform.SetPositionAndRotation(new Vector3(c.x, basePos.y + h * 0.5f, c.z), Tri.Rot(yaw));\n"
     "            apoioPes.transform.localScale = new Vector3(APOIO_PES_LARGURA, h, APOIO_PES_FUNDO);\n"
     "            Debug.Log($\"[Sentar] {name}: apoio de pés de {h * 1000f:F0} mm (sola a {(CadeiraConferida.SolaY - basePos.y) * 1000f:F0} mm do chão)\");\n"
     "        }\n\n"
     "        string Componentes()\n"),
])
print("apoio de pés aplicado")
