using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 13/11/2026 (o12c, decisão do coordenador): o PovoarCidade punha os estacionados encostados na guia, mas ainda em cima da faixa
    /// de rolamento — o TrafegoCidade.TirarEstacionadosDasFaixas apagava 65 de 66. Agora o carro vai para a vaga mais perto FORA das
    /// faixas, ao lado da rua (faixa de estacionamento, recuo, calçada larga/garagem), com o tamanho do modelo (carros_medidas.json):
    ///  • o contorno inteiro (15 pontos da caixa) a ≥ <see cref="TrafegoCidade.FOLGA_ESTACIONADO"/> m do eixo de qualquer faixa ou
    ///    conversão (o mesmo critério do SoOndeCabe: quem passa não encosta nele);
    ///  • chão firme e plano sob as 4 rodas e o centro (desnível ≤ 12 cm, normal ≥ 0,94) e perto da altura da rua (−0,3…+0,6 m);
    ///  • OBJETOS SÓLIDOS: Physics.CheckBox da caixa do carro (+15 cm de folga, a partir de 15 cm do chão) contra o cenário — parede,
    ///    poste, casa, árvore, carro com colisão — tem de dar vazio;
    ///  • sem sobrepor outro carro parado (caixas 2D, com 0,8 m de folga na frente/atrás e 0,4 m do lado).
    /// Procura dos dois lados da faixa mais perto (primeiro o lado onde o carro já está), andando até ±15 m ao longo dela e
    /// afastando 2,6–7 m do eixo, do mais perto para o mais longe (prefere a rua à calçada). Sem vaga: false (o chamador apaga o lugar,
    /// como antes). Só é chamado com o cenário daquele trecho carregado (EstacionadosPerto: perto do jogador, sem carga de setor em
    /// andamento), porque longe, na build, as casas e postes ainda não têm colisor.
    /// </summary>
    public static class VagasEstacionados
    {
        const float CEL = 16f;
        static readonly Dictionary<long, List<Vector4>> grade = new Dictionary<long, List<Vector4>>();
        static TrafegoCidade gradeDe;
        static readonly List<Vector4> perto = new List<Vector4>();

        /// <summary>Caixas 2D (centro xz, eixo comprido xz, meio-comprimento, meia-largura) dos carros já parados.</summary>
        public struct Caixa { public Vector2 c, u; public float hl, hw; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { grade.Clear(); gradeDe = null; passagens = null; gradePass.Clear(); }

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        static void Montar(TrafegoCidade tr)
        {
            grade.Clear(); gradeDe = tr;
            void Por(TrafegoCidade.Trecho f)
            {
                for (int i = 1; i < f.p.Length; i++)
                {
                    var a = f.p[i - 1]; var b = f.p[i];
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / CEL);
                    int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z) / CEL);
                    var sg = new Vector4(a.x, a.z, b.x, b.z);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            var k = Chave(x, z);
                            if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<Vector4>();
                            l.Add(sg);
                        }
                }
            }
            foreach (var f in tr.faixas) Por(f);
            foreach (var f in tr.conexoes) Por(f);
        }

        /// <summary>Segmentos de faixa num raio de ~r m de p (grade de 16 m).</summary>
        static List<Vector4> Segmentos(Vector2 p, float r)
        {
            perto.Clear();
            int x0 = Mathf.FloorToInt((p.x - r) / CEL), x1 = Mathf.FloorToInt((p.x + r) / CEL);
            int z0 = Mathf.FloorToInt((p.y - r) / CEL), z1 = Mathf.FloorToInt((p.y + r) / CEL);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (grade.TryGetValue(Chave(x, z), out var l))
                        foreach (var s in l) if (!perto.Contains(s)) perto.Add(s);
            return perto;
        }

        static float Dist2(Vector2 q, Vector4 sg)
        {
            var a = new Vector2(sg.x, sg.y); var ab = new Vector2(sg.z, sg.w) - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return (a + ab * t - q).sqrMagnitude;
        }

        /// <summary>Duas caixas 2D se cruzam (teste dos eixos separadores), com folga na frente/atrás e do lado.</summary>
        public static bool Cruzam(Caixa A, Caixa B, float folgaL = 0.8f, float folgaW = 0.4f)
        {
            float ahl = A.hl + folgaL * 0.5f, ahw = A.hw + folgaW * 0.5f, bhl = B.hl + folgaL * 0.5f, bhw = B.hw + folgaW * 0.5f;
            var av = new Vector2(-A.u.y, A.u.x); var bv = new Vector2(-B.u.y, B.u.x); var d = B.c - A.c;
            foreach (var ax in new[] { A.u, av, B.u, bv })
            {
                float ra = ahl * Mathf.Abs(Vector2.Dot(A.u, ax)) + ahw * Mathf.Abs(Vector2.Dot(av, ax));
                float rb = bhl * Mathf.Abs(Vector2.Dot(B.u, ax)) + bhw * Mathf.Abs(Vector2.Dot(bv, ax));
                if (Mathf.Abs(Vector2.Dot(d, ax)) > ra + rb) return false;
            }
            return true;
        }

        /// <summary>Caixa 2D de um carro qualquer pela caixa do mundo (CarroEstacionado.Limites) e pelo eixo comprido.</summary>
        public static bool CaixaDe(Transform c, out Caixa cx)
        {
            cx = default;
            var ce = c.GetComponent<CarroEstacionado>(); var md = ce != null ? MedidasCarros.De(ce.modelo) : null;
            if (md != null)
            {
                // o lugar tem giro = rot × paraZ; o eixo comprido do carro no mundo é rot·forward
                var u3 = c.rotation * Quaternion.Inverse(md.aoLongoDeX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity) * Vector3.forward;
                var u = new Vector2(u3.x, u3.z); if (u.sqrMagnitude < 1e-6f) u = Vector2.up;
                cx = new Caixa { c = new Vector2(c.position.x, c.position.z), u = u.normalized, hl = md.comprimento / 2f, hw = md.largura / 2f };
                if (CarroEstacionado.Limites(c, out var bb)) cx.c = new Vector2(bb.center.x, bb.center.z);
                return true;
            }
            if (!CarroEstacionado.Limites(c, out var b)) return false;
            bool x = b.size.x >= b.size.z;
            cx = new Caixa { c = new Vector2(b.center.x, b.center.z), u = x ? Vector2.right : Vector2.up, hl = Mathf.Max(b.extents.x, b.extents.z), hw = Mathf.Min(b.extents.x, b.extents.z) };
            return true;
        }

        /// <summary>Distância mínima (m) do carro a cruzamento/esquina/faixa de pedestres (conversões e pontas das faixas).</summary>
        public const float LONGE_CRUZAMENTO = 10f;
        /// <summary>Passagem livre (m) para pedestre entre o carro e o que estiver atrás dele na calçada.</summary>
        public const float PASSAGEM = 1.2f;
        /// <summary>Até quantos metros ao longo da rua procurar (a quadra seguinte).</summary>
        public const float ALCANCE = 30f;

        static float proxCache = -99f;
        static readonly List<Vector2> pontosOnibus = new List<Vector2>();
        static void CachePontos()
        {
            if (Time.unscaledTime < proxCache) return;
            proxCache = Time.unscaledTime + 10f;
            pontosOnibus.Clear();
            foreach (var q in Object.FindObjectsByType<GTA4.Quebravel>(FindObjectsSortMode.None))
                if (q != null && q.tipo == GTA4.TipoQuebravel.PontoOnibus) pontosOnibus.Add(new Vector2(q.transform.position.x, q.transform.position.z));
            foreach (var pc in GTA4.PontoCenarioPop.todos)
                if (pc != null && pc.tipo == "PontoOnibus") pontosOnibus.Add(new Vector2(pc.transform.position.x, pc.transform.position.z));
        }

        static bool NomeDePassagem(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            n = n.ToLowerInvariant();
            return n.Contains("garag") || n.Contains("portao") || n.Contains("portão") || n.Contains("porta") || n.Contains("door") || n.Contains("gate");
        }

        static readonly Collider[] bufNomes = new Collider[64];

        // ---- 13/11/2026 (o12c, prova v3: fusca da Vila na frente de portão de garagem): portões de garagem, portas de enrolar e portas
        // das casas novas não têm colisor/objeto próprio (são parte da malha da casa). tools/agentes_2026-11-12/o12c_garagens/
        // gerar_passagens.py tira cada uma dos .glb (quad vertical no pé da fachada) e põe na posição de cada casa (levantamento do
        // o12i): Resources/Povoamento/passagens_portas.json. Na frente de cada uma fica um corredor de PASSAGEM_PORTA m que carro não ocupa.
        /// <summary>Comprimento (m) do corredor livre na frente de cada porta/portão (da fachada para a rua).</summary>
        public const float PASSAGEM_PORTA = 6f;
        [System.Serializable] class PassagemJ { public float[] c, u, n; public float meia; public bool garagem; }
        [System.Serializable] class PassagensJ { public PassagemJ[] passagens; }
        struct Passagem { public Vector2 c, u, n; public float meia; }
        static List<Passagem> passagens;
        static readonly Dictionary<long, List<int>> gradePass = new Dictionary<long, List<int>>();
        /// <summary>Quantas portas/portões estão protegidos (teste).</summary>
        public static int Passagens => passagens == null ? -1 : passagens.Count;
        static void CarregarPassagens()
        {
            if (passagens != null) return;
            passagens = new List<Passagem>(); gradePass.Clear();
            var ta = Resources.Load<TextAsset>("Povoamento/passagens_portas");
            if (ta == null) { Debug.LogWarning("[Estacionados] sem Resources/Povoamento/passagens_portas.json: portões não protegidos"); return; }
            var l = JsonUtility.FromJson<PassagensJ>(ta.text); Resources.UnloadAsset(ta);
            if (l == null || l.passagens == null) return;
            foreach (var pj in l.passagens)
            {
                if (pj.c == null || pj.u == null || pj.n == null) continue;
                var ps = new Passagem { c = new Vector2(pj.c[0], pj.c[1]), u = new Vector2(pj.u[0], pj.u[1]), n = new Vector2(pj.n[0], pj.n[1]), meia = pj.meia };
                int i = passagens.Count; passagens.Add(ps);
                var k = Chave(Mathf.FloorToInt(ps.c.x / CEL), Mathf.FloorToInt(ps.c.y / CEL));
                if (!gradePass.TryGetValue(k, out var li)) gradePass[k] = li = new List<int>();
                li.Add(i);
            }
            Debug.Log($"[Estacionados] {passagens.Count} portas/portões das casas protegidos");
        }

        /// <summary>A caixa do carro (centro c, eixos u/v, meias hl/hw) entra no corredor na frente de alguma porta/portão?</summary>
        static bool TapaPassagem(Vector2 c, Vector2 u, Vector2 v, float hl, float hw)
        {
            if (passagens == null || passagens.Count == 0) return false;
            int x0 = Mathf.FloorToInt((c.x - 12f) / CEL), x1 = Mathf.FloorToInt((c.x + 12f) / CEL);
            int z0 = Mathf.FloorToInt((c.y - 12f) / CEL), z1 = Mathf.FloorToInt((c.y + 12f) / CEL);
            for (int gx = x0; gx <= x1; gx++)
                for (int gz = z0; gz <= z1; gz++)
                {
                    if (!gradePass.TryGetValue(Chave(gx, gz), out var li)) continue;
                    foreach (int i in li)
                    {
                        var ps = passagens[i];
                        // pontos do corredor: ao longo da porta (+30 cm de cada lado) x da fachada até PASSAGEM_PORTA m para fora
                        for (float a = -ps.meia - 0.3f; a <= ps.meia + 0.3f + 1e-3f; a += 0.5f)
                            for (float d = 0.3f; d <= PASSAGEM_PORTA + 1e-3f; d += 0.5f)
                            {
                                var q = ps.c + ps.u * a + ps.n * d - c;
                                if (Mathf.Abs(Vector2.Dot(q, u)) < hl + 0.3f && Mathf.Abs(Vector2.Dot(q, v)) < hw + 0.3f) return true;
                            }
                    }
                }
            return false;
        }

        /// <summary>
        /// 13/11/2026 (decisão do coordenador, opção 1): vaga na CALÇADA, no MEIO da quadra, como em bairro brasileiro.
        ///  • contorno a ≥ FOLGA_ESTACIONADO m do eixo de toda faixa/conversão (o trânsito passa livre);
        ///  • contorno a ≥ <see cref="LONGE_CRUZAMENTO"/> m de toda conversão (cruzamento/esquina) e das pontas das faixas (linha de
        ///    retenção e faixa de pedestres);
        ///  • as 4 rodas e o centro em cima da calçada: chão firme e plano (desnível ≤ 12 cm) entre 6 e 45 cm acima do asfalto
        ///    (subiu a guia; nem afundado nem flutuando: a origem do modelo vai na altura medida);
        ///  • passagem de ≥ <see cref="PASSAGEM"/> m do lado de dentro, livre (nada sólido até 2 m de altura) e com chão de calçada;
        ///  • nunca ilha/canteiro: depois da passagem o chão não pode voltar ao nível do asfalto;
        ///  • nada sólido dentro da caixa do carro (+15 cm: parede, poste, árvore, carro) e nenhum morador;
        ///  • não tapa porta/vitrine (LugaresCidade, a menos de 2 m da caixa), portão/garagem (colisor com esse nome a 1,5 m) nem ponto
        ///    de ônibus (a menos de 8 m);
        ///  • não cruza outro carro parado.
        /// Procura dos dois lados da faixa mais perto, até ±<see cref="ALCANCE"/> m ao longo dela (a quadra seguinte), do mais perto ao
        /// mais longe da guia. Ônibus nunca vai para a calçada: só no asfalto de avenida/coletora, fora das faixas; senão false.
        /// </summary>
        public static bool Achar(CarroEstacionado c, IList<Caixa> ocupadas, out Vector3 pos, out Quaternion giro, out string porque)
        {
            pos = c.transform.position; giro = c.transform.rotation; porque = "";
            var tr = TrafegoCidade.Instancia; var md = MedidasCarros.De(c.modelo);
            if (tr == null || md == null) { porque = "sem trânsito/medidas"; return false; }
            if (gradeDe != tr) Montar(tr);
            CachePontos();
            CarregarPassagens();
            bool onibus = c.modelo.Contains("onibus");
            var paraZ = md.aoLongoDeX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity;
            float hl = md.comprimento / 2f, hw = md.largura / 2f, folga = TrafegoCidade.FOLGA_ESTACIONADO;
            var p0 = c.transform.position;
            // faixa mais perto (eixo, direção, altura do asfalto, classe)
            float melhor = float.MaxValue; Vector3 pl = p0, dir = Vector3.forward; string classe = "";
            foreach (var f in tr.faixas)
                for (int i = 1; i < f.p.Length; i++)
                {
                    var a = f.p[i - 1]; var ab = f.p[i] - a; ab.y = 0f; if (ab.sqrMagnitude < 1e-6f) continue;
                    if (Mathf.Abs(a.x - p0.x) > 60f || Mathf.Abs(a.z - p0.z) > 60f) continue;
                    float t = Mathf.Clamp01(Vector3.Dot(p0 - a, ab) / ab.sqrMagnitude);
                    var pp = a + ab * t; var d = p0 - pp; d.y = 0f;
                    if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; pl = a + (f.p[i] - a) * t; dir = ab.normalized; classe = f.classe ?? ""; }
                }
            if (melhor > 20f * 20f) { porque = "sem faixa a 20 m"; return false; }
            if (onibus && classe != "avenida" && classe != "coletora" && classe != "coletora2") { porque = "ônibus fora de via larga (não estaciona na calçada)"; return false; }
            var direita = new Vector3(dir.z, 0f, -dir.x);
            var lado0 = Vector3.Dot(p0 - pl, direita) >= 0f ? direita : -direita;
            var fr0 = c.transform.rotation * Quaternion.Inverse(paraZ) * Vector3.forward; fr0.y = 0f;
            var frente = Vector3.Dot(fr0, dir) >= 0f ? dir : -dir;
            var rot = Quaternion.LookRotation(frente, Vector3.up);
            var bOrig = CarroEstacionado.LimitesEm(md, Matrix4x4.TRS(Vector3.zero, rot * paraZ, Vector3.one));
            var desloc = new Vector3(bOrig.center.x, 0f, bOrig.center.z);
            float R = ALCANCE + 2f * hl + 12f;
            var segs = new List<Vector4>(Segmentos(new Vector2(pl.x, pl.z), R));
            // cruzamentos: segmentos das conversões e pontas das faixas por perto
            var conv = new List<Vector4>(); var pontas = new List<Vector2>();
            foreach (var f in tr.conexoes)
            {
                if (Mathf.Abs(f.p[0].x - pl.x) > R + 40f || Mathf.Abs(f.p[0].z - pl.z) > R + 40f) continue;
                for (int i = 1; i < f.p.Length; i++) conv.Add(new Vector4(f.p[i - 1].x, f.p[i - 1].z, f.p[i].x, f.p[i].z));
            }
            foreach (var f in tr.faixas)
            {
                var a = f.p[0]; var b = f.p[f.p.Length - 1];
                if (Mathf.Abs(a.x - pl.x) < R + 20f && Mathf.Abs(a.z - pl.z) < R + 20f) pontas.Add(new Vector2(a.x, a.z));
                if (Mathf.Abs(b.x - pl.x) < R + 20f && Mathf.Abs(b.z - pl.z) < R + 20f) pontas.Add(new Vector2(b.x, b.z));
            }
            var portas = new List<Vector2>();
            var lc = LugaresCidade.Instancia;
            if (lc != null)
                foreach (var l in lc.lugares)
                    if ((l.tipo == LugaresCidade.Tipo.Porta || l.tipo == LugaresCidade.Tipo.Vitrine) && Mathf.Abs(l.pos.x - pl.x) < R + 10f && Mathf.Abs(l.pos.z - pl.z) < R + 10f)
                        portas.Add(new Vector2(l.pos.x, l.pos.z));
            var u2 = new Vector2(frente.x, frente.z); var v2 = new Vector2(-u2.y, u2.x);
            int fEsquinaGuia = 0, fGuia = 0, fFaixa = 0, fEsquina = 0, fCarro = 0, fChao = 0, fSolido = 0, fGente = 0, fPassagem = 0, fIlha = 0, fPorta = 0, fOnibus = 0;
            float L2 = LONGE_CRUZAMENTO * LONGE_CRUZAMENTO;
            int passos = Mathf.RoundToInt(ALCANCE / 3f);
            // 13/11 (o12c, prova v3: kia da Arena a 4 m da curva de uma rua lateral fora da rede do trânsito): a guia é medida de metro em
            // metro ao longo da rua; onde ela some (boca de outra rua, mesmo sem faixa), dobra (esquina arredondada) ou desvia mais de
            // 0,5 m da guia do carro, a até LONGE_CRUZAMENTO m da caixa, não estaciona
            int S = Mathf.CeilToInt(ALCANCE + hl + LONGE_CRUZAMENTO + 1f);
            foreach (var lado in new[] { lado0, -lado0 })
            {
                var perfil = new float[2 * S + 1];
                for (int si = -S; si <= S; si++)
                {
                    float xg = -1f;
                    if (!onibus)
                        for (float xx = 0.5f; xx <= 8.5f; xx += 0.2f)
                        {
                            var g = pl + dir * si + lado * xx;
                            if (Physics.Raycast(new Vector3(g.x, pl.y + 3f, g.z), Vector3.down, out var hg, 4.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                                && hg.collider.attachedRigidbody == null && hg.point.y > pl.y + 0.06f && hg.point.y < pl.y + 0.45f) { xg = xx; break; }
                        }
                    perfil[si + S] = xg;
                }
                for (int it = 0; it <= 2 * passos; it++)
                {
                    float tl = (it + 1) / 2 * 3f * (it % 2 == 1 ? 1f : -1f);   // 0, +3, −3 … ±30 m
                    // 13/11 (prova v2: o fusca da Vila ficou colado nas garagens, longe da guia): a guia neste ponto da rua = primeiro chão
                    // de calçada saindo do eixo da faixa; o carro estaciona ENCOSTADO nela (lado da rua a ≤ 0,6 m da guia), como se faz,
                    // e a calçada de dentro fica para o pedestre e para as portas/garagens
                    float xGuia = perfil[Mathf.RoundToInt(tl) + S];
                    if (!onibus && xGuia < 0f) { fChao++; continue; }
                    if (!onibus)
                    {
                        bool guiaReta = true; int alc = Mathf.CeilToInt(hl + LONGE_CRUZAMENTO);
                        for (int k = Mathf.RoundToInt(tl) - alc; k <= Mathf.RoundToInt(tl) + alc && guiaReta; k++)
                        {
                            if (k < -S || k > S) continue;
                            float xg = perfil[k + S];
                            if (xg < 0f || Mathf.Abs(xg - xGuia) > 0.5f) guiaReta = false;
                        }
                        if (!guiaReta) { fEsquinaGuia++; continue; }
                    }
                    for (float x = 2.6f; x <= 8.0f; x += 0.25f)
                    {
                        if (!onibus && (x - hw < xGuia + 0.1f || x - hw > xGuia + 0.6f)) { if (x - hw > xGuia + 0.6f) { fGuia++; break; } continue; }
                        var cen = pl + dir * tl + lado * x;
                        var c2 = new Vector2(cen.x, cen.z);
                        // 1) contorno longe das faixas  2) e dos cruzamentos/esquinas/faixas de pedestres
                        bool invade = false, esquina = false;
                        for (int ix = 0; ix <= 2 && !invade && !esquina; ix++)
                            for (int iz = 0; iz <= 4 && !invade && !esquina; iz++)
                            {
                                var q = c2 + v2 * (hw * (ix - 1)) + u2 * (hl * (iz / 2f - 1f));
                                foreach (var sg in segs) if (Dist2(q, sg) < folga * folga) { invade = true; break; }
                                if (invade) break;
                                foreach (var sg in conv) if (Dist2(q, sg) < L2) { esquina = true; break; }
                                if (esquina) break;
                                foreach (var pt in pontas) if ((pt - q).sqrMagnitude < L2) { esquina = true; break; }
                            }
                        if (invade) { fFaixa++; continue; }
                        if (esquina) { fEsquina++; continue; }
                        // 3) outro carro parado
                        var cx = new Caixa { c = c2, u = u2, hl = hl, hw = hw };
                        bool bate = false; foreach (var o in ocupadas) if (Cruzam(cx, o)) { bate = true; break; }
                        if (bate) { fCarro++; continue; }
                        // 4) chão: calçada (carro) ou asfalto de via larga (ônibus), firme e plano
                        float ymin = float.MaxValue, ymax = float.MinValue, yc = 0f; bool chao = true;
                        for (int k = 0; k < 5 && chao; k++)
                        {
                            var q = k == 4 ? cen : cen + frente * (hl * 0.8f * (k < 2 ? 1f : -1f)) + Vector3.Cross(Vector3.up, frente) * (hw * 0.85f * (k % 2 == 0 ? 1f : -1f));
                            if (!Physics.Raycast(new Vector3(q.x, pl.y + 3f, q.z), Vector3.down, out var h, 4.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                                || h.normal.y < 0.94f || h.collider.attachedRigidbody != null) { chao = false; break; }
                            ymin = Mathf.Min(ymin, h.point.y); ymax = Mathf.Max(ymax, h.point.y); if (k == 4) yc = h.point.y;
                        }
                        bool nivelOk = onibus ? (ymin > pl.y - 0.08f && ymax < pl.y + 0.06f) : (ymin > pl.y + 0.06f && ymax < pl.y + 0.45f);
                        if (!chao || ymax - ymin > 0.12f || !nivelOk) { fChao++; continue; }
                        // 5) objetos sólidos e gente
                        var centroCaixa = new Vector3(cen.x, ymax + 0.15f + 0.75f, cen.z);
                        var meia = new Vector3(hw + 0.15f, 0.75f, hl + 0.15f);
                        if (Physics.CheckBox(centroCaixa, meia, rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { fSolido++; continue; }
                        if (Physics.CheckBox(centroCaixa, meia + new Vector3(0.3f, 0.2f, 0.3f), rot, 1 << Tri.CamadaMoradores, QueryTriggerInteraction.Collide)) { fGente++; continue; }
                        // 6) porta/vitrine, portão/garagem, ponto de ônibus
                        bool tapa = false;
                        foreach (var pt in portas)
                        {
                            var d = pt - c2;
                            if (Mathf.Abs(Vector2.Dot(d, u2)) < hl + 2f && Mathf.Abs(Vector2.Dot(d, v2)) < hw + 2f) { tapa = true; break; }
                        }
                        if (!tapa)
                        {
                            int nn = Physics.OverlapBoxNonAlloc(centroCaixa, meia + new Vector3(1.5f, 0.6f, 1.0f), bufNomes, rot, Tri.MascaraCenario, QueryTriggerInteraction.Collide);
                            for (int k = 0; k < nn && !tapa; k++)
                            {
                                var col = bufNomes[k];
                                if (NomeDePassagem(col.name) || (col.transform.parent != null && NomeDePassagem(col.transform.parent.name))) tapa = true;
                            }
                        }
                        if (!tapa && !onibus && TapaPassagem(c2, u2, v2, hl, hw)) tapa = true;   // portão/porta das casas (passagens_portas.json)
                        if (tapa) { fPorta++; continue; }
                        bool ponto = false; foreach (var pt in pontosOnibus) if ((pt - c2).sqrMagnitude < 8f * 8f) { ponto = true; break; }
                        if (ponto && !onibus) { fOnibus++; continue; }
                        if (!onibus)
                        {
                            // 7) passagem livre de pedestre do lado de dentro (chão de calçada, nada sólido até 2 m)
                            var cPass = cen + lado * (hw + 0.15f + PASSAGEM / 2f);
                            bool livre = !Physics.CheckBox(new Vector3(cPass.x, ymax + 0.15f + 0.95f, cPass.z), new Vector3(PASSAGEM / 2f, 0.95f, hl), rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                            for (int k = -1; k <= 1 && livre; k++)
                            {
                                var q = cPass + frente * (hl * 0.8f * k);
                                if (!Physics.Raycast(new Vector3(q.x, ymax + 2.5f, q.z), Vector3.down, out var h, 3.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                                    || Mathf.Abs(h.point.y - ymax) > 0.15f || h.normal.y < 0.9f) livre = false;
                            }
                            if (!livre) { fPassagem++; continue; }
                            // 8) ilha/canteiro: logo depois da passagem o chão não pode descer de novo ao nível do asfalto
                            var qi = cen + lado * (hw + 0.15f + PASSAGEM + 1.5f);
                            if (Physics.Raycast(new Vector3(qi.x, ymax + 2.5f, qi.z), Vector3.down, out var hi, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                                && hi.point.y < pl.y + 0.05f) { fIlha++; continue; }
                        }
                        pos = new Vector3(cen.x, yc, cen.z) - desloc;
                        giro = rot * paraZ;
                        return true;
                    }
                }
            }
            porque = $"sem vaga (esquina pela guia {fEsquinaGuia}, longe da guia {fGuia}, faixa {fFaixa}, esquina {fEsquina}, carro {fCarro}, chão {fChao}, sólido {fSolido}, gente {fGente}, porta {fPorta}, ponto {fOnibus}, passagem {fPassagem}, ilha {fIlha})";
            return false;
        }
    }
}
