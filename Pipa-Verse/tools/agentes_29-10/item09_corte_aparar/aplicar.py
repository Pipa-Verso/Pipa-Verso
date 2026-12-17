# -*- coding: utf-8 -*-
"""Item 9 (29/10/2026): pipa cortada embolada na linha de quem ganhou o Rélo + aparar + "plim".
Aplica SÓ os trechos do item 9 sobre os arquivos ATUAIS (outros agentes mexem nos mesmos arquivos).
Uso: python aplicar.py <pasta Scripts> [--testar]   (--testar = só confere as âncoras, não grava)"""
import sys, os, io

MARCA = "29/10/2026 (item 9)"

def ler(p):
    with io.open(p, "r", encoding="utf-8-sig") as f: return f.read()

def gravar(p, t, bom):
    with io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(t)

def tem_bom(p):
    with open(p, "rb") as f: return f.read(3) == b"\xef\xbb\xbf"

# ---------------------------------------------------------------------------------------------- Pipa.cs
PIPA = []
PIPA.append(("""            if (state == EstadoPipa.Cortada)
            {
                float hc = dt / SUBPASSOS;
                for (int i = 0; i < SUBPASSOS && state == EstadoPipa.Cortada; i++) PassoCortada(hc);
                AtualizarVisual(dt);
                return;
            }""", """            if (state == EstadoPipa.Cortada)
            {
                float hc = dt / SUBPASSOS;
                // 29/10/2026 (item 9): embolada na linha de quem ganhou o Rélo = pendurada nela; senão vai com o vento
                for (int i = 0; i < SUBPASSOS && state == EstadoPipa.Cortada; i++) { if (EmboladaEm != null) PassoEmbolada(hc); else PassoCortada(hc); }
                if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida) AtualizarVisual(dt);   // aparada: já sumiu
                return;
            }"""))
PIPA.append(("""            if (state == EstadoPipa.Recolhendo && Vector3.Distance(position, anchor) < 2f)
            {
                state = EstadoPipa.Guardada;""", """            if (state == EstadoPipa.Recolhendo && Vector3.Distance(position, anchor) < 2f)
            {
                ApararEmboladas();   // 29/10/2026 (item 9): a pipa embolada na linha vem junto e chega na mão
                state = EstadoPipa.Guardada;"""))
PIPA.append(("""        public void Guardar()
        {
            if (!Active) return;
            state = EstadoPipa.Guardada;""", """        public void Guardar()
        {
            if (!Active) return;
            ApararEmboladas();   // 29/10/2026 (item 9): a embolada vem junto com a linha
            state = EstadoPipa.Guardada;"""))
PIPA.append(("""        void AtualizarVisual(float dt)
        {
            if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida)
            {""", """        void AtualizarVisual(float dt)
        {
            if (Embolada) { VisualEmbolada(dt); return; }   // 29/10/2026 (item 9)
            if (state == EstadoPipa.Cortada || state == EstadoPipa.Perdida)
            {"""))
