# T26 (22/11/2026): edições pontuais em Pipa.cs e CaudaFisica.cs (relê do disco, troca trechos exatos, cada um 1 vez só).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def trocar(arq, pares):
    p = S + arq
    raw = io.open(p, "rb").read(); bom = raw.startswith(bytes([0xEF,0xBB,0xBF]))
    s = io.open(p, encoding="utf-8-sig").read()
    for a, b in pares:
        n = s.count(a)
        if n != 1:
            print("FALHOU", arq, n, repr(a[:80])); sys.exit(1)
        s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print("ok", arq, len(pares))

NL = "\r\n" if "\r\n" in io.open(S + "Pipa.cs", encoding="utf-8-sig", newline="").read() else "\n"
def L(*linhas): return NL.join(linhas)

trocar("Pipa.cs", [
    # 1) a classe vira partial (o resto do T26 fica em PipaParede.cs)
    ("    public class Pipa" + NL + "    {", "    public partial class Pipa" + NL + "    {"),
    # 2) pipa perdida movida para a rua: pousa afastada das paredes
    (L("        public void MoverPara(Vector3 p)",
       "        {",
       "            position = p;",
       "            kiteMesh.position = p;",
       "        }"),
     L("        public void MoverPara(Vector3 p)",
       "        {",
       "            PousarEm(p);   // 22/11/2026 (T26): deitada no chão, afastada das paredes (PipaParede.cs)",
       "        }")),
    # 3) Caída que ainda não pousou: cai e escorrega pela parede até o chão
    (L("                else",
       "                {",
       "                    float dist0 = Vector3.Distance(position, anchor);",
       "                    lineLength = Mathf.Clamp(lineLength, dist0, dist0 + 3f);",
       "                    return;"),
     L("                else",
       "                {",
       "                    if (!apoiada) { PassoCaidaLivre(dt); return; }   // 22/11/2026 (T26): bateu na parede = escorrega e cai até o chão",
       "                    float dist0 = Vector3.Distance(position, anchor);",
       "                    lineLength = Mathf.Clamp(lineLength, dist0, dist0 + 3f);",
       "                    return;")),
    # 4) Colidir: parede = escorrega; chão/laje/telhado = pousa (PipaParede.Varrer)
    (L("            if (!free && state == EstadoPipa.Recolhendo) return false;",
       "            var mv = position - prev;",
       "            float len = mv.magnitude;",
       "            if (len < 1e-5f) return false;",
       "            mv /= len;",
       "            if (!Physics.Raycast(prev, mv, out var hit, len + 0.15f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;",
       "            position = prev + mv * hit.distance + hit.normal * 0.12f;",
       "            velocity = Vector3.zero;",
       "            if (!free) state = EstadoPipa.Caida;",
       "            return true;"),
     L("            // 22/11/2026 (T26, Eduardo: \"nenhuma pipa pode bater numa parede e ficar dentro dela, se ela bater na parede ela deve cair",
       "            // no chão\"): era um raio no centro que parava a pipa onde batesse (grudada na parede, no alto). Agora (PipaParede.Varrer):",
       "            // parede = escorrega encostada e cai; chão/laje/telhado = pousa deitada. Voando: bateu = Caída (cai até o chão).",
       "            int r = Varrer(free);",
       "            if (r == 0) return false;",
       "            if (free) return r == 2;   // cortada: na parede segue avoada, escorregando; pousou = Perdida",
       "            state = EstadoPipa.Caida;",
       "            return true;")),
    # 5) visual: encostada/pousada fica de costas na superfície
    (L("            CalcularBico();",
       "            var back = -d;"),
     L("            if (ApoioVisual(out var dApoio)) d = dApoio;   // 22/11/2026 (T26): de costas na parede/chão em que encostou",
       "            CalcularBico();",
       "            var back = -d;")),
    # 6) pedaço de linha da cortada: chão e paredes
    (L("                var dd = linePts[i] - linePts[i - 1];",
       "                float m = dd.magnitude;",
       "                if (m > seg && m > 1e-6f) linePts[i] = linePts[i - 1] + dd * (seg / m);",
       "            }",
       "        }"),
     L("                var dd = linePts[i] - linePts[i - 1];",
       "                float m = dd.magnitude;",
       "                if (m > seg && m > 1e-6f) linePts[i] = linePts[i - 1] + dd * (seg / m);",
       "            }",
       "            ColidirSobra(dt);   // 22/11/2026 (T26): não entra no chão nem na parede",
       "        }")),
    # 7) rabiola: planos de parede
    (L("        float chaoY = float.NegativeInfinity, chaoT;"),
     L("        float chaoY = float.NegativeInfinity, chaoT;",
       "        // 22/11/2026 (T26): até 2 paredes perto da rabiola (ParedeCauda): nenhum ponto/laço passa delas",
       "        readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2];",
       "        int planos;")),
    (L("                chaoY = Physics.Raycast(origem, Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)",
       "                    ? hc.point.y : float.NegativeInfinity;",
       "            }"),
     L("                chaoY = Physics.Raycast(origem, Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)",
       "                    ? hc.point.y : float.NegativeInfinity;",
       "                planos = ParedeCauda.Planos(points[0], points, n, planoP, planoN);   // 22/11/2026 (T26)",
       "            }")),
    (L("                prev[i] = Vector3.Lerp(prev[i], points[i], 0.8f);",
       "            }",
       "            for (int i = 0; i < n; i++) obj.SetPosition(i, points[i]);"),
     L("                prev[i] = Vector3.Lerp(prev[i], points[i], 0.8f);",
       "            }",
       "            ParedeCauda.Empurrar(points, prev, 1, n, planoP, planoN, planos, FOLGA_PAREDE);   // 22/11/2026 (T26)",
       "            for (int i = 0; i < n; i++) obj.SetPosition(i, points[i]);")),
    (L("                axisX.Normalize();",
       "                var axisZ = Tri.Cruz(axisX, axisY);",
       "                bows[i - 1].position = points[i];",
       "                // o plástico tremula no vento",
       "                float trem = Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f;"),
     L("                axisX.Normalize();",
       "                // 22/11/2026 (T26): encostado na parede ou no chão, o laço deita no plano dela e quase não tremula (não entra nela)",
       "                float tremK = 1f;",
       "                if (ParedeCauda.Perto(points[i], planoP, planoN, planos, chaoY, 0.3f, out var nPerto))",
       "                {",
       "                    var ax = Vector3.Cross(nPerto, axisY);",
       "                    if (ax.sqrMagnitude > 1e-4f) { axisX = ax.normalized; tremK = 0.2f; }",
       "                }",
       "                var axisZ = Tri.Cruz(axisX, axisY);",
       "                bows[i - 1].position = points[i];",
       "                // o plástico tremula no vento",
       "                float trem = (Mathf.Sin(tempo * 11f + i * 1.7f) * 28f + Mathf.Sin(tempo * 4.3f + i) * 12f) * tremK;")),
    (L("        const float SEG = 0.3f;"),
     L("        const float SEG = 0.3f;",
       "        /// <summary>22/11/2026 (T26): distância mínima (m) da linha da rabiola até a parede (o laço deitado tem ~1 cm de espessura).</summary>",
       "        const float FOLGA_PAREDE = 0.04f;")),
])

