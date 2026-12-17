using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Censo da memória de VÍDEO por categoria (06/11/2026, agente RR; perfil mínimo ainda com ~1,6 GB de vídeo e os anéis da cidade
    /// somando só ~0,85 GB). Só medição. Com <c>-censo-video S</c> (qualquer build), S segundos depois de a cidade abrir e de novo 90 s
    /// depois, grava <c>censo_video.txt</c> ao lado do exe:
    /// <list type="bullet">
    /// <item>malhas e texturas carregadas, cada uma contada UMA vez, na 1ª categoria de quem a usa: personagens, carros, pipas,
    ///   animais, cenário (cenas de setor e a cidade), interface (Image/RawImage), outros; e as carregadas que nenhum renderizador usa;</item>
    /// <item>tamanho na placa estimado pelo formato: textura no mip que está carregado (streaming: loadedMipmapLevel; sem streaming:
    ///   o limite global de mip, menos as que ignoram o limite), malha pelos buffers de vértice + índices (a cópia da CPU das legíveis
    ///   vai à parte, é RAM);</item>
    /// <item>RenderTextures (alvos do URP, sombras, prévias) com MSAA e profundidade;</item>
    /// <item>o total medido (DXGI e contador do Windows) menos a soma = resto (buffers do GPU Resident Drawer, constantes, driver).</item>
    /// </list>
    /// </summary>
    public class CensoVideo : MonoBehaviour
    {
        float em = -1f, cidadeDesde = -1f; int feitos;
        const float MB = 1024f * 1024f;
        const string SEM = "sem renderer (carregadas)";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (Application.isEditor) return;
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-censo-video");
            if (i < 0 || FindFirstObjectByType<CensoVideo>() != null) return;
            float s = 45f;
            if (i + 1 < a.Length) float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s);
            var go = new GameObject("CensoVideo") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<CensoVideo>().em = s;
        }

        void Update()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") { cidadeDesde = -1f; return; }
            if (cidadeDesde < 0f) cidadeDesde = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - cidadeDesde < em + 90f * feitos) return;
            feitos++;
            try { Contar(); } catch (System.Exception e) { Debug.LogException(e); }
            if (feitos >= 2) enabled = false;
        }

        static readonly string[] Ordem = { "personagens", "carros", "pipas", "animais", "cenário", "interface", "outros" };

        static string Categoria(Renderer r, int camMoradores, int camJogador)
        {
            var go = r.gameObject;
            if (go.layer == camMoradores || go.layer == camJogador) return "personagens";
            for (var t = r.transform; t != null; t = t.parent)
            {
                foreach (var c in t.GetComponents<MonoBehaviour>())
                {
                    if (c == null) continue;
                    var n = c.GetType().Name;
                    if (n.Contains("Veiculo") || n.Contains("Carro") || n == "MotoristaVeiculo") return "carros";
                    if (n == "Pipa" || n.StartsWith("Pipa") || n.Contains("Rabiola")) return "pipas";
                    if (n.Contains("Morador") || n.Contains("Avatar") || n == "Jogador" || n.Contains("Npc") || n.Contains("Genies")) return "personagens";
                    if (n.Contains("Cachorro") || n.Contains("Gato") || n.Contains("Galinha") || n.Contains("Fauna") || n.Contains("Animal") || n.Contains("Boid")) return "animais";
                }
            }
            var raiz = r.transform.root.name;
            if (raiz.Contains("Pipa")) return "pipas";
            var cena = go.scene.name ?? "";
            if (cena.StartsWith("Perto") || cena.StartsWith("Medio") || cena.StartsWith("Longe") || cena.StartsWith("Nucleo") || cena == "ReeloCity" || cena.StartsWith("Setor")) return "cenário";
            return "outros";
        }

        static long BytesTextura(Texture t, out bool streaming, out int mip0)
        {
            streaming = false; mip0 = 0;
            if (t == null) return 0;
            try
            {
                int mips = Mathf.Max(1, t.mipmapCount);
                if (t is Texture2D t2)
                {
                    streaming = t2.streamingMipmaps && QualitySettings.streamingMipmapsActive;
                    if (streaming) mip0 = Mathf.Clamp(t2.loadedMipmapLevel, 0, mips - 1);
                    else if (!t2.ignoreMipmapLimit) mip0 = Mathf.Clamp(QualitySettings.globalTextureMipmapLimit, 0, mips - 1);
                }
                var f = t.graphicsFormat; long s = 0;
                for (int m = mip0; m < mips; m++) s += (long)GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, t.width >> m), Mathf.Max(1, t.height >> m), f);
                int fatias = t is Cubemap ? 6 : t is Texture2DArray a ? a.depth : t is Texture3D t3 ? t3.depth : 1;
                return s * fatias;
            }
            catch { return 0; }
        }

        static long BytesMalha(Mesh m)
        {
            long b = 0;
            try
            {
                for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
                long idx = 0; for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s);
                b += idx * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
            }
            catch { }
            return b;
        }

        static long BytesRT(RenderTexture rt, out string desc)
        {
            desc = "";
            if (rt == null || !rt.IsCreated()) return 0;
            int aa = Mathf.Max(1, rt.antiAliasing);
            long px = (long)rt.width * rt.height * Mathf.Max(1, rt.volumeDepth);
            long cor = rt.graphicsFormat != GraphicsFormat.None ? (long)GraphicsFormatUtility.GetBlockSize(rt.graphicsFormat) * px : 0;
            long prof = rt.depthStencilFormat != GraphicsFormat.None ? (long)GraphicsFormatUtility.GetBlockSize(rt.depthStencilFormat) * px : 0;
            long b = (cor + prof) * aa + (aa > 1 ? cor : 0);
            if (rt.useMipMap) b = b * 4 / 3;
            desc = $"{rt.width}x{rt.height} {rt.graphicsFormat} prof {rt.depthStencilFormat} MSAA {aa}";
            return b;
        }

        sealed class Soma { public long tex, texStream, texSem, malha, malhaCpu; public int nTex, nMalha, nRend, nVis, nSkin; }

        void Contar()
        {
            int camMor = LayerMask.NameToLayer("Moradores"), camJog = LayerMask.NameToLayer("Jogador");
            var cat = new Dictionary<string, Soma>();
            Soma S(string k) { if (!cat.TryGetValue(k, out var s)) cat[k] = s = new Soma(); return s; }
            var texVista = new HashSet<Texture>(); var malhaVista = new HashSet<Mesh>();
            var outrosRaiz = new Dictionary<string, long>();
            var props = new List<int>();

            // 07/11/2026 (agente QQ, b9; coordenador): os maiores do "sem renderer" por nome
            var semTex = new List<(string n, long b, string info)>(); var semMalha = new List<(string n, long b, string info)>();
            var deColisor = new HashSet<Mesh>();
            var usoPers = new Dictionary<Texture, (bool ativo, bool visivel, string raiz, int n)>();
            foreach (var mc in Resources.FindObjectsOfTypeAll<MeshCollider>()) if (mc != null && mc.sharedMesh != null && mc.gameObject.scene.IsValid()) deColisor.Add(mc.sharedMesh);
            void ContarTex(Texture t, string k)
            {
                if (t == null || t is RenderTexture || !texVista.Add(t)) return;
                var s = S(k); long b = BytesTextura(t, out bool st, out _); s.tex += b; s.nTex++; if (st) s.texStream += b; else s.texSem += b;
                if (k == SEM) semTex.Add((t.name, b, $"{t.width}x{t.height} {t.graphicsFormat}{(st ? " streaming" : "")}{(t.isReadable ? " legível" : "")}"));
            }
            void ContarMalha(Mesh m, string k, string raiz)
            {
                if (m == null || !malhaVista.Add(m)) return;
                var s = S(k); long b = BytesMalha(m); s.malha += b; s.nMalha++; if (m.isReadable) s.malhaCpu += b;
                if (k == SEM) semMalha.Add((m.name, b, $"{m.vertexCount} vért{(m.isReadable ? " legível" : "")}{(deColisor.Contains(m) ? " COLISOR" : "")}{(m.bindposeCount > 0 ? " ossos" : "")}"));
                if (k == "outros") { outrosRaiz.TryGetValue(raiz, out var x); outrosRaiz[raiz] = x + b; }
            }

            // renderizadores de todas as cenas (ativos e inativos) e do DontDestroyOnLoad
            var rends = Resources.FindObjectsOfTypeAll<Renderer>().Where(r => r != null && r.gameObject.scene.IsValid()).ToArray();
            // ordem: personagens antes do resto (a malha/textura compartilhada fica com a 1ª categoria da lista)
            var porCat = rends.Select(r => (r, k: Categoria(r, camMor, camJog))).OrderBy(x => System.Array.IndexOf(Ordem, x.k)).ToList();
            foreach (var (r, k) in porCat)
            {
                var s = S(k); s.nRend++; if (r.isVisible) s.nVis++;
                string raiz = r.transform.root.name;
                if (r is SkinnedMeshRenderer smr) { s.nSkin++; ContarMalha(smr.sharedMesh, k, raiz); }
                else if (r.TryGetComponent<MeshFilter>(out var mf)) ContarMalha(mf.sharedMesh, k, raiz);
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    mat.GetTexturePropertyNameIDs(props);
                    foreach (var id in props)
                    {
                        var tx = mat.GetTexture(id);
                        ContarTex(tx, k);
                        // 07/11/2026 (agente QQ, b10): textura de personagem e o estado de quem a usa (montado/ativo, visível)
                        if (k == "personagens" && tx != null && !(tx is RenderTexture))
                        {
                            bool at = r.enabled && r.gameObject.activeInHierarchy, vi = at && r.isVisible;
                            if (!usoPers.TryGetValue(tx, out var u)) u = (false, false, raiz, 0);
                            usoPers[tx] = (u.ativo || at, u.visivel || vi, u.raiz, u.n + 1);
                        }
                    }
                }
            }
            foreach (var g in Resources.FindObjectsOfTypeAll<Graphic>())
            {
                if (g == null || !g.gameObject.scene.IsValid()) continue;
                ContarTex(g.mainTexture, "interface");
            }
            // carregadas que ninguém usa agora
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) ContarTex(t, SEM);
            foreach (var t in Resources.FindObjectsOfTypeAll<Cubemap>()) ContarTex(t, SEM);
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) ContarMalha(m, SEM, "-");

            var rts = Resources.FindObjectsOfTypeAll<RenderTexture>().Select(rt => (rt, b: BytesRT(rt, out var d), d)).Where(x => x.b > 0).OrderByDescending(x => x.b).ToList();
            long somaRT = rts.Sum(x => x.b);

            var l = MemoriaVideo.Ler();
            long somaTudo = cat.Values.Sum(s => s.tex + s.malha) + somaRT;
            var sb = new StringBuilder();
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            sb.AppendLine($"=== censo de vídeo {feitos} — {System.DateTime.Now:HH:mm:ss}, t cidade {Time.realtimeSinceStartup - cidadeDesde:F0} s, tela {Screen.width}x{Screen.height}, " +
                          $"render scale {(urp != null ? urp.renderScale : -1):F2}, HDR {(urp != null && urp.supportsHDR)}, MSAA {(urp != null ? urp.msaaSampleCount : -1)}, sombra {(urp != null ? urp.mainLightShadowmapResolution : -1)}, " +
                          $"GRD {(urp != null ? urp.gpuResidentDrawerMode.ToString() : "-")}, mip limite {QualitySettings.globalTextureMipmapLimit}, {OrcamentoVideo.Estado}");
            sb.AppendLine($"medido: {l}");
            sb.AppendLine("categoria | renderizadores (visíveis, skinned) | texturas qtd / MB (streaming / sem streaming) | malhas qtd / MB na placa (cópia CPU das legíveis MB)");
            foreach (var k in Ordem.Concat(new[] { "sem renderer (carregadas)" }))
            {
                if (!cat.TryGetValue(k, out var s)) continue;
                sb.AppendLine($"{k} | {s.nRend} ({s.nVis}, {s.nSkin}) | {s.nTex} / {s.tex / MB:F0} ({s.texStream / MB:F0} / {s.texSem / MB:F0}) | {s.nMalha} / {s.malha / MB:F0} ({s.malhaCpu / MB:F0})");
            }
            sb.AppendLine($"render textures: {rts.Count}, {somaRT / MB:F0} MB");
            foreach (var x in rts.Take(15)) sb.AppendLine($"  {x.b / MB,7:F1} MB  {x.rt.name}  {x.d}");
            float medido = Mathf.Max(l.vidLocalMb, l.winDedicadaMb) + Mathf.Max(0f, Mathf.Max(l.vidNaoLocalMb, l.winCompartilhadaMb));
            sb.AppendLine($"soma estimada {somaTudo / MB:F0} MB | medido (dedicada+compartilhada, maior entre DXGI e Windows) {medido:F0} MB | resto (GRD, constantes, driver, o que a estimativa não vê) {medido - somaTudo / MB:F0} MB");
            sb.AppendLine($"sem renderer — 20 maiores malhas ({semMalha.Count(x => x.info.Contains("COLISOR"))} delas de MeshCollider, {semMalha.Where(x => x.info.Contains("COLISOR")).Sum(x => x.b) / MB:F0} MB):");
            foreach (var x in semMalha.OrderByDescending(x => x.b).Take(20)) sb.AppendLine($"  {x.b / MB,7:F2} MB  {x.n}  {x.info}");
            {
                long bVis = 0, bAtivo = 0, bInativo = 0; int nVis = 0, nAtivo = 0, nInativo = 0;
                var lista = new List<(Texture t, long b, string info)>();
                foreach (var kv in usoPers)
                {
                    long b = BytesTextura(kv.Key, out bool st, out _);
                    if (kv.Value.visivel) { bVis += b; nVis++; continue; }
                    if (kv.Value.ativo) { bAtivo += b; nAtivo++; } else { bInativo += b; nInativo++; }
                    var t = kv.Key;
                    lista.Add((t, b, $"{t.width}x{t.height} {t.graphicsFormat}{(st ? " streaming" : "")}{(string.IsNullOrEmpty(t.name) ? " (sem nome: criada em runtime?)" : "")} | {(kv.Value.ativo ? "ativo, fora da tela" : "só em objeto desligado")} | {kv.Value.n} usos | 1º em {kv.Value.raiz}"));
                }
                sb.AppendLine($"personagens — texturas: usadas por renderizador visível {nVis} / {bVis / MB:F0} MB | só por ativos fora da tela {nAtivo} / {bAtivo / MB:F0} MB | só por desligados {nInativo} / {bInativo / MB:F0} MB; 20 maiores das não visíveis:");
                foreach (var x in lista.OrderByDescending(x => x.b).Take(20)) sb.AppendLine($"  {x.b / MB,7:F2} MB  {x.t.name}  {x.info}");
            }
            sb.AppendLine("sem renderer — 20 maiores texturas:");
            foreach (var x in semTex.OrderByDescending(x => x.b).Take(20)) sb.AppendLine($"  {x.b / MB,7:F2} MB  {x.n}  {x.info}");
            sb.AppendLine("outros por raiz (malhas MB): " + string.Join(" | ", outrosRaiz.OrderByDescending(x => x.Value).Take(15).Select(x => $"{x.Key}={x.Value / MB:F1}")));
            sb.AppendLine();
            var arq = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "censo_video.txt");
            try { File.AppendAllText(arq, sb.ToString()); } catch { }
            Debug.Log("[CensoVideo]\n" + sb);
        }
    }
}