PIPA.append(("""        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável""",
r"""        // ------------------------------------------------------------ 29/10/2026 (item 9): embolada na linha de quem ganhou o Rélo
        // Eduardo: "a pipa cortada fica com a rabiola embolada na linha do adversário que ganhou o Rélo, e o jogador consegue aparar".
        // A cortada fica pendurada pela rabiola (ou pela cauda do modelo, ou pelo resto da própria linha) no ponto em que as linhas se
        // cruzaram, a uma fração fixa da linha de quem ganhou: recolhendo a linha (F/Z) o nó vem para a mão e, a DIST_APARAR da mão,
        // a pipa é aparada (AoAparar). Se a linha de quem ganhou some (cortada, guardada sem recolher), a embolada se solta e cai.

        /// <summary>Pipa de quem ganhou o Rélo, em cuja linha esta pipa cortada ficou embolada; nulo = solta no vento.</summary>
        public Pipa EmboladaEm { get; private set; }
        /// <summary>Cortada e pendurada na linha de quem ganhou.</summary>
        public bool Embolada => EmboladaEm != null && state == EstadoPipa.Cortada;
        /// <summary>Quem aparou (dono da linha) e a pipa aparada. Chamado quando a embolada chega na mão de quem ganhou.</summary>
        public static event System.Action<Pipa, Pipa> AoAparar;
        /// <summary>Distância (m) do nó até a mão de quem ganhou em que a pipa embolada é pega.</summary>
        public const float DIST_APARAR = 2.2f;
        /// <summary>Comprimento (m) de rabiola entre a pipa e o nó na linha (o resto fica enrolado em volta da linha).</summary>
        const float RABIOLA_ATE_NO = 1.5f;
        const int PONTOS_ATE_NO = 5;   // 5 trechos de 0,3 m da Rabiola = 1,5 m

        float emboladaFracao, emboladaCorda, emboladaT, emboladaSolta;
        readonly System.Collections.Generic.List<Pipa> emboladasAqui = new System.Collections.Generic.List<Pipa>();
        /// <summary>Pipas cortadas emboladas na linha desta agora.</summary>
        public int QuantasEmboladas => emboladasAqui.Count;

        /// <summary>
        /// Prende esta pipa (acabou de ser cortada: <see cref="Cortar"/>) na linha de <paramref name="vencedor"/>, em
        /// <paramref name="fracao"/> (0 = mão, 1 = pipa) da linha dele. <paramref name="soltaEm"/> &gt; 0: a embolada se solta sozinha
        /// depois desses segundos e quem ganhou NÃO apara (pipa do jogador na linha de um NPC: NPC não captura, Bíblia P2 "11 · Captura").
        /// </summary>
        public void Embolar(Pipa vencedor, float fracao, float soltaEm = 0f)
        {
            if (vencedor == null || vencedor == this || state != EstadoPipa.Cortada || !vencedor.Active) return;
            EmboladaEm = vencedor;
            emboladaFracao = Mathf.Clamp(fracao, soltaEm > 0f ? 0.35f : 0.12f, 0.97f);
            emboladaT = 0f; emboladaSolta = soltaEm;
            if (!vencedor.emboladasAqui.Contains(this)) vencedor.emboladasAqui.Add(this);
            emboladaCorda = PrepararCordaEmbolada();
            var p = vencedor.PontoNaLinha(emboladaFracao, out _);
            var dd = position - p;
            if (dd.magnitude > emboladaCorda) position = p + dd.normalized * emboladaCorda;   // começa pendurada no nó (sem pulo)
            velocity *= 0.3f;
        }

        /// <summary>Solta a embolada: ela segue cortada, indo com o vento (cai para quem quiser buscar).</summary>
        public void Desembolar()
        {
            if (EmboladaEm == null) return;
            EmboladaEm.emboladasAqui.Remove(this);
            EmboladaEm = null;
            SoltarCordaEmbolada();
        }

        /// <summary>Ponto da linha desenhada (com a barriga) em <paramref name="f"/> (0 = mão, 1 = pipa) e a direção da linha ali.</summary>
        public Vector3 PontoNaLinha(float f, out Vector3 tangente)
        {
            float x = Mathf.Clamp01(f) * (linePts.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(x), linePts.Length - 2);
            tangente = linePts[i + 1] - linePts[i];
            if (tangente.sqrMagnitude < 1e-8f) tangente = position - anchor;
            tangente = tangente.sqrMagnitude > 1e-8f ? tangente.normalized : Vector3.up;
            return Vector3.Lerp(linePts[i], linePts[i + 1], x - i);
        }

        /// <summary>Quem ganhou recolheu a linha até a mão (ou guardou na hora): as emboladas vêm junto e são aparadas.</summary>
        void ApararEmboladas()
        {
            if (emboladasAqui.Count == 0) return;
            var lista = emboladasAqui.ToArray();
            foreach (var e in lista) Aparar(e);
        }

        void Aparar(Pipa e)
        {
            emboladasAqui.Remove(e);
            if (e.EmboladaEm != this || e.state != EstadoPipa.Cortada) return;
            e.EmboladaEm = null;
            e.SoltarCordaEmbolada();
            e.state = EstadoPipa.Guardada;
            e.SetVisible(false);
            AoAparar?.Invoke(this, e);
        }

        /// <summary>Comprimento (m) do centro da pipa até o nó: rabiola de laços, cauda do modelo ou o resto da própria linha.</summary>
        float PrepararCordaEmbolada()
        {
            float base_ = 0.45f * ESCALA;   // do centro até a ponta de baixo, onde a rabiola sai
            if (tail) { rabiola.Prender(PONTOS_ATE_NO); return RABIOLA_ATE_NO * 0.94f + base_; }
            var fis = PipasModelos.Fisica(kiteMesh.gameObject);
            if (fis != null && fis.TemCauda)
            {
                float usado = fis.PrepararPrender(RABIOLA_ATE_NO, out float raiz);
                if (usado > 0.2f) return usado * 0.94f + raiz;
                fis.Soltar();
            }
            return 1.2f + base_;   // sem cauda: o pedaço da própria linha que ficou enroscado
        }

        void SoltarCordaEmbolada()
        {
            rabiola.Soltar();
            var fis = kiteMesh != null ? PipasModelos.Fisica(kiteMesh.gameObject) : null;
            if (fis != null) fis.Soltar();
            if (lineObj != null) lineObj.enabled = false;
        }

        /// <summary>Pendurada no nó: gravidade e vento na vela (tremulando), presa a no máximo <see cref="emboladaCorda"/> do nó.</summary>
        void PassoEmbolada(float dt)
        {
            var v = EmboladaEm;
            if (v == null || !v.Active) { Desembolar(); PassoCortada(dt); return; }
            emboladaT += dt;
            if (emboladaSolta > 0f && emboladaT >= emboladaSolta) { Desembolar(); velocity.y += 1f; PassoCortada(dt); return; }
            var P = v.PontoNaLinha(emboladaFracao, out _);
            if (emboladaSolta <= 0f && emboladaT > 1f && (P - v.anchor).magnitude < DIST_APARAR) { v.Aparar(this); return; }

            var wind = windField.Amostra(position);
            var apparent = wind - velocity;
            float speed = apparent.magnitude;
            float q = 0.5f * DENSIDADE_AR * speed * speed;
            tumble += dt * 2.2f;
            var force = new Vector3(0f, -GRAVIDADE * MassaTotal, 0f);
            if (speed > 1e-4f)
            {
                force += apparent * ((drag * 1.8f * area * q) / speed);
                // a vela tremula pendurada (o vento bate de um lado e do outro)
                force.x += 0.3f * area * q * Mathf.Sin(tumble * 1.3f);
                force.z += 0.3f * area * q * Mathf.Cos(tumble * 0.9f);
            }
            velocity += force * (dt / MassaTotal);
            velocity *= 1f - 0.6f * dt;
            prev = position;
            position += velocity * dt;
            // presa pela rabiola: no máximo a corda até o nó (inextensível); a velocidade para fora (relativa ao nó) some
            var r = position - P;
            float L = r.magnitude;
            if (L > emboladaCorda && L > 1e-5f)
            {
                r /= L;
                position = P + r * emboladaCorda;
                float radial = Vector3.Dot(velocity, r);
                if (radial > 0f) velocity -= r * radial;
            }
            // nada entra em nada: a rabiola não atravessa telhado/muro/chão — o raio sai do NÓ até a pipa (30/10: do ponto anterior ela
            // ficava presa atrás de uma parede enquanto a linha seguia, a 22 m do nó); bateu = a pipa fica no lado do nó, encostada
            var dn = position - P; float ln = dn.magnitude;
            if (ln > 1e-4f && Physics.Raycast(P, dn / ln, out var hit, ln + 0.15f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
            {
                position = P + dn / ln * Mathf.Max(0f, hit.distance - 0.12f);
                velocity = Vector3.ProjectOnPlane(velocity, hit.normal) * 0.5f;
            }
        }

        /// <summary>Pendurada pela rabiola: a ponta de baixo da pipa aponta para o nó; a vela fica de frente para o vento e tremula.</summary>
        void VisualEmbolada(float dt)
        {
            var v = EmboladaEm;
            var P = v.PontoNaLinha(emboladaFracao, out var tang);
            var paraNo = P - position;
            if (paraNo.sqrMagnitude < 1e-6f) paraNo = Vector3.up;
            paraNo.Normalize();
            nose = -paraNo;   // presa pela ponta de baixo: o bico fica do lado oposto ao nó
            var w = windField.Amostra(position);
            var face = w - nose * Vector3.Dot(w, nose);
            if (face.sqrMagnitude < 1e-4f) face = Tri.Cruz(nose, tang);
            if (face.sqrMagnitude < 1e-6f) face = Tri.Cruz(nose, Vector3.right);
            face.Normalize();
            var rot = Quaternion.AngleAxis(Mathf.Sin(tumble * 1.7f) * 30f, nose) * Quaternion.LookRotation(face, nose);
            kiteMesh.SetPositionAndRotation(position, rot);
            var cauda = position + nose * (-0.45f * ESCALA);
            var fis = tail ? null : PipasModelos.Fisica(kiteMesh.gameObject);
            if (tail)
            {
                lineObj.enabled = false;
                rabiola.SetVisible(true);
                rabiola.Update(dt, cauda, P, tang);
            }
            else if (fis != null && fis.Presa)
            {
                lineObj.enabled = false;
                fis.pontaPresa = P; fis.eixoPreso = tang;
            }
            else
            {
                // sem cauda: o resto da própria linha, da ponta de baixo até o nó, e enrolado em volta da linha de quem ganhou
                lineObj.enabled = true;
                int n = linePts.Length, ate = 20;
                float corda = Vector3.Distance(cauda, P);
                for (int i = 0; i <= ate; i++)
                {
                    float t = i / (float)ate;
                    var p = Vector3.Lerp(cauda, P, t);
                    p.y -= Mathf.Max(0f, 1.25f - corda) * 0.5f * 4f * t * (1f - t);   // folga: a linha faz barriga
                    lineObj.SetPosition(i, p);
                }
                for (int i = ate + 1; i < n; i++) lineObj.SetPosition(i, Enrolada(P, tang, i - ate));
            }
        }

        /// <summary>Ponto <paramref name="j"/> da parte enrolada em volta da linha, perto do nó (bolo de voltas de 3,5 cm de raio).</summary>
        public static Vector3 Enrolada(Vector3 no, Vector3 eixo, int j)
        {
            var u = Tri.Cruz(eixo, Vector3.up);
            if (u.sqrMagnitude < 1e-6f) u = Tri.Cruz(eixo, Vector3.right);
            u.Normalize();
            var w = Tri.Cruz(eixo, u).normalized;
            float a = j * 2.3f, ao = ((j * 7) % 11 - 5) * 0.022f;   // voltas desencontradas ao longo de ±11 cm: embolado, não mola
            float raio = 0.025f + 0.012f * Mathf.Sin(j * 1.9f);
            return no + eixo * ao + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * raio;
        }

        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável"""))
