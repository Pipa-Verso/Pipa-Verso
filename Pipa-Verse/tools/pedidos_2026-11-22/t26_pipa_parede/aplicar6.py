# T26 (23/11, correção CQ, 2ª): colisão sólida comum (ParedeCauda.Solida) para a cauda dos modelos E a rabiola de laços.
# Causa medida na rodada cq2: a esfera que ficava encostada no chão (folga de 2 mm) começava o passo seguinte tocando nele e o
# SphereCast ignora o que já toca no início -> o ponto atravessava o chão (fita 2 m abaixo da rua). Agora: (1) o ponto nunca fica do
# outro lado de uma superfície em relação ao ponto de cima (o trecho é testado e, se cruza, o ponto para na superfície), (2) folga
# de 2 mm na direção da normal, (3) salto > 2 m (teleporte/ponto novo) parte do ponto de cima.
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def abrir(arq):
    s = io.open(S + arq, encoding="utf-8", newline="").read()
    return s, ("\r\n" if "\r\n" in s else "\n")
def gravar(arq, s, NL):
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(S + arq, "w", encoding="utf-8", newline="").write(s)
def rep(s, a, b, arq):
    n = s.count(a)
    if n != 1: print("FALHOU", arq, n, repr(a[:90])); sys.exit(1)
    return s.replace(a, b)

# ---------------------------------------------------------------- PipaParede.cs
s, NL = abrir("PipaParede.cs"); s = s.replace("\r\n", "\n")
s = rep(s, """                if (fisCache != null) fisCache.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
            }
""", """                if (fisCache != null) fisCache.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
            }
            rabiola.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
""", "PipaParede.cs")
s = rep(s, """        /// <summary>Normal da superfície (parede achada ou chão em <paramref name="chaoY"/>) a menos de <paramref name="dist"/> do ponto.</summary>""",
"""        /// <summary>
        /// 23/11/2026 (T26): corrente sólida (cauda dos modelos e rabiola de laços). Cada ponto é uma esfera de raio <paramref name="rc"/>
        /// que vai do último lugar livre (<paramref name="ok"/>) até o novo e para na superfície — chão, parede, teto, beiral, laje, de
        /// qualquer lado —, escorregando nela; o trecho do ponto de cima até ele nunca cruza uma superfície (se cruza, o ponto para
        /// nela: nunca fica do outro lado). <paramref name="cn"/> = normal da superfície em que o ponto encosta (ou que está a menos de
        /// <paramref name="perto"/>), zero = solto. Longe de tudo (pipa no céu): só 1 CheckBox. Devolve se há cenário perto.
        /// </summary>
        public static bool Solida(Vector3[] p, Vector3[] prev, Vector3[] ok, Vector3[] cn, int n, float rc, float perto)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var b = new Bounds(p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(p[k]); if ((ok[k] - p[k]).sqrMagnitude < 4f) b.Encapsulate(ok[k]); }
            b.Expand(2f * (perto + rc + 0.06f));
            if (!Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT))
            {
                for (int k = 0; k < n; k++) { ok[k] = p[k]; cn[k] = Vector3.zero; }
                return false;
            }
            ok[0] = p[0];
            for (int k = 1; k < n; k++)
            {
                var de = ok[k];
                if ((de - p[k]).sqrMagnitude > 4f || Physics.CheckSphere(de, rc, mask, QT)) de = p[k - 1];   // ponto novo/teleporte/tocando
                var alvo = p[k]; var cnK = Vector3.zero;
                for (int it = 0; it < 3; it++)
                {
                    var mv = alvo - de; float len = mv.magnitude; if (len < 1e-5f) break;
                    mv /= len;
                    if (!Physics.SphereCast(de, rc, mv, out var h, len, mask, QT)) break;
                    var enc = de + mv * Mathf.Max(0f, h.distance - 0.002f) + h.normal * 0.002f;
                    cnK = h.normal;
                    alvo = it == 2 ? enc : enc + Vector3.ProjectOnPlane(alvo - enc, h.normal);   // escorrega na superfície
                    de = enc;
                }
                // o trecho do ponto de cima até este não cruza nada (quina de beiral, mureta, degrau, chão)
                var sgm = alvo - p[k - 1]; float sl = sgm.magnitude;
                if (sl > 1e-4f && Physics.SphereCast(p[k - 1], rc * 0.5f, sgm / sl, out var hs, sl, mask, QT))
                {
                    var t = Vector3.ProjectOnPlane(sgm, hs.normal);
                    var novo = t.sqrMagnitude > 1e-8f ? p[k - 1] + t.normalized * sl : p[k - 1] + hs.normal * sl;
                    if (t.sqrMagnitude > 1e-8f && !Physics.CheckSphere(novo, rc, mask, QT) && !Physics.SphereCast(p[k - 1], rc * 0.5f, (novo - p[k - 1]) / sl, out _, sl, mask, QT))
                        alvo = novo;
                    else
                        alvo = p[k - 1] + sgm / sl * Mathf.Max(0f, hs.distance - 0.002f) + hs.normal * 0.002f;
                    cnK = hs.normal;
                }
                // continua deitado na superfície em que encostava, ou no chão logo embaixo
                if (cnK == Vector3.zero && cn[k] != Vector3.zero && Physics.Raycast(alvo, -cn[k], out var hp, perto + rc + 0.03f, mask, QT)) cnK = hp.normal;
                if (cnK == Vector3.zero && Physics.Raycast(alvo, Vector3.down, out var hd, perto + rc, mask, QT)) cnK = hd.normal;
                if ((alvo - p[k]).sqrMagnitude > 1e-12f) prev[k] = Vector3.Lerp(prev[k] + (alvo - p[k]), alvo, 0.8f);   // atrito
                p[k] = alvo; ok[k] = alvo; cn[k] = cnK;
            }
            return true;
        }

        /// <summary>Normal da superfície (parede achada ou chão em <paramref name="chaoY"/>) a menos de <paramref name="dist"/> do ponto.</summary>""", "PipaParede.cs")
