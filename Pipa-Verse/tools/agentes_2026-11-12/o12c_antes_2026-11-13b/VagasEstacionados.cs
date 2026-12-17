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
        static void Zerar() { grade.Clear(); gradeDe = null; }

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

        /// <summary>
        /// Procura a vaga de <paramref name="c"/> (lugar de estacionado com <see cref="CarroEstacionado"/>). true = <paramref name="pos"/>
        /// (origem do modelo, no chão) e <paramref name="giro"/> (giro do lugar, já com o paraZ do modelo).
        /// </summary>
        public static bool Achar(CarroEstacionado c, IList<Caixa> ocupadas, out Vector3 pos, out Quaternion giro, out string porque)
        {
            pos = c.transform.position; giro = c.transform.rotation; porque = "";
            var tr = TrafegoCidade.Instancia; var md = MedidasCarros.De(c.modelo);
            if (tr == null || md == null) { porque = "sem trânsito/medidas"; return false; }
            if (gradeDe != tr) Montar(tr);
            var paraZ = md.aoLongoDeX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity;
            float hl = md.comprimento / 2f, hw = md.largura / 2f, folga = TrafegoCidade.FOLGA_ESTACIONADO;
            var p0 = c.transform.position; var q0 = new Vector2(p0.x, p0.z);
            // faixa mais perto (eixo, direção, altura do asfalto)
            float melhor = float.MaxValue; Vector3 pl = p0, dir = Vector3.forward;
            foreach (var f in tr.faixas)
                for (int i = 1; i < f.p.Length; i++)
                {
                    var a = f.p[i - 1]; var ab = f.p[i] - a; ab.y = 0f; if (ab.sqrMagnitude < 1e-6f) continue;
                    if (Mathf.Abs(a.x - p0.x) > 60f || Mathf.Abs(a.z - p0.z) > 60f) continue;
                    float t = Mathf.Clamp01(Vector3.Dot(p0 - a, ab) / ab.sqrMagnitude);
                    var pp = a + ab * t; var d = p0 - pp; d.y = 0f;
                    if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; pl = a + (f.p[i] - a) * t; dir = ab.normalized; }
                }
            if (melhor > 20f * 20f) { porque = "sem faixa a 20 m"; return false; }
            var direita = new Vector3(dir.z, 0f, -dir.x);
            var lado0 = Vector3.Dot(p0 - pl, direita) >= 0f ? direita : -direita;
            // sentido do carro: o mais perto do atual (o lugar tem giro rot×paraZ)
            var fr0 = c.transform.rotation * Quaternion.Inverse(paraZ) * Vector3.forward; fr0.y = 0f;
            var frente = Vector3.Dot(fr0, dir) >= 0f ? dir : -dir;
            var rot = Quaternion.LookRotation(frente, Vector3.up);
            // a origem do modelo não é o meio da caixa: deslocamento (horizontal) do meio da caixa em relação à origem, já girado
            var bOrig = CarroEstacionado.LimitesEm(md, Matrix4x4.TRS(Vector3.zero, rot * paraZ, Vector3.one));
            var desloc = new Vector3(bOrig.center.x, 0f, bOrig.center.z);
            var segs = Segmentos(new Vector2(pl.x, pl.z), 32f);
            int falhaFaixa = 0, falhaChao = 0, falhaSolido = 0, falhaCarro = 0;
            foreach (var lado in new[] { lado0, -lado0 })
                for (int it = 0; it <= 10; it++)
                {
                    float tl = (it + 1) / 2 * 3f * (it % 2 == 1 ? 1f : -1f);   // 0, +3, −3, +6, −6 … ±15 m
                    for (float x = 2.6f; x <= 7.0f; x += 0.25f)
                    {
                        var cen = pl + dir * tl + lado * x;
                        var c2 = new Vector2(cen.x, cen.z);
                        var u2 = new Vector2(frente.x, frente.z); var v2 = new Vector2(-u2.y, u2.x);
                        // 1) contorno longe das faixas
                        bool invade = false;
                        for (int ix = 0; ix <= 2 && !invade; ix++)
                            for (int iz = 0; iz <= 4 && !invade; iz++)
                            {
                                var q = c2 + v2 * (hw * (ix - 1)) + u2 * (hl * (iz / 2f - 1f));
                                foreach (var sg in segs) if (Dist2(q, sg) < folga * folga) { invade = true; break; }
                            }
                        if (invade) { falhaFaixa++; continue; }
                        // 2) outro carro parado
                        var cx = new Caixa { c = c2, u = u2, hl = hl, hw = hw };
                        bool bate = false; foreach (var o in ocupadas) if (Cruzam(cx, o)) { bate = true; break; }
                        if (bate) { falhaCarro++; continue; }
                        // 3) chão firme e plano (4 rodas + centro), perto da altura da rua
                        float ymin = float.MaxValue, ymax = float.MinValue, yc = 0f; bool chao = true;
                        for (int k = 0; k < 5 && chao; k++)
                        {
                            var q = k == 4 ? cen : cen + frente * (hl * 0.8f * (k < 2 ? 1f : -1f)) + Vector3.Cross(Vector3.up, frente) * (hw * 0.85f * (k % 2 == 0 ? 1f : -1f));
                            if (!Physics.Raycast(new Vector3(q.x, pl.y + 3f, q.z), Vector3.down, out var h, 4.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                                || h.normal.y < 0.94f || h.collider.attachedRigidbody != null) { chao = false; break; }
                            ymin = Mathf.Min(ymin, h.point.y); ymax = Mathf.Max(ymax, h.point.y); if (k == 4) yc = h.point.y;
                        }
                        if (!chao || ymax - ymin > 0.12f || yc < pl.y - 0.3f || yc > pl.y + 0.6f) { falhaChao++; continue; }
                        // 4) OBJETOS SÓLIDOS: nada do cenário dentro da caixa do carro
                        var centroCaixa = new Vector3(cen.x, ymax + 0.15f + 0.75f, cen.z);
                        if (Physics.CheckBox(centroCaixa, new Vector3(hw + 0.15f, 0.75f, hl + 0.15f), rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { falhaSolido++; continue; }
                        pos = new Vector3(cen.x, yc, cen.z) - desloc;
                        giro = rot * paraZ;
                        return true;
                    }
                }
            porque = $"sem vaga (faixa {falhaFaixa}, carro {falhaCarro}, chão {falhaChao}, sólido {falhaSolido})";
            return false;
        }
    }
}