PIPA.append(('''        public void Sumir()
        {
            state = EstadoPipa.Guardada;''', '''        public void Sumir()
        {
            Desembolar();   // 29/10/2026 (item 9): sumiu = não fica pendurada (nem é aparada depois)
            state = EstadoPipa.Guardada;'''))
PIPA.append(('''        public void Lancar(Vector3 hand)
        {''', '''        public void Lancar(Vector3 hand)
        {
            if (EmboladaEm != null) Desembolar();   // 29/10/2026 (item 9)'''))
# Rabiola: ponta presa no nó + o resto enrolado na linha
PIPA.append(("""        public void Update(float dt, Vector3 head)
        {
            var cam = Camera.main;""", """        // 29/10/2026 (item 9): rabiola embolada na linha de outra pipa — o ponto presoIdx fica no nó, os seguintes enrolados na linha
        int presoIdx = -1;
        Vector3 presoP, presoEixo = Vector3.up;
        /// <summary>Prende o ponto <paramref name="idx"/> (trechos de 0,3 m a partir da pipa) no nó; os pontos depois dele enrolam na linha.</summary>
        public void Prender(int idx) => presoIdx = Mathf.Clamp(idx, 2, n - 1);
        /// <summary>A rabiola volta a ficar solta.</summary>
        public void Soltar() => presoIdx = -1;
        /// <summary>Passo com a rabiola presa no nó <paramref name="no"/> da linha de direção <paramref name="eixo"/>.</summary>
        public void Update(float dt, Vector3 head, Vector3 no, Vector3 eixo)
        {
            presoP = no; presoEixo = eixo.sqrMagnitude > 1e-8f ? eixo.normalized : Vector3.up;
            Update(dt, head);
        }

        public void Update(float dt, Vector3 head)
        {
            var cam = Camera.main;"""))
