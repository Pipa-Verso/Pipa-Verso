using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// LUT-08: acerto por esferas nos ossos (StrikeBone0/1 + raio) contra o corpo da vítima.
    /// Dois modos: (a) com colliders de partes do corpo numa layer (Physics.OverlapSphere, sem alocação);
    /// (b) sem colliders: geometria pelos ossos do Humanoid (cabeça = esfera, tronco = cápsula quadril→pescoço,
    /// pernas = cápsulas coxa→pé). O teste só vale entre o início do golpe e o frame crítico (+ folga).
    /// </summary>
    public static class AcertoOssos
    {
        static readonly Collider[] buf = new Collider[8];
        public const float RAIO_CABECA = 0.12f, RAIO_TRONCO = 0.17f, RAIO_PERNA = 0.08f;

        /// <summary>Testa os ossos de acerto do golpe. 'regiao' = "cabeca", "peito", "barriga" ou "pernas".</summary>
        public static bool Testar(Animator atacante, ResultadoLuta r, Animator vitima, LayerMask partes, out Vector3 ponto, out string regiao)
        {
            ponto = Vector3.zero; regiao = null;
            if (atacante == null || r == null || vitima == null) return false;
            return TestarOsso(atacante, r.ossoAcerto0, r.raio0, vitima, partes, out ponto, out regiao)
                || TestarOsso(atacante, r.ossoAcerto1, r.raio1, vitima, partes, out ponto, out regiao);
        }

        static bool TestarOsso(Animator a, HumanBodyBones osso, float raio, Animator vitima, LayerMask partes, out Vector3 ponto, out string regiao)
        {
            ponto = Vector3.zero; regiao = null;
            if (osso == HumanBodyBones.LastBone || !a.isHuman) return false;
            var t = a.GetBoneTransform(osso);
            if (t == null) return false;
            return TestarPonto(t.position, raio, vitima, partes, out ponto, out regiao);
        }

        /// <summary>Uma esfera (centro, raio) contra o corpo da vítima.</summary>
        public static bool TestarPonto(Vector3 centro, float raio, Animator vitima, LayerMask partes, out Vector3 ponto, out string regiao)
        {
            ponto = centro; regiao = null;
            if (partes.value != 0)
            {
                int n = Physics.OverlapSphereNonAlloc(centro, raio, buf, partes, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    if (!buf[i].transform.IsChildOf(vitima.transform.root)) continue;
                    ponto = PipaVerse.Tri.PontoMaisPerto(buf[i], centro); regiao = RegiaoPeloNome(buf[i].name); return true;
                }
                return false;
            }
            if (!vitima.isHuman) return false;
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (cab != null)
            {
                var c = cab.position + Vector3.up * 0.07f;
                if ((centro - c).sqrMagnitude < Sq(RAIO_CABECA + raio)) { ponto = c + (centro - c).normalized * RAIO_CABECA; regiao = "cabeca"; return true; }
            }
            if (qua != null && pes != null && Capsula(centro, qua.position, pes.position, RAIO_TRONCO + raio, out var u, out var p))
            { ponto = p; regiao = u > 0.55f ? "peito" : "barriga"; return true; }
            for (int lado = 0; lado < 2; lado++)
            {
                var coxa = vitima.GetBoneTransform(lado == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var pe = vitima.GetBoneTransform(lado == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                if (coxa != null && pe != null && Capsula(centro, coxa.position, pe.position, RAIO_PERNA + raio, out _, out var pp))
                { ponto = pp; regiao = "pernas"; return true; }
            }
            return false;
        }

        static bool Capsula(Vector3 x, Vector3 a, Vector3 b, float r, out float u, out Vector3 maisPerto)
        {
            var ab = b - a; u = Mathf.Clamp01(Vector3.Dot(x - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            maisPerto = a + ab * u;
            return (x - maisPerto).sqrMagnitude < r * r;
        }

        static float Sq(float v) => v * v;

        /// <summary>Nome do collider da parte → região (Head/Cabeca, Spine/Chest/Peito, Hips/Barriga, Leg/Perna/Foot/Pe).</summary>
        public static string RegiaoPeloNome(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("head") || n.Contains("cabe") || n.Contains("neck") || n.Contains("pesco")) return "cabeca";
            if (n.Contains("leg") || n.Contains("perna") || n.Contains("foot") || n.Contains("pe_") || n.Contains("knee") || n.Contains("coxa")) return "pernas";
            if (n.Contains("hip") || n.Contains("pelv") || n.Contains("barriga") || n.Contains("abd")) return "barriga";
            return "peito";
        }

        /// <summary>Altura do peito (para a altura relativa da LUT-09 e as faixas HeightRange).</summary>
        public static float AlturaPeito(Animator a, Transform raiz)
        {
            if (a != null && a.isHuman)
            {
                var c = a.GetBoneTransform(HumanBodyBones.Chest); if (c == null) c = a.GetBoneTransform(HumanBodyBones.Spine);
                if (c != null) return c.position.y;
            }
            return raiz.position.y + 1.25f;
        }
    }
}
