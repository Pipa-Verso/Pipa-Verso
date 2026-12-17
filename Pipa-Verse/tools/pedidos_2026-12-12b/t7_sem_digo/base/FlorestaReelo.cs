using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// Floresta da Reelo City (morro em volta da cidade e matas entre os bairros), exportada do
    /// Reelo_City.blend como instâncias: cada árvore é um modelo + matriz. Desenhada com
    /// Graphics.RenderMeshInstanced por célula de 120 m: perto vai o modelo completo (com sombra até
    /// <see cref="DistanciaSombra"/>), longe vai a versão decimada. 12/11/2026 (o12h): o completo só até
    /// <see cref="DistanciaCheia"/> (55 m, por árvore) e o sub-bosque nunca usa o completo. Os colisores de tronco são
    /// criados ao entrar em Play (não ficam salvos na cena).
    /// </summary>
    [ExecuteAlways]
    public class FlorestaReelo : MonoBehaviour
    {
        [System.Serializable]
        public class Modelo
        {
            public Mesh Perto;
            public Mesh Longe;
            public Material[] Materiais;
            /// <summary>Só desenha de perto (sub-bosque: arbustos, folhagens).</summary>
            public bool SoPerto;
            /// <summary>Sem colisor de tronco (arbusto atravessável).</summary>
            public bool SemColisor;
            /// <summary>Árvore de longe: cartão cruzado com a foto da própria árvore (gerado por floresta_impostores.cs).</summary>
            public Mesh Impostor;
            public Material ImpostorMaterial;
        }

        /// <summary>A partir daqui (m) a árvore vira cartão com a foto dela (07/10/2026: desempenho sem tirar árvore).</summary>
        public float DistanciaImpostor = 320f;
        /// <summary>Colisores de tronco só nas células até esta distância do jogador (criados quando chega perto).</summary>
        public float RaioColisores = 150f;

        /// <summary>Modelos de árvore (mesma ordem do arquivo de matrizes).</summary>
        public Modelo[] Modelos;
        /// <summary>Matrizes (16 floats por árvore, por modelo): int n por modelo e depois os floats.</summary>
        public TextAsset Matrizes;
        public float DistanciaPerto = 260f;
        public float DistanciaSombra = 140f;
        public float DistanciaMaxima = 2500f;
        public float TamanhoCelula = 120f;
        public bool Colisores = true;
        public float RaioTronco = 0.35f;
        public float AlturaTronco = 3.5f;

        /// <summary>
        /// 12/11/2026 (agente o12h, aprovado pelo Eduardo: "árvores mais leves, vale para todos os PCs"): a árvore CHEIA (~3,5 mil tri)
        /// só aparece até esta distância, medida árvore a árvore (não pela caixa da célula de 120 m). Daí até
        /// <see cref="DistanciaImpostor"/> vai a versão decimada <see cref="Modelo.Longe"/> (567–717 tri) e, depois, o cartão.
        /// Antes, na cena, DistanciaPerto = DistanciaImpostor = 160 m e a decimada nunca aparecia. Fica no código (não na cena)
        /// para valer em todos os PCs; o efetivo é o menor entre isto e <see cref="DistanciaPerto"/>.
        /// </summary>
        public const float DistanciaCheia = 55f;
        /// <summary>
        /// Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = desenha como antes do o12h (cheia até
        /// DistanciaPerto pela célula, sub-bosque com a árvore cheia). No jogo fica sempre false.
        /// </summary>
        public static bool ModoAntigo;
        /// <summary>Medição (última câmera do jogo): triângulos mandados pela floresta no passe principal e no da sombra, e quantas árvores de cada jeito.</summary>
        public static long UltTriangulos, UltTriangulosSombra;
        /// <summary>Medição: árvores desenhadas cheias, decimadas e em cartão na última câmera do jogo.</summary>
        public static int UltCheias, UltDecimadas, UltCartoes;

        class Celula
        {
            public Bounds Limites;
            public List<Matrix4x4>[] PorModelo;
            public GameObject Colisores;
        }

        List<Celula> celulas;
        // Decimada e cartão efetivos por modelo: o sub-bosque (modelos 9–11, SoPerto) não tem Longe na cena, mas usa a MESMA malha
        // cheia e os MESMOS materiais de um modelo de árvore (9 = 4, 10 = 2, 11 = 5); pega a decimada/cartão dele (o12h, 12/11/2026).
        Mesh[] longeEf, cartaoEf; Material[] cartaoMatEf;
        readonly Dictionary<Mesh, long> triMalha = new Dictionary<Mesh, long>();
        readonly Plane[] planos = new Plane[6];
        Matrix4x4[] lote = new Matrix4x4[1023];

        void OnEnable()
        {
            Carregar();
            RenderPipelineManager.beginCameraRendering += Desenhar;
            // colisores: criados por célula quando o jogador chega perto (Update), desligados quando se afasta
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Desenhar;

        void Carregar()
        {
            celulas = new List<Celula>();
            if (Matrizes == null || Modelos == null) return;
            var mapa = new Dictionary<Vector2Int, Celula>();
            var bytes = Matrizes.bytes; int p = 0;
            for (int q = 0; q < Modelos.Length; q++)
            {
                int n = System.BitConverter.ToInt32(bytes, p); p += 4;
                var malha = Modelos[q].Perto;
                for (int i = 0; i < n; i++)
                {
                    var m = new Matrix4x4();
                    for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, p); p += 4; }
                    var pos = (Vector3)m.GetColumn(3);
                    var chave = new Vector2Int(Mathf.FloorToInt(pos.x / TamanhoCelula), Mathf.FloorToInt(pos.z / TamanhoCelula));
                    if (!mapa.TryGetValue(chave, out var c))
                    {
                        c = new Celula { PorModelo = new List<Matrix4x4>[Modelos.Length] };
                        for (int j = 0; j < Modelos.Length; j++) c.PorModelo[j] = new List<Matrix4x4>();
                        c.Limites = new Bounds(pos, Vector3.zero);
                        mapa[chave] = c;
                    }
                    c.PorModelo[q].Add(m);
                    var b = malha != null ? malha.bounds : new Bounds(Vector3.zero, Vector3.one * 8f);
                    c.Limites.Encapsulate(m.MultiplyPoint3x4(b.min));
                    c.Limites.Encapsulate(m.MultiplyPoint3x4(b.max));
                }
            }
            celulas.AddRange(mapa.Values);
            PrepararEfetivos();
        }

        static bool MesmosMateriais(Material[] a, Material[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Decimada/cartão de cada modelo; quem não tem pega de outro modelo com a mesma malha cheia e os mesmos materiais.</summary>
        void PrepararEfetivos()
        {
            int n = Modelos != null ? Modelos.Length : 0;
            longeEf = new Mesh[n]; cartaoEf = new Mesh[n]; cartaoMatEf = new Material[n];
            for (int q = 0; q < n; q++)
            {
                var md = Modelos[q]; if (md == null) continue;
                longeEf[q] = md.Longe;
                if (md.Impostor != null && md.ImpostorMaterial != null) { cartaoEf[q] = md.Impostor; cartaoMatEf[q] = md.ImpostorMaterial; }
                for (int r = 0; r < n && (longeEf[q] == null || cartaoEf[q] == null); r++)
                {
                    var o = Modelos[r];
                    if (r == q || o == null || md.Perto == null || o.Perto != md.Perto || !MesmosMateriais(o.Materiais, md.Materiais)) continue;
                    if (longeEf[q] == null && o.Longe != null) longeEf[q] = o.Longe;
                    if (cartaoEf[q] == null && o.Impostor != null && o.ImpostorMaterial != null) { cartaoEf[q] = o.Impostor; cartaoMatEf[q] = o.ImpostorMaterial; }
                }
            }
        }

        long Tri(Mesh m)
        {
            if (m == null) return 0;
            if (triMalha.TryGetValue(m, out var t)) return t;
            t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (long)m.GetIndexCount(s) / 3;
            triMalha[m] = t; return t;
        }

        static readonly Unity.Profiling.ProfilerMarker PM_Desenhar = new Unity.Profiling.ProfilerMarker("PV.Floresta.Desenhar");
        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            using (PM_Desenhar.Auto()) DesenharMedido(cam);
        }
        // 06/11/2026 (agente LL, CPU do render: 0,26 ms/quadro só aqui): antes era uma chamada de RenderMeshInstanced por célula ×
        // modelo × submalha. Agora as células visíveis são juntadas por (modelo, malha perto/longe/cartão, sombra) e vão em poucas
        // chamadas de até 1023 árvores, com os limites somados das células. Mesmas árvores, mesmas malhas, mesmas regras de
        // distância e de sombra — só muda quantas vezes o Unity é chamado.
        const int EST_PERTO_SOMBRA = 0, EST_PERTO = 1, EST_LONGE_SOMBRA = 2, EST_LONGE = 3, EST_CARTAO = 4, N_EST = 5;
        List<Matrix4x4>[,] juntas; Bounds[,] limJuntas; bool[,] usadas;
        Material[] matCartao = new Material[1];

        void DesenharMedido(Camera cam)
        {
            if (celulas == null || celulas.Count == 0) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            if (juntas == null || juntas.GetLength(0) != Modelos.Length)
            {
                juntas = new List<Matrix4x4>[Modelos.Length, N_EST]; limJuntas = new Bounds[Modelos.Length, N_EST]; usadas = new bool[Modelos.Length, N_EST];
                for (int q = 0; q < Modelos.Length; q++) for (int e = 0; e < N_EST; e++) juntas[q, e] = new List<Matrix4x4>(256);
            }
            for (int q = 0; q < Modelos.Length; q++) for (int e = 0; e < N_EST; e++) { juntas[q, e].Clear(); usadas[q, e] = false; }
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float max2 = DistanciaMaxima * DistanciaMaxima;
            if (longeEf == null || longeEf.Length != Modelos.Length) PrepararEfetivos();
            if (!ModoAntigo) { DesenharLeve(cam, olho, max2); return; }
            foreach (var c in celulas)
            {
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                float d2 = c.Limites.SqrDistance(olho);
                if (d2 > max2) continue;
                bool perto = d2 < DistanciaPerto * DistanciaPerto;
                bool impostor = d2 > DistanciaImpostor * DistanciaImpostor;
                bool sombra = d2 < DistanciaSombra * DistanciaSombra;
                for (int q = 0; q < Modelos.Length; q++)
                {
                    var lista = c.PorModelo[q]; if (lista.Count == 0) continue;
                    var md = Modelos[q]; if (md.SoPerto && !perto) continue;
                    int e;
                    if (impostor && md.Impostor != null && md.ImpostorMaterial != null) e = EST_CARTAO;
                    else
                    {
                        bool usaPerto = perto || md.Longe == null;
                        if ((usaPerto ? md.Perto : md.Longe) == null) continue;
                        bool somb = sombra && !impostor;
                        e = usaPerto ? (somb ? EST_PERTO_SOMBRA : EST_PERTO) : (somb ? EST_LONGE_SOMBRA : EST_LONGE);
                    }
                    juntas[q, e].AddRange(lista);
                    if (usadas[q, e]) limJuntas[q, e].Encapsulate(c.Limites); else { limJuntas[q, e] = c.Limites; usadas[q, e] = true; }
                }
            }
            Enviar(cam);
        }

        void Marcar(int q, int e, Bounds lim)
        {
            if (usadas[q, e]) limJuntas[q, e].Encapsulate(lim); else { limJuntas[q, e] = lim; usadas[q, e] = true; }
        }

        /// <summary>
        /// Regra leve (o12h, 12/11/2026), para todos os PCs. Árvore: cheia só até <see cref="DistanciaCheia"/> (distância de cada
        /// árvore), decimada daí até <see cref="DistanciaImpostor"/> (pela célula, como antes), cartão depois. Sub-bosque (SoPerto):
        /// nunca a cheia — decimada até DistanciaCheia, cartão até DistanciaPerto e some depois (como antes). Sombra: mesma regra de
        /// antes (célula até <see cref="DistanciaSombra"/>, cartão sem sombra), agora na malha que é desenhada.
        /// </summary>
        void DesenharLeve(Camera cam, Vector3 olho, float max2)
        {
            float cheia = Mathf.Min(DistanciaCheia, DistanciaPerto), cheia2 = cheia * cheia;
            float perto2 = DistanciaPerto * DistanciaPerto, imp2 = DistanciaImpostor * DistanciaImpostor, somb2 = DistanciaSombra * DistanciaSombra;
            foreach (var c in celulas)
            {
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                float d2 = c.Limites.SqrDistance(olho);
                if (d2 > max2) continue;
                bool impostor = d2 > imp2, sombra = d2 < somb2 && !impostor, temCheia = d2 < cheia2;
                for (int q = 0; q < Modelos.Length; q++)
                {
                    var lista = c.PorModelo[q]; if (lista.Count == 0) continue;
                    var md = Modelos[q];
                    bool temCartao = cartaoEf[q] != null;
                    int eLonge = longeEf[q] != null ? (sombra ? EST_LONGE_SOMBRA : EST_LONGE) : -1;
                    int ePerto = md.Perto != null ? (sombra ? EST_PERTO_SOMBRA : EST_PERTO) : -1;
                    int eDentro, eFora;
                    if (md.SoPerto)
                    {
                        if (d2 >= perto2) continue;   // sub-bosque some além de DistanciaPerto (como antes)
                        // decimada até DistanciaCheia; daí em diante cartão (sem ele, a decimada; sem as duas, a cheia de antes)
                        eDentro = eLonge >= 0 ? eLonge : (temCartao ? EST_CARTAO : ePerto);
                        eFora = temCartao ? EST_CARTAO : eDentro;
                    }
                    else
                    {
                        eDentro = ePerto >= 0 ? ePerto : eLonge;
                        eFora = impostor && temCartao ? EST_CARTAO : (eLonge >= 0 ? eLonge : ePerto);
                    }
                    if (eFora < 0 && eDentro < 0) continue;
                    if (!temCheia || eDentro == eFora || eDentro < 0) { if (eFora < 0) continue; juntas[q, eFora].AddRange(lista); Marcar(q, eFora, c.Limites); continue; }
                    bool usouD = false, usouF = false;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        var m = lista[i];
                        float dx = m.m03 - olho.x, dy = m.m13 - olho.y, dz = m.m23 - olho.z;
                        if (dx * dx + dy * dy + dz * dz < cheia2 || eFora < 0) { juntas[q, eDentro].Add(m); usouD = true; }
                        else { juntas[q, eFora].Add(m); usouF = true; }
                    }
                    if (usouD) Marcar(q, eDentro, c.Limites);
                    if (usouF) Marcar(q, eFora, c.Limites);
                }
            }
            Enviar(cam);
        }

        void Enviar(Camera cam)
        {
            long tri = 0, triS = 0; int nCheia = 0, nDec = 0, nCart = 0;
            for (int q = 0; q < Modelos.Length; q++)
                for (int e = 0; e < N_EST; e++)
                {
                    if (!usadas[q, e]) continue;
                    var md = Modelos[q]; var lista = juntas[q, e];
                    Mesh malha; Material[] mats;
                    if (e == EST_CARTAO)
                    {
                        if (ModoAntigo) { malha = md.Impostor; matCartao[0] = md.ImpostorMaterial; }
                        else { malha = cartaoEf[q]; matCartao[0] = cartaoMatEf[q]; }
                        mats = matCartao;
                    }
                    else { malha = (e == EST_PERTO_SOMBRA || e == EST_PERTO) ? md.Perto : (ModoAntigo ? md.Longe : longeEf[q]); mats = md.Materiais; }
                    if (malha == null || mats == null) continue;
                    bool somb = e == EST_PERTO_SOMBRA || e == EST_LONGE_SOMBRA;
                    long tt = Tri(malha) * lista.Count; tri += tt; if (somb) triS += tt;
                    if (e == EST_CARTAO) nCart += lista.Count; else if (e == EST_PERTO_SOMBRA || e == EST_PERTO) nCheia += lista.Count; else nDec += lista.Count;
                    for (int s = 0; s < malha.subMeshCount && s < mats.Length; s++)
                    {
                        var rp = new RenderParams(mats[s])
                        {
                            camera = cam,
                            shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): árvore não projeta sombra (era somb ? On : Off)
                            receiveShadows = true,
                            worldBounds = limJuntas[q, e],
                            layer = gameObject.layer,
                        };
                        for (int ini = 0; ini < lista.Count; ini += lote.Length)
                        {
                            int n = Mathf.Min(lote.Length, lista.Count - ini);
                            Graphics.RenderMeshInstanced(rp, malha, s, lista, n, ini);
                        }
                    }
                }
            if (cam.cameraType == CameraType.Game) { UltTriangulos = tri; UltTriangulosSombra = triS; UltCheias = nCheia; UltDecimadas = nDec; UltCartoes = nCart; }
        }

        float proximaChecagem;
        void Update()
        {
            if (!Application.isPlaying || !Colisores || celulas == null || Time.time < proximaChecagem) return;
            proximaChecagem = Time.time + 0.5f;
            var cam = Camera.main; if (cam == null) return;
            var p = cam.transform.position; float r2 = RaioColisores * RaioColisores, s2 = (RaioColisores + 60f) * (RaioColisores + 60f);
            foreach (var c in celulas)
            {
                float d2 = c.Limites.SqrDistance(p);
                if (d2 < r2 && c.Colisores == null) c.Colisores = CriarColisoresCelula(c);
                if (c.Colisores != null) { bool on = d2 < s2; if (c.Colisores.activeSelf != on) c.Colisores.SetActive(on); }
            }
        }

        GameObject CriarColisoresCelula(Celula c)
        {
            var raiz = new GameObject("FlorestaColisores_celula");
            raiz.transform.SetParent(transform, false);
            for (int q = 0; q < c.PorModelo.Length; q++)
                if (!Modelos[q].SemColisor) foreach (var m in c.PorModelo[q])
                    {
                        float s = m.lossyScale.y;
                        var g = new GameObject("t");
                        g.transform.SetParent(raiz.transform, false);
                        g.transform.position = (Vector3)m.GetColumn(3) + Vector3.up * (AlturaTronco * s * 0.5f);
                        var cc = g.AddComponent<CapsuleCollider>();
                        cc.radius = RaioTronco * s; cc.height = AlturaTronco * s;
                        g.isStatic = true;
                    }
            return raiz;
        }

        void CriarColisores()
        {
            var raiz = new GameObject("FlorestaColisores");
            raiz.transform.SetParent(transform, false);
            foreach (var c in celulas)
                for (int q = 0; q < c.PorModelo.Length; q++)
                    if (!Modelos[q].SemColisor) foreach (var m in c.PorModelo[q])
                    {
                        float s = m.lossyScale.y;
                        var g = new GameObject("t");
                        g.transform.SetParent(raiz.transform, false);
                        g.transform.position = (Vector3)m.GetColumn(3) + Vector3.up * (AlturaTronco * s * 0.5f);
                        var cc = g.AddComponent<CapsuleCollider>();
                        cc.radius = RaioTronco * s; cc.height = AlturaTronco * s;
                        g.isStatic = true;
                    }
        }
    }
}