PIPA.append(("""            for (int iter = 0; iter < 3; iter++)
            {
                for (int i = 1; i < n; i++)
                {
                    var a = points[i - 1];
                    var b = points[i];
                    var dv = b - a;
                    float len = dv.magnitude;
                    if (len < 1e-6f) len = 1e-6f;
                    float k = (len - SEG) / len;
                    if (i == 1) points[i] = b - dv * k;
                    else { points[i - 1] = a + dv * k * 0.5f; points[i] = b - dv * k * 0.5f; }
                }
            }""", """            // 29/10/2026 (item 9): embolada — o ponto presoIdx fica no nó e os seguintes enrolados na linha (fora do cálculo)
            int fim = presoIdx > 0 ? Mathf.Min(presoIdx, n - 1) : n - 1;
            if (presoIdx > 0)
            {
                points[fim] = presoP; prev[fim] = presoP;
                for (int i = fim + 1; i < n; i++) { points[i] = Pipa.Enrolada(presoP, presoEixo, i - fim); prev[i] = points[i]; }
            }
            for (int iter = 0; iter < (presoIdx > 0 ? 8 : 3); iter++)
            {
                for (int i = 1; i <= fim; i++)
                {
                    var a = points[i - 1];
                    var b = points[i];
                    var dv = b - a;
                    float len = dv.magnitude;
                    if (len < 1e-6f) len = 1e-6f;
                    float k = (len - SEG) / len;
                    if (presoIdx > 0 && i == fim) points[i - 1] = a + dv * k;   // a ponta presa no nó não sai do lugar
                    else if (i == 1) points[i] = b - dv * k;
                    else { points[i - 1] = a + dv * k * 0.5f; points[i] = b - dv * k * 0.5f; }
                }
            }"""))

