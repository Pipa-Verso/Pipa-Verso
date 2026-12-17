using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PipaVerse
{
    /// <summary>
    /// Espelho de verdade (16/10/2026, Eduardo: "o espelho não tá mostrando o avatar"): uma câmera espelhada pelo plano do
    /// vidro desenha a cena numa textura, e o vidro mostra essa textura pelas coordenadas de tela (shader PipaVerse/EspelhoTela).
    /// Só desenha quando o espelho aparece na tela; a textura tem metade da resolução da tela.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    [DefaultExecutionOrder(30000)]   // depois da câmera do jogo se mexer (CameraRig)
    public class EspelhoPlanar : MonoBehaviour
    {
        Renderer vidro;
        Camera cam;
        RenderTexture rt;
        Material mat;
        Vector3 normalLocal;   // eixo fino da caixa do vidro, virado para dentro do cômodo
        static Shader shader;

        /// <summary>Liga o reflexo num objeto de vidro (a caixa fina do espelho). <paramref name="paraDentro"/>: um ponto do cômodo.</summary>
        public static EspelhoPlanar Ligar(Renderer r, Vector3 paraDentro)
        {
            if (r == null) return null;
            var e = r.GetComponent<EspelhoPlanar>() ?? r.gameObject.AddComponent<EspelhoPlanar>();
            e.Preparar(paraDentro);
            return e;
        }

        void Preparar(Vector3 paraDentro)
        {
            vidro = GetComponent<Renderer>();
            var mf = GetComponent<MeshFilter>();
            var b = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            var s = Vector3.Scale(b.size, transform.lossyScale);
            int fino = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
            normalLocal = fino == 0 ? Vector3.right : fino == 1 ? Vector3.up : Vector3.forward;
            var n = transform.TransformDirection(normalLocal);
            if (Vector3.Dot(n, paraDentro - vidro.bounds.center) < 0f) normalLocal = -normalLocal;
            if (shader == null) shader = Resources.Load<Shader>("Shaders/EspelhoTela");
            if (shader == null) { Debug.LogWarning("[Espelho] falta Resources/Shaders/EspelhoTela"); enabled = false; return; }
            if (mat == null) { mat = new Material(shader); vidro.sharedMaterial = mat; }
            if (cam == null)
            {
                var go = new GameObject("CameraEspelho");
                go.transform.SetParent(transform, false);
                cam = go.AddComponent<Camera>();
                cam.enabled = false;
                var dados = go.AddComponent<UniversalAdditionalCameraData>();
                dados.renderPostProcessing = false;
                dados.renderShadows = true;
            }
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += AntesDaCamera;
            RenderPipelineManager.endCameraRendering += DepoisDaCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= AntesDaCamera;
            RenderPipelineManager.endCameraRendering -= DepoisDaCamera;
            if (cam != null) cam.enabled = false;
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (mat != null) Destroy(mat);
        }

        /// <summary>Todo quadro, depois da câmera do jogo: põe a câmera espelhada no lugar da principal refletida.</summary>
        void LateUpdate()
        {
            var principal = Camera.main;
            if (cam == null || vidro == null || principal == null || !vidro.isVisible) { if (cam != null) cam.enabled = false; return; }
            int w = Mathf.Max(64, principal.pixelWidth / 2), h = Mathf.Max(64, principal.pixelHeight / 2);
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "espelho", antiAliasing = 2 };
                mat.SetTexture("_MainTex", rt);
            }
            var n = transform.TransformDirection(normalLocal).normalized;
            var p = vidro.bounds.center;
            float d = -Vector3.Dot(n, p);
            // matriz de reflexão pelo plano n·x + d = 0
            var R = new Matrix4x4();
            R.m00 = 1f - 2f * n.x * n.x; R.m01 = -2f * n.x * n.y; R.m02 = -2f * n.x * n.z; R.m03 = -2f * d * n.x;
            R.m10 = -2f * n.y * n.x; R.m11 = 1f - 2f * n.y * n.y; R.m12 = -2f * n.y * n.z; R.m13 = -2f * d * n.y;
            R.m20 = -2f * n.z * n.x; R.m21 = -2f * n.z * n.y; R.m22 = 1f - 2f * n.z * n.z; R.m23 = -2f * d * n.z;
            R.m33 = 1f;
            cam.CopyFrom(principal);
            cam.targetTexture = rt;
            cam.depth = principal.depth - 1f;
            cam.cullingMask = principal.cullingMask & ~(1 << 5);   // sem UI
            cam.transform.position = R.MultiplyPoint(principal.transform.position);
            cam.worldToCameraMatrix = principal.worldToCameraMatrix * R;
            // plano de corte oblíquo no vidro: nada atrás do espelho aparece no reflexo
            var pc = cam.worldToCameraMatrix.MultiplyPoint(p + n * 0.01f);
            var nc = cam.worldToCameraMatrix.MultiplyVector(n).normalized;
            cam.projectionMatrix = principal.CalculateObliqueMatrix(new Vector4(nc.x, nc.y, nc.z, -Vector3.Dot(pc, nc)));
            cam.enabled = true;
        }

        void AntesDaCamera(ScriptableRenderContext ctx, Camera c) { if (c == cam) GL.invertCulling = true; }
        void DepoisDaCamera(ScriptableRenderContext ctx, Camera c) { if (c == cam) GL.invertCulling = false; }
    }
}
