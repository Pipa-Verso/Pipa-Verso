using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Alças da mochila calculadas sobre o corpo do avatar: saem do topo da mochila, passam por
    /// cima do ombro, descem pela frente do peito, passam por baixo da axila e voltam ao canto de
    /// baixo da mochila. O caminho é medido na malha do corpo (raios), suavizado (Catmull-Rom) e
    /// projetado na superfície com 4 mm de folga + meia espessura; a faixa (3,5 cm × 4 mm) herda os
    /// pesos de pele do vértice do corpo mais próximo, então se deforma como a pele embaixo dela.
    /// </summary>
    public static class AlcasMochila
    {
        const int Camada = 31;          // camada temporária (colisão do corpo só para raios)
        const float Largura = 0.035f, Espessura = 0.004f, Folga = 0.004f;

        public struct Referencias
        {
            public Transform hips, peito, pescoco, bracoE, bracoD;
            public Vector3 frente, lado;          // do corpo (horizontal)
            public Bounds mochila;                // caixa da mochila no mundo
            public float faceMochila;             // posição (ao longo de frente) da face que encosta nas costas
            public Material material;
        }

        /// <summary>Cria as duas alças (filhas da raiz do personagem). Devolve os objetos criados.</summary>
        public static List<GameObject> Criar(Transform personagem, Referencias r)
        {
            var criados = new List<GameObject>();
            var corpo = CorpoPrincipal(personagem);
            if (corpo == null || r.hips == null || r.bracoE == null || r.bracoD == null) return criados;
            var col = Colisor(corpo, out var assado);
            // raios de DENTRO do tronco para fora, aceitando o lado de dentro das faces: o primeiro
            // ponto é sempre a pele do tronco (nunca a cabeça ou o braço, que ficam mais longe)
            bool trasAntes = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                foreach (int s in new[] { -1, 1 })
                {
                    var caminho = Caminho(r, s);
                    if (caminho == null) continue;
                    var go = Faixa(personagem, corpo, assado, caminho, r, s);
                    if (go != null) criados.Add(go);
                }
            }
            finally { Physics.queriesHitBackfaces = trasAntes; Object.Destroy(assado); Object.Destroy(col); }
            return criados;
        }

        /// <summary>O SkinnedMeshRenderer do corpo (o de mais vértices; roupas e rosto ficam de fora).</summary>
        static SkinnedMeshRenderer CorpoPrincipal(Transform personagem)
        {
            SkinnedMeshRenderer melhor = null; int n = 0;
            foreach (var smr in personagem.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                if (smr.transform.parent != null && smr.transform.parent.name.StartsWith("roupa_genies")) continue;
                if (smr.sharedMesh.vertexCount > n) { n = smr.sharedMesh.vertexCount; melhor = smr; }
            }
            return melhor;
        }

        static GameObject Colisor(SkinnedMeshRenderer corpo, out Mesh assado)
        {
            assado = new Mesh();
            corpo.BakeMesh(assado, true);
            var go = new GameObject("alcas_corpo_temp") { layer = Camada };
            go.transform.SetPositionAndRotation(corpo.transform.position, corpo.transform.rotation);
            go.AddComponent<MeshCollider>().sharedMesh = assado;
            Physics.SyncTransforms();
            return go;
        }

        /// <summary>Superfície do corpo vista de <paramref name="de"/> olhando na direção <paramref name="dir"/>.</summary>
        static bool Superficie(Vector3 de, Vector3 dir, float alcance, out RaycastHit h)
            => Physics.Raycast(de, dir, out h, alcance, 1 << Camada, QueryTriggerInteraction.Ignore);

        /// <summary>
        /// Superfície mais externa do tronco na direção <paramref name="dir"/>, a partir de um ponto de
        /// dentro do corpo. O corpo Genies tem camadas (pele e, 1–2 cm por fora, a roupa); um raio só
        /// devolve um cruzamento por colisor, então a medida é feita em marcha: cruza cada face que o
        /// raio atravessa SAINDO (normal no sentido do raio) e para na primeira face em que ele ENTRA
        /// (normal contra o raio — o braço, que é outro volume) ou quando não há mais nada em 5 cm.
        /// </summary>
        static bool Pele(Vector3 dentro, Vector3 dir, out Vector3 p, out Vector3 n)
        {
            p = dentro; n = dir;
            if (!Intervalo(dentro, dir, out float tp, out _)) return false;
            p = dentro + dir * tp;
            // normal da superfície no ponto: raio de volta, de fora para dentro
            if (Physics.Raycast(p + dir * 0.01f, -dir, out var h, 0.02f, 1 << Camada, QueryTriggerInteraction.Ignore))
                n = Vector3.Dot(h.normal, dir) >= 0f ? h.normal : -h.normal;
            return true;
        }

        /// <summary>
        /// Espaço livre ao longo de <paramref name="dir"/> a partir de <paramref name="eixo"/> (dentro do
        /// tronco): <paramref name="tPele"/> = distância até a última camada do tronco (saída);
        /// <paramref name="tOutro"/> = distância até o próximo volume (braço) logo depois, ou infinito.
        /// </summary>
        static bool Intervalo(Vector3 eixo, Vector3 dir, out float tPele, out float tOutro)
        {
            tPele = 0f; tOutro = float.PositiveInfinity;
            bool achou = false; var o = eixo; float andou = 0f, alcance = 0.6f;
            for (int i = 0; i < 16; i++)
            {
                if (!Physics.Raycast(o, dir, out var h, alcance, 1 << Camada, QueryTriggerInteraction.Ignore)) break;
                andou += h.distance;
                if (Vector3.Dot(h.normal, dir) <= 0f)
                {
                    // face de entrada: casca de roupa de dois lados (sai de novo em até 1,2 cm) ou outro volume (braço)
                    var o2 = h.point + dir * 0.0005f;
                    if (Physics.Raycast(o2, dir, out var h2, CascaMax, 1 << Camada, QueryTriggerInteraction.Ignore)
                        && Vector3.Dot(h2.normal, dir) > 0f)
                    {
                        andou += 0.0005f + h2.distance; tPele = andou; achou = true;
                        o = h2.point + dir * 0.0005f; andou += 0.0005f; alcance = 0.05f;
                        continue;
                    }
                    if (achou) tOutro = andou;
                    break;
                }
                tPele = andou; achou = true;
                o = h.point + dir * 0.0005f; andou += 0.0005f; alcance = 0.05f;
            }
            return achou;
        }

        const float CascaMax = 0.012f; // espessura máxima de uma casca de roupa (o braço tem ~6 cm)

        /// <summary>Distância ao longo do raio em que um objeto de meia espessura <paramref name="meia"/> fica: folga da pele, sem tocar o braço.</summary>
        static float Encaixe(float tPele, float tOutro, float folga)
        {
            float t = tPele + folga;
            if (t > tOutro - 0.001f) t = Mathf.Max(tPele + 0.001f, (tPele + tOutro) * 0.5f);
            return t;
        }

        /// <summary>Pontos de controle da alça do lado <paramref name="s"/> (−1 esquerda, +1 direita), já na pele do tronco.</summary>
        static List<Vector3> Caminho(Referencias r, int s)
        {
            var f = r.frente; var l = r.lado;
            float yOmbro = (r.bracoE.position.y + r.bracoD.position.y) * 0.5f;
            float meiaOmbros = Vector3.Distance(r.bracoE.position, r.bracoD.position) * 0.5f;
            float tronco = yOmbro - r.hips.position.y;
            Vector3 Eixo(float y) => new Vector3(r.peito.position.x, y, r.peito.position.z);
            float lAlca = s * meiaOmbros * 0.55f; // entre o pescoço e a ponta do ombro

            // A: topo da mochila, na face que encosta nas costas
            var b = r.mochila;
            var A = Eixo(b.max.y - 0.025f) + l * (s * b.extents.x * 0.45f);
            A += f * (r.faceMochila - Vector3.Dot(A, f));
            // B: pele de cima do ombro (de dentro do ombro para cima)
            if (!Pele(Eixo(yOmbro - 0.06f) + l * lAlca, Vector3.up, out var B, out _)) return null;
            // C, D: pele da frente do peito, 18 % e 38 % do tronco abaixo do ombro
            Pele(Eixo(yOmbro - tronco * 0.18f) + l * (lAlca * 0.9f), f, out var C, out _);
            Pele(Eixo(yOmbro - tronco * 0.38f) + l * (lAlca * 0.9f), (f + l * s * 0.35f).normalized, out var D, out _);
            // E: lateral do tronco, por baixo da axila. Na pose de repouso o braço encosta no tronco
            // logo abaixo do ombro; a alça cruza a lateral na altura mais alta (descendo de 1 em 1 cm)
            // em que a fresta entre a última camada do tronco e o braço cabe a alça (espessura + 2 mm).
            var dirE = (l * s - f * 0.25f).normalized;
            float yE = yOmbro - tronco * 0.5f;
            for (float y = yOmbro - tronco * 0.3f; y > yOmbro - tronco * 0.8f; y -= 0.01f)
            {
                // a curva D→E atravessa a lateral inteira: a fresta tem de caber em todo o leque,
                // da frente-lateral à trás-lateral
                bool cabe = true;
                for (float a = -0.6f; a <= 0.61f && cabe; a += 0.2f)
                {
                    var d = (l * s + f * a).normalized;
                    if (Intervalo(Eixo(y), d, out float tp, out float to) && to - tp < Espessura + 0.002f) cabe = false;
                }
                if (cabe) { yE = y; break; }
            }
            Pele(Eixo(yE), dirE, out var E, out _);
            // D sai do peito na direção da lateral, na metade do caminho entre C e E (a curva não
            // atalha pela axila)
            if (yE < yOmbro - tronco * 0.38f)
                Pele(Eixo((yOmbro - tronco * 0.18f + yE) * 0.5f) + l * (lAlca * 0.9f), (f + l * s * 0.6f).normalized, out D, out _);
            // F: canto de baixo da mochila, na face que encosta
            var F = Eixo(b.min.y + 0.035f) + l * (s * b.extents.x * 0.6f);
            F += f * (r.faceMochila - Vector3.Dot(F, f));
            return new List<Vector3> { A, B, C, D, E, F };
        }

        /// <summary>Catmull-Rom pelos pontos, amostras a cada ~1,5 cm, cada uma projetada na superfície com folga.</summary>
        static List<(Vector3 p, Vector3 n)> Amostrar(List<Vector3> pts, Referencias r, int s)
        {
            var saida = new List<(Vector3, Vector3)>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.015f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    var p = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
                    saida.Add(Projetar(p, r, s));
                }
            }
            saida.Add(Projetar(pts[pts.Count - 1], r, s));
            return saida;
        }

        /// <summary>
        /// Direção "para fora" do tronco em <paramref name="p"/>: do eixo da coluna na altura do ponto;
        /// perto do ombro, o eixo está no pescoço, então parte de dentro do ombro do lado da alça.
        /// </summary>
        static Vector3 Fora(Vector3 p, Referencias r, int s, out Vector3 eixo)
        {
            eixo = new Vector3(r.peito.position.x, p.y, r.peito.position.z);
            float yOmbro = (r.bracoE.position.y + r.bracoD.position.y) * 0.5f;
            if (p.y > yOmbro - 0.1f)
                eixo += r.lado * (s * Vector3.Distance(r.bracoE.position, r.bracoD.position) * 0.5f * 0.45f);
            var dir = p - eixo;
            if (dir.sqrMagnitude < 1e-6f) dir = r.frente;
            return dir.normalized;
        }

        /// <summary>Leva o ponto para a superfície mais externa do tronco + folga + meia espessura.</summary>
        static (Vector3 p, Vector3 n) Projetar(Vector3 p, Referencias r, int s)
        {
            var dir = Fora(p, r, s, out var eixo);
            if (!Pele(eixo, dir, out _, out var n)) return (p, dir);
            Intervalo(eixo, dir, out float tp, out float to);
            return (eixo + dir * Encaixe(tp, to, Folga + Espessura * 0.5f), n);
        }

        static GameObject Faixa(Transform personagem, SkinnedMeshRenderer corpo, Mesh assado, List<Vector3> controle, Referencias r, int s)
        {
            var amostras = Amostrar(controle, r, s);
            if (amostras.Count < 3) return null;
            // anéis retangulares (4 vértices) ao longo do caminho
            var mundo = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i < amostras.Count; i++)
            {
                var (p, n) = amostras[i];
                var tan = (amostras[Mathf.Min(i + 1, amostras.Count - 1)].p - amostras[Mathf.Max(i - 1, 0)].p).normalized;
                var lat = Vector3.Cross(n, tan).normalized; // largura da alça, deitada na pele
                var nn = Vector3.Cross(tan, lat).normalized; // normal para fora
                float w = Largura * 0.5f, e = Espessura * 0.5f;
                mundo.Add(p + lat * w + nn * e); mundo.Add(p - lat * w + nn * e);
                mundo.Add(p - lat * w - nn * e); mundo.Add(p + lat * w - nn * e);
                if (i == 0) continue;
                int a = (i - 1) * 4, c = i * 4;
                for (int q = 0; q < 4; q++)
                {
                    int q1 = (q + 1) % 4;
                    tri.AddRange(new[] { a + q, c + q, c + q1, a + q, c + q1, a + q1 });
                }
            }
            // restrição final (não-interpenetração), vértice a vértice: medido do eixo do tronco na
            // direção do vértice, ele tem de ficar entre a última camada do tronco (+1 mm) e o próximo
            // volume (braço, −1 mm). Se a fresta for menor que 2 mm, fica no meio dela.
            for (int i = 0; i < mundo.Count; i++)
            {
                var v = mundo[i];
                var dir = Fora(v, r, s, out var eixo);
                if (!Intervalo(eixo, dir, out float tp, out float to)) continue;
                float tv = Vector3.Distance(v, eixo);
                float lo = tp + 0.001f, hi = to - 0.001f;
                float t = lo > hi ? (tp + to) * 0.5f : Mathf.Clamp(tv, lo, hi);
                if (!Mathf.Approximately(t, tv)) mundo[i] = eixo + dir * t;
            }
            // pesos de pele: do vértice do corpo mais próximo (pose atual)
            var corpoMesh = corpo.sharedMesh;
            var vsCorpo = assado.vertices;
            var mCorpo = corpo.transform.localToWorldMatrix;
            var corpoMundo = new Vector3[vsCorpo.Length];
            for (int i = 0; i < vsCorpo.Length; i++) corpoMundo[i] = mCorpo.MultiplyPoint3x4(vsCorpo[i]);
            var pesosCorpo = corpoMesh.boneWeights;
            var ossos = corpo.bones;
            var bind = corpoMesh.bindposes;
            var pesos = new BoneWeight[mundo.Count];
            var local = new Vector3[mundo.Count];
            for (int i = 0; i < mundo.Count; i++)
            {
                int melhor = 0; float dMin = float.MaxValue;
                for (int k = 0; k < corpoMundo.Length; k++)
                {
                    float d = (corpoMundo[k] - mundo[i]).sqrMagnitude;
                    if (d < dMin) { dMin = d; melhor = k; }
                }
                var bw = pesosCorpo.Length > melhor ? pesosCorpo[melhor] : new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                pesos[i] = bw;
                // posição no espaço de ligação: inversa da matriz de pele (soma ponderada) na pose atual
                var M = Pele(bw, ossos, bind);
                local[i] = M.inverse.MultiplyPoint3x4(mundo[i]);
            }
            var malha = new Mesh { name = "alca_mochila" };
            malha.SetVertices(local);
            malha.SetTriangles(tri, 0);
            malha.boneWeights = pesos;
            malha.bindposes = bind;
            malha.RecalculateNormals();
            malha.RecalculateBounds();
            var go = new GameObject(s < 0 ? "alca_esquerda" : "alca_direita");
            go.transform.SetParent(corpo.transform.parent, false);
            go.transform.localPosition = corpo.transform.localPosition;
            go.transform.localRotation = corpo.transform.localRotation;
            go.transform.localScale = corpo.transform.localScale;
            go.layer = corpo.gameObject.layer;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = malha;
            smr.bones = ossos;
            smr.rootBone = corpo.rootBone;
            smr.sharedMaterial = r.material;
            smr.updateWhenOffscreen = false;
            smr.localBounds = corpo.localBounds;
            return go;
        }

        static Matrix4x4 Pele(BoneWeight bw, Transform[] ossos, Matrix4x4[] bind)
        {
            Matrix4x4 m = new Matrix4x4();
            void Soma(int i, float w)
            {
                if (w <= 0f || i < 0 || i >= ossos.Length || ossos[i] == null) return;
                var b = ossos[i].localToWorldMatrix * bind[i];
                for (int k = 0; k < 16; k++) m[k] += b[k] * w;
            }
            Soma(bw.boneIndex0, bw.weight0); Soma(bw.boneIndex1, bw.weight1);
            Soma(bw.boneIndex2, bw.weight2); Soma(bw.boneIndex3, bw.weight3);
            return m;
        }
    }
}

namespace PipaVerse.Demo
{
    /// <summary>Objetos que acompanham este (alças da mochila): aparecem, somem e morrem junto.</summary>
    public class Vinculados : MonoBehaviour
    {
        public System.Collections.Generic.List<GameObject> objetos = new System.Collections.Generic.List<GameObject>();
        void OnEnable() { foreach (var o in objetos) if (o != null) o.SetActive(true); }
        void OnDisable() { foreach (var o in objetos) if (o != null) o.SetActive(false); }
        void OnDestroy() { foreach (var o in objetos) if (o != null) Destroy(o); }
    }
}