# ---------------------------------------------------------------------------------------------- CaudaFisica.cs
CAUDA = []
CAUDA.append(("""                ch.prev[k] += (novo - ch.p[k]) * 0.9f;
                ch.p[k] = novo;
            }
        }""", """                ch.prev[k] += (novo - ch.p[k]) * 0.9f;
                ch.p[k] = novo;
            }
            if (ch == presa && pontaPresa.HasValue) PrenderCadeia(ch, esc);   // 29/10/2026 (item 9)
        }

        // ------------------------------------------------------------ 29/10/2026 (item 9): cauda embolada na linha de outra pipa
        /// <summary>Nó na linha de quem ganhou o Rélo (a pipa passa todo quadro); nulo = cauda solta.</summary>
        public Vector3? pontaPresa;
        /// <summary>Direção da linha no nó (o resto da cauda enrola em volta dela).</summary>
        public Vector3 eixoPreso = Vector3.up;
        Cadeia presa; int presaIdx = -1;
        /// <summary>Uma cadeia está presa no nó.</summary>
        public bool Presa => presa != null;

        /// <summary>
        /// Escolhe a cadeia mais longa presa na pipa (rabo/rabiola/fita) e o ponto dela a até <paramref name="maxComp"/> m (escala do mundo)
        /// da raiz, que vai ficar no nó. Devolve o comprimento da raiz até esse ponto (0 = sem cauda) e, em <paramref name="raizDist"/>,
        /// a distância do centro da pipa até a raiz da cadeia.
        /// </summary>
        public float PrepararPrender(float maxComp, out float raizDist)
        {
            Preparar();
            raizDist = 0f; presa = null; presaIdx = -1; pontaPresa = null;
            float esc = transform.lossyScale.x, melhor = 0f;
            foreach (var ch in cadeias)
            {
                if (ch.pai >= 0) continue;
                float s = 0f; foreach (var l in ch.L) s += l * esc;
                if (s > melhor) { melhor = s; presa = ch; }
            }
            if (presa == null) return 0f;
            float acc = 0f; int idx = 1;
            for (int k = 1; k < presa.L.Length; k++) { if (acc + presa.L[k] * esc > maxComp && k > 1) break; acc += presa.L[k] * esc; idx = k; }
            presaIdx = idx;
            raizDist = Vector3.Distance(transform.position, transform.TransformPoint(presa.rest[0]));
            return acc;
        }

        /// <summary>A cauda volta a ficar solta.</summary>
        public void Soltar() { presa = null; presaIdx = -1; pontaPresa = null; }

        /// <summary>Ponto presaIdx fixo no nó, a raiz na pipa, os trechos entre os dois com o comprimento certo; o que passa do nó enrola na linha.</summary>
        void PrenderCadeia(Cadeia ch, float esc)
        {
            int n = ch.p.Length, m = Mathf.Clamp(presaIdx, 1, n - 1);
            var P = pontaPresa.Value;
            for (int it = 0; it < 8; it++)
            {
                ch.p[m] = P;
                for (int k = 1; k <= m; k++)
                {
                    var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude; if (len < 1e-6f) continue;
                    var corr = dv * ((len - ch.L[k] * esc) / len);
                    if (k == m) { if (k > 1) ch.p[k - 1] += corr; }
                    else if (k == 1) ch.p[k] -= corr;
                    else { ch.p[k - 1] += corr * 0.5f; ch.p[k] -= corr * 0.5f; }
                }
            }
            ch.p[m] = P; ch.prev[m] = P;
            for (int k = m + 1; k < n; k++) { ch.p[k] = Pipa.Enrolada(P, eixoPreso, k - m); ch.prev[k] = ch.p[k]; }
        }"""))

