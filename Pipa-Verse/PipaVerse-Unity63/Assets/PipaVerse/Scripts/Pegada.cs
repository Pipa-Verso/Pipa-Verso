using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Medidas da mão de um personagem, tiradas da própria malha na pose de
    /// ligação (bind pose): centro do punho e três eixos (análise de
    /// componentes principais dos vértices da mão). Os modelos não têm ossos de
    /// dedo; os dedos fazem parte da "mão", então o maior eixo aponta para os
    /// dedos, o do meio corre do polegar ao mindinho (onde passa um cabo ou uma
    /// lata segurada) e o menor é a normal da palma.
    /// </summary>
    public class Mao
    {
        public Transform osso;
        public Vector3 centroLocal;
        public Vector3 dedosLocal, lateralLocal, palmaLocal;
        public float largura; // tamanho do punho (m, no espaço do osso)

        public Vector3 Centro => osso.TransformPoint(centroLocal);
        public Vector3 Dedos => osso.TransformDirection(dedosLocal).normalized;
        public Vector3 Lateral => osso.TransformDirection(lateralLocal).normalized;
        public Vector3 Palma => osso.TransformDirection(palmaLocal).normalized;

        public static Mao Medir(Transform personagem, string nomeOsso)
        {
            var osso = Tri.Achar(personagem, nomeOsso);
            if (osso == null) return null;
            // avatar Genies: a malha é presa aos ossos auxiliares "<nome>Bind", filhos do osso da pose
            var ossoBind = Tri.Achar(osso, nomeOsso + "Bind");
            foreach (var smr in personagem.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var bones = smr.bones;
                int bi = System.Array.IndexOf(bones, osso);
                if (bi < 0 && ossoBind != null && (bi = System.Array.IndexOf(bones, ossoBind)) >= 0) osso = ossoBind;
                if (bi < 0) continue;
                var mesh = smr.sharedMesh;
                // 03/12/2026: peça do avatar sem malha (ou malha não legível) derrubava o carregamento da cidade em 93%
                if (mesh == null || !mesh.isReadable) continue;
                var bw = mesh.boneWeights;
                var vs = mesh.vertices;
                var bind = mesh.bindposes[bi];
                // vértices dominados pela mão
                var pts = new System.Collections.Generic.List<Vector3>();
                for (int i = 0; i < vs.Length; i++)
                {
                    var w = bw[i];
                    float p = w.boneIndex0 == bi ? w.weight0 : w.boneIndex1 == bi ? w.weight1 : w.boneIndex2 == bi ? w.weight2 : w.boneIndex3 == bi ? w.weight3 : 0f;
                    if (p >= 0.5f) pts.Add(bind.MultiplyPoint3x4(vs[i]));
                }
                if (pts.Count < 8) continue;
                var c = Vector3.zero;
                foreach (var q in pts) c += q;
                c /= pts.Count;
                // covariância 3×3
                float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
                foreach (var q in pts)
                {
                    var d = q - c;
                    xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z;
                }
                var (v1, v2, v3, l1) = Autovetores(xx, xy, xz, yy, yz, zz);
                var mao = new Mao { osso = osso, centroLocal = c };
                // dedos: para longe do punho (origem do osso da mão fica no pulso)
                if (Vector3.Dot(v1, c) < 0) v1 = -v1;
                mao.dedosLocal = v1;
                mao.lateralLocal = v2;
                // palma: o sinal do autovetor é arbitrário — o polegar fica do lado da palma
                Transform polegar = null;
                foreach (var t in osso.GetComponentsInChildren<Transform>())
                    if (t != osso && t.name.Contains("Thumb")) { polegar = t; if (t.name.EndsWith("2")) break; }
                if (polegar != null)
                {
                    var pl = osso.InverseTransformPoint(polegar.position);
                    if (Vector3.Dot(v3, pl - c) < 0f) v3 = -v3;
                }
                mao.palmaLocal = v3;
                mao.largura = Mathf.Sqrt(l1 / pts.Count) * 2f;
                return mao;
            }
            // sem malha pesada na mão: usa o eixo do osso
            return new Mao { osso = osso, centroLocal = Vector3.up * 0.06f, dedosLocal = Vector3.up, lateralLocal = Vector3.forward, palmaLocal = Vector3.right, largura = 0.1f };
        }

        /// <summary>Autovetores de uma matriz simétrica 3×3 (Jacobi), do maior para o menor autovalor.</summary>
        static (Vector3, Vector3, Vector3, float) Autovetores(float xx, float xy, float xz, float yy, float yz, float zz)
        {
            var a = new double[3, 3] { { xx, xy, xz }, { xy, yy, yz }, { xz, yz, zz } };
            var v = new double[3, 3] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            for (int it = 0; it < 32; it++)
            {
                int p = 0, q = 1;
                double max = System.Math.Abs(a[0, 1]);
                if (System.Math.Abs(a[0, 2]) > max) { p = 0; q = 2; max = System.Math.Abs(a[0, 2]); }
                if (System.Math.Abs(a[1, 2]) > max) { p = 1; q = 2; max = System.Math.Abs(a[1, 2]); }
                if (max < 1e-12) break;
                double th = 0.5 * System.Math.Atan2(2 * a[p, q], a[q, q] - a[p, p]);
                double cs = System.Math.Cos(th), sn = System.Math.Sin(th);
                for (int k = 0; k < 3; k++)
                {
                    double akp = a[k, p], akq = a[k, q];
                    a[k, p] = cs * akp - sn * akq; a[k, q] = sn * akp + cs * akq;
                }
                for (int k = 0; k < 3; k++)
                {
                    double apk = a[p, k], aqk = a[q, k];
                    a[p, k] = cs * apk - sn * aqk; a[q, k] = sn * apk + cs * aqk;
                }
                for (int k = 0; k < 3; k++)
                {
                    double vkp = v[k, p], vkq = v[k, q];
                    v[k, p] = cs * vkp - sn * vkq; v[k, q] = sn * vkp + cs * vkq;
                }
            }
            var idx = new[] { 0, 1, 2 };
            System.Array.Sort(idx, (i, j) => a[j, j].CompareTo(a[i, i]));
            Vector3 Col(int k) => new Vector3((float)v[0, k], (float)v[1, k], (float)v[2, k]).normalized;
            return (Col(idx[0]), Col(idx[1]), Col(idx[2]), (float)a[idx[0], idx[0]]);
        }
    }

    /// <summary>Fecha os dedos (indicador a mindinho) em direção à palma, por falange.</summary>
    public static class Dedos
    {
        static readonly string[] Nomes = { "Index", "Middle", "Ring", "Pinky", "Thumb" };
        static readonly System.Collections.Generic.Dictionary<Transform, Transform[]> cache = new System.Collections.Generic.Dictionary<Transform, Transform[]>();

        /// <summary>Falanges 1–3 de cada dedo (5×3, nulos onde faltar), achadas uma vez por mão.</summary>
        static Transform[] Falanges(Transform osso)
        {
            if (cache.TryGetValue(osso, out var fs) && fs != null) return fs;
            fs = new Transform[15];
            var todos = osso.GetComponentsInChildren<Transform>();
            for (int d = 0; d < 5; d++)
                for (int f = 1; f <= 3; f++)
                    foreach (var t in todos)
                        if (t.name.EndsWith(Nomes[d] + f) && t.childCount > 0) { fs[d * 3 + f - 1] = t; break; }
            cache[osso] = fs;
            return fs;
        }

        public static void Curvar(Transform osso, Vector3 palma, Vector3 lateral, float graus, float polegar = 0f)
        {
            if (osso == null) return;
            var fs = Falanges(osso);
            for (int d = 0; d < 5; d++)
            {
                float g = d == 4 ? polegar : graus;
                if (g == 0f) continue;
                for (int f = 0; f < 3; f++)
                {
                    var j = fs[d * 3 + f];
                    if (j == null) continue;
                    var seg = j.GetChild(0).position - j.position;
                    // gira no sentido que leva a ponta do dedo para a palma
                    var eixo = Vector3.Cross(seg, palma);
                    if (eixo.sqrMagnitude < 1e-10f) eixo = lateral;
                    j.rotation = Quaternion.AngleAxis(g * (f == 0 ? 0.8f : 1f), eixo.normalized) * j.rotation;
                }
            }
        }
    }

    /// <summary>IK analítico de dois ossos (braço): leva o pulso até um alvo, cotovelo apontando para a dica.</summary>
    public static class IK
    {
        public static void DoisOssos(Transform a, Transform b, Transform c, Vector3 alvo, Vector3 dica, float peso = 1f)
        {
            if (peso <= 0f) return;
            var pa = a.position; var pb = b.position; var pc = c.position;
            float la = (pb - pa).magnitude, lb = (pc - pb).magnitude;
            var paraAlvo = alvo - pa;
            float d = Mathf.Clamp(paraAlvo.magnitude, Mathf.Abs(la - lb) + 1e-4f, la + lb - 1e-4f);
            // ângulo no ombro pela lei dos cossenos
            float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
            var dirAlvo = paraAlvo.normalized;
            var planoN = Vector3.Cross(dirAlvo, dica - pa);
            if (planoN.sqrMagnitude < 1e-8f) planoN = Vector3.Cross(dirAlvo, Vector3.up);
            planoN.Normalize();
            var dirCot = Quaternion.AngleAxis(Mathf.Acos(cosA) * Mathf.Rad2Deg, planoN) * dirAlvo;
            var cot = pa + dirCot * la;
            var rotA = Quaternion.FromToRotation(pb - pa, cot - pa) * a.rotation;
            a.rotation = Quaternion.Slerp(a.rotation, rotA, peso);
            var pb2 = b.position;
            var alvoFinal = pa + dirAlvo * d;
            var rotB = Quaternion.FromToRotation(c.position - pb2, alvoFinal - pb2) * b.rotation;
            b.rotation = Quaternion.Slerp(b.rotation, rotB, peso);
        }
    }
}
