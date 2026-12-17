# item 4 (29/10/2026): aplica SÓ os trechos do item 4 por cima dos arquivos ATUAIS (outros agentes podem ter mexido).
# Uso: python -I aplicar_trechos.py <pasta_Scripts>   (falha sem gravar nada se alguma âncora não bater)
import sys, os
base = sys.argv[1]
M = "item 4 (29/10/2026)"


def troca(txt, velho, novo, arq):
    n = txt.count(velho)
    if n != 1:
        raise SystemExit(f"ANCORA {n}x em {arq}: {velho[:90]!r}")
    return txt.replace(velho, novo)


def ler(arq):
    b = open(arq, "rb").read()
    bom = b.startswith(b"\xef\xbb\xbf")
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


saida = {}
# ---------------------------------------------------------------- GpsMapa.cs
arq = os.path.join(base, "UI", "GpsMapa.cs")
g, bom, crlf = ler(arq)
if M in g:
    raise SystemExit("GpsMapa.cs já tem o item 4")
g = troca(g, "        public void AlternarMundo(float x, float z)\n",
"""        // ---------------------------------------------------- alvo que anda (item 4 (29/10/2026): o cachorro do mandado)
        // Eduardo: "O cachorro pegou o mandado! Vai atrás dele!" — o jogador não sabia para onde ir. O alvo que anda aparece com
        // ícone próprio no minimapa (preso na borda do aro quando está longe, apontando a direção) e no mapa grande, a rota e o
        // feixe/rótulo do mundo apontam para ele ("Cachorro" + distância), e tudo some quando a perseguição termina.
        bool seguindo; string seguirNome, seguirIconeNome; Sprite seguirIcone; Vector3 seguirPos; float seguirEm, seguirRotaEm = -1f;
        /// <summary>Seguindo um alvo que anda (atualizado há menos de 1,5 s: corrotina parada por fora não deixa o ícone preso).</summary>
        bool SeguindoAgora => seguindo && Time.time - seguirEm < 1.5f;
        /// <summary>Texto do rótulo do mundo sobre o destino ("Rota", ou o nome do alvo que anda).</summary>
        public string RotuloDoAlvo => SeguindoAgora ? seguirNome : "Rota";

        /// <summary>
        /// Marca um alvo que anda (chamar todo quadro com a posição atual). O ícone (Resources/Icones/&lt;icone&gt;, colorido de
        /// IconesMapaCor/&lt;icone&gt;__historia) acompanha a posição exata; a rota pelas ruas e o feixe são refeitos a cada 0,2 s.
        /// </summary>
        public void Seguir(string nome, string icone, Vector3 pos)
        {
            if (seguirIconeNome != icone)
            {
                seguirIconeNome = icone;
                var t = Resources.Load<Texture2D>("Icones/" + icone);
                seguirIcone = t != null ? UIUtil.SpriteDe(t) : null;
            }
            bool novo = !seguindo || seguirNome != nome;
            seguindo = true; seguirNome = nome; seguirPos = pos; seguirEm = Time.time;
            if (novo || Time.time >= seguirRotaEm) { seguirRotaEm = Time.time + 0.2f; MarcarMundo(pos); }
        }

        /// <summary>Fim da perseguição: o ícone, a rota e o feixe somem.</summary>
        public void PararDeSeguir()
        {
            if (!seguindo) return;
            Limpar();
        }

        public void AlternarMundo(float x, float z)
""", arq)
g = troca(g, """        public void Limpar()
        {
            if (waypoints.Count == 0) return;""", """        public void Limpar()
        {
            seguindo = false;   // item 4 (29/10/2026)
            if (waypoints.Count == 0) return;""", arq)
g = troca(g, "if (t.HasValue && new Vector2(t.Value.x - s.player.x, t.Value.z - s.player.z).magnitude < REACH_DIST)",
          "if (t.HasValue && !SeguindoAgora && new Vector2(t.Value.x - s.player.x, t.Value.z - s.player.z).magnitude < REACH_DIST)   // item 4 (29/10/2026): alvo que anda não some ao chegar perto", arq)
