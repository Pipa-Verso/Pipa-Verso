using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.UI
{
    /// <summary>
    /// Foto aérea do cenário (MapImage.ts) usada como fundo do minimapa e do
    /// mapa completo: uma câmera ortográfica olhando para baixo, com o norte
    /// (−Z) para cima, renderiza para uma textura.
    /// Limites em coordenadas do Three.js: x0..x1, z0 (norte)..z1 (sul).
    /// 04/11/2026 (plano de otimização, etapa 2): o jogo usa a imagem pronta Resources/Mapa/foto_aerea (gerada no editor por
    /// tools/ue/rs/mapa_gerar.cs com esta mesma câmera e o mesmo enquadramento). A câmera ao vivo só existe se a imagem faltar
    /// ou quando <see cref="CapturaAoVivo"/> está ligada (para gerar a imagem): antes ela renderizava a cidade inteira duas vezes
    /// no começo da partida numa textura de 4096 px (~64 MB) mais a captura temporária com profundidade e MSAA.
    /// <see cref="largura"/>/<see cref="altura"/> continuam no espaço de 4096 px: GPS, marcadores e zoom não mudam.
    /// </summary>
    public class FotoAerea
    {
        public readonly float x0, x1, z0, z1;
        /// <summary>pixels por metro</summary>
        public readonly float escala;
        public readonly int largura, altura;
        public Texture textura;
        /// <summary>Imagem pronta no Resources (sem câmera). Falso = captura ao vivo.</summary>
        public readonly bool pronto;
        /// <summary>Gerar a imagem (editor): ignora a imagem pronta e cria a câmera.</summary>
        public static bool CapturaAoVivo;
        public const string RECURSO = "Mapa/foto_aerea";
        public bool pronta;
        readonly Camera cam;
        int quadrosRestantes;
        RenderTexture captura, rtFoto;                  // MSAA só durante a captura (07/10: a RT fixa com MSAA 4x + profundidade ocupava 600 MB de VRAM)

        public FotoAerea(float x0, float x1, float z0, float z1, int larguraPx, Transform parent)
        {
            this.x0 = x0; this.x1 = x1; this.z0 = z0; this.z1 = z1;
            escala = larguraPx / (x1 - x0);
            largura = larguraPx;
            altura = Mathf.RoundToInt((z1 - z0) * escala);
            var img = CapturaAoVivo ? null : Resources.Load<Texture2D>(RECURSO);
            if (img != null) { textura = img; pronto = pronta = true; return; }
            // foto sem serrilhado: captura numa RT com MSAA (temporária) e a imagem resolvida fica nesta, sem MSAA e sem
            // profundidade, com mipmaps para o minimapa reduzido (~55 MB em vez de 600 MB)
            textura = rtFoto = new RenderTexture(largura, altura, 0, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 1,
                useMipMap = true,
                autoGenerateMips = true,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };
            rtFoto.Create();

            var go = new GameObject("CamMapa");
            go.transform.SetParent(parent, false);
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = (z1 - z0) / 2f;
            cam.aspect = (x1 - x0) / (z1 - z0);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 700f;
            // x do Three = −x da Unity: o centro em x troca de sinal
            cam.transform.position = new Vector3(-(x0 + x1) / 2f, 400f, (z0 + z1) / 2f);
            cam.transform.rotation = Quaternion.Euler(90f, 180f, 0f); // norte para cima, leste para a direita
            cam.cullingMask = Tri.MascaraCenario & ~(1 << Tri.CamadaPanorama);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pv.Trilho;   // fora do cenário: bege do Pipaverso (era azul-escuro)
            var dados = cam.GetUniversalAdditionalCameraData();
            // 08/10: sem pós (vinheta/tons/bloom deixavam a foto azulada e apagada) e sem névoa (a câmera fica a 400 m do chão)
            dados.renderPostProcessing = false;
            dados.renderShadows = true;
            cam.enabled = false;
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesDeRenderizar;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += DepoisDeRenderizar;
        }

        bool nevoaAntes;
        void AntesDeRenderizar(UnityEngine.Rendering.ScriptableRenderContext c, Camera camera)
        {
            if (camera != cam) return;
            nevoaAntes = RenderSettings.fog; RenderSettings.fog = false;
        }
        void DepoisDeRenderizar(UnityEngine.Rendering.ScriptableRenderContext c, Camera camera)
        {
            if (camera != cam) return;
            RenderSettings.fog = nevoaAntes;
        }

        /// <summary>Solta a câmera, as texturas e os eventos de render (ao sair da cena; antes ficavam presos a cada recarga).</summary>
        public void Liberar()
        {
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesDeRenderizar;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= DepoisDeRenderizar;
            if (captura != null) { RenderTexture.ReleaseTemporary(captura); captura = null; }
            if (rtFoto != null) { rtFoto.Release(); Apagar(rtFoto); rtFoto = null; }
            if (cam != null) Apagar(cam.gameObject);
        }

        static void Apagar(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }   // gerar a imagem roda fora do Play

        /// <summary>Renderiza a foto nos próximos quadros (só na captura ao vivo).</summary>
        public void Capturar()
        {
            if (cam == null) return;
            if (captura == null) { captura = RenderTexture.GetTemporary(largura, altura, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 2); }
            cam.targetTexture = captura;
            cam.enabled = true;
            quadrosRestantes = 2;
        }

        public void Update()
        {
            if (cam == null || !cam.enabled) return;
            if (--quadrosRestantes <= 0)
            {
                cam.enabled = false;
                Graphics.Blit(captura, rtFoto);                     // resolve o MSAA; os mips da textura são gerados sozinhos
                cam.targetTexture = null; RenderTexture.ReleaseTemporary(captura); captura = null;
                pronta = true;
            }
        }

        /// <summary>
        /// Gerar a imagem pronta (editor, FORA do Play — LEI "Unity: não quebrar": nada de câmera extra renderizando em Play):
        /// renderiza já em <see cref="largura"/> px sem MSAA e reduz para <paramref name="saida"/> px (a redução faz o antisserrilhado;
        /// ~100 MB no pico em vez de ~800 MB com MSAA 8× em 4096). Só na captura ao vivo.
        /// </summary>
        public Texture2D RenderizarAgora(int saida)
        {
            if (cam == null) return null;
            int sh = (Mathf.RoundToInt(altura * (float)saida / largura) + 3) / 4 * 4;   // múltiplo de 4: compressão DXT sem redimensionar
            var rt = RenderTexture.GetTemporary(largura, altura, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 1);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var res = RenderTexture.GetTemporary(saida, sh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 1);
            res.filterMode = FilterMode.Bilinear;
            Graphics.Blit(rt, res);
            var ant = RenderTexture.active; RenderTexture.active = res;
            var tex = new Texture2D(saida, sh, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, saida, sh), 0, 0); tex.Apply();
            RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(res);
            return tex;
        }

        /// <summary>Posição da Unity → pixel da imagem (origem no canto superior esquerdo).</summary>
        public Vector2 ParaPixel(Vector3 p) => new Vector2((-p.x - x0) * escala, (p.z - z0) * escala);

        /// <summary>Inverso de ParaPixel (devolve x, z da Unity).</summary>
        public Vector2 ParaMundo(float px, float py) => new Vector2(-(px / escala + x0), py / escala + z0);
    }
}
