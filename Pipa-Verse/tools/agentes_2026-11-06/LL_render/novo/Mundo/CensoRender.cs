using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Censo do que passa pelo render, pela física e pelo NavMesh (06/11/2026, agente LL — CPU da thread principal). Só medição:
    /// não muda nada no jogo. Liga só na build de DESENVOLVIMENTO com <c>-censo S</c>: S segundos depois de a cidade abrir, conta
    /// câmeras, luzes, renderizadores (por tipo, camada, sombra, MaterialPropertyBlock, visíveis), SkinnedMeshRenderer com
    /// updateWhenOffscreen, Animator, Rigidbody acordados, colisores, NavMeshAgent/Obstacle, sistemas de partículas e Canvas, e
    /// grava censo_render.txt ao lado do exe (repete a cada 20 s, 3 vezes, para pegar o percurso andando).
    /// </summary>
    public class CensoRender : MonoBehaviour
    {
        float em = -1f, cidadeDesde = -1f; int feitos;
        readonly Dictionary<Collider, Vector3> posEstaticos = new Dictionary<Collider, Vector3>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (Application.isEditor || !Debug.isDebugBuild) return;
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-censo");
            if (i < 0) return;
            float s = 40f;
            if (i + 1 < a.Length) float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s);
            var go = new GameObject("CensoRender") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<CensoRender>().em = s;
        }

        void Update()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") { cidadeDesde = -1f; return; }
            if (cidadeDesde < 0f) cidadeDesde = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - cidadeDesde < em + 20f * feitos) return;
            feitos++;
            try { Contar(); } catch (System.Exception e) { Debug.LogException(e); }
            if (feitos >= 3) Destroy(gameObject);
        }

        static string Camada(int l) { var n = LayerMask.LayerToName(l); return string.IsNullOrEmpty(n) ? l.ToString() : l + ":" + n; }
        static void Mais(Dictionary<string, int> d, string k, int v = 1) { d.TryGetValue(k, out var x); d[k] = x + v; }
        static string Nome(Transform t) { var r = t; for (int i = 0; i < 2 && r.parent != null; i++) r = r.parent; var n = r.name; int p = n.IndexOf('('); if (p > 0) n = n.Substring(0, p); n = n.TrimEnd(' ', '_'); while (n.Length > 0 && char.IsDigit(n[n.Length - 1])) n = n.Substring(0, n.Length - 1); return n; }
        static void Top(StringBuilder sb, string tit, Dictionary<string, int> d, int n = 25)
        {
            sb.AppendLine($"  {tit}: " + string.Join(" | ", d.OrderByDescending(x => x.Value).Take(n).Select(x => $"{x.Key}={x.Value}")));
        }

        void Contar()
        {
            var sb = new StringBuilder();
            var cam = Camera.main;
            Vector3 cp = cam != null ? cam.transform.position : Vector3.zero;
            sb.AppendLine($"=== censo {feitos} — {System.DateTime.Now:HH:mm:ss}, t cidade {Time.realtimeSinceStartup - cidadeDesde:F0} s, câmera {cp:F0}, quadro {Time.frameCount}");

            // câmeras
            sb.AppendLine("CÂMERAS (todas, inclusive desligadas):");
            foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine($"  {c.name} ativa={c.isActiveAndEnabled} rt={(c.targetTexture != null ? c.targetTexture.width + "x" + c.targetTexture.height : "-")} prof={c.depth} far={c.farClipPlane:F0} mascara=0x{c.cullingMask:X} oclusao={c.useOcclusionCulling}");

            // luzes
            var luzes = FindObjectsByType<Light>(FindObjectsSortMode.None);
            var dl = new Dictionary<string, int>();
            int luzSombra = 0, luzAtivaPerto = 0;
            foreach (var l in luzes)
            {
                if (!l.isActiveAndEnabled) { Mais(dl, l.type + " desligada"); continue; }
                Mais(dl, l.type + (l.shadows != LightShadows.None ? " COM sombra" : "") + (l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked ? " baked" : ""));
                if (l.shadows != LightShadows.None && l.type != LightType.Directional) luzSombra++;
                if (l.type != LightType.Directional && (l.transform.position - cp).magnitude < l.range + 300f) luzAtivaPerto++;
            }
            sb.AppendLine($"LUZES {luzes.Length}: " + string.Join(" | ", dl.Select(x => x.Key + "=" + x.Value)) + $"; pontuais/spot com sombra {luzSombra}; até 300 m {luzAtivaPerto}");
            sb.AppendLine($"  ReflectionProbe ativos {FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length}; LightProbes na cena {(LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0)}; LODGroup ativos {FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length}");

            // renderizadores
            var rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var porTipo = new Dictionary<string, int>(); var porCamadaVis = new Dictionary<string, int>(); var mpbNomes = new Dictionary<string, int>(); var mpbVisNomes = new Dictionary<string, int>();
            var shaderVisNaoGrd = new Dictionary<string, int>(); var smrNomes = new Dictionary<string, int>(); var smrOffNomes = new Dictionary<string, int>();
            int ligados = 0, vis = 0, mpb = 0, mpbVis = 0, sombra = 0, sombraVis = 0, mv = 0, probeBlend = 0, smr = 0, smrVis = 0, smrOff = 0, smrOffVis = 0, estaticos = 0, forcaOff = 0;
            foreach (var r in rs)
            {
                if (!r.enabled) continue;
                ligados++;
                string tipo = r.GetType().Name; Mais(porTipo, tipo + (r.isVisible ? " vis" : ""));
                bool v = r.isVisible; if (v) { vis++; Mais(porCamadaVis, Camada(r.gameObject.layer) + "/" + tipo); }
                if (r.forceRenderingOff) forcaOff++;
                if (r.isPartOfStaticBatch) estaticos++;
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { sombra++; if (v) sombraVis++; }
                if (r.motionVectorGenerationMode == MotionVectorGenerationMode.Object) mv++;
                if (r.lightProbeUsage == UnityEngine.Rendering.LightProbeUsage.BlendProbes) probeBlend++;
                if (r.HasPropertyBlock()) { mpb++; Mais(mpbNomes, tipo + ":" + Nome(r.transform)); if (v) { mpbVis++; Mais(mpbVisNomes, tipo + ":" + Nome(r.transform)); } }
                if (r is SkinnedMeshRenderer s)
                {
                    smr++; if (v) smrVis++; Mais(smrNomes, Nome(s.transform));
                    if (s.updateWhenOffscreen) { smrOff++; if (v) smrOffVis++; Mais(smrOffNomes, Nome(s.transform)); }
                }
                if (v && !(r is MeshRenderer)) { var m = r.sharedMaterial; Mais(shaderVisNaoGrd, tipo + ":" + (m != null && m.shader != null ? m.shader.name : "-")); }
            }
            sb.AppendLine($"RENDERIZADORES {rs.Length} (ligados {ligados}, visíveis p/ alguma câmera {vis}); estáticos(batch) {estaticos}; forceRenderingOff {forcaOff}");
            sb.AppendLine($"  sombra ligada {sombra} (visíveis {sombraVis}); vetores de movimento por objeto {mv}; BlendProbes {probeBlend}");
            sb.AppendLine($"  MaterialPropertyBlock {mpb} (visíveis {mpbVis}) — fora do GPU Resident Drawer");
            Top(sb, "tipos", porTipo);
            Top(sb, "visíveis por camada/tipo", porCamadaVis, 40);
            Top(sb, "MPB (todos) por objeto", mpbNomes, 30);
            Top(sb, "MPB visíveis por objeto", mpbVisNomes, 30);
            Top(sb, "não-MeshRenderer visíveis por shader", shaderVisNaoGrd, 30);
            sb.AppendLine($"  SkinnedMeshRenderer ligados {smr} (visíveis {smrVis}); updateWhenOffscreen {smrOff} (visíveis {smrOffVis})");
            Top(sb, "SMR por dono", smrNomes, 20);
            Top(sb, "SMR updateWhenOffscreen por dono", smrOffNomes, 20);

            // animadores
            var an = FindObjectsByType<Animator>(FindObjectsSortMode.None);
            var da = new Dictionary<string, int>();
            foreach (var a in an) Mais(da, (a.enabled ? "ligado " : "desligado ") + a.cullingMode + " " + a.updateMode);
            sb.AppendLine($"ANIMATOR {an.Length}: " + string.Join(" | ", da.Select(x => x.Key + "=" + x.Value)));

            // física
            var rbs = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            int acord = 0, cin = 0, cinAcord = 0, interp = 0, cont = 0; var acordNomes = new Dictionary<string, int>(); var rbCamada = new Dictionary<string, int>();
            foreach (var b in rbs)
            {
                if (b.isKinematic) cin++;
                if (b.interpolation != RigidbodyInterpolation.None) interp++;
                if (b.collisionDetectionMode != CollisionDetectionMode.Discrete) cont++;
                Mais(rbCamada, Camada(b.gameObject.layer));
                if (!b.IsSleeping()) { acord++; if (b.isKinematic) cinAcord++; Mais(acordNomes, (b.isKinematic ? "cin:" : "din:") + Nome(b.transform)); }
            }
            sb.AppendLine($"RIGIDBODY {rbs.Length}: acordados {acord} (cinemáticos acordados {cinAcord}), cinemáticos {cin}, interpolação {interp}, contínuo {cont}");
            Top(sb, "acordados por objeto", acordNomes, 30);
            Top(sb, "rigidbody por camada", rbCamada, 20);
            var cols = FindObjectsByType<Collider>(FindObjectsSortMode.None);
            var dc = new Dictionary<string, int>(); int trig = 0, semRb = 0, meshNaoConvexo = 0;
            foreach (var c in cols)
            {
                if (!c.enabled) continue;
                Mais(dc, c.GetType().Name); if (c.isTrigger) trig++;
                if (c.attachedRigidbody == null) semRb++;
                if (c is MeshCollider mc && !mc.convex) meshNaoConvexo++;
            }
            // colisores sem Rigidbody que se moveram desde o censo anterior (o PhysX trata como estático movido)
            int movidos = 0; var movNomes = new Dictionary<string, int>();
            foreach (var c in cols)
            {
                if (!c.enabled || c.attachedRigidbody != null || c is CharacterController) continue;
                var p = c.transform.position;
                if (posEstaticos.TryGetValue(c, out var p0) && (p - p0).sqrMagnitude > 1e-4f) { movidos++; Mais(movNomes, c.GetType().Name + ":" + Nome(c.transform)); }
                posEstaticos[c] = p;
            }
            if (feitos > 1) { sb.AppendLine($"  colisores SEM rigidbody que se moveram nos últimos 20 s: {movidos}"); Top(sb, "movidos por dono", movNomes, 30); }
            sb.AppendLine($"COLISORES {cols.Length}: " + string.Join(" | ", dc.Select(x => x.Key + "=" + x.Value)) + $"; trigger {trig}; estáticos (sem rigidbody) {semRb}; MeshCollider côncavo {meshNaoConvexo}");
            sb.AppendLine($"  Physics: fixedDeltaTime {Time.fixedDeltaTime}, autoSyncTransforms {Physics.autoSyncTransforms}, reuseCollisionCallbacks {Physics.reuseCollisionCallbacks}, solver {Physics.defaultSolverIterations}/{Physics.defaultSolverVelocityIterations}, sleep {Physics.sleepThreshold}, simulationMode {Physics.simulationMode}");
            var camadasCol = new StringBuilder();
            for (int x = 0; x < 32; x++) { if (string.IsNullOrEmpty(LayerMask.LayerToName(x))) continue; var com = new List<string>(); for (int y = 0; y < 32; y++) if (!string.IsNullOrEmpty(LayerMask.LayerToName(y)) && !Physics.GetIgnoreLayerCollision(x, y)) com.Add(y.ToString()); camadasCol.Append($" [{Camada(x)} colide com {string.Join(",", com)}]"); }
            sb.AppendLine("  matriz:" + camadasCol);

            // NavMesh
            var ags = FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None);
            int agOn = 0, agCaminho = 0, agParado = 0, agFora = 0; var agEv = new Dictionary<string, int>(); var agNomes = new Dictionary<string, int>(); var agDist = new int[4];
            foreach (var g in ags)
            {
                if (!g.enabled) continue; agOn++;
                if (!g.isOnNavMesh) { agFora++; continue; }
                if (g.hasPath) agCaminho++;
                if (g.isStopped || g.velocity.sqrMagnitude < 0.01f) agParado++;
                Mais(agEv, g.obstacleAvoidanceType.ToString()); Mais(agNomes, Nome(g.transform));
                float d = (g.transform.position - cp).magnitude; agDist[d < 40 ? 0 : d < 80 ? 1 : d < 150 ? 2 : 3]++;
            }
            var obs = FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None);
            sb.AppendLine($"NAVMESH agentes {ags.Length} (ligados {agOn}, fora da malha {agFora}, com caminho {agCaminho}, parados {agParado}); distância <40/40-80/80-150/>150 m: {string.Join("/", agDist)}; obstáculos {obs.Length} (carving {obs.Count(o => o.enabled && o.carving)})");
            sb.AppendLine($"  evitar: " + string.Join(" | ", agEv.Select(x => x.Key + "=" + x.Value)) + $"; pathfindingIterationsPerFrame {NavMesh.pathfindingIterationsPerFrame}; avoidancePredictionTime {NavMesh.avoidancePredictionTime}");
            Top(sb, "agentes por dono", agNomes, 20);

            // partículas e UI
            var ps = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            sb.AppendLine($"PARTÍCULAS {ps.Length} (tocando {ps.Count(p => p.isPlaying)}, vivas {ps.Count(p => p.particleCount > 0)})");
            var cv = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            sb.AppendLine($"CANVAS {cv.Length} (raiz ligados {cv.Count(c => c.isRootCanvas && c.enabled)}); MonoBehaviours ativos {FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Length}");
            sb.AppendLine();

            var arq = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "censo_render.txt");
            try { if (feitos == 1) File.WriteAllText(arq, ""); File.AppendAllText(arq, sb.ToString()); } catch { }
        }
    }
}