# ---------------------------------------------------------------------------------------------- CombateLinha.cs
COMBATE = []
COMBATE.append(("""            public bool corte;
            public Pipa loser, winner;""", """            public bool corte;
            public Pipa loser, winner;
            /// <summary>29/10/2026 (item 9): onde as linhas se cruzaram, na linha de quem ganhou (0 = mão, 1 = pipa): ali a cortada embola.</summary>
            public float fracaoVencedor;"""))
COMBATE.append(("""                    float d = MinDistancia(a, na, b, nb);""", """                    float d = MinDistancia(a, na, b, nb, out float fa, out float fb);"""))
COMBATE.append(("SUBST_TODOS", "loser = kb, winner = ka }", "loser = kb, winner = ka, fracaoVencedor = fa }"))
COMBATE.append(("SUBST_TODOS", "loser = ka, winner = kb }", "loser = ka, winner = kb, fracaoVencedor = fb }"))
COMBATE.append(("""        static float MinDistancia(Vector3[] a, int na, Vector3[] b, int nb)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i + 1 < na; i++)
                for (int j = 0; j + 1 < nb; j++)
                {
                    float d = DistanciaSegmentos(a[i], a[i + 1], b[j], b[j + 1]);
                    if (d < best) best = d;
                }
            return best;
        }

        static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe)
        {""", """        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>
        static float MinDistancia(Vector3[] a, int na, Vector3[] b, int nb, out float fa, out float fb)
        {
            float best = float.PositiveInfinity;
            fa = fb = 0.5f;
            for (int i = 0; i + 1 < na; i++)
                for (int j = 0; j + 1 < nb; j++)
                {
                    float d = DistanciaSegmentos(a[i], a[i + 1], b[j], b[j + 1], out float s, out float t);
                    if (d < best) { best = d; fa = (i + s) / Mathf.Max(1, na - 1); fb = (j + t) / Mathf.Max(1, nb - 1); }
                }
            return best;
        }

        static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe) => DistanciaSegmentos(p0, pe, q0, qe, out _, out _);

        static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe, out float sOut, out float tOut)
        {"""))
