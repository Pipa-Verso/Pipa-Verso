using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Capa de barbeiro APROVADA no Blender (06/10/2026): o tecido foi simulado lá (colisão com o corpo e a cadeira,
    /// a barra mexendo com os pés balançando) e gravado quadro a quadro em Resources/capa_barbearia.bytes
    /// (tools/animacao/exportar_barbearia_unity.py). Aqui ele é tocado em sincronia com pose_cadeira_sentado e no
    /// mesmo referencial (ponto "cena" da cadeira), ancorado na base do pescoço real do avatar.
    ///
    /// 20/10/2026 — avatar do catálogo próprio (Genies não é mais usado): a gravação foi feita sobre o corpo e a roupa do
    /// Genies antigo, e a calça/bota do avatar atual atravessavam a barra (até 47 mm na canela, dedos furando o pano).
    /// Agora, ao vestir, a capa é AJUSTADA ao corpo VESTIDO de verdade, uma vez para os 120 quadros do laço:
    ///  1) a pose sentada é aplicada nos ossos quadro a quadro (mesma conta da PoseCalculadaGenies) e a malha deformada do
    ///     corpo + roupas (o que o jogo desenha) é lida com BakeMesh; os ossos voltam como estavam;
    ///  2) numa thread separada: cada vértice da capa dentro da malha (ou a menos de 6 mm) sai pela normal do triângulo
    ///     mais perto; pontas do corpo (canela, pé, dedos) que passam ENTRE os vértices do pano empurram o triângulo do
    ///     pano; o deslocamento é alisado na região mexida (+8 anéis) e nenhuma aresta estica mais que 1,2x; repete 12 vezes.
    ///     A gola (neoprene) faz o mesmo com 4,5 mm. Protótipo idêntico medido no Blender (tools/barbearia/blender/
    ///     empurrao_malha.py + t_final.py): 0 vértice dentro e 0 triângulo cruzando a malha em todos os quadros conferidos.
    /// O ajuste fica guardado por roupa (mesmas malhas = reaproveita). Enquanto um quadro não está pronto a capa não aparece.
    /// </summary>
    [DefaultExecutionOrder(21010)]
    public class CapaBarbeiroGravada : MonoBehaviour
    {
        /// <summary>Quadro da pose sentada (0..120, contínuo; o mesmo usado em pose_cadeira_sentado).</summary>
        public float Quadro;

        float[][] quadros;
        int nCapa, nGola, nQuadros;
        int[] triCapa, triGola;
        Mesh malhaCapa, malhaGola;
        Vector3[] vCapa, vGola;
        Renderer rCapa, rGola;
        Vector3 origem;
        Quaternion rot;
        Transform pescocoAvatar;
        float relogio;
        bool avisou;

        // ajuste ao corpo vestido: posições finais por quadro (null = ainda calculando)
        Vector3[][] ajCapa, ajGola;
        Task tarefa;
        CancellationTokenSource cancelar;
        static readonly Dictionary<string, (Vector3[][] capa, Vector3[][] gola)> guardados = new Dictionary<string, (Vector3[][], Vector3[][])>();

        /// <summary>Lê a capa gravada e monta pano e gola. Falso se o arquivo não existir ou for de outra versão.</summary>
        public bool Configurar(Vector3 origemCena, Quaternion rotCena, Transform pescoco, Material pano, Material gola, int camada)
        {
            origem = origemCena; rot = rotCena; pescocoAvatar = pescoco;
            var arquivo = Resources.Load<TextAsset>("capa_barbearia");
            if (arquivo == null) { Debug.LogError("Barbearia: Resources/capa_barbearia.bytes ausente."); return false; }
            using (var r = new BinaryReader(new MemoryStream(arquivo.bytes)))
            {
                var magica = new string(r.ReadChars(4));
                int versao = r.ReadInt32();
                if (magica != "CAPA" || versao != 2) { Debug.LogError("Barbearia: capa_barbearia.bytes com formato inesperado (" + magica + " v" + versao + ")."); return false; }
                nQuadros = r.ReadInt32();
                nCapa = r.ReadInt32(); triCapa = LerInts(r, r.ReadInt32());
                nGola = r.ReadInt32(); triGola = LerInts(r, r.ReadInt32());
                int porQuadro = 3 * (nCapa + nGola + 1);
                quadros = new float[nQuadros][];
                for (int k = 0; k < nQuadros; k++)
                {
                    var q = new float[porQuadro];
                    Buffer.BlockCopy(r.ReadBytes(porQuadro * 4), 0, q, 0, porQuadro * 4);
                    quadros[k] = q;
                }
            }
            gameObject.layer = camada;
            malhaCapa = CriarParte("Pano", nCapa, triCapa, pano, camada, out vCapa, out rCapa);
            malhaGola = CriarParte("Gola", nGola, triGola, gola, camada, out vGola, out rGola);
            try { IniciarAjuste(); }
            catch (Exception e) { Debug.LogWarning("Barbearia: ajuste da capa ao corpo falhou, capa gravada sem ajuste: " + e); ajCapa = null; }
            Aplicar();
            return true;
        }

        static int[] LerInts(BinaryReader r, int n)
        {
            var v = new int[n];
            Buffer.BlockCopy(r.ReadBytes(n * 4), 0, v, 0, n * 4);
            return v;
        }

        Mesh CriarParte(string nome, int n, int[] tri, Material mat, int camada, out Vector3[] verts, out Renderer rend)
        {
            var go = new GameObject(nome);
            go.layer = camada;
            go.transform.SetParent(transform, false);
            verts = new Vector3[n];
            var m = new Mesh { name = "CapaBarbeiro_" + nome };
            m.indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.MarkDynamic();
            m.vertices = verts;
            m.triangles = tri;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            rend = mr;
            return m;
        }

        void LateUpdate()
        {
            if (quadros == null) return;
            Aplicar();
        }

        void OnDestroy()
        {
            cancelar?.Cancel();
        }

        bool Pronto(int k) => Volatile.Read(ref ajCapa[k]) != null && Volatile.Read(ref ajGola[k]) != null;

        Vector3 PescocoGravado(int k)
        {
            var A = quadros[k]; int p = 3 * (nCapa + nGola);
            return new Vector3(A[p], A[p + 1], A[p + 2]);
        }

        /// <summary>Quadro atual (interpolado entre dois gravados), posto no referencial da cadeira e ancorado no pescoço.</summary>
        void Aplicar()
        {
            float q = Mathf.Repeat(Quadro, nQuadros);
            int a = Mathf.FloorToInt(q) % nQuadros, b = (a + 1) % nQuadros;
            float w = q - Mathf.Floor(q);
            float[] A = quadros[a], B = quadros[b];
            var pescocoBlender = Vector3.Lerp(PescocoGravado(a), PescocoGravado(b), w);
            // âncora: a base do pescoço do Blender cai sobre a base do pescoço real do avatar
            var desvio = pescocoAvatar != null ? pescocoAvatar.position - (origem + rot * pescocoBlender) : Vector3.zero;
            transform.SetPositionAndRotation(origem + desvio, rot);
            bool ajustando = ajCapa != null;
            Vector3[] ca = null, cb = null, ga = null, gb = null; float wa = w;
            if (ajustando)
            {
                // quadro pronto mais perto antes (até 2) e depois (até 2): enquanto os ímpares ainda estão sendo calculados,
                // interpola entre os pares (o laço já aparece com a metade dos quadros)
                int ia = -1, ib = -1;
                for (int d = 0; d <= 2 && ia < 0; d++) { int k = (a - d + nQuadros) % nQuadros; if (Pronto(k)) ia = d; }
                for (int d = 1; d <= 3 && ib < 0; d++) { int k = (a + d) % nQuadros; if (Pronto(k)) ib = d; }
                if (ia >= 0 && ib >= 0)
                {
                    int ka = (a - ia + nQuadros) % nQuadros, kb = (a + ib) % nQuadros;
                    ca = Volatile.Read(ref ajCapa[ka]); cb = Volatile.Read(ref ajCapa[kb]);
                    ga = Volatile.Read(ref ajGola[ka]); gb = Volatile.Read(ref ajGola[kb]);
                    wa = (ia + w) / (ia + ib);
                }
            }
            if (ajustando && (ca == null || cb == null || ga == null || gb == null))
            {
                // o ajuste deste trecho ainda está sendo calculado: não mostra pano atravessando o corpo
                rCapa.enabled = rGola.enabled = false;
                return;
            }
            rCapa.enabled = rGola.enabled = true;
            if (ajustando)
            {
                for (int i = 0; i < nCapa; i++) vCapa[i] = Vector3.LerpUnclamped(ca[i], cb[i], wa);
                for (int i = 0; i < nGola; i++) vGola[i] = Vector3.LerpUnclamped(ga[i], gb[i], wa);
            }
            else
            {
                for (int i = 0, j = 0; i < nCapa; i++, j += 3)
                    vCapa[i] = new Vector3(A[j] + (B[j] - A[j]) * w, A[j + 1] + (B[j + 1] - A[j + 1]) * w, A[j + 2] + (B[j + 2] - A[j + 2]) * w);
                for (int i = 0, j = 3 * nCapa; i < nGola; i++, j += 3)
                    vGola[i] = new Vector3(A[j] + (B[j] - A[j]) * w, A[j + 1] + (B[j + 1] - A[j + 1]) * w, A[j + 2] + (B[j + 2] - A[j + 2]) * w);
            }
            malhaCapa.vertices = vCapa; malhaCapa.RecalculateNormals();
            malhaGola.vertices = vGola; malhaGola.RecalculateNormals();
            relogio += Time.deltaTime;
            if (!avisou && relogio > 1f)
            {
                avisou = true;
                Debug.Log($"Barbearia: capa gravada ({nQuadros} q, pano {nCapa} vért) — desvio do pescoço do avatar em relação ao Blender: {desvio.magnitude * 1000f:0.0} mm; ajuste ao corpo vestido: {(ajustando ? "sim" : "não")}");
            }
        }

        // =====================================================================================================
        // Ajuste ao corpo vestido
        // =====================================================================================================

        [Serializable] class DadosPose { public int quadros; public string[] ossos; public float[] rot; public float[] quadril; }

        static readonly string[] PapeisFora = { "cabelo", "boca", "olhoD", "olhoE", "cilios", "sobrancelha", "barba" };

        /// <summary>Malha deformada do corpo vestido (referencial da capa) nos 120 quadros + triângulos e "pontas".</summary>
        class Corpo
        {
            public Vector3[][] v;      // [quadro][vértice]
            public int[] tri;
            public bool[] ponta;       // canela, pé, dedos: podem passar entre os vértices do pano
        }

        void IniciarAjuste()
        {
            var pose = pescocoAvatar != null ? pescocoAvatar.GetComponentInParent<PoseCalculadaGenies>() : null;
            var raiz = pose != null ? pose.transform : (pescocoAvatar != null ? pescocoAvatar.GetComponentInParent<Animator>()?.transform : null);
            if (raiz == null) { Debug.LogWarning("Barbearia: avatar sem raiz para ajustar a capa."); return; }
            var ta = Resources.Load<TextAsset>("pose_cadeira_sentado");
            if (ta == null) { Debug.LogWarning("Barbearia: pose_cadeira_sentado ausente; capa sem ajuste."); return; }
            var d = JsonUtility.FromJson<DadosPose>(ta.text);
            if (d == null || d.quadros != nQuadros) { Debug.LogWarning("Barbearia: pose e capa com quadros diferentes; capa sem ajuste."); return; }

            // renderers que o jogo desenha agora (a peça de cima já saiu: TirarCima desativa as peças velhas)
            var montado = raiz.GetComponentInChildren<AvatarProprio.AvatarMontado>(true);
            var rends = new List<SkinnedMeshRenderer>();
            var chave = new System.Text.StringBuilder();
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
                string papel = null;
                if (montado != null) montado.papeis.TryGetValue(smr, out papel);
                if (papel != null && Array.IndexOf(PapeisFora, papel) >= 0) continue;
                if (papel == null && (smr.name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0 || smr.name.IndexOf("cabelo", StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                rends.Add(smr);
                chave.Append(smr.sharedMesh.GetInstanceID()).Append(',');
            }
            if (rends.Count == 0) return;
            var esc = raiz.lossyScale; chave.Append(esc.x.ToString("0.000")).Append(';');
            foreach (var smr in rends) foreach (var o in smr.bones) if (o != null && o.name.EndsWith("Bind")) { var s = o.localScale; chave.Append(s.x.ToString("0.00")).Append(s.y.ToString("0.00")); }
            string k = chave.ToString();
            ajCapa = new Vector3[nQuadros][]; ajGola = new Vector3[nQuadros][];
            lock (guardados) { if (guardados.TryGetValue(k, out var g)) { ajCapa = g.capa; ajGola = g.gola; return; } }

            var corpo = LerCorpoNasPoses(raiz, d, rends);
            if (corpo == null) { ajCapa = ajGola = null; return; }
            // posições gravadas (referencial da capa) por quadro
            var gravCapa = new Vector3[nQuadros][]; var gravGola = new Vector3[nQuadros][];
            for (int q = 0; q < nQuadros; q++)
            {
                var A = quadros[q]; var c = new Vector3[nCapa]; var gg = new Vector3[nGola];
                for (int i = 0, j = 0; i < nCapa; i++, j += 3) c[i] = new Vector3(A[j], A[j + 1], A[j + 2]);
                for (int i = 0, j = 3 * nCapa; i < nGola; i++, j += 3) gg[i] = new Vector3(A[j], A[j + 1], A[j + 2]);
                gravCapa[q] = c; gravGola[q] = gg;
            }
            var arCapa = Arestas(triCapa); var arGola = Arestas(triGola);
            var pescocos = new Vector3[nQuadros]; for (int q = 0; q < nQuadros; q++) pescocos[q] = PescocoGravado(q);
            var resCapa = ajCapa; var resGola = ajGola; var tc = triCapa; var tg = triGola; int nq = nQuadros;
            int inicio = Mathf.FloorToInt(Mathf.Repeat(Quadro, nQuadros));
            cancelar = new CancellationTokenSource(); var tok = cancelar.Token;
            float t0 = Time.realtimeSinceStartup;
            tarefa = Task.Run(() =>
            {
                // primeiro os quadros PARES a partir do atual (a capa aparece com metade do trabalho), depois os ímpares; em paralelo,
                // na ordem da lista (sem dividir em blocos)
                var ordem = new List<int>(nq);
                for (int i = 0; i < nq; i++) { int q = (inicio + i) % nq; if (q % 2 == 0) ordem.Add(q); }
                for (int i = 0; i < nq; i++) { int q = (inicio + i) % nq; if (q % 2 == 1) ordem.Add(q); }
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(ordem, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { CancellationToken = tok, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) }, q =>
                {
                    var aj = new CapaAjusteCorpo(corpo.v[q], corpo.tri, corpo.ponta);
                    var gola = aj.Liso(gravGola[q], tg, arGola, CapaAjusteCorpo.FOLGA_GOLA, false, 6, 4, 0.5f, pescocos[q]);
                    var pano = aj.Liso(gravCapa[q], tc, arCapa, CapaAjusteCorpo.FOLGA, true, 12, 8, 0.6f, pescocos[q]);
                    Volatile.Write(ref resGola[q], gola); Volatile.Write(ref resCapa[q], pano);
                });
            }, tok);
            var cronometro = System.Diagnostics.Stopwatch.StartNew();
            tarefa.ContinueWith(t =>
            {
                if (t.IsFaulted) Debug.LogWarning("Barbearia: ajuste da capa falhou: " + t.Exception);
                else if (!t.IsCanceled)
                {
                    lock (guardados) guardados[k] = (resCapa, resGola);
                    Debug.Log($"Barbearia: capa ajustada ao corpo vestido nos {nq} quadros em {cronometro.ElapsedMilliseconds / 1000f:0.0} s");
                }
            });
            Debug.Log($"Barbearia: capa sendo ajustada ao corpo vestido ({rends.Count} malhas, {corpo.v[0].Length} vért, leitura das poses {(Time.realtimeSinceStartup - t0) * 1000f:0} ms)");
        }

        /// <summary>
        /// Aplica a pose sentada nos ossos (como a PoseCalculadaGenies: quadril na posição gravada, rotação de mundo =
        /// rot * D * repouso), lê a malha deformada de cada quadro e devolve os ossos como estavam.
        /// </summary>
        Corpo LerCorpoNasPoses(Transform raiz, DadosPose d, List<SkinnedMeshRenderer> rends)
        {
            int nOs = d.ossos.Length;
            var repouso = MedirRepouso(raiz);
            var alvo = new Transform[nOs]; var rep = new Quaternion[nOs];
            var porNome = new Dictionary<string, Transform>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
            for (int i = 0; i < nOs; i++)
            {
                porNome.TryGetValue(d.ossos[i], out alvo[i]);
                if (alvo[i] == null || !Repouso(raiz, repouso, alvo[i], out rep[i])) alvo[i] = null;
            }
            if (alvo[0] == null) return null;
            // estado atual dos ossos (volta no fim)
            var guardaP = new Vector3[nOs]; var guardaR = new Quaternion[nOs];
            for (int i = 0; i < nOs; i++) if (alvo[i] != null) { guardaP[i] = alvo[i].localPosition; guardaR[i] = alvo[i].localRotation; }
            // malha: triângulos e pontas (osso dominante de cada vértice)
            var tri = new List<int>(); var ponta = new List<bool>(); int nV = 0;
            var baked = new Mesh();
            foreach (var smr in rends)
            {
                var m = smr.sharedMesh; var t = m.triangles; var bw = m.boneWeights; var ossos = smr.bones;
                for (int i = 0; i < t.Length; i++) tri.Add(t[i] + nV);
                for (int i = 0; i < m.vertexCount; i++)
                {
                    int bi = 0; float wmax = -1f;
                    if (bw != null && bw.Length == m.vertexCount)
                    {
                        var b = bw[i];
                        if (b.weight0 > wmax) { wmax = b.weight0; bi = b.boneIndex0; }
                        if (b.weight1 > wmax) { wmax = b.weight1; bi = b.boneIndex1; }
                        if (b.weight2 > wmax) { wmax = b.weight2; bi = b.boneIndex2; }
                        if (b.weight3 > wmax) { wmax = b.weight3; bi = b.boneIndex3; }
                    }
                    string n = bi >= 0 && bi < ossos.Length && ossos[bi] != null ? ossos[bi].name : "";
                    ponta.Add(EhPonta(n));
                }
                nV += m.vertexCount;
            }
            var v = new Vector3[nQuadros][];
            try
            {
                for (int q = 0; q < nQuadros; q++)
                {
                    // pose do quadro q (mesma conta da PoseCalculadaGenies, sem peso/mistura)
                    alvo[0].position = origem + rot * new Vector3(d.quadril[3 * q], d.quadril[3 * q + 1], d.quadril[3 * q + 2]);
                    for (int i = 0; i < nOs; i++)
                    {
                        if (alvo[i] == null) continue;
                        int o = 4 * (q * nOs + i);
                        alvo[i].rotation = rot * new Quaternion(d.rot[o], d.rot[o + 1], d.rot[o + 2], d.rot[o + 3]) * rep[i];
                    }
                    // referencial da capa neste quadro (âncora no pescoço, igual ao Aplicar)
                    var desvio = pescocoAvatar.position - (origem + rot * PescocoGravado(q));
                    var paraCapa = Matrix4x4.TRS(origem + desvio, rot, Vector3.one).inverse;
                    var vq = new Vector3[nV]; int b0 = 0;
                    foreach (var smr in rends)
                    {
                        smr.BakeMesh(baked, true);
                        var vs = baked.vertices;
                        var M = paraCapa * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        for (int i = 0; i < vs.Length && b0 + i < nV; i++) vq[b0 + i] = M.MultiplyPoint3x4(vs[i]);
                        b0 += smr.sharedMesh.vertexCount;
                    }
                    v[q] = vq;
                }
            }
            finally
            {
                for (int i = nOs - 1; i >= 0; i--) if (alvo[i] != null) { alvo[i].localPosition = guardaP[i]; alvo[i].localRotation = guardaR[i]; }
                Destroy(baked);
            }
            return new Corpo { v = v, tri = tri.ToArray(), ponta = ponta.ToArray() };
        }

        static bool EhPonta(string n)
        {
            if (n.Contains("UpLeg")) return false;
            return n.Contains("Leg") || n.Contains("Foot") || n.Contains("Toe") || n.Contains("Thumb") || n.Contains("Index")
                   || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Pinky");
        }

        // ---- repouso: cópia exata de PoseCalculadaGenies.MedirRepouso/Repouso
        static Dictionary<Transform, Quaternion> MedirRepouso(Transform raiz)
        {
            var r = new Dictionary<Transform, Quaternion>();
            var inv = Quaternion.Inverse(raiz.rotation);
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bp = smr.sharedMesh.bindposes; var ossos = smr.bones;
                var smrRaiz = inv * smr.transform.rotation;
                for (int i = 0; i < ossos.Length && i < bp.Length; i++)
                {
                    if (ossos[i] == null || r.ContainsKey(ossos[i])) continue;
                    r[ossos[i]] = smrRaiz * bp[i].inverse.rotation;
                }
            }
            return r;
        }

        static bool Repouso(Transform raiz, Dictionary<Transform, Quaternion> repousoRaiz, Transform osso, out Quaternion r)
        {
            if (repousoRaiz.TryGetValue(osso, out r)) return true;
            var localRepouso = new Dictionary<string, Quaternion>();
            var an = raiz.GetComponentInChildren<Animator>(true);
            if (an != null && an.avatar != null)
                foreach (var b in an.avatar.humanDescription.skeleton) localRepouso[b.name] = b.rotation;
            Quaternion Local(Transform t) => localRepouso.TryGetValue(t.name, out var q) ? q : t.localRotation;
            var fila = new Queue<(Transform t, Quaternion caminho)>();
            foreach (Transform c in osso) fila.Enqueue((c, Local(c)));
            while (fila.Count > 0)
            {
                var (t, q) = fila.Dequeue();
                if (repousoRaiz.TryGetValue(t, out var rb)) { r = rb * Quaternion.Inverse(q); return true; }
                foreach (Transform c in t) fila.Enqueue((c, q * Local(c)));
            }
            return false;
        }

        static int[] Arestas(int[] tri)
        {
            var s = new HashSet<long>();
            for (int i = 0; i < tri.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = tri[i + e], b = tri[i + (e + 1) % 3];
                    if (a > b) { var x = a; a = b; b = x; }
                    s.Add(((long)a << 32) | (uint)b);
                }
            var r = new int[s.Count * 2]; int k = 0;
            foreach (var x in s) { r[k++] = (int)(x >> 32); r[k++] = (int)(x & 0xffffffff); }
            return r;
        }
    }
}