g = troca(g, """            if (waypoints.Count == 0) return "";
            var p = PoiPerto(""", """            if (waypoints.Count == 0) return "";
            if (SeguindoAgora) return seguirNome;   // item 4 (29/10/2026)
            var p = PoiPerto(""", arq)
g = troca(g, "                    var p = LimitarAro(Em(waypoints[i]), 9);\n",
          "                    if (i == 0 && SeguindoAgora) continue;   // item 4 (29/10/2026): no lugar do círculo \"1\", o ícone do alvo\n"
          "                    var p = LimitarAro(Em(waypoints[i]), 9);\n", arq)
g = troca(g, "                    var m = Marca(fullPool, fullMarks, usados++, UIUtil.Circulo(), Pv.Laranja, 16, (i + 1).ToString(), 0);\n",
          "                    if (i == 0 && SeguindoAgora) continue;   // item 4 (29/10/2026)\n"
          "                    var m = Marca(fullPool, fullMarks, usados++, UIUtil.Circulo(), Pv.Laranja, 16, (i + 1).ToString(), 0);\n", arq)
g = troca(g, "            miniLinhaPipa.SetVerticesDirty();\n",
"""            miniLinhaPipa.SetVerticesDirty();
            if (SeguindoAgora)
            {
                // item 4 (29/10/2026): o alvo que anda por cima de tudo, na posição exata; longe = preso na borda do aro (direção)
                var m = Marca(miniPool, miniMarks, usados++, seguirIcone != null ? seguirIcone : UIUtil.Circulo(), COR_HISTORIA, 22, "", contra, seguirIcone != null, null, "historia");
                m.anchoredPosition = LimitarAro(Em(seguirPos), 12);
            }
""", arq)
g = troca(g, "            fullLinhaPipa.SetVerticesDirty();\n",
"""            fullLinhaPipa.SetVerticesDirty();
            if (SeguindoAgora)
            {
                var m = Marca(fullPool, fullMarks, usados++, seguirIcone != null ? seguirIcone : UIUtil.Circulo(), COR_HISTORIA, 30, "", 0, seguirIcone != null, null, "historia");   // item 4 (29/10/2026)
                m.anchoredPosition = At(seguirPos);
            }
""", arq)
saida[arq] = (g, bom, crlf)
# ---------------------------------------------------------------- Jogo.cs
arq = os.path.join(base, "Jogo.cs")
j, bom, crlf = ler(arq)
j = troca(j, 'rotuloRota = rotulos.Add("rota", "Rota", t.Value, 2.4f);',
          'rotuloRota = rotulos.Add("rota", gps.RotuloDoAlvo, t.Value, 2.4f);   // item 4 (29/10/2026): "Cachorro" na perseguição', arq)
saida[arq] = (j, bom, crlf)
# ---------------------------------------------------------------- JogoCapitulo1.cs
arq = os.path.join(base, "JogoCapitulo1.cs")
c, bom, crlf = ler(arq)
c = troca(c, "            float gpsEm = 0f;\n            while (!pegou)\n            {\n                if (gc == null) yield break;\n",
          "            while (!pegou)\n            {\n                if (gc == null) { gps.PararDeSeguir(); yield break; }\n", arq)
c = troca(c, "                gpsEm -= Time.deltaTime;\n                if (gpsEm <= 0f) { gpsEm = 0.2f; gps.MarcarMundo(gc.transform.position); }\n",
          "                // item 4 (29/10/2026): o cão marcado no minimapa/mapa (ícone que anda com ele) e a rota/feixe \"Cachorro\" nele\n"
          "                gps.Seguir(\"Cachorro\", \"cachorro\", gc.transform.position);\n", arq)
c = troca(c, "            interativosCap.Remove(pegar); if (pegar != null) Destroy(pegar.gameObject);\n        }\n",
          "            gps.PararDeSeguir();   // item 4 (29/10/2026): pegou o mandado = o marcador do cão some\n"
          "            interativosCap.Remove(pegar); if (pegar != null) Destroy(pegar.gameObject);\n        }\n", arq)
saida[arq] = (c, bom, crlf)
for a, (t, bom, crlf) in saida.items():
    if crlf:
        t = t.replace("\n", "\r\n")
    open(a, "wb").write((b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8"))
print("aplicado:", ", ".join(os.path.basename(a) for a in saida))
