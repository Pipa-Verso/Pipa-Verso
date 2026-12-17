# T26 (23/11, correção CQ 2, rodada cq5): (A) pouso em telhado inclinado ao lado de parede: os raios horizontais batiam no
# próprio telhado e não achavam a parede (varetas 656 mm dentro da parede). Agora, depois de achar o chão, 16 raios NO PLANO da pipa
# empurram o corpo para longe de toda parede/fachada (3 voltas) e o chão é medido de novo. (B) a raiz da cauda (osso 0) também deita
# na superfície (fita 9–13 mm no chão junto da pipa). (C) rabiola de laços: corrente sólida (ParedeCauda.Solida, com a superfície
# mais perto em 7 direções) — o método antigo (1 chão pela ponta + 2 planos) deixava laços 94–128 mm dentro da calçada (cq5).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
def editar(arq, pares):
    p = S + arq
    s = io.open(p, encoding="utf-8", newline="").read()
    NL = "\r\n" if "\r\n" in s else "\n"; s = s.replace("\r\n", "\n")
    for a, b in pares:
        n = s.count(a)
        if n != 1: print("FALHOU", arq, n, repr(a[:90])); sys.exit(1)
        s = s.replace(a, b)
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8", newline="").write(s); print("ok", arq)

editar("PipaParede.cs", [("""            c.y += sobe;
            return true;
        }
""", """            c.y += sobe;
            // 23/11/2026 (T26): parede/fachada/mureta do lado, medida NO PLANO da pipa (em telhado inclinado o raio horizontal batia no
            // próprio telhado): 16 raios do centro até a borda do corpo; batendo em algo que não é o chão em que ela deita, o corpo se
            // afasta o que falta (3 voltas) e o chão embaixo é medido de novo
            for (int volta = 0; volta < 3; volta++)
            {
                var emp = Vector3.zero;
                var t1 = Vector3.Cross(n, Vector3.forward); if (t1.sqrMagnitude < 1e-4f) t1 = Vector3.Cross(n, Vector3.right); t1.Normalize();
                var t2 = Vector3.Cross(n, t1);
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * Mathf.PI / 8f;
                    var dir = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                    foreach (float alt in new[] { 0.01f, 0.12f })
                    {
                        if (!Physics.Raycast(c + n * alt, dir, out var hw, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                        if (Vector3.Dot(hw.normal, n) > 0.8f) continue;   // o próprio chão/telhado
                        var fora = Vector3.ProjectOnPlane(hw.normal, n);
                        if (fora.sqrMagnitude < 1e-4f) continue;
                        fora.Normalize();
                        float falta = (r - hw.distance) * Mathf.Max(0.2f, -Vector3.Dot(dir, fora));
                        if (falta > Vector3.Dot(emp, fora)) emp += fora * (falta - Vector3.Dot(emp, fora));
                    }
                }
                if (emp.sqrMagnitude < 1e-6f) break;
                var novoC = c + emp;
                if (!Physics.Raycast(novoC + n * 0.6f, -n, out var hn2, 1.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || hn2.normal.y < CHAO_MIN) { c = novoC; return false; }   // saiu da laje: segue caindo
                n = hn2.normal;
                c = hn2.point + n * (corpoTras + FOLGA_TOQUE);
            }
            return true;
        }
""")])

editar("CaudaFisica.cs", [("""                if (ch.perto && ch.cn != null && k > 0 && dir.sqrMagnitude > 1e-10f)
                {
                    var wW = q * (rot * ch.largK); var nS = ch.cn[k];""", """                if (ch.perto && ch.cn != null && dir.sqrMagnitude > 1e-10f)
                {
                    var wW = q * (rot * ch.largK); var nS = ch.cn[k > 0 ? k : Mathf.Min(1, n - 1)];   // a raiz deita como o osso seguinte""")])

editar("Pipa.cs", [
("""        // 22/11/2026 (T26): até 2 paredes perto da rabiola (ParedeCauda): nenhum ponto/laço passa delas
        readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2];
        int planos;""", """        // 23/11/2026 (T26): rabiola sólida (ParedeCauda.Solida): último lugar livre e normal em que cada ponto encosta
        readonly Vector3[] okR = new Vector3[N], cnR = new Vector3[N];"""),
("""            chaoT -= dt;
            if (chaoT <= 0f)
            {
                chaoT = 0.2f;
                var ponta = points[n - 1];
                var origem = new Vector3(ponta.x, Mathf.Max(ponta.y, points[0].y) + 0.1f, ponta.z);
                chaoY = Physics.Raycast(origem, Vector3.down, out var hc, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    ? hc.point.y : float.NegativeInfinity;
                planos = ParedeCauda.Planos(points[0], points, n, planoP, planoN);   // 22/11/2026 (T26)
            }
            for (int i = 1; i < n; i++)
            {
                if (points[i].y >= chaoY + 0.03f) continue;
                points[i].y = chaoY + 0.03f;
                // atrito: no chão ela quase não escorrega
                prev[i] = Vector3.Lerp(prev[i], points[i], 0.8f);
            }
            ParedeCauda.Empurrar(points, prev, 1, n, planoP, planoN, planos, FOLGA_PAREDE);   // 22/11/2026 (T26)
""", """            // 23/11/2026 (T26): chão, parede, teto e beiral em cada ponto e em cada trecho (era 1 chão pela ponta + 2 planos de parede)
            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, FOLGA_PAREDE, 0.3f);
"""),
("""                if (ParedeCauda.Perto(points[i], planoP, planoN, planos, chaoY, 0.3f, out var nPerto))
                {""", """                var nPerto = cnR[i];
                if (nPerto != Vector3.zero)
                {"""),
])