COMBATE.append(("""            s = a > 1e-8f ? Mathf.Clamp01((b * t - d) / a) : 0f;
            return Vector3.Distance(p0 + u * s, q0 + v * t);""", """            s = a > 1e-8f ? Mathf.Clamp01((b * t - d) / a) : 0f;
            sOut = s; tOut = t;
            return Vector3.Distance(p0 + u * s, q0 + v * t);"""))

# ---------------------------------------------------------------------------------------------- Missao.cs
MISSAO = []
MISSAO.append(("""        public System.Action aoJogadorCortar;""", """        public System.Action aoJogadorCortar;
        /// <summary>29/10/2026 (item 9): o jogador aparou a pipa de um empinador (nome do dono); o Jogo põe a pipa na bag.</summary>
        public System.Action<string> aoJogadorAparar;
        /// <summary>29/10/2026 (item 9): segundos que a pipa do jogador fica embolada na linha do moleque antes de se soltar e cair.</summary>
        const float SOLTA_DO_MOLEQUE = 5f;

        void OnEnable() => Pipa.AoAparar += AoAparar;
        void OnDisable() => Pipa.AoAparar -= AoAparar;

        /// <summary>29/10/2026 (item 9): a pipa cortada embolada na linha do jogador chegou na mão dele (recolheu a linha).</summary>
        void AoAparar(Pipa quem, Pipa aparada)
        {
            if (quem == null || quem != pipaJogador) return;
            var dono = praca_.Find(e => e.kite == aparada);
            if (dono == null) return;
            dono.bot.AoCortar(true);   // a criança solta outra pipa daqui a 7 s
            aoJogadorAparar?.Invoke(dono.nome);
        }"""))
MISSAO.append(("""            corte.feito = true;
            if (pv.Active) pv.Cortar();""", """            corte.feito = true;
            if (pv.Active) pv.Cortar();
            if (Vector3.Distance(jogador.Posicao, pv.position) < 90f) PipaVerse.Audio.SomPlim.Tocar(pv.position);   // 29/10/2026 (item 9): "plim" do corte"""))
