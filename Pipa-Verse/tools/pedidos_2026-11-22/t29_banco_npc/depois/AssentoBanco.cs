using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (T29, Eduardo: "objeto algum no jogo deveria ser atravessável"): morador sentado num banco da cidade (AgendaNpc e
    /// cenário SentarBanco do GTA4). A altura do corpo sentado vinha só dos pés no chão (PesNoChaoNpc) e da pose "sentado" do jogador:
    /// conforme a perna do avatar, as coxas/bumbum entravam até ~2 cm no assento (medido no Play: 14, 133 e 1011 vértices dentro).
    /// Aqui a malha visível do avatar (todos os vértices perto do banco) é medida contra os colisores do próprio banco e sai quanto o
    /// corpo precisa SUBIR (coxa/bumbum fora do assento) e ir para a FRENTE (costas fora do encosto). Quem aplica é a agenda/cenário:
    /// <see cref="Avatares.PesNoChaoNpc.elevacao"/> e o assento um pouco à frente; os pés voltam ao chão pelo IK
    /// (<see cref="Avatares.PesNoChaoNpc.plantarSentado"/>) quando a subida é pequena, ou ficam pendurados (criança) quando não é.
    /// Não é MonoBehaviour: só contas.
    /// </summary>
    public static class AssentoBanco
    {
        /// <summary>Folga (m) que fica entre a malha e o banco depois da subida/recuo.</summary>
        public static float FOLGA = 0.003f;
        /// <summary>Maior subida (m) aceita; acima disso a medida é descartada (pose estranha).</summary>
        public static float SUBIR_MAX = 0.18f;
        /// <summary>Maior ida para a frente (m) aceita para tirar as costas do encosto.</summary>
        public static float FRENTE_MAX = 0.10f;
        /// <summary>Acima do topo do assento + isto (m) o vértice é "costas" (sai pela frente); abaixo é "assento" (sai por cima).</summary>
        public static float ALTURA_COSTAS = 0.12f;
        /// <summary>Distância (m) da câmera até onde vale medir (ninguém vê mais longe; mede quando chegar perto).</summary>
        public static float DIST_MEDIR = 45f;

        /// <summary>Para a prova: medidas feitas e vértices dentro antes/depois da última.</summary>
        public static int Medidas, UltimoDentroAntes, UltimoDentroDepois;

        static readonly Dictionary<string, Vector2> lembrado = new Dictionary<string, Vector2>();
        static readonly Collider[] buf = new Collider[48];
        static readonly List<Collider> cols = new List<Collider>(8);
        static readonly List<Vector3> pts = new List<Vector3>(4096);
        static Mesh bake;

        static string Chave(Morador m, LugaresCidade.Lugar l) => m.GetInstanceID() + "|" + (l.nome ?? "") + "|" + l.pos.x.ToString("F1") + "|" + l.pos.z.ToString("F1");

        /// <summary>Subida (x) e frente (y) já medidas para este morador neste lugar (senta de novo sem afundar no começo).</summary>
        public static bool Lembrado(Morador m, LugaresCidade.Lugar l, out float subir, out float frente)
        {
            subir = frente = 0f;
            if (m == null || l == null || !lembrado.TryGetValue(Chave(m, l), out var v)) return false;
            subir = v.x; frente = v.y; return true;
        }

        static bool DeGente(Collider c)
        {
            if (c == null || c.isTrigger) return true;
            int ly = c.gameObject.layer;
            if (ly == 13 || ly == Tri.CamadaMoradores || ly == Tri.CamadaJogador) return true;
            return c.GetComponentInParent<Morador>() != null || c.GetComponentInParent<Jogador>() != null;
        }

        /// <summary>
        /// Colisores do banco do lugar: o que não é gente/chão e encosta na caixa do assento. Se o banco tem o colisor de malha
        /// (nome *_colisor, a forma do banco), só ele vale; uma caixa grosseira em volta do banco inteiro não é a forma dele.
        /// </summary>
        public static List<Collider> Colisores(LugaresCidade.Lugar l)
        {
            cols.Clear();
            var c = new Vector3(l.pos.x, l.chegada.y + 0.6f, l.pos.z);
            int n = Physics.OverlapBoxNonAlloc(c, new Vector3(0.9f, 0.55f, 0.9f), buf, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            bool temMalha = false;
            for (int i = 0; i < n; i++)
            {
                var k = buf[i];
                if (DeGente(k)) continue;
                var b = k.bounds; if (b.size.x > 7f || b.size.z > 7f || b.size.y > 2.5f) continue;   // chão, prédio
                if (b.max.y < l.chegada.y + 0.12f) continue;                                          // piso, meio-fio
                cols.Add(k);
                if (k is MeshCollider && k.name.ToLowerInvariant().Contains("colisor")) temMalha = true;
            }
            if (temMalha) cols.RemoveAll(k => !(k is MeshCollider && k.name.ToLowerInvariant().Contains("colisor")));
            return cols;
        }

        static readonly Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        /// <summary>O ponto está dentro do colisor? (convexo: ClosestPoint; malha: raios que saem por faces de trás em ≥ 5 de 6 direções)</summary>
        public static bool Dentro(Collider c, Vector3 p)
        {
            bool convexo = !(c is MeshCollider mc) || mc.convex;
            if (convexo) return (c.ClosestPoint(p) - p).sqrMagnitude < 1e-10f;
            int costas = 0, falhas = 0;
            foreach (var d in dirs)
            {
                if (c.Raycast(new Ray(p, d), out var h, 2f) && Vector3.Dot(h.normal, d) > 0f) { if (++costas >= 5) return true; }
                else if (++falhas > 1) return false;
            }
            return costas >= 5;
        }

        /// <summary>Distância (m) até sair do colisor andando em <paramref name="d"/> (0 se não sair em 1 m).</summary>
        static float Saida(Collider c, Vector3 p, Vector3 d)
        {
            // raio de fora para dentro: entra pela face de saída
            var de = p + d * 1f;
            return c.Raycast(new Ray(de, -d), out var h, 1f) ? 1f - h.distance : 0f;
        }

        /// <summary>Vértices (mundo) da malha visível do avatar perto do banco, sem a subida já aplicada.</summary>
        static bool Vertices(Animator an, Bounds perto, float subirAplicado)
        {
            pts.Clear();
            if (bake == null) bake = new Mesh();
            foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
                r.BakeMesh(bake, true);
                var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;   // BakeMesh(useScale) já tem a escala
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = mt.MultiplyPoint3x4(vs[i]); w.y -= subirAplicado;
                    if (perto.Contains(w)) pts.Add(w);
                }
            }
            return true;
        }

        static int Contar(List<Collider> cs, Vector3 desloc)
        {
            int n = 0;
            foreach (var p0 in pts) { var p = p0 + desloc; foreach (var c in cs) if (Dentro(c, p)) { n++; break; } }
            return n;
        }

        /// <summary>
        /// Mede a pose sentada AGORA (os ossos têm a pose final do quadro anterior) e devolve a subida e a ida para a frente que deixam
        /// 0 vértices dentro do banco. <paramref name="subirAplicado"/>/<paramref name="frenteAplicada"/> = o que já está aplicado.
        /// false = não deu para medir (sem avatar visível, longe, sem colisor).
        /// </summary>
        public static bool Medir(Morador m, LugaresCidade.Lugar l, float subirAplicado, float frenteAplicada, out float subir, out float frente)
        {
            subir = subirAplicado; frente = frenteAplicada;
            if (m == null || l == null) return false;
            if ((m.transform.position - GTA4.VistaCamera.Olho).sqrMagnitude > DIST_MEDIR * DIST_MEDIR) return false;
            var an = CorpoLuta.Anim(m); if (an == null || !an.isHuman) return false;
            var cs = Colisores(l); if (cs.Count == 0) return false;
            Bounds cx = cs[0].bounds; foreach (var c in cs) cx.Encapsulate(c.bounds);
            var perto = cx; perto.Expand(SUBIR_MAX + 0.05f);
            Vertices(an, perto, 0f);                     // pose como está (com a subida aplicada)
            var fr = l.olhar; fr.y = 0f; fr = fr.sqrMagnitude > 1e-4f ? fr.normalized : Vector3.forward;
            float topo = l.pos.y;
            bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            try
            {
                int antes = Contar(cs, Vector3.zero);
                float maisSubir = 0f, maisFrente = 0f;
                foreach (var p in pts)
                    foreach (var c in cs)
                    {
                        if (!Dentro(c, p)) continue;
                        if (p.y < topo + ALTURA_COSTAS) maisSubir = Mathf.Max(maisSubir, Saida(c, p, Vector3.up) + FOLGA);
                        else maisFrente = Mathf.Max(maisFrente, Saida(c, p, fr) + FOLGA);
                        break;
                    }
                // a subida pode empurrar a coxa para uma ripa de cima / a frente pode levar a canela à ripa da frente: confere e repete
                for (int it = 0; it < 3 && (maisSubir > 0f || maisFrente > 0f); it++)
                {
                    var d = Vector3.up * maisSubir + fr * maisFrente;
                    float s2 = 0f, f2 = 0f;
                    foreach (var p0 in pts)
                    {
                        var p = p0 + d;
                        foreach (var c in cs)
                        {
                            if (!Dentro(c, p)) continue;
                            if (p.y < topo + ALTURA_COSTAS + maisSubir) s2 = Mathf.Max(s2, Saida(c, p, Vector3.up) + FOLGA);
                            else f2 = Mathf.Max(f2, Saida(c, p, fr) + FOLGA);
                            break;
                        }
                    }
                    if (s2 <= 0f && f2 <= 0f) break;
                    maisSubir += s2; maisFrente += f2;
                }
                float ns = subirAplicado + maisSubir, nf = frenteAplicada + maisFrente;
                if (ns > SUBIR_MAX || nf > FRENTE_MAX) { UltimoDentroAntes = antes; UltimoDentroDepois = -1; return false; }
                UltimoDentroAntes = antes;
                UltimoDentroDepois = Contar(cs, Vector3.up * maisSubir + fr * maisFrente);
                subir = ns; frente = nf; Medidas++;
                lembrado[Chave(m, l)] = new Vector2(subir, frente);
                return true;
            }
            finally { Physics.queriesHitBackfaces = hb; }
        }
    }
}