trocar("CaudaFisica.cs", [
    (L("            public float chaoY = float.NegativeInfinity, chaoT;"),
     L("            public float chaoY = float.NegativeInfinity, chaoT;",
       "            /// <summary>22/11/2026 (T26): até 2 paredes perto da cadeia (ParedeCauda).</summary>",
       "            public readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2]; public int planos;")),
    (L("                ch.chaoY = Physics.Raycast(origem, Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hc.point.y : float.NegativeInfinity;",
       "            }"),
     L("                ch.chaoY = Physics.Raycast(origem, Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hc.point.y : float.NegativeInfinity;",
       "                ch.planos = ParedeCauda.Planos(ch.p[0], ch.p, n, ch.planoP, ch.planoN);   // 22/11/2026 (T26): a cauda não entra na parede",
       "            }")),
    (L("                ch.prev[k] = Vector3.Lerp(ch.prev[k], ch.p[k], 0.8f);   // atrito no chão",
       "            }"),
     L("                ch.prev[k] = Vector3.Lerp(ch.prev[k], ch.p[k], 0.8f);   // atrito no chão",
       "            }",
       "            ParedeCauda.Empurrar(ch.p, ch.prev, 1, n, ch.planoP, ch.planoN, ch.planos, 0.04f);   // 22/11/2026 (T26)")),
])