MISSAO.append(("""                if (!e.correndo && (e.kite.state == EstadoPipa.Cortada || e.kite.state == EstadoPipa.Perdida)) CorrerAtras(e);""",
"""                if (!e.correndo && !e.kite.Embolada && (e.kite.state == EstadoPipa.Cortada || e.kite.state == EstadoPipa.Perdida)) CorrerAtras(e);   // embolada na linha do jogador: não corre (item 9)"""))
MISSAO.append(("""                if (!ev.corte || ev.loser == null) continue;
                if (ev.loser == pipaJogador) hud.Toast($"{Dono(ev.winner)} cortou sua pipa! Vá buscar.", "ruim", 2.4f);
                else if (ev.winner == pipaJogador)
                {
                    aoJogadorCortar?.Invoke();
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}! {Jogo.TextoRecompensaCorte}", "bom", 2.4f);
                    jogador.personagem?.Tocar("comemorar");
                }""", """                if (!ev.corte || ev.loser == null) continue;
                // 29/10/2026 (item 9): "plim" no corte; a cortada fica embolada pela rabiola na linha de quem ganhou o Rélo
                bool comJogador = ev.loser == pipaJogador || ev.winner == pipaJogador;
                if (comJogador) PipaVerse.Audio.SomPlim.Tocar();
                else if (Vector3.Distance(jogador.Posicao, ev.loser.position) < 90f) PipaVerse.Audio.SomPlim.Tocar(ev.loser.position);
                if (ev.loser == pipaJogador)
                {
                    hud.Toast($"{Dono(ev.winner)} cortou sua pipa! Vá buscar.", "ruim", 2.4f);
                    // na linha do moleque ela embola uns segundos e se solta (cai para o jogador buscar, como sempre): NPC não captura
                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor, SOLTA_DO_MOLEQUE);
                }
                else if (ev.winner == pipaJogador)
                {
                    aoJogadorCortar?.Invoke();
                    hud.Toast($"Você cortou a pipa de {Dono(ev.loser)}! {Jogo.TextoRecompensaCorte} Recolha a linha para aparar.", "bom", 3f);
                    jogador.personagem?.Tocar("comemorar");
                    ev.loser.Embolar(ev.winner, ev.fracaoVencedor);   // fica na linha do jogador até ele recolher (aparar)
                }"""))

# ---------------------------------------------------------------------------------------------- JogoDemo.cs
DEMO = []
DEMO.append(("""            missao.aoJogadorCortar = RecompensaCorte;   // +10 Reelo Coins por pipa cortada (JogoRecompensas)""",
"""            missao.aoJogadorCortar = RecompensaCorte;   // +10 Reelo Coins por pipa cortada (JogoRecompensas)
            missao.aoJogadorAparar = AoApararPipa;      // 29/10/2026 (item 9): pipa aparada vai para a bag (JogoAparar)"""))

DESAFIO = []
DESAFIO.append(('''                    if (!e.corte || e.loser == null) continue;
                    if (e.loser == pipa) cortouJogador = true;''', '''                    if (!e.corte || e.loser == null) continue;
                    PipaVerse.Audio.SomPlim.Tocar();   // 29/10/2026 (item 9): "plim" do corte
                    if (e.loser == pipa) cortouJogador = true;'''))

ARQS = [("Pipa.cs", PIPA), ("CaudaFisica.cs", CAUDA), ("CombateLinha.cs", COMBATE), ("Demo/Missao.cs", MISSAO), ("JogoDemo.cs", DEMO), ("JogoCapitulo2Desafio.cs", DESAFIO)]

def aplicar(raiz, testar):
    if not testar and not aplicar(raiz, True): return False
    ok = True
    for rel, lista in ARQS:
        p = os.path.join(raiz, rel)
        t = ler(p).replace("\r\n", "\n")
        crlf = b"\r\n" in open(p, "rb").read()
        if MARCA in t:
            print(f"[{rel}] já tem o item 9 — pulado"); continue
        for item in lista:
            if item[0] == "SUBST_TODOS":
                c = t.count(item[1])
                if c == 0: print(f"[{rel}] FALTA (todos): {item[1]!r}"); ok = False; continue
                t = t.replace(item[1], item[2]); continue
            velho, novo = item
            c = t.count(velho)
            if c != 1:
                print(f"[{rel}] âncora {c}x (precisa 1): {velho.splitlines()[0]!r}"); ok = False; continue
            t = t.replace(velho, novo)
        if not testar and ok:
            if crlf: t = t.replace("\n", "\r\n")
            gravar(p, t, tem_bom(p))
            print(f"[{rel}] gravado")
    return ok

if __name__ == "__main__":
    raiz = sys.argv[1]; testar = "--testar" in sys.argv
    r = aplicar(raiz, testar)
    print("OK" if r else "FALHOU")
    sys.exit(0 if r else 1)
