using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// Janelas, portas e vasos dos assets nas casas e prédios da cidade, desenhados por instância (07/10/2026).
    /// Cada peça é só uma matriz: a malha do asset existe UMA vez na memória (antes, cada prédio tinha a sua cópia: 9 GB,
    /// a placa de vídeo estourava e o jogo travava). Por célula de 100 m, conforme a distância da câmera:
    ///  • até <see cref="DistanciaPerto"/>: peça completa, com sombra até <see cref="DistanciaSombra"/>;
    ///  • até <see cref="DistanciaLonge"/>: versão simplificada da peça (vasos somem — de longe não se vê);
    ///  • além: nada (prédios têm a janela pintada na própria parede atrás).
    /// Dados: <see cref="Dados"/> (gerado por tools/ue/rs/aberturas_instanciar.cs).
    /// </summary>
    [ExecuteAlways]
    public class AberturasInstanciadas : MonoBehaviour
    {
        [System.Serializable]
        public class Peca
        {
            public Mesh Perto;
            public Mesh Longe;
            public Material[] Materiais;
            public bool SoPerto;
        }

        public Peca[] Pecas;
        /// <summary>Por peça: int n e n matrizes 4x4 (16 floats, linha a linha).</summary>
        public TextAsset Dados;
        public float DistanciaPerto = 90f;
        public float DistanciaSombra = 45f;
        public float DistanciaLonge = 380f;
        public float TamanhoCelula = 100f;

        class Celula { public Bounds Limites; public List<Matrix4x4>[] PorPeca; }
        List<Celula> celulas;
        readonly Plane[] planos = new Plane[6];
        readonly Matrix4x4[] lote = new Matrix4x4[1023];

        void OnEnable() { Carregar(); RenderPipelineManager.beginCameraRendering += Desenhar; }
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Desenhar;

        public void Carregar()
        {
            celulas = new List<Celula>();
            if (Dados == null || Pecas == null) return;
            var mapa = new Dictionary<Vector2Int, Celula>();
            var b = Dados.bytes; int p = 0;
            for (int q = 0; q < Pecas.Length && p < b.Length; q++)
            {
                int n = System.BitConverter.ToInt32(b, p); p += 4;
                var malha = Pecas[q].Perto;
                for (int i = 0; i < n; i++)
                {
                    var m = new Matrix4x4();
                    for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(b, p); p += 4; }
                    var pos = (Vector3)m.GetColumn(3);
                    var chave = new Vector2Int(Mathf.FloorToInt(pos.x / TamanhoCelula), Mathf.FloorToInt(pos.z / TamanhoCelula));
                    if (!mapa.TryGetValue(chave, out var c))
                    {
                        c = new Celula { PorPeca = new List<Matrix4x4>[Pecas.Length], Limites = new Bounds(pos, Vector3.zero) };
                        for (int j = 0; j < Pecas.Length; j++) c.PorPeca[j] = new List<Matrix4x4>();
                        mapa[chave] = c;
                    }
                    c.PorPeca[q].Add(m);
                    var bb = malha != null ? malha.bounds : new Bounds(Vector3.zero, Vector3.one);
                    c.Limites.Encapsulate(m.MultiplyPoint3x4(bb.min)); c.Limites.Encapsulate(m.MultiplyPoint3x4(bb.max));
                }
            }
            celulas.AddRange(mapa.Values);
        }

        static readonly Unity.Profiling.ProfilerMarker PM_Desenhar = new Unity.Profiling.ProfilerMarker("PV.Aberturas.Desenhar");
        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            using (PM_Desenhar.Auto()) DesenharMedido(cam);
        }
        void DesenharMedido(Camera cam)
        {
            if (celulas == null || celulas.Count == 0) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            foreach (var c in celulas)
            {
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                float d2 = c.Limites.SqrDistance(olho);
                if (d2 > DistanciaLonge * DistanciaLonge) continue;
                bool perto = d2 < DistanciaPerto * DistanciaPerto, sombra = d2 < DistanciaSombra * DistanciaSombra;
                for (int q = 0; q < Pecas.Length; q++)
                {
                    var lista = c.PorPeca[q]; if (lista.Count == 0) continue;
                    var pc = Pecas[q]; if (pc.SoPerto && !perto) continue;
                    var malha = perto || pc.Longe == null ? pc.Perto : pc.Longe; if (malha == null) continue;
                    for (int s = 0; s < malha.subMeshCount && s < pc.Materiais.Length; s++)
                    {
                        if (pc.Materiais[s] == null) continue;
                        var rp = new RenderParams(pc.Materiais[s]) { camera = cam, shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = c.Limites, layer = gameObject.layer };
                        for (int ini = 0; ini < lista.Count; ini += lote.Length)
                        {
                            int n = Mathf.Min(lote.Length, lista.Count - ini);
                            Graphics.RenderMeshInstanced(rp, malha, s, lista, n, ini);   // 06/11 (LL): direto da lista, sem copiar as matrizes
                        }
                    }
                }
            }
        }
    }
}
