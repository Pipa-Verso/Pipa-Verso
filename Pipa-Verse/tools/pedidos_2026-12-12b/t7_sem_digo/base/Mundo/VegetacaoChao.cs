using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// G1 (20/10/2026) — vegetação do chão da Laje Nova (Eduardo: "bastante capim alto nas partes vazias, grama baixa onde tem casas").
    /// Instâncias planejadas fora do Unity (tools/agentes_20-10/G1/py/planejar.py) e assentadas no chão por raio (g1_aplicar.cs).
    /// Desenho com Graphics.RenderMeshInstanced: células de <see cref="TamanhoCelula"/> m, corte por frustum e distância
    /// (capim some a <see cref="DistanciaCapim"/> m, grama baixa a <see cref="DistanciaGrama"/> m), densidade caindo com a distância,
    /// malha mais simples de longe e todas as células visíveis juntadas em poucos lotes por tipo (poucos draw calls).
    /// Máquina fraca (<see cref="Demo.MenuInicial.MaquinaFraca"/>): menos densidade, distâncias menores e sem sombra.
    /// Sem colisor (atravessável). Vale também no modo de edição (fotos da cena).
    /// </summary>
    [ExecuteAlways]
    public class VegetacaoChao : MonoBehaviour
    {
        /// <summary>Um tipo de planta: malha de perto, malha de longe e material.</summary>
        [System.Serializable]
        public class Tipo
        {
            public string Nome;
            public Mesh Perto;
            public Mesh Longe;
            public Material Material;
            /// <summary>true = capim alto (usa as distâncias do capim); false = grama baixa.</summary>
            public bool Alto;
            /// <summary>Distância máxima própria (m); 0 = usa a do capim ou da grama. Cartões de cobertura: 15 m.</summary>
            public float DistanciaMax;
        }

        /// <summary>Tipos, na ordem do byte "tipo" do arquivo de instâncias.</summary>
        public Tipo[] Tipos;
        /// <summary>Instâncias: int n; por instância float x, y, z, giro (graus), escala e byte tipo.</summary>
        public TextAsset Instancias;

        public float TamanhoCelula = 12f;
        /// <summary>Capim alto some a partir daqui (m).</summary>
        public float DistanciaCapim = 60f;
        /// <summary>Grama baixa some a partir daqui (m).</summary>
        public float DistanciaGrama = 35f;
        /// <summary>Até esta fração da distância máxima a densidade é cheia; depois cai até <see cref="DensidadeNoFim"/>.</summary>
        public float InicioRalear = 0.4f;
        public float DensidadeNoFim = 0.35f;
        /// <summary>A partir desta fração da distância máxima usa a malha de longe.</summary>
        public float FracaoLonge = 0.42f;
        /// <summary>Capim alto faz sombra até aqui (m). Grama baixa nunca faz sombra.</summary>
        public float DistanciaSombra = 22f;
        /// <summary>Força do vento no capim (0 = parado).</summary>
        public float ForcaVento = 1f;

        /// <summary>Medição: instâncias, triângulos e lotes desenhados na última câmera.</summary>
        public static int UltInstancias, UltTriangulos, UltLotes;

        class Celula
        {
            public Bounds Limites;
            public Matrix4x4[][] PorTipo;
        }

        List<Celula> celulas;
        readonly Plane[] planos = new Plane[6];
        Matrix4x4[][] juntos;      // [tipo*2 + longe]
        int[] nJuntos;
        List<Matrix4x4>[] sombraPerto;
        bool fraca;
        Vector3 dirVento;
        static readonly int idVento = Shader.PropertyToID("_PV_VentoDir");

        void OnEnable()
        {
            fraca = Demo.MenuInicial.MaquinaFraca;
            dirVento = new Vento().DirecaoBase();
            Carregar();
            RenderPipelineManager.beginCameraRendering += Desenhar;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Desenhar;

        /// <summary>Lê o arquivo de instâncias e separa por célula e tipo.</summary>
        public void Carregar()
        {
            celulas = new List<Celula>();
            if (Instancias == null || Tipos == null || Tipos.Length == 0) return;
            var b = Instancias.bytes; int p = 0;
            int n = System.BitConverter.ToInt32(b, p); p += 4;
            var mapa = new Dictionary<Vector2Int, List<Matrix4x4>[]>();
            var lim = new Dictionary<Vector2Int, Bounds>();
            for (int i = 0; i < n; i++)
            {
                float x = System.BitConverter.ToSingle(b, p), y = System.BitConverter.ToSingle(b, p + 4), z = System.BitConverter.ToSingle(b, p + 8);
                float giro = System.BitConverter.ToSingle(b, p + 12), esc = System.BitConverter.ToSingle(b, p + 16);
                int tipo = b[p + 20]; p += 21;
                if (tipo >= Tipos.Length) continue;
                var pos = new Vector3(x, y, z);
                var chave = new Vector2Int(Mathf.FloorToInt(x / TamanhoCelula), Mathf.FloorToInt(z / TamanhoCelula));
                if (!mapa.TryGetValue(chave, out var listas))
                {
                    listas = new List<Matrix4x4>[Tipos.Length];
                    for (int k = 0; k < listas.Length; k++) listas[k] = new List<Matrix4x4>();
                    mapa[chave] = listas; lim[chave] = new Bounds(pos, Vector3.zero);
                }
                listas[tipo].Add(Matrix4x4.TRS(pos, Quaternion.Euler(0f, giro, 0f), new Vector3(esc, esc, esc)));
                var bb = lim[chave]; bb.Encapsulate(pos + Vector3.up * (1.4f * esc)); bb.Encapsulate(pos - Vector3.up * 0.1f); lim[chave] = bb;
            }
            foreach (var kv in mapa)
            {
                var c = new Celula { PorTipo = new Matrix4x4[Tipos.Length][] };
                for (int k = 0; k < Tipos.Length; k++) c.PorTipo[k] = kv.Value[k].ToArray();
                var bb = lim[kv.Key]; bb.Expand(new Vector3(1.2f, 0.2f, 1.2f)); c.Limites = bb;
                celulas.Add(c);
            }
            juntos = new Matrix4x4[Tipos.Length * 2][];
            nJuntos = new int[Tipos.Length * 2];
            for (int k = 0; k < juntos.Length; k++) juntos[k] = new Matrix4x4[1023];
            sombraPerto = new List<Matrix4x4>[Tipos.Length];
            for (int k = 0; k < Tipos.Length; k++) sombraPerto[k] = new List<Matrix4x4>(2048);
        }

        void Update()
        {
            // direção do vento global do jogo (Vento.DirecaoBase, 20° por padrão)
            Shader.SetGlobalVector(idVento, new Vector4(dirVento.x, 0f, dirVento.z, ForcaVento));
        }

        static readonly Unity.Profiling.ProfilerMarker PM_Desenhar = new Unity.Profiling.ProfilerMarker("PV.Vegetacao.Desenhar");
        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            using (PM_Desenhar.Auto()) DesenharMedido(ctx, cam);
        }
        void DesenharMedido(ScriptableRenderContext ctx, Camera cam)
        {
            if (celulas == null || celulas.Count == 0 || Tipos == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            if (!Application.isPlaying) Shader.SetGlobalVector(idVento, new Vector4(dirVento.x, 0f, dirVento.z, ForcaVento));
            float fDist = fraca ? 0.7f : 1f, fDens = fraca ? 0.45f : 1f;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float dmaxCapim = DistanciaCapim * fDist, dmaxGrama = DistanciaGrama * fDist;
            int inst = 0, tri = 0, lotes = 0;
            for (int k = 0; k < nJuntos.Length; k++) nJuntos[k] = 0;

            // sombra só do capim perto: lote separado, com sombra, para as células dentro de DistanciaSombra
            for (int k = 0; k < sombraPerto.Length; k++) sombraPerto[k].Clear();

            foreach (var c in celulas)
            {
                float d = Mathf.Sqrt(c.Limites.SqrDistance(olho));
                if (d > dmaxCapim) continue;
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                for (int t = 0; t < Tipos.Length; t++)
                {
                    var arr = c.PorTipo[t]; if (arr.Length == 0) continue;
                    var tp = Tipos[t]; float dmax = tp.DistanciaMax > 0f ? tp.DistanciaMax * fDist : (tp.Alto ? dmaxCapim : dmaxGrama);
                    if (d > dmax) continue;
                    float f = d / dmax;
                    float dens = f < InicioRalear ? 1f : Mathf.Lerp(1f, DensidadeNoFim, (f - InicioRalear) / (1f - InicioRalear));
                    int n = Mathf.Clamp(Mathf.RoundToInt(arr.Length * dens * fDens), 0, arr.Length);
                    if (n == 0) continue;
                    bool longe = f > FracaoLonge && tp.Longe != null;
                    bool sombra = !fraca && tp.Alto && !longe && d < DistanciaSombra;
                    if (sombra)
                    {
                        var sl = sombraPerto[t]; for (int q = 0; q < n; q++) sl.Add(arr[q]);
                        continue;
                    }
                    int slot = t * 2 + (longe ? 1 : 0);
                    var malha = longe ? tp.Longe : tp.Perto;
                    int ini = 0;
                    while (ini < n)
                    {
                        int cabe = Mathf.Min(1023 - nJuntos[slot], n - ini);
                        System.Array.Copy(arr, ini, juntos[slot], nJuntos[slot], cabe);
                        nJuntos[slot] += cabe; ini += cabe;
                        if (nJuntos[slot] == 1023) { Enviar(cam, tp, malha, juntos[slot], 1023, false); lotes++; nJuntos[slot] = 0; }
                    }
                    inst += n; tri += n * (int)(malha.GetIndexCount(0) / 3);
                }
            }
            for (int t = 0; t < Tipos.Length; t++)
            {
                for (int l = 0; l < 2; l++)
                {
                    int slot = t * 2 + l; if (nJuntos[slot] == 0) continue;
                    Enviar(cam, Tipos[t], l == 1 ? Tipos[t].Longe : Tipos[t].Perto, juntos[slot], nJuntos[slot], false); lotes++;
                }
                var sp = sombraPerto[t]; if (sp.Count == 0) continue;
                var tmp = juntos[t * 2];
                for (int ini = 0; ini < sp.Count; ini += 1023)
                {
                    int n = Mathf.Min(1023, sp.Count - ini);
                    sp.CopyTo(ini, tmp, 0, n);
                    Enviar(cam, Tipos[t], Tipos[t].Perto, tmp, n, true); lotes++;
                }
                inst += sp.Count; tri += sp.Count * (int)(Tipos[t].Perto.GetIndexCount(0) / 3);
            }
            UltInstancias = inst; UltTriangulos = tri; UltLotes = lotes;
        }

        void Enviar(Camera cam, Tipo tp, Mesh malha, Matrix4x4[] m, int n, bool sombra)
        {
            if (malha == null || tp.Material == null) return;
            var rp = new RenderParams(tp.Material)
            {
                camera = cam,
                shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): vegetação não projeta sombra
                receiveShadows = true,
                layer = gameObject.layer,
                worldBounds = new Bounds(cam.transform.position, Vector3.one * (DistanciaCapim * 2.2f)),
            };
            Graphics.RenderMeshInstanced(rp, malha, 0, m, n);
        }
    }
}