gravar("PipaParede.cs", s, NL); print("ok PipaParede.cs")

# ---------------------------------------------------------------- CaudaFisica.cs: Chao usa Solida
s, NL = abrir("CaudaFisica.cs"); s = s.replace("\r\n", "\n")
i0 = s.index("            ch.ok[0] = ch.p[0];\n            for (int k = 1; k < n; k++)\n            {\n                var de = ch.ok[k];")
i1 = s.index("        void Aplicar(Cadeia ch)")
s = s[:i0] + "            ch.perto = ParedeCauda.Solida(ch.p, ch.prev, ch.ok, ch.cn, n, rc, ch.meia + 0.02f);   // 23/11/2026 (T26)\n        }\n\n" + s[i1:]
s = rep(s, """            var b = new Bounds(ch.p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(ch.p[k]); b.Encapsulate(ch.ok[k]); }
            b.Expand(2f * (ch.meia + 0.06f));
            ch.perto = Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT);
            if (!ch.perto) { for (int k = 0; k < n; k++) { ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; } return; }
""", "", "CaudaFisica.cs")
s = rep(s, """            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);""", """            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);""", "CaudaFisica.cs")
gravar("CaudaFisica.cs", s, NL); print("ok CaudaFisica.cs")

# ---------------------------------------------------------------- Pipa.cs (Rabiola)
s, NL = abrir("Pipa.cs"); s = s.replace("\r\n", "\n")
s = rep(s, """        // 22/11/2026 (T26): até 2 paredes perto da rabiola (ParedeCauda): nenhum ponto/laço passa delas
        readonly Vector3[] planoP = new Vector3[2], planoN = new Vector3[2];
        int planos;""", """        // 23/11/2026 (T26): rabiola sólida (ParedeCauda.Solida): último lugar livre e normal em que cada ponto encosta
        readonly Vector3[] okR = new Vector3[N], cnR = new Vector3[N];
        /// <summary>23/11/2026 (T26): a pipa está pousada no chão: a rabiola não sobe com o vento (só cai e deita).</summary>
        public bool pousada;""", "Pipa.cs")
s = rep(s, """                var vel = (p - prev[i]) / h;
                var w = wind.Amostra(p);
                float ax = (w.x - vel.x) * 6f;""", """                var vel = (p - prev[i]) / h;
                var w = pousada ? Vector3.zero : wind.Amostra(p);   // 23/11/2026 (T26): pousada = sem vento
                float ax = (w.x - vel.x) * 6f;""", "Pipa.cs")
s = rep(s, """            chaoT -= dt;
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
""", "Pipa.cs")
s = rep(s, """                if (ParedeCauda.Perto(points[i], planoP, planoN, planos, chaoY, 0.3f, out var nPerto))
                {""", """                var nPerto = cnR[i];
                if (nPerto != Vector3.zero)
                {""", "Pipa.cs")
gravar("Pipa.cs", s, NL); print("ok Pipa.cs")
