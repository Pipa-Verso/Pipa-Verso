using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 04/11/2026 (plano de otimização, agente F "memoria-ram"): fotografia da memória do jogo, por tipo de objeto, para achar
    /// desperdício (duplicatas, caches que nunca soltam, malhas/texturas legíveis na CPU sem precisar, áudio descomprimido) e o que
    /// continua vivo depois de voltar ao menu leve.
    /// Grava <c>memoria_&lt;rótulo&gt;.txt</c> ao lado do executável (no editor, na pasta do projeto). Funciona no Release:
    /// quando o <see cref="Profiler.GetRuntimeMemorySizeLong"/> devolve 0, o tamanho é estimado pelo formato (textura), pelos
    /// vetores de vértices/índices (malha) e pelas amostras (áudio).
    /// </summary>
    public static class MemoriaRelatorio
    {
        const int TOP = 25;

        static ProfilerRecorder rSis, rTot, rRes, rGc, rGfx, rTex, rMalha, rAudio;
        static bool ligados;

        /// <summary>Liga os contadores de memória (precisam de um quadro para ter valor).</summary>
        public static void Ligar()
        {
            if (ligados) return;
            ligados = true;
            rSis = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            rTot = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            rRes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Reserved Memory");
            rGc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
            rGfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            rTex = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
            rMalha = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Mesh Memory");
            rAudio = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Audio Used Memory");
        }

        static string Mb(long b) => (b / (1024.0 * 1024.0)).ToString("F1");

        // ------------------------------------------------ 05/11/2026 (agente H, RAM do menu depois do reinício)
        // O "System Used Memory" do percurso é a memória do PROCESSO; o "Total Used" é só o que a Unity aloca e rastreia. A diferença
        // é memória que os alocadores nativos da Unity reservaram e não devolveram (blocos TLSF, alocadores lineares de job que só
        // crescem), o heap do IL2CPP/Mono (o GC Boehm nunca devolve) e o driver de vídeo. Estas leituras separam cada parte.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct ContadoresProcesso
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage,
                QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage;
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")]
        static extern bool GetProcessMemoryInfo(IntPtr processo, ref ContadoresProcesso c, uint tamanho);
#endif

        /// <summary>
        /// Memória do processo segundo o Windows: <paramref name="privada"/> = commit privado (o que o Gerenciador de Tarefas mostra
        /// em "Memória"), <paramref name="residente"/> = working set, <paramref name="pico"/> = pico do working set. -1 fora do Windows.
        /// </summary>
        /// <example><code>MemoriaRelatorio.Processo(out var priv, out var ws, out var pico);</code></example>
        public static void Processo(out long privada, out long residente, out long pico)
        {
            privada = residente = pico = -1;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                var c = new ContadoresProcesso { cb = (uint)System.Runtime.InteropServices.Marshal.SizeOf<ContadoresProcesso>() };
                if (GetProcessMemoryInfo(GetCurrentProcess(), ref c, c.cb))
                { privada = (long)c.PrivateUsage.ToUInt64(); residente = (long)c.WorkingSetSize.ToUInt64(); pico = (long)c.PeakWorkingSetSize.ToUInt64(); }
            }
            catch { }
#endif
        }

        /// <summary>Cabeçalho das colunas de <see cref="Resumo"/>.</summary>
        public const string CabecalhoResumo = "processo privada/residente/pico MB | Unity alocado MB | Unity reservado MB (livre dentro) | heap gerenciado MB (usado) | texturas MB | não rastreado MB (privada − reservado − heap)";

        /// <summary>
        /// Uma linha barata (sem percorrer objetos) com a memória separada por dono: processo, alocadores nativos (alocado x
        /// reservado), heap gerenciado (IL2CPP/Mono) e texturas. "não rastreado" = o que nem a Unity nem o GC contam (driver de vídeo,
        /// pilhas de thread, DLLs nativas).
        /// </summary>
        /// <example><code>Debug.Log("[Memoria] " + MemoriaRelatorio.Resumo());</code></example>
        public static string Resumo()
        {
            Processo(out long priv, out long ws, out long pico);
            long aloc = Profiler.GetTotalAllocatedMemoryLong(), res = Profiler.GetTotalReservedMemoryLong(), livre = Profiler.GetTotalUnusedReservedMemoryLong();
            long heap = Profiler.GetMonoHeapSizeLong(), usado = Profiler.GetMonoUsedSizeLong();
            string F(long b) => b < 0 ? "-" : (b / (1024.0 * 1024.0)).ToString("F0");
            return $"{F(priv)}/{F(ws)}/{F(pico)} | {F(aloc)} | {F(res)} ({F(livre)}) | {F(heap)} ({F(usado)}) | {F((long)Texture.totalTextureMemory)} | {(priv < 0 ? "-" : F(priv - res - heap))}";
        }
        static string Ct(ProfilerRecorder r) => r.Valid ? Mb(r.LastValue) : "-";

        class Grupo { public int n; public long bytes, legivel; public int nLegivel; public readonly List<(long b, string nome)> itens = new List<(long, string)>(); }

        /// <summary>Tamanho (bytes) de uma textura na GPU (todas as mips) + a cópia na CPU quando legível.</summary>
        public static long BytesTextura(Texture t, out bool legivel)
        {
            legivel = false;
            if (t == null) return 0;
            long rt = Profiler.GetRuntimeMemorySizeLong(t);
            try { legivel = t.isReadable; } catch { }
            if (rt > 0) return rt;
            long s = 0;
            try
            {
                var f = t.graphicsFormat;
                int w = t.width, h = t.height, mips = Mathf.Max(1, t.mipmapCount);
                int fatias = t is Cubemap ? 6 : t is Texture2DArray a ? a.depth : t is Texture3D t3 ? t3.depth : 1;
                for (int m = 0; m < mips; m++) { s += (long)GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, w >> m), Mathf.Max(1, h >> m), f); }
                s *= fatias;
                if (t is RenderTexture r && r.depth > 0) s += (long)w * h * 4;
            }
            catch { }
            return legivel ? s * 2 : s;
        }

        /// <summary>Tamanho (bytes) de uma malha: vértices + índices (× 2 quando legível: cópia na CPU).</summary>
        public static long BytesMalha(Mesh m, out bool legivel)
        {
            legivel = false;
            if (m == null) return 0;
            long rt = Profiler.GetRuntimeMemorySizeLong(m);
            try { legivel = m.isReadable; } catch { }
            if (rt > 0) return rt;
            long s = 0;
            try
            {
                int nv = m.vertexCount;
                for (int i = 0; i < m.vertexBufferCount; i++) s += (long)m.GetVertexBufferStride(i) * nv;
                long ni = 0;
                for (int i = 0; i < m.subMeshCount; i++) ni += m.GetIndexCount(i);
                s += ni * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
                s += (long)m.blendShapeCount * nv * 36;   // posição/normal/tangente por forma (estimativa)
                if (m.bindposeCount > 0) s += (long)nv * 32;   // pesos de ossos (estimativa)
            }
            catch { }
            return legivel ? s * 2 : s;
        }

        static long BytesAudio(AudioClip c)
        {
            long rt = Profiler.GetRuntimeMemorySizeLong(c);
            if (rt > 0) return rt;
            if (c.loadType == AudioClipLoadType.DecompressOnLoad) return (long)c.samples * c.channels * 2;
            return 0;
        }

        static void Somar(Dictionary<string, Grupo> g, string tipo, long b, bool legivel, string nome)
        {
            if (!g.TryGetValue(tipo, out var x)) g[tipo] = x = new Grupo();
            x.n++; x.bytes += b;
            if (legivel) { x.nLegivel++; x.legivel += b / 2; }
            x.itens.Add((b, nome));
        }

        /// <summary>
        /// 07/11/2026 (agente QQ; perfil mínimo da b6: 350 MB de textura SEM streaming de mip na cidade): as Texture2D vivas que não fazem
        /// streaming, somadas por origem (prefixo do nome / tipo) e as maiores — para saber o que cortar ou pôr no streaming (UI fica: LEI).
        /// </summary>
        static void SemStreaming(StringBuilder sb)
        {
            var por = new Dictionary<string, (int n, long b)>(); var maiores = new List<(long b, string nome)>(); long tot = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (t == null || t.streamingMipmaps) continue;
                long b = BytesTextura(t, out _); if (b <= 0) continue;
                tot += b;
                string k = t.mipmapCount <= 1 ? "sem mip (criada em código, UI, dado)" : t.isReadable ? "legível" : "com mip, sem streaming";
                var n = t.name ?? ""; int c = n.IndexOfAny(new[] { '_', ' ', '.', '-' });
                string pre = c > 0 ? n.Substring(0, c) : n;
                por.TryGetValue(k + " | " + pre, out var x); por[k + " | " + pre] = (x.n + 1, x.b + b);
                maiores.Add((b, $"{n} {t.width}x{t.height} {t.graphicsFormat} mips {t.mipmapCount}"));
            }
            sb.AppendLine();
            sb.AppendLine($"Texture2D SEM streaming de mip: {Mb(tot)} MB — por tipo | prefixo do nome (≥ 2 MB):");
            var l = new List<KeyValuePair<string, (int n, long b)>>(por); l.Sort((a, b) => b.Value.b.CompareTo(a.Value.b));
            foreach (var kv in l) if (kv.Value.b >= 2L * 1024 * 1024) sb.AppendLine($"  {Mb(kv.Value.b)} MB  ×{kv.Value.n}  {kv.Key}");
            maiores.Sort((a, b) => b.b.CompareTo(a.b));
            sb.AppendLine("  maiores sem streaming:");
            for (int i = 0; i < maiores.Count && i < 20; i++) sb.AppendLine($"    {Mb(maiores[i].b)}  {maiores[i].nome}");
        }

        /// <summary>Monta o relatório (texto). <paramref name="detalhe"/>: lista os maiores de cada tipo.</summary>
        public static string Montar(string rotulo, bool detalhe = true)
        {
            Ligar();
            var sb = new StringBuilder();
            sb.AppendLine($"Pipa Verse — memória '{rotulo}', {DateTime.Now:dd/MM/yyyy HH:mm:ss}, cena {SceneManager.GetActiveScene().name}, t={Time.realtimeSinceStartup:F0} s, editor {Application.isEditor}");
            sb.AppendLine($"contadores MB: System Used {Ct(rSis)} | Total Used {Ct(rTot)} | Total Reserved {Ct(rRes)} | GC Used {Ct(rGc)} | Gfx Used {Ct(rGfx)} | Texture {Ct(rTex)} | Mesh {Ct(rMalha)} | Audio {Ct(rAudio)}");
            sb.AppendLine("resumo: " + CabecalhoResumo);
            sb.AppendLine("resumo: " + Resumo());
            sb.AppendLine($"Profiler: alocado {Mb(Profiler.GetTotalAllocatedMemoryLong())} | reservado {Mb(Profiler.GetTotalReservedMemoryLong())} | mono heap {Mb(Profiler.GetMonoHeapSizeLong())} usado {Mb(Profiler.GetMonoUsedSizeLong())} | gráficos (driver) {Mb(Profiler.GetAllocatedMemoryForGraphicsDriver())} | Texture.totalTextureMemory {Mb((long)Texture.totalTextureMemory)} | GC.GetTotalMemory {Mb(GC.GetTotalMemory(false))}");

            var g = new Dictionary<string, Grupo>();
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture>())
            {
                long b = BytesTextura(t, out bool leg);
                string extra = t is RenderTexture ? " [RT]" : "";
                Somar(g, t.GetType().Name, b, leg, $"{t.name}{extra} {t.width}x{t.height} {t.graphicsFormat}{(leg ? " LEGÍVEL" : "")}{(t.hideFlags != 0 ? " hf=" + t.hideFlags : "")}");
            }
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long b = BytesMalha(m, out bool leg);
                Somar(g, "Mesh", b, leg, $"{m.name} v{m.vertexCount}{(leg ? " LEGÍVEL" : "")}");
            }
            foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>())
                Somar(g, "AudioClip", BytesAudio(c), false, $"{c.name} {c.length:F1}s {c.loadType} {c.frequency}Hz×{c.channels}");
            foreach (var c in Resources.FindObjectsOfTypeAll<AnimationClip>())
                Somar(g, "AnimationClip", Profiler.GetRuntimeMemorySizeLong(c), false, c.name);
            foreach (var c in Resources.FindObjectsOfTypeAll<Material>())
                Somar(g, "Material", Profiler.GetRuntimeMemorySizeLong(c), false, c.name);
            foreach (var c in Resources.FindObjectsOfTypeAll<TextAsset>())
                Somar(g, "TextAsset", Math.Max(Profiler.GetRuntimeMemorySizeLong(c), c.dataSize), false, c.name);
            foreach (var c in Resources.FindObjectsOfTypeAll<Shader>())
                Somar(g, "Shader", Profiler.GetRuntimeMemorySizeLong(c), false, c.name);
            foreach (var c in Resources.FindObjectsOfTypeAll<ScriptableObject>())
                Somar(g, "ScriptableObject:" + c.GetType().Name, Profiler.GetRuntimeMemorySizeLong(c), false, c.name);
            Somar(g, "GameObject", 0, false, null); g["GameObject"].n = Resources.FindObjectsOfTypeAll<GameObject>().Length - 1;
            g["GameObject"].itens.Clear();

            sb.AppendLine();
            sb.AppendLine("tipo | qtd | MB | legíveis (qtd / MB da cópia na CPU)");
            var ordem = new List<KeyValuePair<string, Grupo>>(g);
            ordem.Sort((a, b) => b.Value.bytes.CompareTo(a.Value.bytes));
            foreach (var kv in ordem)
                if (kv.Value.bytes > 256 * 1024 || kv.Key == "GameObject" || !kv.Key.StartsWith("ScriptableObject:"))
                    sb.AppendLine($"{kv.Key} | {kv.Value.n} | {Mb(kv.Value.bytes)} | {kv.Value.nLegivel} / {Mb(kv.Value.legivel)}");

            // duplicatas: mesmo nome e tamanho (texturas e malhas carregadas duas vezes)
            sb.AppendLine();
            sb.AppendLine("duplicatas (mesmo tipo, nome e tamanho, ≥ 0,5 MB somados nas cópias extras):");
            foreach (var kv in ordem)
            {
                if (kv.Key != "Texture2D" && kv.Key != "Mesh" && kv.Key != "AudioClip") continue;
                var cont = new Dictionary<string, (int n, long b)>();
                foreach (var it in kv.Value.itens) { var k = it.nome + "|" + it.b; cont.TryGetValue(k, out var x); cont[k] = (x.n + 1, it.b); }
                var dup = new List<(long extra, string nome, int n)>();
                long tot = 0;
                foreach (var d in cont) if (d.Value.n > 1) { long e = d.Value.b * (d.Value.n - 1); tot += e; dup.Add((e, d.Key.Substring(0, d.Key.LastIndexOf('|')), d.Value.n)); }
                dup.Sort((a, b) => b.extra.CompareTo(a.extra));
                sb.AppendLine($"  {kv.Key}: {Mb(tot)} MB em cópias extras");
                for (int i = 0; i < dup.Count && i < 12; i++) if (dup[i].extra >= 512 * 1024) sb.AppendLine($"    {Mb(dup[i].extra)} MB  ×{dup[i].n}  {dup[i].nome}");
            }

            if (detalhe)
                foreach (var kv in ordem)
                {
                    if (kv.Value.itens.Count == 0 || kv.Value.bytes < 4L * 1024 * 1024) continue;
                    sb.AppendLine();
                    sb.AppendLine($"maiores {kv.Key}:");
                    var l = kv.Value.itens; l.Sort((a, b) => b.b.CompareTo(a.b));
                    for (int i = 0; i < l.Count && i < TOP; i++) sb.AppendLine($"  {Mb(l[i].b)}  {l[i].nome}");
                }

            SemStreaming(sb);
            Avatar(sb);
            Persistentes(sb);
            Prefabs(sb);
            Estaticos(sb);
            return sb.ToString();
        }

        /// <summary>
        /// 05/11/2026 (agente T, RAM dos avatares): de onde vêm as texturas de avatar vivas — tingidas do TingirRoupas, peças do catálogo
        /// carregadas (Reelo Wear x Genies, alta x baixa) e quanto delas não está em nenhum renderer de avatar, ícones do catálogo e as
        /// RenderTextures das prévias (loja, criação, oficina, ícones). Só lê o que já está na memória (não carrega nada).
        /// </summary>
        static void Avatar(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("avatar (texturas por origem, agente T 05/11):");
            try
            {
                sb.AppendLine("  TingirRoupas: " + PipaVerse.Avatares.TingirRoupas.Diagnostico());
                Debug.Log("[Memoria] avatar: " + PipaVerse.Avatares.TingirRoupas.Diagnostico());
                // texturas em algum renderer vivo de avatar/prévia (SkinnedMeshRenderer: avatares; MeshRenderer só na camada da vitrine)
                var emRenderer = new HashSet<Texture>();
                var ids = new List<int>();
                void DoMaterial(Material m, HashSet<Texture> em)
                {
                    if (m == null) return;
                    m.GetTexturePropertyNameIDs(ids);
                    foreach (var id in ids) { var t = m.GetTexture(id); if (t != null) em.Add(t); }
                }
                foreach (var r in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>())
                    if (r != null && r.gameObject.scene.IsValid()) foreach (var m in r.sharedMaterials) DoMaterial(m, emRenderer);
                int camadaVitrine = PipaVerse.Demo.VitrinePrevia.Camada;
                foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                    if (r != null && r.gameObject.layer == camadaVitrine && r.gameObject.scene.IsValid()) foreach (var m in r.sharedMaterials) DoMaterial(m, emRenderer);
                // peças do catálogo carregadas (objetos PecaAvatar na memória), por grupo
                var grupos = new SortedDictionary<string, (int pecas, HashSet<Texture> tex)>();
                foreach (var p in Resources.FindObjectsOfTypeAll<PipaVerse.AvatarProprio.PecaAvatar>())
                {
                    if (p == null) continue;
                    string g = (p.name.StartsWith("ReeloWear") ? "Reelo Wear" : p.tipo == PipaVerse.AvatarProprio.TipoPeca.Base ? "corpo base" : "Genies " + p.tipo) + (PipaVerse.AvatarProprio.CatalogoAvatar.DoBaixo(p) ? " (qualidade baixa)" : "");
                    if (!grupos.TryGetValue(g, out var x)) x = (0, new HashSet<Texture>());
                    x.pecas++;
                    foreach (var lista in new[] { p.partes, p.partesMasculino })
                        if (lista != null) foreach (var pa in lista) if (pa != null) DoMaterial(pa.material, x.tex);
                    grupos[g] = x;
                }
                long totPeca = 0, totFora = 0;
                foreach (var kv in grupos)
                {
                    long b = 0, fora = 0; int nFora = 0;
                    foreach (var t in kv.Value.tex)
                    {
                        long tb = BytesTextura(t, out _);
                        b += tb;
                        if (!emRenderer.Contains(t)) { fora += tb; nFora++; }
                    }
                    totPeca += b; totFora += fora;
                    sb.AppendLine($"  peças {kv.Key}: {kv.Value.pecas} peças, {kv.Value.tex.Count} texturas {Mb(b)} MB | fora de qualquer renderer de avatar: {nFora} texturas {Mb(fora)} MB");
                }
                sb.AppendLine($"  peças (todas): {Mb(totPeca)} MB, fora de renderer {Mb(totFora)} MB (longe = material original no NPC; aqui entram as peças só guardadas)");
                // ícones do catálogo (referência direta das entradas)
                var icones = new HashSet<Texture>();
                foreach (var c in Resources.FindObjectsOfTypeAll<PipaVerse.AvatarProprio.CatalogoAvatar>())
                    if (c != null) foreach (var e in c.entradas) if (e != null && e.icone != null) icones.Add(e.icone);
                long bi = 0; foreach (var t in icones) bi += BytesTextura(t, out _);
                sb.AppendLine($"  ícones do catálogo: {icones.Count} texturas {Mb(bi)} MB");
                // prévias (RenderTexture)
                long brt = 0; int nrt = 0, nIcone = 0; long bIcone = 0;
                foreach (var rt in Resources.FindObjectsOfTypeAll<RenderTexture>())
                {
                    if (rt == null || rt.name == null) continue;
                    bool previa = rt.name == "vitrine_grande" || rt.name == "criacao_genies_previa" || rt.name == "criacao_previa" || rt.name == "oficina_previa" || rt.name == "icone_msaa_desenho" || rt.name == "retrato_jogador";
                    bool icone = rt.name.StartsWith("icone_") && !previa;
                    if (!previa && !icone) continue;
                    long b = rt.IsCreated() ? BytesTextura(rt, out _) : 0;
                    if (icone) { nIcone++; bIcone += b; continue; }
                    brt += b; nrt++;
                    sb.AppendLine($"  prévia {rt.name} {rt.width}x{rt.height} MSAA {rt.antiAliasing} {(rt.IsCreated() ? "alocada" : "solta")} {Mb(b)} MB");
                }
                sb.AppendLine($"  ícones da loja (RT): {nIcone} {Mb(bIcone)} MB | prévias: {nrt} {Mb(brt)} MB");
            }
            catch (Exception e) { sb.AppendLine("  falhou: " + e.Message); }
        }

        /// <summary>Raízes da cena DontDestroyOnLoad (persistentes entre cenas) com quantos objetos/renderers têm.</summary>
        static void Persistentes(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("persistentes (DontDestroyOnLoad):");
            if (!Application.isPlaying) { sb.AppendLine("  (fora do Play)"); return; }
            var tmp = new GameObject("_sonda_memoria");
            UnityEngine.Object.DontDestroyOnLoad(tmp);
            var cena = tmp.scene;
            foreach (var r in cena.GetRootGameObjects())
            {
                if (r == tmp) continue;
                int n = r.GetComponentsInChildren<Transform>(true).Length;
                int rs = r.GetComponentsInChildren<Renderer>(true).Length;
                sb.AppendLine($"  {r.name} | {n} objetos | {rs} renderers | ativo {r.activeSelf}");
            }
            UnityEngine.Object.Destroy(tmp);
        }

        /// <summary>
        /// 05/11/2026 (agente H): GameObjects que NÃO estão em cena nenhuma (prefabs carregados de Resources/Addressables e guardados
        /// por alguém) — raízes, com quantos filhos e quantos MB de malhas/texturas os renderers deles seguram. No menu depois do
        /// reinício eram ~9 mil GameObjects (no 1º menu, 200): esta lista diz de quem são.
        /// </summary>
        static void Prefabs(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("prefabs/objetos fora de cena vivos (raiz | objetos | malhas MB | texturas MB), ≥ 0,5 MB ou ≥ 50 objetos:");
            var linhas = new List<(long b, string s)>();
            int nRaiz = 0; long totM = 0, totT = 0;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go == null || go.scene.IsValid() || go.transform.parent != null) continue;
                nRaiz++;
                var malhas = new HashSet<Mesh>(); var texs = new HashSet<Texture>();
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) malhas.Add(mf.sharedMesh);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is SkinnedMeshRenderer sk && sk.sharedMesh != null) malhas.Add(sk.sharedMesh);
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t != null) texs.Add(t); }
                    }
                }
                long bm = 0, bt = 0;
                foreach (var m in malhas) bm += BytesMalha(m, out _);
                foreach (var t in texs) bt += BytesTextura(t, out _);
                totM += bm; totT += bt;
                int n = go.GetComponentsInChildren<Transform>(true).Length;
                if (bm + bt >= 512 * 1024 || n >= 50) linhas.Add((bm + bt, $"  {go.name} | {n} | {Mb(bm)} | {Mb(bt)}"));
            }
            linhas.Sort((a, b) => b.b.CompareTo(a.b));
            sb.AppendLine($"  ({nRaiz} raízes; somando, com repetição entre prefabs: malhas {Mb(totM)} MB, texturas {Mb(totT)} MB)");
            for (int i = 0; i < linhas.Count && i < 60; i++) sb.AppendLine(linhas[i].s);
        }

        /// <summary>
        /// Campos estáticos do jogo (Assembly-CSharp) que guardam coleções não vazias ou objetos da Unity vivos: caches que podem
        /// segurar memória depois que a cidade sai.
        /// </summary>
        static void Estaticos(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("campos estáticos com conteúdo (coleções: itens / objetos Unity vivos dentro / MB estimados de texturas+malhas):");
            var linhas = new List<(long b, string s)>();
            Assembly asm = typeof(MemoriaRelatorio).Assembly;
            Type[] tipos;
            try { tipos = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { tipos = Array.FindAll(e.Types, t => t != null); }
            const BindingFlags F = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var t in tipos)
            {
                if (t.IsGenericTypeDefinition) continue;
                FieldInfo[] campos;
                try { campos = t.GetFields(F); } catch { continue; }
                foreach (var c in campos)
                {
                    if (c.IsLiteral) continue;
                    object v;
                    try { v = c.GetValue(null); } catch { continue; }
                    if (v == null) continue;
                    if (v is UnityEngine.Object uo)
                    {
                        if (uo == null) continue;
                        long b = Tam(uo);
                        if (uo is Texture || uo is Mesh || uo is AudioClip) linhas.Add((b, $"  {t.FullName}.{c.Name} = {uo.GetType().Name} '{uo.name}' {Mb(b)} MB"));
                        continue;
                    }
                    if (v is ICollection col && !(v is Array arr && arr.Rank > 1))
                    {
                        int n = col.Count;
                        if (n == 0) continue;
                        int vivos = 0; long b = 0;
                        int lim = 0;
                        foreach (var e in col)
                        {
                            if (++lim > 20000) break;
                            Contar(e, ref vivos, ref b, 0);
                        }
                        if (n >= 50 || vivos > 0) linhas.Add((b, $"  {t.FullName}.{c.Name} | {n} itens | {vivos} objetos vivos | {Mb(b)} MB"));
                    }
                }
            }
            linhas.Sort((a, b) => b.b.CompareTo(a.b));
            foreach (var l in linhas) sb.AppendLine(l.s);
        }

        static long Tam(UnityEngine.Object o)
        {
            if (o is Texture t) return BytesTextura(t, out _);
            if (o is Mesh m) return BytesMalha(m, out _);
            if (o is AudioClip a) return BytesAudio(a);
            return 0;
        }

        static void Contar(object e, ref int vivos, ref long b, int prof)
        {
            if (e == null || prof > 2) return;
            if (e is UnityEngine.Object o) { if (o != null) { vivos++; b += Tam(o); } return; }
            if (e is DictionaryEntry de) { Contar(de.Key, ref vivos, ref b, prof + 1); Contar(de.Value, ref vivos, ref b, prof + 1); return; }
            var tp = e.GetType();
            if (tp.IsPrimitive || e is string) return;
            if (tp.IsGenericType && tp.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            {
                Contar(tp.GetProperty("Key").GetValue(e), ref vivos, ref b, prof + 1);
                Contar(tp.GetProperty("Value").GetValue(e), ref vivos, ref b, prof + 1);
                return;
            }
            if (e is ICollection c) { int k = 0; foreach (var x in c) { if (++k > 64) break; Contar(x, ref vivos, ref b, prof + 1); } return; }
            if (tp.IsClass || (tp.IsValueType && !tp.IsEnum))
                foreach (var f in tp.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (f.FieldType.IsPrimitive) continue;
                    object v; try { v = f.GetValue(e); } catch { continue; }
                    if (v is UnityEngine.Object || v is ICollection) Contar(v, ref vivos, ref b, prof + 1);
                }
        }

        /// <summary>Grava o relatório em <c>memoria_&lt;rótulo&gt;.txt</c> e devolve o caminho.</summary>
        public static string Gravar(string rotulo, bool detalhe = true)
        {
            string texto;
            try { texto = Montar(rotulo, detalhe); }
            catch (Exception e) { texto = "falhou: " + e; }
            var pasta = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? Application.persistentDataPath : Path.GetDirectoryName(Application.dataPath) ?? ".";
            var arq = Path.Combine(pasta, "memoria_" + rotulo + ".txt");
            try { File.WriteAllText(arq, texto); }
            catch { arq = Path.Combine(Application.persistentDataPath, "memoria_" + rotulo + ".txt"); File.WriteAllText(arq, texto); }
            Debug.Log($"[Memoria] relatório '{rotulo}' em {arq}");
            return arq;
        }
    }
}
