using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// Floresta da Reelo City (morro em volta da cidade e matas entre os bairros), exportada do
    /// Reelo_City.blend como instâncias: cada árvore é um modelo + matriz. Desenhada com
    /// Graphics.RenderMeshInstanced por célula de 120 m: perto vai o modelo completo (com sombra até
    /// <see cref="DistanciaSombra"/>), longe vai a versão decimada. Os colisores de tronco são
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

        class Celula
        {
            public Bounds Limites;
            public List<Matrix4x4>[] PorModelo;
            public GameObject Colisores;
        }

        List<Celula> celulas;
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
        }

        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            if (celulas == null || celulas.Count == 0) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float max2 = DistanciaMaxima * DistanciaMaxima;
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
                    var malha = perto || md.Longe == null ? md.Perto : md.Longe;
                    var mats = md.Materiais;
                    if (impostor && md.Impostor != null && md.ImpostorMaterial != null) { malha = md.Impostor; mats = new[] { md.ImpostorMaterial }; }
                    if (malha == null) continue;
                    for (int s = 0; s < malha.subMeshCount && s < mats.Length; s++)
                    {
                        var rp = new RenderParams(mats[s])
                        {
                            camera = cam,
                            shadowCastingMode = sombra && !impostor ? ShadowCastingMode.On : ShadowCastingMode.Off,
                            receiveShadows = true,
                            worldBounds = c.Limites,
                            layer = gameObject.layer,
                        };
                        for (int ini = 0; ini < lista.Count; ini += lote.Length)
                        {
                            int n = Mathf.Min(lote.Length, lista.Count - ini);
                            lista.CopyTo(ini, lote, 0, n);
                            Graphics.RenderMeshInstanced(rp, malha, s, lote, n);
                        }
                    }
                }
            }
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
