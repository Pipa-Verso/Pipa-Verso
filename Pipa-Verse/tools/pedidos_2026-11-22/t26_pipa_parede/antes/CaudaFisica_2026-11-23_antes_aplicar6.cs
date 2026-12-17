using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 28/10/2026 (Eduardo: "Não quero que você tire essas coisas, fitas, biruta, rabiola, faça a física pra elas"): física das caudas das
    /// 49 pipas-modelo (<see cref="PipasModelos"/>). A cauda é a malha aprovada no Blender, com pele: cada fita, rabo, biruta, franja e a
    /// linha da rabiola é uma cadeia de ossos "cNN_KK" (KK = 0..n, o último é a ponta); laços, tiras e nós vão presos na cadeia mais perto
    /// (tools/historia/cap2/pipa/modelos_ref/cauda_ossos.py). Cada cadeia é uma corrente de pontos (Verlet, como a <see cref="Rabiola"/>):
    /// gravidade, arrasto puxando para o vento, comprimento fixo de cada trecho e o chão (deita em vez de atravessar). O osso 0 segue a
    /// pipa (ou o ponto da cadeia-mãe onde a cadeia está presa: franjas na boca da biruta). Os mesmos ossos existem em LOD0/1/2: todos
    /// recebem o mesmo resultado. Sem vento (<see cref="vento"/> nulo: dentro da loja, na mão) a cauda só cai e balança.
    /// </summary>
    public class CaudaFisica : MonoBehaviour
    {
        /// <summary>Vento do mundo (a pipa empinada passa o dela); nulo = parado.</summary>
        public Vento vento;
        /// <summary>23/11/2026 (T26): a pipa está caída/pousada no chão: a cauda não sobe com o vento (só cai e deita).</summary>
        public bool pousada;
        const float ARRASTO = 5f, AMORTECE = 0.985f, PASSO = 1f / 45f;
        static readonly Vector3 G = new Vector3(0f, -9.81f, 0f);

        class Cadeia
        {
            public int pai = -1, osPai;
            public readonly List<Transform[]> conjuntos = new List<Transform[]>();   // um por LOD
            public Vector3[] rest, restDir, p, prev; public Quaternion[] restRot; public float[] L;
            /// <summary>23/11/2026 (T26): último lugar livre de cada ponto (fora do cenário), normal da superfície em que o ponto encosta
            /// (zero = solto), rotação final de cada osso; perto = a caixa da cadeia toca o cenário (senão nada é procurado).</summary>
            public Vector3[] ok, cn; public Quaternion[] rw; public bool perto;
            /// <summary>23/11/2026 (T26): meia-espessura (m) da fita (na direção perpendicular a ela) e eixo da largura no espaço da pipa.</summary>
            public float esp; public Vector3 largK = Vector3.right;
            /// <summary>23/11/2026 (T26): meia-largura (m) da fita/rabo desta cadeia, medida na malha: a borda da fita, e não só o osso,
            /// fica fora do chão e da parede (a fita deitada de lado entrava 12 cm no chão).</summary>
            public float meia;
        }
        /// <summary>Por LOD (mesma ordem dos conjuntos de ossos): as malhas com pele dele. Só se mexe nos ossos do LOD desenhado.</summary>
        readonly List<SkinnedMeshRenderer[]> peles = new List<SkinnedMeshRenderer[]>();
        bool[] desenhado = new bool[0], antes = new bool[0];
        readonly List<Cadeia> cadeias = new List<Cadeia>();
        bool pronto, iniciado;
        float acumulado; int quadro;
        Vector3 ultimaRaiz;

        /// <summary>Tem alguma cadeia (a pipa-modelo tem cauda com ossos).</summary>
        public bool TemCauda { get { Preparar(); return cadeias.Count > 0; } }

        void Preparar()
        {
            if (pronto) return;
            pronto = true;
            var porNome = new Dictionary<string, List<Transform>>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                var n = t.name;
                if (n.Length != 6 || n[0] != 'c' || n[3] != '_') continue;
                if (!porNome.TryGetValue(n, out var l)) porNome[n] = l = new List<Transform>();
                l.Add(t);
            }
            var ids = new SortedDictionary<int, SortedDictionary<int, List<Transform>>>();
            foreach (var kv in porNome)
            {
                if (!int.TryParse(kv.Key.Substring(1, 2), out int c) || !int.TryParse(kv.Key.Substring(4, 2), out int k)) continue;
                if (!ids.TryGetValue(c, out var d)) ids[c] = d = new SortedDictionary<int, List<Transform>>();
                d[k] = kv.Value;
            }
            var indice = new Dictionary<int, int>();
            foreach (var kv in ids)
            {
                var ossos = new List<List<Transform>>(kv.Value.Values);
                int n = ossos.Count, sets = int.MaxValue;
                foreach (var o in ossos) sets = Mathf.Min(sets, o.Count);
                if (n < 2 || sets == 0) continue;
                var ch = new Cadeia();
                for (int s = 0; s < sets; s++) { var arr = new Transform[n]; for (int k = 0; k < n; k++) arr[k] = ossos[k][s]; ch.conjuntos.Add(arr); }
                var refs = ch.conjuntos[0];
                ch.rest = new Vector3[n]; ch.restDir = new Vector3[n]; ch.restRot = new Quaternion[n]; ch.L = new float[n];
                ch.p = new Vector3[n]; ch.prev = new Vector3[n];
                var qi = Quaternion.Inverse(transform.rotation);
                for (int k = 0; k < n; k++) { ch.rest[k] = transform.InverseTransformPoint(refs[k].position); ch.restRot[k] = qi * refs[k].rotation; }
                for (int k = 0; k < n; k++)
                {
                    ch.restDir[k] = k < n - 1 ? ch.rest[k + 1] - ch.rest[k] : ch.rest[k] - ch.rest[k - 1];
                    if (k > 0) ch.L[k] = (ch.rest[k] - ch.rest[k - 1]).magnitude;
                }
                var paiT = refs[0].parent;
                if (paiT != null && paiT.name.Length == 6 && paiT.name[0] == 'c' && int.TryParse(paiT.name.Substring(1, 2), out int pc) && int.TryParse(paiT.name.Substring(4, 2), out int pk))
                { ch.pai = pc; ch.osPai = pk; }
                indice[kv.Key] = cadeias.Count;
                cadeias.Add(ch);
            }
            // as malhas com pele de cada conjunto (o conjunto s é o LOD s: os ossos de cada glb ficam debaixo do LOD dele)
            if (cadeias.Count > 0)
            {
                var todas = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var osso0 in cadeias[0].conjuntos.ConvertAll(c => c[0]))
                {
                    var l = new List<SkinnedMeshRenderer>();
                    foreach (var smr in todas) foreach (var b in smr.bones) if (b == osso0) { l.Add(smr); break; }
                    peles.Add(l.ToArray());
                }
                desenhado = new bool[peles.Count]; antes = new bool[peles.Count];
            }
            MedirLarguras();   // 23/11/2026 (T26)
            // pai: índice na lista (as cadeias-mãe vêm antes: número menor)
            foreach (var ch in cadeias) if (ch.pai >= 0) ch.pai = indice.TryGetValue(ch.pai, out int i) ? i : -1;
            // as malhas se mexem além da caixa importada: aumenta a caixa (senão some na borda da tela)
            float maior = 0f;
            foreach (var ch in cadeias) { float s = 0f; foreach (var l in ch.L) s += l; maior = Mathf.Max(maior, s); }
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var b = smr.localBounds; float e = maior / Mathf.Max(1e-4f, smr.rootBone != null ? smr.rootBone.lossyScale.x / transform.lossyScale.x : 1f);
                b.Expand(e * 2f); smr.localBounds = b; smr.updateWhenOffscreen = false;
            }
        }

        class Larguras { public float[] meia, esp; public Vector3[] eixo; }
        static readonly Dictionary<int, Larguras> largCache = new Dictionary<int, Larguras>();

        /// <summary>
        /// 23/11/2026 (T26): de cada cadeia, medida na malha em repouso (LOD0): meia-largura (maior afastamento de um vértice ao trecho
        /// de osso mais perto), o eixo dessa largura (no espaço da pipa) e a meia-espessura (afastamento na direção perpendicular à
        /// fita). Uma vez por malha (cache): as pipas iguais reaproveitam.
        /// </summary>
        void MedirLarguras()
        {
            if (peles.Count == 0 || peles[0].Length == 0 || peles[0][0] == null || peles[0][0].sharedMesh == null) return;
            int chave = peles[0][0].sharedMesh.GetInstanceID();
            int nc = cadeias.Count;
            if (!largCache.TryGetValue(chave, out var lg) || lg.meia.Length != nc)
            {
                lg = new Larguras { meia = new float[nc], esp = new float[nc], eixo = new Vector3[nc] };
                var offs = new List<Vector3>(); var segs = new List<Vector3>(); var quem = new List<int>();
                var tmp = new Mesh(); var vs = new List<Vector3>();
                foreach (var smr in peles[0])
                {
                    if (smr == null) continue;
                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = smr.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Count; i += 2)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]); int melhor = -1; float md = float.MaxValue; Vector3 cp = w, sg = Vector3.down;
                        for (int c = 0; c < nc; c++)
                        {
                            var os = cadeias[c].conjuntos[0];
                            for (int k = 0; k < os.Length - 1; k++)
                            {
                                Vector3 a = os[k].position, ab = os[k + 1].position - a;
                                float t = ab.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(w - a, ab) / ab.sqrMagnitude) : 0f;
                                var q = a + ab * t; float d2 = (q - w).sqrMagnitude;
                                if (d2 < md) { md = d2; melhor = c; cp = q; sg = ab; }
                            }
                        }
                        if (melhor < 0) continue;
                        offs.Add(w - cp); segs.Add(sg.sqrMagnitude > 1e-10f ? sg.normalized : Vector3.down); quem.Add(melhor);
                    }
                }
                Object.Destroy(tmp);
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; float m = offs[j].magnitude;
                    if (m > lg.meia[c]) { lg.meia[c] = m; lg.eixo[c] = offs[j] / m; }
                }
                for (int j = 0; j < offs.Count; j++)
                {
                    int c = quem[j]; var nr = Vector3.Cross(segs[j], lg.eixo[c]);
                    if (nr.sqrMagnitude < 1e-6f) continue;
                    lg.esp[c] = Mathf.Max(lg.esp[c], Mathf.Abs(Vector3.Dot(offs[j], nr.normalized)));
                }
                for (int c = 0; c < nc; c++)
                {
                    lg.meia[c] = Mathf.Min(lg.meia[c], 0.25f); lg.esp[c] = Mathf.Min(lg.esp[c], lg.meia[c]);
                    var e = transform.InverseTransformDirection(lg.eixo[c]);
                    lg.eixo[c] = e.sqrMagnitude > 1e-8f ? e.normalized : Vector3.right;
                }
                largCache[chave] = lg;
            }
            for (int c = 0; c < nc; c++) { cadeias[c].meia = lg.meia[c]; cadeias[c].esp = lg.esp[c]; cadeias[c].largK = lg.eixo[c]; }
        }

        void Reiniciar()
        {
            foreach (var ch in cadeias)
            {
                int n = ch.p.Length;
                if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; }
                for (int k = 0; k < n; k++) { ch.p[k] = transform.TransformPoint(ch.rest[k]); ch.prev[k] = ch.p[k]; ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; }
            }
            iniciado = true;
            ultimaRaiz = transform.position;
        }

        void LateUpdate() => Avancar(Time.deltaTime);

        /// <summary>Avança a física <paramref name="dt"/> s (o LateUpdate chama todo quadro; a prova em modo de edição chama direto, com <paramref name="sempre"/>).</summary>
        public void Avancar(float dt, bool sempre = false)
        {
            Preparar();
            if (cadeias.Count == 0) { enabled = false; return; }
            if (!iniciado || (transform.position - ultimaRaiz).sqrMagnitude > 25f) Reiniciar();   // teleporte: volta a pendurar
            ultimaRaiz = transform.position;
            // longe da câmera calcula menos vezes (o passo acumula); a forma continua certa, só menos suave
            acumulado += dt; quadro++;
            var cam = Camera.main;
            float d2 = cam != null && !sempre ? (cam.transform.position - transform.position).sqrMagnitude : 0f;
            // qual LOD está na tela agora (só os ossos dele se mexem); fora da tela calcula raramente (a cauda não aparece)
            bool algum = sempre, apareceu = false;
            for (int s = 0; s < peles.Count; s++)
            {
                bool v = sempre; foreach (var r in peles[s]) if (r != null && r.isVisible) { v = true; break; }
                desenhado[s] = v; algum |= v; apareceu |= v && !antes[s]; antes[s] = v;
            }
            if (apareceu && iniciado) foreach (var ch in cadeias) Aplicar(ch);   // o LOD que acabou de aparecer já entra na pose atual
            int cada = !algum ? 16 : d2 < 30f * 30f ? 1 : d2 < 70f * 70f ? 2 : d2 < 130f * 130f ? 4 : 8;
            if (quadro % cada != 0) return;
            dt = Mathf.Min(acumulado, 0.2f); acumulado = 0f;
            int passos = Mathf.Clamp(Mathf.CeilToInt(dt / PASSO), 1, 4); float h = dt / passos;
            float esc = transform.lossyScale.x;
            for (int s = 0; s < passos; s++) foreach (var ch in cadeias) Passo(ch, h, esc);
            foreach (var ch in cadeias) Chao(ch, dt);
            foreach (var ch in cadeias) Aplicar(ch);
        }

        void Passo(Cadeia ch, float h, float esc)
        {
            int n = ch.p.Length;
            // ponta presa: na pipa ou no ponto da cadeia-mãe (mesmo deslocamento do modelo)
            if (ch.pai < 0) ch.p[0] = transform.TransformPoint(ch.rest[0]);
            else { var m = cadeias[ch.pai]; ch.p[0] = m.p[ch.osPai] + transform.TransformVector(ch.rest[0] - m.rest[ch.osPai]); }
            ch.prev[0] = ch.p[0];
            for (int k = 1; k < n; k++)
            {
                var p = ch.p[k]; var vel = (p - ch.prev[k]) / h;
                var w = vento != null && !pousada ? vento.Amostra(p) : Vector3.zero;   // 23/11/2026 (T26): pousada = sem vento
                var a = (w - vel) * ARRASTO + G;
                ch.prev[k] = p;
                ch.p[k] = p + vel * (h * AMORTECE) + a * (h * h);
            }
            // comprimento: 3 voltas de correção dividida (suaviza) e no fim cada ponto vai para a distância exata do anterior,
            // a partir da ponta presa (a fita/linha não estica nada); o que a correção tira vira menos velocidade (não ganha energia)
            for (int it = 0; it < 3; it++)
                for (int k = 1; k < n; k++)
                {
                    var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude; if (len < 1e-6f) continue;
                    float alvo = ch.L[k] * esc; var corr = dv * ((len - alvo) / len);
                    if (k == 1) ch.p[k] -= corr; else { ch.p[k - 1] += corr * 0.5f; ch.p[k] -= corr * 0.5f; }
                }
            for (int k = 1; k < n; k++)
            {
                var dv = ch.p[k] - ch.p[k - 1]; float len = dv.magnitude;
                var novo = len > 1e-6f ? ch.p[k - 1] + dv * (ch.L[k] * esc / len) : ch.p[k - 1] + Vector3.down * (ch.L[k] * esc);
                ch.prev[k] += (novo - ch.p[k]) * 0.9f;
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
        }

        /// <summary>
        /// 23/11/2026 (T26, Eduardo: "objetos são sólidos, nada entra em nada"): cada ponto da cadeia é uma esfera da espessura da fita
        /// que vai do último lugar livre até o novo e para na superfície (chão, parede, teto, beiral, laje — qualquer lado), escorregando
        /// nela; o trecho do osso de cima até ele não atravessa quina. Antes era um só chão (raio da ponta) e 2 planos de parede: a fita
        /// subia com o vento por baixo dos beirais e entrava no chão longe da ponta. Pipa no céu, longe de tudo: 1 CheckBox e mais nada.
        /// </summary>
        void Chao(Cadeia ch, float dt)
        {
            int n = ch.p.Length;
            if (ch.ok == null) { ch.ok = new Vector3[n]; ch.cn = new Vector3[n]; ch.rw = new Quaternion[n]; for (int k = 0; k < n; k++) ch.ok[k] = ch.p[k]; }
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float rc = Mathf.Max(0.015f, ch.esp + 0.012f);
            var b = new Bounds(ch.p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(ch.p[k]); b.Encapsulate(ch.ok[k]); }
            b.Expand(2f * (ch.meia + 0.06f));
            ch.perto = Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT);
            if (!ch.perto) { for (int k = 0; k < n; k++) { ch.ok[k] = ch.p[k]; ch.cn[k] = Vector3.zero; } return; }
            ch.ok[0] = ch.p[0];
            for (int k = 1; k < n; k++)
            {
                var de = ch.ok[k];
                if (Physics.CheckSphere(de, rc * 0.9f, mask, QT)) de = ch.p[k - 1];   // o lugar livre ficou dentro: parte do ponto de cima
                var alvo = ch.p[k]; var cnK = Vector3.zero;
                for (int it = 0; it < 3; it++)
                {
                    var mv = alvo - de; float len = mv.magnitude; if (len < 1e-5f) break;
                    mv /= len;
                    if (!Physics.SphereCast(de, rc, mv, out var h, len, mask, QT)) break;
                    var enc = de + mv * Mathf.Max(0f, h.distance - 0.002f);
                    cnK = h.normal;
                    alvo = it == 2 ? enc : enc + Vector3.ProjectOnPlane(alvo - enc, h.normal);   // escorrega na superfície
                    de = enc;
                }
                // o trecho do osso de cima até este não passa por dentro de uma quina (beiral, mureta, degrau)
                var sgm = alvo - ch.p[k - 1]; float sl = sgm.magnitude;
                if (sl > 1e-4f && Physics.SphereCast(ch.p[k - 1], rc * 0.5f, sgm / sl, out var hs, sl, mask, QT))
                {
                    var t = Vector3.ProjectOnPlane(sgm, hs.normal);
                    var novo = t.sqrMagnitude > 1e-8f ? ch.p[k - 1] + t.normalized * sl : ch.p[k - 1] + hs.normal * sl;
                    if (!Physics.CheckSphere(novo, rc * 0.9f, mask, QT) && !Physics.SphereCast(ch.p[k - 1], rc * 0.5f, (novo - ch.p[k - 1]).normalized, out _, sl, mask, QT))
                    { alvo = novo; cnK = hs.normal; }
                }
                // perto da superfície em que já encostava (até a meia-largura) ou do chão: continua deitada nela
                if (cnK == Vector3.zero && ch.cn[k] != Vector3.zero && Physics.Raycast(alvo, -ch.cn[k], out var hp, ch.meia + 0.05f, mask, QT)) cnK = hp.normal;
                if (cnK == Vector3.zero && Physics.Raycast(alvo, Vector3.down, out var hd, ch.meia + 0.02f, mask, QT)) cnK = hd.normal;
                if ((alvo - ch.p[k]).sqrMagnitude > 1e-12f) ch.prev[k] = Vector3.Lerp(ch.prev[k] + (alvo - ch.p[k]), alvo, 0.8f);   // atrito
                ch.p[k] = alvo; ch.ok[k] = alvo; ch.cn[k] = cnK;
            }
        }

        void Aplicar(Cadeia ch)
        {
            int n = ch.p.Length; var rot = transform.rotation;
            if (ch.rw == null || ch.rw.Length != n) ch.rw = new Quaternion[n];
            int mask = Tri.MascaraCenario;
            for (int k = 0; k < n; k++)
            {
                var dir = k < n - 1 ? ch.p[k + 1] - ch.p[k] : ch.p[k] - ch.p[k - 1];
                var restW = rot * ch.restDir[k];
                var q = dir.sqrMagnitude > 1e-10f && restW.sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(restW, dir) : Quaternion.identity;
                var R = q * (rot * ch.restRot[k]);
                // 23/11/2026 (T26): encostada (ou com a borda da fita a menos da meia-largura de algo), a fita gira no próprio eixo e deita
                // na superfície — de lado, a borda entrava no chão/parede
                if (ch.perto && ch.cn != null && k > 0 && dir.sqrMagnitude > 1e-10f)
                {
                    var wW = q * (rot * ch.largK); var nS = ch.cn[k];
                    if (nS == Vector3.zero && ch.meia > ch.esp + 0.01f)
                    {
                        if (Physics.Raycast(ch.p[k], wW, out var hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                        else if (Physics.Raycast(ch.p[k], -wW, out hw, ch.meia + 0.01f, mask, QueryTriggerInteraction.Ignore)) nS = hw.normal;
                    }
                    if (nS != Vector3.zero)
                    {
                        var dN = dir.normalized; var alvoW = Vector3.Cross(nS, dN); var wP = Vector3.ProjectOnPlane(wW, dN);
                        if (alvoW.sqrMagnitude > 1e-4f && wP.sqrMagnitude > 1e-6f)
                        {
                            if (Vector3.Dot(wP, alvoW) < 0f) alvoW = -alvoW;
                            R = Quaternion.FromToRotation(wP.normalized, alvoW.normalized) * R;
                            ch.cn[k] = nS;
                        }
                    }
                }
                ch.rw[k] = R;
            }
            for (int s = 0; s < ch.conjuntos.Count; s++)
            {
                if (s < desenhado.Length && !desenhado[s]) continue;   // LOD fora da tela: ossos ficam (ele não aparece)
                var ossos = ch.conjuntos[s];
                for (int k = 0; k < n; k++) ossos[k].SetPositionAndRotation(ch.p[k], ch.rw[k]);
            }
        }
    }
}
