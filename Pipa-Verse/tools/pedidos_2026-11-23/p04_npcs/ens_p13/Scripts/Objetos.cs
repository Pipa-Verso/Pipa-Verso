using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Objetos que os moradores seguram ou usam. Nada de escala "no olho":
    /// cada objeto é medido (caixa envolvente) e levado ao tamanho real, e a
    /// pegada vem da própria mão do personagem (<see cref="Mao"/>):
    /// lata atravessada no punho, celular deitado na palma, carretel preso
    /// pelo puxador, vassoura com o cabo passando pelas duas mãos (IK).
    /// A cadeira é medida por um raio no assento para o quadril apoiar nele.
    /// </summary>
    public static class Objetos
    {
        public class ObjetoPreso
        {
            public string prop;
            public Transform pivot;
            public bool fixa;
            public bool naMao;
            public Mao mao;
            /// <summary>deslocamento do centro do objeto ao longo do eixo da pegada (m)</summary>
            public float desloca;
            /// <summary>03/11/2026: avatar visível (Genies) onde a cadeira é medida; já medida nele; resultado da medida (m; -1/NaN = não medida).</summary>
            public Transform raizVisual; public bool medidaNoVisual;
            public int malhaDentro = -1; public float folgaMin = float.NaN, folgaBumbum = float.NaN;
            /// <summary>03/11/2026: quanto (m) o corpo sentado sobe para o bumbum apoiar no assento (pés pendurados); 0 = não medida.</summary>
            public float elevacao;
            public AmostraCadeira amostra;
            /// <summary>11/11/2026: altura (m) do topo do assento acima da base da cadeira, na escala atual (provisória do Morador).</summary>
            public float topoAssento;
        }

        /// <summary>Tamanho real (m) da maior dimensão de cada objeto.</summary>
        static float Tamanho(string prop)
        {
            switch (prop)
            {
                case "lata": return 0.122f;
                case "celular": return 0.15f;
                case "vassoura": return 1.5f;
                case "carretel": return 0.145f;
                default: return 1f;
            }
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>
        /// Normaliza o modelo dentro de um pivô: tamanho real, centro na origem e
        /// o maior eixo do modelo apontando para +Y do pivô. Devolve o pivô.
        /// </summary>
        static Transform Normalizar(GameObject modelo, string prop, out Vector3 tamanho)
        {
            var rotOriginal = modelo.transform.rotation;
            modelo.transform.position = Vector3.zero;
            var b = Limites(modelo);
            var s = b.size;
            // gira para o maior eixo virar Y
            Quaternion giro = Quaternion.identity;
            if (s.x >= s.y && s.x >= s.z) giro = Quaternion.Euler(0, 0, 90);
            else if (s.z >= s.x && s.z >= s.y) giro = Quaternion.Euler(90, 0, 0);
            var piv = new GameObject($"obj_{prop}").transform;
            modelo.transform.rotation = giro * rotOriginal;
            modelo.transform.position = Vector3.zero;
            var b2 = Limites(modelo);
            float k = Tamanho(prop) / Mathf.Max(0.0001f, Mathf.Max(b2.size.x, Mathf.Max(b2.size.y, b2.size.z)));
            modelo.transform.SetParent(piv, true);
            piv.localScale = Vector3.one * k;
            modelo.transform.localPosition -= b2.center; // centro na origem do pivô
            tamanho = b2.size * k;
            if (prop == "carretel")
            {
                // puxador em −Y: o lado com menos massa (média dos vértices) fica para baixo
                float soma = 0f; int n = 0;
                foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mf.sharedMesh.vertices) { soma += piv.InverseTransformPoint(mf.transform.TransformPoint(v)).y; n++; }
                if (n > 0 && soma / n < 0f) modelo.transform.RotateAround(piv.position, piv.right, 180f);
            }
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return piv;
        }

        /// <summary>Prende um objeto ao morador (modelo já instanciado pelo chamador).</summary>
        public static ObjetoPreso Prender(Morador morador, string prop, GameObject modelo, Transform grupo)
        {
            var a = new ObjetoPreso { prop = prop };
            if (prop == "amarelinha_chao")
            {
                var pivot = new GameObject("amarelinha").transform;
                pivot.SetParent(grupo, false);
                modelo.transform.SetParent(pivot, false);
                a.pivot = pivot;
                FixarAmarelinha(a, morador);
                return a;
            }
            if (modelo == null) return null;
            if (prop == "banquinho")
            {
                a.pivot = new GameObject("obj_cadeira").transform;
                modelo.transform.SetParent(a.pivot, false);
                a.pivot.SetParent(grupo, true);
                ColocarCadeira(a, morador);
                return a;
            }
            var piv = Normalizar(modelo, prop, out var tam);
            piv.SetParent(grupo, true);
            a.pivot = piv;
            if (prop == "lata") { a.mao = Mao.Medir(morador.transform, "LeftHand"); a.naMao = true; morador.gameObject.AddComponent<Bebendo>().Configurar(morador); }
            else if (prop == "celular")
            {
                // mão na orelha por IK (a captura de "telefone" deixava o braço esticado)
                morador.gameObject.AddComponent<Telefonando>().Configurar(morador);
                a.mao = Mao.Medir(morador.transform, "RightHand");
                a.naMao = true;
            }
            else if (prop == "vassoura")
            {
                // o gari da praça varre o pé das muretas com as animações feitas no Blender para esse lugar;
                // os outros ainda usam a animação procedural (IK nas duas mãos)
                if (VarredorPraca.EhDaPraca(morador))
                    morador.gameObject.AddComponent<VarredorPraca>().Configurar(morador, piv, tam.y);
                else
                    morador.gameObject.AddComponent<Varredor>().Configurar(morador, piv, tam.y);
            }
            AtualizarObjeto(a, morador);
            return a;
        }

        /// <summary>Carretel na mão direita de quem empina (jogador, Digo, crianças da praça).</summary>
        // 20/10/2026: a classe CarretelNaMao saiu deste arquivo para CarretelNaMao.cs (um MonoBehaviour por arquivo, LEI).
        public static CarretelNaMao Carretel(Transform personagem, GameObject modelo)
        {
            if (modelo == null) return null;
            var piv = Normalizar(modelo, "carretel", out var tam);
            var c = personagem.gameObject.AddComponent<CarretelNaMao>();
            c.Configurar(personagem, piv, tam.y);
            return c;
        }

        /// <summary>Objetos que dependem da pose (chamado depois da animação, em LateUpdate).</summary>
        public static void AtualizarObjeto(ObjetoPreso a, Morador morador)
        {
            if (a.mao == null || a.pivot == null) return;
            var m = a.mao;
            if (a.prop == "lata")
            {
                // lata atravessada no punho: eixo polegar→mindinho, um pouco para dentro da palma
                a.pivot.SetPositionAndRotation(m.Centro + m.Palma * (m.largura * 0.15f), Quaternion.LookRotation(m.Dedos, m.Lateral));
            }
            else if (a.prop == "celular")
            {
                // celular deitado na palma: comprido na direção dos dedos, tela para fora da palma
                // celular na palma, centrado um pouco abaixo da ponta dos dedos (fica encostado na orelha)
                a.pivot.SetPositionAndRotation(m.Centro + m.Palma * 0.024f - m.Dedos * 0.01f, Quaternion.LookRotation(m.Palma, m.Dedos));
            }
        }

        /// <summary>Cadeira sob o quadril: o assento (medido com um raio) fica logo abaixo do bumbum.</summary>
        static void ColocarCadeira(ObjetoPreso a, Morador morador)
        {
            if (a.fixa) return;
            var hips = Tri.Achar(morador.transform, "Hips");
            if (hips == null) return;
            // mede o quadril já na pose sentada
            if (morador.model != null && morador.model.Tem("sentado")) morador.model.TocarAgora("sentado");
            var modelo = a.pivot.GetChild(0).gameObject;
            // base da cadeira na origem do pivô, frente da cadeira para +Z (o modelo vem com a frente em +X)
            modelo.transform.localRotation = Quaternion.Euler(0, -90, 0) * modelo.transform.localRotation;
            a.pivot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            a.pivot.localScale = Vector3.one;
            var b = Limites(modelo);
            modelo.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            // altura do assento: o ponto mais alto da coluna central da cadeira abaixo do encosto
            // (vértices perto do centro, abaixo de 75% da altura)
            float assento = b.size.y * 0.45f;
            float melhor = 0f;
            foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = a.pivot.InverseTransformPoint(mf.transform.TransformPoint(v));
                    if (Mathf.Abs(w.x) > b.size.x * 0.2f || Mathf.Abs(w.z) > b.size.z * 0.2f) continue;
                    if (w.y < b.size.y * 0.75f && w.y > melhor) melhor = w.y;
                }
            }
            if (melhor > b.size.y * 0.2f) assento = melhor;
            // bumbum: um pouco abaixo e atrás do osso do quadril
            float yaw = morador.Yaw;
            var frente = Tri.Frente(yaw);
            var bumbum = hips.position - Vector3.up * 0.09f * morador.transform.localScale.x - frente * 0.04f;
            float chao = morador.transform.position.y;
            // 03/11/2026: cadeira de tamanho plausível até a medida no Genies (a 0,6 ela virava cadeira de brinquedo)
            float escala = Mathf.Clamp((bumbum.y - chao) / Mathf.Max(0.05f, assento), AjusteCadeira.ESCALA_MIN_REAL, AjusteCadeira.ESCALA_MAX);
            a.pivot.localScale = Vector3.one * escala;
            a.topoAssento = assento * escala;   // 11/11/2026: base da elevação provisória antes da medida no Genies
            a.pivot.rotation = Tri.Rot(yaw);
            a.pivot.position = new Vector3(bumbum.x, chao, bumbum.z) - frente * 0.03f;
            a.fixa = true;
        }

        // ============================================================ cadeira medida no avatar visível (03/11/2026)
        // Eduardo: o morador sentado afundava na cadeira de plástico (quadril e coxas dentro do assento e dos braços). A cadeira era
        // posta UMA vez no Prender, medida no quadril do modelo antigo (Meshy), e o avatar Genies (outras proporções; o quadril dele é
        // posto pelo PesNoChaoNpc com os pés no chão) chegava depois. Agora, quando o Genies chega (Morador.UsarVisual), a cadeira é
        // medida de novo na MALHA do Genies na pose sentada assentada (vários quadros, o ponto mais baixo de cada vértice), e fica fixa.
        // Busca: maior escala da cadeira (assento mais alto) sem NENHUM vértice do corpo dentro dela (número de voltas da malha da
        // cadeira acima do ponto) e com folga >= FOLGA_MIN; se não couber, alarga entre os braços e depois recua (encosto).
        // 03/11/2026 (cadeira de brinquedo): a busca encolhia a cadeira até 61 % para o assento descer ao quadril da criança com os pés
        // no chão (0,34 m; cadeira de plástico de adulto: ~0,47 m). Na vida real a criança senta EM CIMA do assento com os pés
        // pendurados. Agora a escala fica em [ESCALA_MIN_REAL, ESCALA_MAX] e quem sobe é o corpo: Δ = topo do assento sob o bumbum −
        // vértice do bumbum + FOLGA_MIN (Morador aplica Δ na raiz da pose só sentado e solta os pés do PesNoChaoNpc). Ordem: escala 1;
        // nela alarga (LARGURA_MAX) e recua; só então encolhe um passo, nunca abaixo de ESCALA_MIN_REAL.

        /// <summary>Ajustes da cadeira do morador sentado (m, s). LEI: nada dentro da cadeira, contato ≤ 8 mm.</summary>
        public static class AjusteCadeira
        {
            /// <summary>s sentado (mistura terminada) antes da primeira amostra.</summary>
            public static float ESPERA_POSE = 1.2f;
            /// <summary>Amostras da pose (s entre elas, quantas): o ponto mais baixo de cada vértice entra na medida (respiração).</summary>
            public static float INTERVALO_AMOSTRA = 0.25f; public static int AMOSTRAS = 6;
            /// <summary>Menor folga (m) malha → cadeira aceita.</summary>
            public static float FOLGA_MIN = 0.001f;
            /// <summary>Contato máximo (m) da LEI, só para o relatório.</summary>
            public static float CONTATO_MAX = 0.008f;
            /// <summary>03/11/2026: escala da cadeira de adulto (tamanho real = 1); abaixo de ESCALA_MIN_REAL vira brinquedo. Passo da busca.</summary>
            public static float ESCALA_MIN_REAL = 0.85f, ESCALA_MAX = 1.0f, ESCALA_PASSO = 0.05f;
            /// <summary>03/11/2026: altura (m, cadeira no tamanho 1) acima do assento até onde o raio procura o topo do assento sob o bumbum.</summary>
            public static float TOPO_ASSENTO_BUSCA = 0.02f;
            /// <summary>03/11/2026: velocidade (m/s) com que a elevação nova entra/sai enquanto já sentado (sem tranco).</summary>
            public static float ELEVAR_VEL = 0.25f;
            /// <summary>Tolerância (m) de arredondamento na comparação da folga com FOLGA_MIN.</summary>
            public static float FOLGA_TOL = 0.0001f;
            /// <summary>Alargar entre os braços (fator x) e recuar (m) quando o corpo encosta nos braços/encosto.</summary>
            public static float LARGURA_MAX = 1.3f, LARGURA_PASSO = 0.05f, RECUO_MAX = 0.10f, RECUO_PASSO = 0.02f;
            /// <summary>Folga (m) entre o ponto mais de trás do corpo e a frente do encosto.</summary>
            public static float FOLGA_ENCOSTO = 0.01f;
            /// <summary>Faixa do corpo medida: de ABAIXO_JOELHO abaixo do joelho (canela não conta) até ACIMA_QUADRIL acima do quadril.</summary>
            public static float ABAIXO_JOELHO = 0.09f, ACIMA_QUADRIL = 0.5f;
            /// <summary>Bumbum = vértices até isto (m) à frente do osso do quadril.</summary>
            public static float BUMBUM_FRENTE = 0.05f;
            /// <summary>Célula (m, cadeira no tamanho 1) da grade de triângulos.</summary>
            public static float CELULA = 0.02f;
            public static bool LOG = true;
            /// <summary>11/11/2026: antes da 1ª medida no Genies, o osso do quadril fica a esta fração do comprimento da perna acima do
            /// topo do assento (medido: menino 1,40 m 5 cm / perna 0,60 m; adulto 7 cm / 0,85 m → 0,083). Só provisória (~2 s).</summary>
            public static float QUADRIL_SOBRE_ASSENTO = 0.083f;
        }

        /// <summary>Amostras da pose sentada (referencial do morador: origem no chão sob o quadril, +Z = frente).</summary>
        public class AmostraCadeira
        {
            public Vector3 origem; public Quaternion rot; public float hipY, hipZ, joelhoY, joelhoZ;
            public readonly Dictionary<SkinnedMeshRenderer, Vector3[]> minimo = new Dictionary<SkinnedMeshRenderer, Vector3[]>();
            public int feitas; public float proxima;
        }

        /// <summary>Triângulos da cadeira (espaço do pivô, tamanho 1) numa grade XZ, para raios verticais.</summary>
        class GradeCadeira
        {
            readonly List<Vector3> ta = new List<Vector3>(), tb = new List<Vector3>(), tc = new List<Vector3>(); readonly List<float> sinal = new List<float>();
            List<int>[] cel; float x0, z0, passo; int nx, nz;
            public Bounds lim; public float assento, zAssento, encostoFrente = float.NaN;

            public static GradeCadeira Montar(Transform pivot, GameObject modelo)
            {
                var g = new GradeCadeira(); bool prim = true; double vol = 0;
                var paraPivo = pivot.worldToLocalMatrix;
                foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                    var M = paraPivo * mf.transform.localToWorldMatrix;
                    var vs = m.vertices;
                    // 03/11/2026: a cadeira tem uma submalha de LINHAS (contorno): m.triangles dava "Failed getting triangles.
                    // Submesh topology is lines or points." Só as submalhas de triângulos entram.
                    for (int sm = 0; sm < m.subMeshCount; sm++)
                    {
                        if (m.GetTopology(sm) != MeshTopology.Triangles) continue;
                        var tr = m.GetTriangles(sm);
                        for (int i = 0; i + 2 < tr.Length; i += 3)
                        {
                            Vector3 a = M.MultiplyPoint3x4(vs[tr[i]]), b = M.MultiplyPoint3x4(vs[tr[i + 1]]), c = M.MultiplyPoint3x4(vs[tr[i + 2]]);
                            var n = Vector3.Cross(b - a, c - a);
                            vol += Vector3.Dot(a, Vector3.Cross(b, c));
                            if (prim) { g.lim = new Bounds(a, Vector3.zero); prim = false; }
                            g.lim.Encapsulate(a); g.lim.Encapsulate(b); g.lim.Encapsulate(c);
                            if (Mathf.Abs(n.y) < 1e-10f) continue;
                            g.ta.Add(a); g.tb.Add(b); g.tc.Add(c); g.sinal.Add(Mathf.Sign(n.y));
                        }
                    }
                }
                if (g.ta.Count == 0) return null;
                if (vol < 0) for (int i = 0; i < g.sinal.Count; i++) g.sinal[i] = -g.sinal[i];   // normais para dentro: inverte (volume > 0 = para fora)
                g.passo = Mathf.Max(0.005f, AjusteCadeira.CELULA); g.x0 = g.lim.min.x; g.z0 = g.lim.min.z;
                g.nx = Mathf.CeilToInt(g.lim.size.x / g.passo) + 1; g.nz = Mathf.CeilToInt(g.lim.size.z / g.passo) + 1;
                g.cel = new List<int>[g.nx * g.nz];
                for (int t = 0; t < g.ta.Count; t++)
                {
                    float mnx = Mathf.Min(g.ta[t].x, Mathf.Min(g.tb[t].x, g.tc[t].x)), mxx = Mathf.Max(g.ta[t].x, Mathf.Max(g.tb[t].x, g.tc[t].x));
                    float mnz = Mathf.Min(g.ta[t].z, Mathf.Min(g.tb[t].z, g.tc[t].z)), mxz = Mathf.Max(g.ta[t].z, Mathf.Max(g.tb[t].z, g.tc[t].z));
                    int i0 = Mathf.Clamp((int)((mnx - g.x0) / g.passo), 0, g.nx - 1), i1 = Mathf.Clamp((int)((mxx - g.x0) / g.passo), 0, g.nx - 1);
                    int k0 = Mathf.Clamp((int)((mnz - g.z0) / g.passo), 0, g.nz - 1), k1 = Mathf.Clamp((int)((mxz - g.z0) / g.passo), 0, g.nz - 1);
                    for (int i = i0; i <= i1; i++) for (int k = k0; k <= k1; k++) { int id = k * g.nx + i; if (g.cel[id] == null) g.cel[id] = new List<int>(); g.cel[id].Add(t); }
                }
                // assento: superfície de cima mais alta da coluna central abaixo de 75 % da altura; encosto: o que fica acima dele, atrás
                float h = g.lim.size.y, y0 = g.lim.min.y; g.assento = float.NegativeInfinity; float somaZ = 0f; int nZ = 0;
                for (float z = g.lim.min.z; z <= g.lim.max.z; z += g.passo)
                {
                    g.Consultar(0f, z, y0 + h * 0.75f, out _, out float topo);
                    if (topo > g.assento) g.assento = topo;
                }
                if (float.IsNegativeInfinity(g.assento)) g.assento = y0 + h * 0.45f;
                for (float z = g.lim.min.z; z <= g.lim.max.z; z += g.passo)
                {
                    g.Consultar(0f, z, y0 + h * 0.75f, out _, out float topo);
                    if (topo > g.assento - 0.08f * h) { somaZ += z; nZ++; }
                }
                g.zAssento = nZ > 0 ? somaZ / nZ : g.lim.center.z;
                foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>())
                {
                    var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                    var M = paraPivo * mf.transform.localToWorldMatrix;
                    foreach (var v in m.vertices)
                    {
                        var w = M.MultiplyPoint3x4(v);
                        if (w.y > g.assento + 0.15f * h && w.z < g.zAssento && Mathf.Abs(w.x) < 0.3f * g.lim.size.x && (float.IsNaN(g.encostoFrente) || w.z > g.encostoFrente)) g.encostoFrente = w.z;
                    }
                }
                return g;
            }

            /// <summary>Raio vertical em (x, z): voltas da malha acima de y (&gt; 0 = ponto dentro) e a superfície de cima mais alta abaixo de y.</summary>
            public void Consultar(float x, float z, float y, out int voltas, out float abaixo)
            {
                voltas = 0; abaixo = float.NegativeInfinity;
                int i = (int)((x - x0) / passo), k = (int)((z - z0) / passo);
                if (x < x0 || z < z0 || i >= nx || k >= nz) return;
                var l = cel[k * nx + i]; if (l == null) return;
                float s = 0f;
                foreach (int t in l)
                {
                    Vector3 a = ta[t], b = tb[t], c = tc[t];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float yc = l1 * a.y + l2 * b.y + l3 * c.y;
                    if (yc > y) s += sinal[t];
                    else if (sinal[t] > 0f && yc > abaixo) abaixo = yc;
                }
                voltas = Mathf.RoundToInt(s);
            }
        }

        /// <summary>O Genies chegou: a cadeira será medida de novo nele (fica onde está até lá).</summary>
        public static void CadeiraNoVisual(ObjetoPreso a, Transform raizVisual)
        {
            if (a == null || a.prop != "banquinho") return;
            a.raizVisual = raizVisual; a.medidaNoVisual = false; a.amostra = null;
        }

        /// <summary>
        /// Chamado a cada quadro com o morador sentado e assentado (Morador.Atualizar, no Update: os ossos ainda têm a pose final do
        /// quadro anterior, depois do PesNoChaoNpc). Junta AMOSTRAS poses e então mede e fixa a cadeira. true = cadeira fixada.
        /// </summary>
        public static bool AmostrarCadeira(ObjetoPreso a, Morador morador)
        {
            if (a == null || a.prop != "banquinho" || a.medidaNoVisual || a.raizVisual == null || a.pivot == null || a.pivot.childCount == 0) return false;
            var anim = a.raizVisual.GetComponentInChildren<Animator>();
            if (anim == null || !anim.isHuman) return false;
            var hips = anim.GetBoneTransform(HumanBodyBones.Hips); var jE = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var jD = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            if (hips == null || jE == null || jD == null) return false;
            // 03/11/2026: a pose amostrada já pode estar elevada (medida refeita com a cadeira antiga): mede sem a elevação aplicada
            var pes = morador.GetComponent<Avatares.PesNoChaoNpc>();
            float elev = pes != null ? pes.ElevacaoAplicada : 0f;
            var ap = a.amostra;
            if (ap == null)
            {
                ap = a.amostra = new AmostraCadeira();
                float chao = morador.transform.position.y;
                if (Physics.Raycast(hips.position, Vector3.down, out var hc, 2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(hc.point.y - chao) < 0.3f) chao = hc.point.y;
                ap.rot = Tri.Rot(morador.Yaw);
                ap.origem = new Vector3(hips.position.x, chao, hips.position.z);
                var inv0 = Quaternion.Inverse(ap.rot);
                var lh = inv0 * (hips.position - ap.origem); var le = inv0 * (jE.position - ap.origem); var ld = inv0 * (jD.position - ap.origem);
                ap.hipY = lh.y - elev; ap.hipZ = lh.z; ap.joelhoY = Mathf.Min(le.y, ld.y) - elev; ap.joelhoZ = Mathf.Min(le.z, ld.z);
                ap.proxima = 0f;
            }
            if (Time.time < ap.proxima) return false;
            ap.proxima = Time.time + AjusteCadeira.INTERVALO_AMOSTRA;
            var inv = Quaternion.Inverse(ap.rot);
            var malha = new Mesh();
            foreach (var smr in a.raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                smr.BakeMesh(malha, true);
                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                var vs = malha.vertices;
                if (!ap.minimo.TryGetValue(smr, out var mn) || mn.Length != vs.Length)
                {
                    mn = new Vector3[vs.Length];
                    for (int i = 0; i < mn.Length; i++) mn[i] = new Vector3(0f, float.PositiveInfinity, 0f);
                    ap.minimo[smr] = mn;
                }
                for (int i = 0; i < vs.Length; i++) { var l = inv * (M.MultiplyPoint3x4(vs[i]) - ap.origem); l.y -= elev; if (l.y < mn[i].y) mn[i] = l; }
            }
            Object.Destroy(malha);
            if (++ap.feitas < Mathf.Max(1, AjusteCadeira.AMOSTRAS)) return false;
            MedirCadeira(a, morador, ap);
            a.medidaNoVisual = true; a.fixa = true; a.amostra = null;
            return true;
        }

        static void MedirCadeira(ObjetoPreso a, Morador morador, AmostraCadeira ap)
        {
            var g = GradeCadeira.Montar(a.pivot, a.pivot.GetChild(0).gameObject);
            if (g == null) { Debug.LogWarning($"[Cadeira] {morador.name}: malha da cadeira sem leitura (Read/Write): cadeira fica como estava"); return; }
            var pts = new List<Vector3>();
            foreach (var kv in ap.minimo)
                foreach (var l in kv.Value)
                    if (!float.IsInfinity(l.y) && l.y > ap.joelhoY - AjusteCadeira.ABAIXO_JOELHO && l.y < ap.hipY + AjusteCadeira.ACIMA_QUADRIL && l.z < ap.joelhoZ + 0.02f) pts.Add(l);
            if (pts.Count == 0) { Debug.LogWarning($"[Cadeira] {morador.name}: nenhum vértice do corpo na faixa do assento"); return; }
            float tras = float.PositiveInfinity; foreach (var l in pts) if (l.y < ap.hipY + 0.15f && l.z < tras) tras = l.z;
            if (float.IsInfinity(tras)) tras = ap.hipZ - 0.1f;

            // 03/11/2026: escala em [ESCALA_MIN_REAL, ESCALA_MAX], da maior para a menor; em cada escala alarga e recua antes de encolher.
            // Para cada tentativa o corpo sobe Δ (bumbum no assento) e o teste de vértices é refeito com o corpo já elevado.
            float sMax = AjusteCadeira.ESCALA_MAX, sMin = Mathf.Min(AjusteCadeira.ESCALA_MIN_REAL, sMax);
            int nEsc = Mathf.Max(0, Mathf.CeilToInt((sMax - sMin) / Mathf.Max(0.005f, AjusteCadeira.ESCALA_PASSO) - 1e-3f));
            float sOk = sMax, kOk = 1f, rOk = 0f, dOk = 0f; bool achou = false; int menos = int.MaxValue;
            for (int ie = 0; ie <= nEsc && !achou; ie++)
            {
                float s = Mathf.Max(sMin, sMax - ie * AjusteCadeira.ESCALA_PASSO);
                for (float k = 1f; k <= AjusteCadeira.LARGURA_MAX + 1e-4f && !achou; k += AjusteCadeira.LARGURA_PASSO)
                    for (float r = 0f; r <= AjusteCadeira.RECUO_MAX + 1e-4f && !achou; r += AjusteCadeira.RECUO_PASSO)
                    {
                        float d = ElevacaoCadeira(g, pts, ap, tras, s, k, r);
                        AvaliarCadeira(g, pts, ap, tras, s, k, r, d, out int dn0, out float fm0, out _);
                        bool ok = dn0 == 0 && fm0 >= AjusteCadeira.FOLGA_MIN - AjusteCadeira.FOLGA_TOL;
                        if (ok || dn0 < menos) { menos = dn0; sOk = s; kOk = k; rOk = r; dOk = d; }
                        achou = ok;
                    }
            }
            AvaliarCadeira(g, pts, ap, tras, sOk, kOk, rOk, dOk, out int dn, out float fm, out float fb);
            var P0 = PosCadeira(g, tras, sOk, rOk);
            a.pivot.rotation = ap.rot;
            a.pivot.position = ap.origem + ap.rot * P0;
            a.pivot.localScale = new Vector3(sOk * kOk, sOk, sOk);
            a.malhaDentro = dn; a.folgaMin = fm; a.folgaBumbum = fb; a.elevacao = dOk; a.topoAssento = (g.assento - g.lim.min.y) * sOk;
            if (AjusteCadeira.LOG || !achou || dn > 0 || fb > AjusteCadeira.CONTATO_MAX)
                Debug.Log($"[Cadeira] {morador.name}: {(achou ? "ok" : "SEM SOLUÇÃO")} escala final {sOk:F3} largura {kOk:F2} recuo {rOk * 100f:F0} cm | elevação Δ {dOk * 100f:F1} cm | vértices dentro {dn} de {pts.Count} | folga mín {fm * 1000f:F1} mm | bumbum {fb * 1000f:F1} mm (LEI ≤ {AjusteCadeira.CONTATO_MAX * 1000f:F0}) | quadril {ap.hipY:F3} → {ap.hipY + dOk:F3} m, assento {(g.assento - g.lim.min.y) * sOk:F3} m");
        }

        /// <summary>
        /// 03/11/2026: quanto (m) o corpo sobe para o bumbum ficar em cima do assento com FOLGA_MIN: o maior (topo do assento sob o
        /// vértice − vértice) entre os vértices do bumbum (até BUMBUM_FRENTE à frente do quadril). Nunca negativo (descer enterraria os pés).
        /// </summary>
        static float ElevacaoCadeira(GradeCadeira g, List<Vector3> pts, AmostraCadeira ap, float tras, float s, float k, float r)
        {
            var P = PosCadeira(g, tras, s, r);
            float yq = g.assento + AjusteCadeira.TOPO_ASSENTO_BUSCA, maior = float.NegativeInfinity;
            foreach (var l in pts)
            {
                if (l.z >= ap.hipZ + AjusteCadeira.BUMBUM_FRENTE) continue;
                if (Mathf.Abs(l.x) > 0.12f || Mathf.Abs(l.z - ap.hipZ) > 0.12f) continue;   // 25/11/2026 (P04 patch 13): só a pelve (as mãos ao lado do quadril subiam o corpo +16 mm)
                g.Consultar((l.x - P.x) / (s * k), (l.z - P.z) / s, yq, out _, out float topo);
                if (float.IsNegativeInfinity(topo)) continue;
                float d = topo * s - l.y; if (d > maior) maior = d;
            }
            return float.IsNegativeInfinity(maior) ? 0f : Mathf.Max(0f, maior + AjusteCadeira.FOLGA_MIN);
        }

        /// <summary>Posição da cadeira (referencial do morador) para escala s e recuo r: encosto logo atrás do corpo (sem encosto: assento centrado).</summary>
        static Vector3 PosCadeira(GradeCadeira g, float tras, float s, float r)
            => new Vector3(0f, 0f, (float.IsNaN(g.encostoFrente) ? -g.zAssento * s : tras - AjusteCadeira.FOLGA_ENCOSTO - g.encostoFrente * s) - r);

        /// <summary>Teste dos vértices do corpo (elevado <paramref name="elev"/> m) contra a cadeira: dentro, folga mínima, folga do bumbum.</summary>
        static void AvaliarCadeira(GradeCadeira g, List<Vector3> pts, AmostraCadeira ap, float tras, float s, float k, float r, float elev, out int dentro, out float folga, out float bumbum)
        {
            dentro = 0; folga = float.PositiveInfinity; bumbum = float.PositiveInfinity; var P = PosCadeira(g, tras, s, r);
            foreach (var l in pts)
            {
                float qy = (l.y + elev) / s;
                g.Consultar((l.x - P.x) / (s * k), (l.z - P.z) / s, qy, out int v, out float ab);
                if (v > 0) { dentro++; continue; }
                if (float.IsNegativeInfinity(ab)) continue;
                float f = (qy - ab) * s; if (f < folga) folga = f;
                if (l.z < ap.hipZ + AjusteCadeira.BUMBUM_FRENTE && f < bumbum) bumbum = f;
            }
        }

        /// <summary>Objetos de chão seguem os pés do morador.</summary>
        public static void SeguirPes(ObjetoPreso a, Morador morador)
        {
            if (a.naMao) return;
            if (a.prop == "banquinho") { ColocarCadeira(a, morador); return; }
            // 21/10/2026 (T05): a amarelinha NÃO segue mais os pés. Antes ela era reposta atrás da criança a cada
            // Reposicionar/SincronizarVisual (agenda, navegação, reações) e andava pela cidade grudada nela.
            if (a.prop == "amarelinha_chao") return;
        }

        /// <summary>Distância (m) entre a origem (pés) da criança e a borda da casa "1".</summary>
        const float AMARELINHA_MARGEM = 0.25f;

        /// <summary>
        /// Risca a amarelinha UMA vez, fixa no chão, NA FRENTE da criança (ela olha para o desenho, fora dele, esperando a vez):
        /// casa "1" a 0,25 m dos pés e o "CÉU" longe dela. Altura = chão real medido por raio no centro e nas 4 pontas
        /// (sem contar moradores); os raios saem só 0,6 m acima dos pés (toldo, galho ou marquise não contam) e só vale chão
        /// até 0,3 m dos pés (degrau/muro não levanta o desenho). 1 cm acima do chão para o giz não piscar.
        /// </summary>
        static void FixarAmarelinha(ObjetoPreso a, Morador morador)
        {
            float yaw = morador.Yaw;
            var frente = Tri.Frente(yaw);
            var lado = Tri.Direita(yaw);
            var pe = morador.BasePos;
            var centro = pe + frente * (AMARELINHA_MARGEM + 1.5f);
            // 29/10/2026 (T05, 3ª conferência: o pé da "Criança na amarelinha 2" ficava a 7 cm do canto do CÉU): se há outra
            // criança esperando do outro lado (à frente, de 3,3 a 5 m), o desenho vai na linha ENTRE as duas, centrado — cada uma
            // fica com a mesma folga até a ponta dela (casa "1" de um lado, "CÉU" do outro), em vez de a 2ª ficar no canto.
            // 29/10/2026, medido NO PLAY (malha assada na pose idle_peso): o pé da frente de cada criança vai 0,34 m adiante da
            // origem e os pés ocupam ±0,22 m para o lado. Centrado entre as duas (3,54 m), o desenho de 3 m pegava os dois pés
            // (406 e 338 vértices dentro). Por isso ele vai AO LADO da linha das duas (1,05 m para o lado: a borda fica a 0,55 m
            // da linha, os pés a ≥ 0,3 m do giz), do lado em que o chão é o mesmo dos pés das crianças e não há parede.
            var par = ParceiraAmarelinha(morador, pe, frente);
            if (par.HasValue)
            {
                var linha = par.Value - pe; linha.y = 0f;
                var fl = linha.normalized; var ll = Vector3.Cross(Vector3.up, fl);
                var meio = (pe + par.Value) * 0.5f; meio.y = pe.y;
                Collider chaoPes = Physics.Raycast(pe + Vector3.up * 0.6f, Vector3.down, out var hp, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hp.collider : null;
                foreach (float s in new[] { AMARELINHA_AO_LADO, -AMARELINHA_AO_LADO })
                    if (LugarDoGiz(meio + ll * s, fl, ll, pe.y, chaoPes))
                    {
                        frente = fl; lado = ll; yaw = Tri.YawDe(fl); centro = meio + ll * s;
                        // 29/10/2026 (Eduardo: "ficou torta, deixa ela reta e não em diagonal"): a linha entre as crianças é
                        // inclinada; o desenho fica PARALELO ao muro/borda que está do lado dele, e o centro se afasta para o lado
                        // do muro o quanto for preciso para os pés das duas crianças ficarem a ≥ 0,3 m do giz.
                        var paraMuro = (s > 0f ? ll : -ll);
                        if (Physics.Raycast(centro + Vector3.up * 0.5f, paraMuro, out var hm, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && Mathf.Abs(hm.normal.y) < 0.3f)
                        {
                            var fm = Vector3.Cross(Vector3.up, new Vector3(hm.normal.x, 0f, hm.normal.z).normalized).normalized;
                            if (Vector3.Dot(fm, fl) < 0f) fm = -fm;
                            var lm = Vector3.Cross(Vector3.up, fm); if (Vector3.Dot(lm, paraMuro) > 0f) lm = -lm;   // lm aponta para as crianças
                            var c2 = centro;
                            foreach (var k in new[] { pe, par.Value })
                            {
                                float lat = Vector3.Dot(k - c2, lm);
                                if (lat < AMARELINHA_PES_LADO) c2 -= lm * (AMARELINHA_PES_LADO - lat);
                            }
                            c2.y = pe.y;
                            if (LugarDoGiz(c2, fm, lm, pe.y, chaoPes)) { frente = fm; lado = lm; yaw = Tri.YawDe(fm); centro = c2; }
                        }
                        break;
                    }
            }
            float chao = float.NegativeInfinity;
            var amostras = new[] { Vector3.zero, frente * 1.5f + lado * 0.5f, frente * 1.5f - lado * 0.5f, -frente * 1.5f + lado * 0.5f, -frente * 1.5f - lado * 0.5f };
            foreach (var d in amostras)
                if (Physics.Raycast(centro + d + Vector3.up * 0.6f, Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(h.point.y - pe.y) <= 0.3f)
                    chao = Mathf.Max(chao, h.point.y);
            if (float.IsNegativeInfinity(chao)) chao = pe.y; // sem colisor medido: o chão é o dos pés da criança
            // pivô virado para onde a criança olha: o topo da textura (CÉU) vai para longe, a casa "1" fica perto dela
            a.pivot.SetPositionAndRotation(new Vector3(centro.x, chao + 0.01f, centro.z), Tri.Rot(yaw));
            a.fixa = true;
        }

        /// <summary>Quanto o desenho sai da linha entre as duas crianças (m).</summary>
        const float AMARELINHA_AO_LADO = 1.05f;
        /// <summary>Distância lateral mínima (m) do centro do desenho até a origem de cada criança: meia largura 0,5 + pés 0,35 + folga 0,3.</summary>
        const float AMARELINHA_PES_LADO = 1.15f;

        /// <summary>O retângulo 1 × 3 m (com 10 cm de folga) cabe aqui: chão em todos os pontos, o MESMO colisor dos pés
        /// (terra, não calçada nem muro), no máximo 0,3 m de desnível, e nada de pé no volume até 1 m de altura (parede, muro).</summary>
        static bool LugarDoGiz(Vector3 c, Vector3 fl, Vector3 ll, float yPe, Collider chaoPes)
        {
            for (int i = -1; i <= 1; i++)
                for (int k = -2; k <= 2; k++)
                {
                    var p = c + ll * (i * 0.6f) + fl * (k * 0.8f);
                    if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
                    if (Mathf.Abs(h.point.y - yPe) > 0.3f || (chaoPes != null && h.collider != chaoPes)) return false;
                }
            return !Physics.CheckBox(c + Vector3.up * 0.55f, new Vector3(0.6f, 0.45f, 1.6f), Quaternion.LookRotation(fl, Vector3.up), Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Outro morador parado à frente da criança, de 3,3 a 5 m, quase na linha do olhar (a amiga do outro lado).</summary>
        static Vector3? ParceiraAmarelinha(Morador morador, Vector3 pe, Vector3 frente)
        {
            Vector3? melhor = null; float melhorD = float.MaxValue;
            foreach (var outro in Object.FindObjectsByType<MoradorInfo>(FindObjectsSortMode.None))
            {
                if (outro == null || outro.gameObject == morador.gameObject || outro.kind != "parado") continue;
                var d = outro.transform.position - pe; float dy = d.y; d.y = 0f; float dist = d.magnitude;
                if (dist < 3.3f || dist > 5f || Mathf.Abs(dy) > 0.4f || Vector3.Dot(d / dist, frente) < 0.95f) continue;
                if (dist < melhorD) { melhorD = dist; melhor = outro.transform.position; }
            }
            return melhor;
        }

        /// <summary>Amarelinha riscada a giz no chão (textura), 1 × 3 m.</summary>
        public static GameObject Amarelinha(Texture2D tex)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "amarelinha_chao";
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = new Vector3(1f, 3f, 1f);
            // 29/10/2026 (T05, conferência: "o giz brilha na sombra, parece colado por cima da imagem"): era Unlit — mesma cor no
            // sol e na sombra do prédio. Agora URP Lit com recorte pelo alfa do giz: recebe a luz e as sombras como a terra embaixo,
            // fosco (giz não brilha), um pouco abaixo do branco puro (giz riscado deixa a terra aparecer).
            var m = MateriaisBase.Lit(new Color(0.86f, 0.86f, 0.84f), 0.05f);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.35f); m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            go.GetComponent<MeshRenderer>().material = m;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
