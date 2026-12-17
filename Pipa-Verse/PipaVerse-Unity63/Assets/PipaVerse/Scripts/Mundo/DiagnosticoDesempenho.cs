using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Registro de desempenho do jogo compilado (12/10/2026: travando num PC com placa de 2 GB). Só medição, não muda
    /// nada no jogo. Grava em "desempenho.txt" ao lado do PipaVerse.exe (ou na pasta de dados do usuário): a máquina
    /// (placa, memória de vídeo, processador, RAM, resolução) e a cada 5 s o FPS médio, o pior quadro, quantas travadas
    /// (&gt; 50 ms), o tempo do processador e da placa por quadro (quem é o gargalo), memória de texturas e malhas,
    /// chamadas de desenho, triângulos e quantos personagens animados estão ativos.
    /// 04/11/2026 (agente J): + espera do Present na thread principal (parte do "CPU ms" que é só esperar o vsync/a placa,
    /// não trabalho) e o vSyncCount em uso — o "CPU ms" da build inclui essa espera.
    /// 06/11/2026 (agente RR, 12 GB de RAM no PC de 2 GB de vídeo): + a memória segundo o WINDOWS e a PLACA (<see cref="MemoriaVideo"/>):
    /// working set e commit do processo (com picos), vídeo dedicado usado / orçamento do driver e vídeo compartilhado (RAM usada
    /// pela placa: cresce quando a placa transborda). E uma linha <c>[MemVideo]</c> no Player.log a cada troca de cena e a cada 30 s.
    /// </summary>
    public class DiagnosticoDesempenho : MonoBehaviour
    {
        const float JANELA = 5f;
        string arquivo;
        float t, pior; int quadros, travadas;
        double somaCpu, somaGpu, somaRender, somaEspera; int nTiming;
        readonly FrameTiming[] ft = new FrameTiming[1];
        ProfilerRecorder rDraw, rBatch, rTri, rSetPass, rTexMem, rMeshMem, rGfx, rTotal, rGc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            if (Application.isEditor) return;
            var go = new GameObject("DiagnosticoDesempenho") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<DiagnosticoDesempenho>();
        }

        void Awake()
        {
            arquivo = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "desempenho.txt");
            try { File.WriteAllText(arquivo, ""); }
            catch { arquivo = Path.Combine(Application.persistentDataPath, "desempenho.txt"); File.WriteAllText(arquivo, ""); }
            rDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            rBatch = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            rSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            rTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            rTexMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
            rMeshMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Mesh Memory");
            rGfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            rTotal = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            rGc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var sb = new StringBuilder();
            sb.AppendLine($"Pipa Verse — registro de desempenho, {System.DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine($"Placa: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), memória de vídeo {SystemInfo.graphicsMemorySize} MB, shader {SystemInfo.graphicsShaderLevel}");
            sb.AppendLine($"Processador: {SystemInfo.processorType}, {SystemInfo.processorCount} núcleos, {SystemInfo.processorFrequency} MHz; RAM {SystemInfo.systemMemorySize} MB");
            sb.AppendLine($"Sistema: {SystemInfo.operatingSystem}; tela {Screen.width}x{Screen.height} @ {Screen.currentResolution.refreshRateRatio.value:F0} Hz");
            var mv = MemoriaVideo.Ler();
            sb.AppendLine($"DXGI: {(MemoriaVideo.Adaptador.Length > 0 ? MemoriaVideo.Adaptador + $", dedicada {MemoriaVideo.AdaptadorDedicadaMb:F0} MB, orçamento agora {mv.vidLocalOrcMb:F0} MB (compartilhada {mv.vidNaoLocalOrcMb:F0} MB)" : "indisponível " + MemoriaVideo.Erro)}");
            sb.AppendLine("cena | fps médio | pior quadro ms | travadas >50ms | CPU ms | render ms | GPU ms | texturas MB (streaming desejado/alvo MB) | malhas MB | vídeo usado MB | RAM MB | GC KB/quadro | draw/batches/setpass | triângulos mil | personagens animados (visíveis) | qualidade | espera Present ms (vsync) | vSyncCount | RAM processo ws/commit MB (pico commit) | vídeo dedicada/orçamento MB | vídeo compartilhada MB");
            Escrever(sb.ToString());
            SceneManager.activeSceneChanged += AoTrocarCena;
            SceneManager.sceneLoaded += AoCarregarCena;
            LogMem("início");
        }

        // ------------------------------------------------ 06/11/2026 (agente RR): linha no Player.log por cena e a cada 30 s
        const float LOG_A_CADA = 30f;
        float proximoLog;
        void AoTrocarCena(Scene de, Scene para) => LogMem("cena ativa " + para.name);
        void AoCarregarCena(Scene c, LoadSceneMode modo) => LogMem("carregou " + c.name + (modo == LoadSceneMode.Additive ? " (aditiva)" : ""));
        void LogMem(string motivo)
        {
            proximoLog = Time.realtimeSinceStartup + LOG_A_CADA;
            Debug.Log($"[MemVideo] {motivo} | cena {SceneManager.GetActiveScene().name} | t {Time.realtimeSinceStartup:F0} s | {MemoriaVideo.Ler()} | texturas {Mb((long)Texture.totalTextureMemory):F0} MB (sem streaming {Mb((long)Texture.nonStreamingTextureMemory):F0}, orç. streaming {QualitySettings.streamingMipmapsMemoryBudget:F0}, mip limite {QualitySettings.globalTextureMipmapLimit}) | malhas {Mb(Ult(rMeshMem)):F0} MB | {OrcamentoVideo.Estado}");
        }

        void Escrever(string s) { try { File.AppendAllText(arquivo, s); } catch { } }

        static float Mb(long b) => b / (1024f * 1024f);
        static long Ult(ProfilerRecorder r) => r.Valid ? r.LastValue : -1;

        // 05/11/2026 (agente EE): na build de DESENVOLVIMENTO, "-marcadores-em S [-marcadores-por D]" liga a medição por marcador
        // S segundos depois que a cidade abriu (ReeloCity ativa) por D s (padrão 60) — grava desempenho_marcadores.txt ao lado do exe.
        float marcadoresEm = -2f, marcadoresPor = 60f; float cidadeDesde = -1f;
        static float ArgF(string nome, float padrao)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, nome);
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : padrao;
        }
        void PedidoMarcadores()
        {
            if (marcadoresEm == -2f) { marcadoresEm = Debug.isDebugBuild ? ArgF("-marcadores-em", -1f) : -1f; marcadoresPor = ArgF("-marcadores-por", 60f); }
            if (marcadoresEm < 0f) return;
            if (SceneManager.GetActiveScene().name != "ReeloCity") { cidadeDesde = -1f; return; }
            if (cidadeDesde < 0f) cidadeDesde = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - cidadeDesde < marcadoresEm) return;
            marcadoresEm = -1f;
            LigarMarcadores(marcadoresPor);
        }

        void Update()
        {
            if (Time.realtimeSinceStartup >= proximoLog) LogMem("30 s");
            PedidoMarcadores();
            ColherMarcadores();
            float dt = Time.unscaledDeltaTime;
            t += dt; quadros++;
            pior = Mathf.Max(pior, dt);
            if (dt > 0.05f) travadas++;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0)
            {
                somaCpu += ft[0].cpuMainThreadFrameTime; somaRender += ft[0].cpuRenderThreadFrameTime; somaGpu += ft[0].gpuFrameTime; somaEspera += ft[0].cpuMainThreadPresentWaitTime; nTiming++;
            }
            if (t < JANELA) return;

            int anim = 0, vis = 0;
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (a.isActiveAndEnabled) { anim++; if (a.isActiveAndEnabled && a.hasBoundPlayables && a.GetComponentInChildren<SkinnedMeshRenderer>() is SkinnedMeshRenderer s && s.isVisible) vis++; }
            var mem = MemoriaVideo.Ler();
            string Tm(double v) => nTiming > 0 ? (v / nTiming).ToString("F1") : "-";
            var linha = $"{SceneManager.GetActiveScene().name} | {quadros / t:F0} | {pior * 1000f:F0} | {travadas} | {Tm(somaCpu)} | {Tm(somaRender)} | {Tm(somaGpu)} | " +
                        $"{Mb((long)Texture.totalTextureMemory):F0} ({Mb((long)Texture.desiredTextureMemory):F0}/{Mb((long)Texture.targetTextureMemory):F0}) | {Mb(Ult(rMeshMem)):F0} | {Mb(Ult(rGfx)):F0} | {Mb(Ult(rTotal)):F0} | " +
                        $"{Ult(rGc) / 1024f:F0} | {Ult(rDraw)}/{Ult(rBatch)}/{Ult(rSetPass)} | {Ult(rTri) / 1000f:F0} | {anim} ({vis}) | {QualitySettings.names[QualitySettings.GetQualityLevel()]} | {Tm(somaEspera)} | {QualitySettings.vSyncCount} | {mem.wsMb:F0}/{mem.commitMb:F0} ({mem.commitPicoMb:F0}) | {mem.vidLocalMb:F0}/{mem.vidLocalOrcMb:F0} | {mem.vidNaoLocalMb:F0}";
            if (OrcamentoVideo.AndroidLeve)
                linha += $" | Android leve {Screen.width}x{Screen.height} escala {PerfilGrafico.EscalaAtual:F3} LOD {QualitySettings.lodBias:F2} texturas {QualitySettings.streamingMipmapsMemoryBudget:F0} MB";
            Escrever(linha + "\n");
            t = 0f; pior = 0f; quadros = 0; travadas = 0; somaCpu = somaGpu = somaRender = somaEspera = 0; nTiming = 0;
        }

        // ------------------------------------------------ 04/11/2026: quem gasta o quadro (só no editor e em build de desenvolvimento)
        // Os marcadores do profiler (scripts "Classe.Update()", física, animação, culling, desenho) somados na thread principal.
        // MedirMarcadores(s) liga, depois de s segundos grava a lista em desempenho_marcadores.txt (editor: na pasta do projeto).
        static readonly string[] MOTOR = { "PlayerLoop", "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "Physics.Simulate",
            "Physics.Processing", "Physics.FetchResults", "Physics.SyncColliderTransform", "Physics.SyncRigidbodyTransform", "PreLateUpdate.DirectorUpdateAnimationBegin",
            "PreLateUpdate.DirectorUpdateAnimationEnd", "Animators.Update", "Director.ProcessFrame", "PostLateUpdate.FinishFrameRendering",
            "Inl_UniversalRenderPipeline.RenderSingleCameraInternal", "Culling", "CullScriptable", "Inl_RenderCameraStack", "UpdateRendererBoundingVolumes",
            "PostLateUpdate.UpdateAllRenderers", "PostLateUpdate.UpdateAllSkinnedMeshes", "MeshSkinning.Update", "GC.Collect", "GC.Alloc",
            "NavMeshManager", "AI.NavMeshUpdate", "PreUpdate.AIUpdatePostScript", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate",
            "FixedUpdate.ScriptRunBehaviourFixedUpdate", "FixedUpdate.PhysicsFixedUpdate", "Shader.CreateGPUProgram", "CreateGPUProgram", "Loading.ReadObject",
            "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForGfxCommandsFromMainThread", "PostLateUpdate.UpdateCustomRenderTextures", "ParticleSystem.Update",
            "UGUI.Rendering.UpdateBatches", "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch", "Layout", "PostLateUpdate.PlayerUpdateCanvases",
            "TransformChangedDispatch", "Audio.Update", "PreLateUpdate.ParticleSystemBeginUpdateAll", "LightProbes", "Camera.Render",
            "GPUResidentDrawer", "RenderLoop.DrawSRPBatcher", "Shadows.Draw", "ShadowCaster", "DrawOpaqueObjects", "RenderLoop.ScheduleDraw" };
        List<(string nome, Recorder r)> marc; double[] soma, maxMs; int quadrosMarc; float fimMarc = -1f;

        /// <summary>Liga a medição por marcador por <paramref name="segundos"/> (editor ou build de desenvolvimento).</summary>
        public static void MedirMarcadores(float segundos)
        {
            var d = FindAnyObjectByType<DiagnosticoDesempenho>();
            if (d == null) { var go = new GameObject("DiagnosticoDesempenho") { hideFlags = HideFlags.HideAndDontSave }; DontDestroyOnLoad(go); d = go.AddComponent<DiagnosticoDesempenho>(); }
            d.LigarMarcadores(segundos);
        }

        void LigarMarcadores(float segundos)
        {
            var d = this;
            var nomes = new List<string>(); Sampler.GetNames(nomes);
            var motor = new HashSet<string>(MOTOR);
            d.marc = new List<(string, Recorder)>();
            foreach (var n in nomes)
            {
                if (!(n.StartsWith("PV.", System.StringComparison.Ordinal) || n.EndsWith("()") || n.Contains("() [") || motor.Contains(n))) continue;
                var r = Recorder.Get(n); if (r == null || !r.isValid) continue;
                r.FilterToCurrentThread(); r.enabled = true; d.marc.Add((n, r));
            }
            d.soma = new double[d.marc.Count]; d.maxMs = new double[d.marc.Count]; d.quadrosMarc = 0; d.fimMarc = Time.realtimeSinceStartup + segundos;
        }

        void ColherMarcadores()
        {
            if (marc == null) return;
            for (int i = 0; i < marc.Count; i++) { double ms = marc[i].r.elapsedNanoseconds / 1e6; soma[i] += ms; if (ms > maxMs[i]) maxMs[i] = ms; }
            quadrosMarc++;
            if (Time.realtimeSinceStartup < fimMarc) return;
            var ordem = new List<int>(); for (int i = 0; i < marc.Count; i++) if (soma[i] > 0) ordem.Add(i);
            ordem.Sort((a, b) => soma[b].CompareTo(soma[a]));
            var sb = new StringBuilder();
            sb.AppendLine($"Marcadores na thread principal, {quadrosMarc} quadros, {System.DateTime.Now:dd/MM HH:mm:ss} (ms médio por quadro | pior quadro ms)");
            for (int k = 0; k < Mathf.Min(90, ordem.Count); k++) { int i = ordem[k]; sb.AppendLine($"{soma[i] / quadrosMarc,8:F2} | {maxMs[i],8:F1} | {marc[i].nome}"); }
            var saida = Application.isEditor ? Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "desempenho_marcadores.txt") : Path.Combine(Path.GetDirectoryName(arquivo) ?? ".", "desempenho_marcadores.txt");
            try { File.WriteAllText(saida, sb.ToString()); } catch { }
            foreach (var m in marc) m.r.enabled = false;
            marc = null;
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= AoTrocarCena; SceneManager.sceneLoaded -= AoCarregarCena;
            rDraw.Dispose(); rBatch.Dispose(); rSetPass.Dispose(); rTri.Dispose(); rTexMem.Dispose(); rMeshMem.Dispose(); rGfx.Dispose(); rTotal.Dispose(); rGc.Dispose();
        }
    }
}
