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
    /// 21/10/2026: o ajuste começa na ENTRADA da barbearia (<see cref="Preparar"/>, na tela preta da transição) e a capa vestida
    /// ao sentar usa os mesmos quadros: ela aparece de uma vez, já no quadro certo, e não some mais. Se o cálculo falhar, a
    /// capa usa os quadros prontos (ou a gravada sem ajuste) em vez de ficar sumida.
    /// 21/10/2026 (3ª, coordenador: "sem piscar, sem sair do corpo, desde o primeiro quadro em que aparece, sem espera"):
    ///  - a capa fica SEMPRE ligada desde o quadro em que é vestida, sempre com o quadro ajustado exato da pose;
    ///  - os quadros são calculados na ordem em que o laço os mostra, a partir do quadro em que a capa é vestida (12);
    ///    se a capa for vestida antes de o quadro da pose estar pronto, ele é calculado na hora (nunca some);
    ///  - enquanto o laço não está todo pronto, <see cref="PodeAndar"/> é falso e o laço sentado fica parado no quadro em
    ///    que a capa foi vestida (a criança senta quieta e depois começa a balançar as pernas), então a capa nunca fica atrás;
    ///  - o ajuste pronto é gravado em disco por corpo vestido (persistentDataPath/capa_barbearia): da 2ª vez em diante,
    ///    mesmo noutra sessão, a capa sai do disco já pronta, na hora.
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
        bool completo;   // 21/10/2026: os 120 quadros ajustados estão prontos (a capa só aparece então, e não some mais)

        // ajuste ao corpo vestido: posições finais por quadro (null = ainda calculando)
        Vector3[][] ajCapa, ajGola;
        Task tarefa;
        Trabalho trabalho;   // dados do cálculo (para calcular um quadro na hora, se preciso)

        /// <summary>
        /// O laço sentado pode andar? Falso só enquanto o ajuste da capa ainda não tem os 120 quadros: o laço fica parado no
        /// quadro em que a capa foi vestida (que já está pronto), e a capa nunca é mostrada fora do quadro certo (21/10/2026).
        /// </summary>
        public bool PodeAndar => ajCapa == null || completo;

        /// <summary>
        /// Ajuste por roupa (mesmas malhas = reaproveita), guardado JÁ ENQUANTO é calculado (21/10/2026): o preparo da entrada
        /// da barbearia e a capa vestida ao sentar dividem os mesmos quadros e a mesma tarefa.
        /// </summary>
        class Ajuste { public Vector3[][] capa, gola; public Task tarefa; public Trabalho trabalho; }

        /// <summary>
        /// Tudo o que o ajuste de um quadro precisa (só leitura) + os resultados. Cada quadro é calculado UMA vez, por quem
        /// pegar primeiro (as threads do cálculo ou, se a capa for vestida antes de o quadro ficar pronto, a thread principal).
        /// </summary>
        sealed class Trabalho
        {
            public Vector3[][] corpoV; public int[] corpoT; public bool[] ponta;
            public Vector3[][] gravCapa, gravGola; public int[] tc, tg, arCapa, arGola; public Vector3[] pescocos;
            public Vector3[][] resCapa, resGola;
            public int[] estado;   // 0 = livre, 1 = calculando, 2 = pronto, 3 = falhou

            public void Calcular(int q)
            {
                if (Interlocked.CompareExchange(ref estado[q], 1, 0) == 0)
                {
                    try
                    {
                        var aj = new CapaAjusteCorpo(corpoV[q], corpoT, ponta);
                        var gola = aj.Liso(gravGola[q], tg, arGola, CapaAjusteCorpo.FOLGA_GOLA, false, 6, 4, 0.5f, pescocos[q]);
                        // o pano conhece a gola já ajustada deste quadro: nenhuma aresta do pano atravessa a gola
                        var pano = aj.Liso(gravCapa[q], tc, arCapa, CapaAjusteCorpo.FOLGA, true, 12, 8, 0.6f, pescocos[q], gola, tg);
                        Volatile.Write(ref resGola[q], gola); Volatile.Write(ref resCapa[q], pano);
                        Volatile.Write(ref estado[q], 2);
                    }
                    catch { Volatile.Write(ref estado[q], 3); throw; }
                    return;
                }
                var espera = new SpinWait();
                while (Volatile.Read(ref estado[q]) == 1) espera.SpinOnce();
                if (Volatile.Read(ref estado[q]) != 2) throw new InvalidOperationException("Barbearia: o ajuste do quadro " + q + " da capa falhou.");
            }
        }

        // ---- ajuste gravado em disco por corpo vestido (21/10/2026)
        const int VERSAO_AJUSTE = 3;   // muda quando o cálculo muda (3 = conferência final do pano: coxas, joelhos e gola)
        const int MAX_ARQUIVOS = 8;
        static string pastaAjustes;
        static readonly Dictionary<string, Ajuste> guardados = new Dictionary<string, Ajuste>();
        // a tarefa é dividida entre o preparo e a capa: só é cancelada quando o jogo fecha (sair da barbearia não perde o cálculo)
        static CancellationTokenSource cancelar;
        static bool cancelamentoLigado;

        /// <summary>Lê a capa gravada e monta pano e gola. Falso se o arquivo não existir ou for de outra versão.</summary>
        public bool Configurar(Vector3 origemCena, Quaternion rotCena, Transform pescoco, Material pano, Material gola, int camada)
        {
            origem = origemCena; rot = rotCena; pescocoAvatar = pescoco;
            if (!LerArquivo()) return false;
            gameObject.layer = camada;
            malhaCapa = CriarParte("Pano", nCapa, triCapa, pano, camada, out vCapa, out rCapa);
            malhaGola = CriarParte("Gola", nGola, triGola, gola, camada, out vGola, out rGola);
            try { IniciarAjuste(Mathf.FloorToInt(Mathf.Repeat(Quadro, nQuadros))); }
            catch (Exception e) { Debug.LogWarning("Barbearia: ajuste da capa ao corpo falhou, capa gravada sem ajuste: " + e); ajCapa = ajGola = null; }
            Aplicar();
            return true;
        }

        /// <summary>
        /// 21/10/2026 (Eduardo: "a toalha fica piscando e saindo do avatar toda hora"): começa o ajuste da capa ao corpo vestido
        /// ANTES de ela ser vestida — na entrada da barbearia, com a tela preta da transição. Quem chama tira a peça de cima
        /// (como ao vestir a capa) e devolve logo depois, no mesmo quadro. Ao sentar, a capa acha os quadros já prontos (mesma
        /// roupa = mesmo ajuste) e aparece na hora, no quadro certo da pose.
        /// </summary>
        public static void Preparar(Vector3 origemCena, Quaternion rotCena, Transform pescoco, int primeiroQuadro)
        {
            var go = new GameObject("CapaBarbeiro_preparo");
            try
            {
                var c = go.AddComponent<CapaBarbeiroGravada>();
                c.origem = origemCena; c.rot = rotCena; c.pescocoAvatar = pescoco;
                if (c.LerArquivo()) c.IniciarAjuste(primeiroQuadro);
            }
            catch (Exception e) { Debug.LogWarning("Barbearia: preparo da capa falhou (o ajuste é feito ao vestir): " + e); }
            finally { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
        }

        /// <summary>Lê Resources/capa_barbearia.bytes (quadros gravados do pano, da gola e da base do pescoço).</summary>
        bool LerArquivo()
        {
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
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
            mr.receiveShadows = true;
            rend = mr;
            return m;
        }

        void LateUpdate()
        {
            if (quadros == null || malhaCapa == null) return;   // sem pano = componente só do preparo
            Aplicar();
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
            if (ajCapa != null && !completo)
            {
                // 21/10/2026 (Eduardo: "a toalha fica piscando e saindo do avatar toda hora"): antes a capa aparecia e sumia
                // conforme o trecho do laço já estava ajustado ou não (o ajuste levava 15 s no build e o laço anda 30 quadros/s),
                // e no meio-tempo era montada com quadros de até 5 quadros de distância da pose do corpo (o pano ficava fora
                // do lugar). Agora ela fica SEMPRE ligada desde o primeiro quadro, sempre com o quadro certo da pose: o laço
                // sentado não anda (PodeAndar) até os 120 quadros estarem prontos.
                completo = true;
                for (int k = 0; k < nQuadros && completo; k++) completo = Pronto(k);
                // a tarefa acabou sem fazer todos os quadros (erro): a capa não pode ficar sumida para sempre
                if (!completo && tarefa != null && tarefa.IsCompleted) UsarQuadrosProntos();
            }
            if (ajCapa != null && !(Pronto(a) && Pronto(b)))
            {
                // vestida antes de o quadro desta pose ficar pronto (só se sentar logo ao entrar): calcula aqui, uma vez
                try { if (trabalho != null) { trabalho.Calcular(a); trabalho.Calcular(b); } }
                catch (Exception e) { Debug.LogWarning("Barbearia: ajuste do quadro da capa falhou: " + e.Message); }
                if (!(Pronto(a) && Pronto(b))) UsarQuadrosProntos();
            }
            bool ajustando = ajCapa != null;
            if (!rCapa.enabled) rCapa.enabled = true;
            if (!rGola.enabled) rGola.enabled = true;
            if (ajustando)
            {
                Vector3[] ca = ajCapa[a], cb = ajCapa[b], ga = ajGola[a], gb = ajGola[b];
                for (int i = 0; i < nCapa; i++) vCapa[i] = Vector3.LerpUnclamped(ca[i], cb[i], w);
                for (int i = 0; i < nGola; i++) vGola[i] = Vector3.LerpUnclamped(ga[i], gb[i], w);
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

        /// <summary>
        /// A tarefa do ajuste terminou sem fazer todos os quadros (erro ou jogo fechando): os que faltam usam o quadro pronto mais
        /// perto; sem nenhum pronto, a capa gravada sem ajuste. Assim a capa nunca fica sumida a sessão inteira.
        /// </summary>
        void UsarQuadrosProntos()
        {
            var c = new Vector3[nQuadros][]; var g = new Vector3[nQuadros][]; int prontos = 0;
            for (int k = 0; k < nQuadros; k++) if (Pronto(k)) { c[k] = ajCapa[k]; g[k] = ajGola[k]; prontos++; }
            if (prontos == 0) ajCapa = ajGola = null;
            else
            {
                for (int k = 0; k < nQuadros; k++)
                {
                    if (c[k] != null) continue;
                    for (int d = 1; d < nQuadros; d++)
                    {
                        int ka = (k - d + nQuadros) % nQuadros, kb = (k + d) % nQuadros;
                        if (Pronto(ka)) { c[k] = ajCapa[ka]; g[k] = ajGola[ka]; break; }
                        if (Pronto(kb)) { c[k] = ajCapa[kb]; g[k] = ajGola[kb]; break; }
                    }
                }
                ajCapa = c; ajGola = g;
            }
            completo = true;
            Debug.LogWarning($"Barbearia: ajuste da capa terminou com {prontos}/{nQuadros} quadros; " + (prontos == 0 ? "capa gravada sem ajuste." : "os que faltam usam o quadro pronto mais perto."));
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

        void IniciarAjuste(int primeiro)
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
            lock (guardados)
            {
                // mesma roupa já ajustada ou sendo ajustada (preparo da entrada da barbearia): usa os mesmos quadros e espera a tarefa
                if (guardados.TryGetValue(k, out var ja) && !ja.tarefa.IsFaulted && !ja.tarefa.IsCanceled) { ajCapa = ja.capa; ajGola = ja.gola; tarefa = ja.tarefa; trabalho = ja.trabalho; return; }
            }

            var leitura = System.Diagnostics.Stopwatch.StartNew();
            var corpo = LerCorpoNasPoses(raiz, d, rends);
            if (corpo == null) { ajCapa = ajGola = null; return; }
            long msLeitura = leitura.ElapsedMilliseconds;

            // ajuste deste mesmo corpo vestido já calculado antes (esta sessão ou outra): sai do disco, pronto, na hora
            string arquivo = null;
            try
            {
                if (pastaAjustes == null) pastaAjustes = Path.Combine(Application.persistentDataPath, "capa_barbearia");
                arquivo = Path.Combine(pastaAjustes, $"ajuste_{HashCorpo(corpo):x16}.bin");
                if (LerAjusteDoDisco(arquivo, out var dc, out var dg))
                {
                    ajCapa = dc; ajGola = dg; tarefa = Task.CompletedTask; trabalho = null;
                    lock (guardados) guardados[k] = new Ajuste { capa = dc, gola = dg, tarefa = tarefa };
                    Debug.Log($"Barbearia: capa ajustada ao corpo vestido lida do disco ({Path.GetFileName(arquivo)}; leitura das poses {msLeitura} ms)");
                    return;
                }
            }
            catch (Exception e) { Debug.LogWarning("Barbearia: ajuste da capa em disco não pôde ser lido (será calculado): " + e.Message); }

            // posições gravadas (referencial da capa) por quadro
            var gravCapa = new Vector3[nQuadros][]; var gravGola = new Vector3[nQuadros][];
            for (int q = 0; q < nQuadros; q++)
            {
                var A = quadros[q]; var c = new Vector3[nCapa]; var gg = new Vector3[nGola];
                for (int i = 0, j = 0; i < nCapa; i++, j += 3) c[i] = new Vector3(A[j], A[j + 1], A[j + 2]);
                for (int i = 0, j = 3 * nCapa; i < nGola; i++, j += 3) gg[i] = new Vector3(A[j], A[j + 1], A[j + 2]);
                gravCapa[q] = c; gravGola[q] = gg;
            }
            var pescocos = new Vector3[nQuadros]; for (int q = 0; q < nQuadros; q++) pescocos[q] = PescocoGravado(q);
            var trab = new Trabalho
            {
                corpoV = corpo.v, corpoT = corpo.tri, ponta = corpo.ponta, gravCapa = gravCapa, gravGola = gravGola,
                tc = triCapa, tg = triGola, arCapa = Arestas(triCapa), arGola = Arestas(triGola), pescocos = pescocos,
                resCapa = new Vector3[nQuadros][], resGola = new Vector3[nQuadros][], estado = new int[nQuadros]
            };
            trabalho = trab; ajCapa = trab.resCapa; ajGola = trab.resGola;
            int nq = nQuadros, inicio = ((primeiro % nq) + nq) % nq;
            if (cancelar == null || cancelar.IsCancellationRequested) cancelar = new CancellationTokenSource();
            if (!cancelamentoLigado) { cancelamentoLigado = true; Application.quitting += () => cancelar?.Cancel(); }
            var tok = cancelar.Token;
#if UNITY_WEBGL && !UNITY_EDITOR
            // 26/10/2026: a Web não tem threads: os quadros são calculados aqui mesmo, na ordem do laço
            for (int i = 0; i < nq; i++) trab.Calcular((inicio + i) % nq);
            tarefa = Task.CompletedTask;
#else
            tarefa = Task.Run(() =>
            {
                // na ordem em que o laço mostra, a partir do quadro em que a capa é vestida; em paralelo, na ordem da lista
                var ordem = new List<int>(nq);
                for (int i = 0; i < nq; i++) ordem.Add((inicio + i) % nq);
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(ordem, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { CancellationToken = tok, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) }, q => trab.Calcular(q));
            }, tok);
#endif
            var registro = new Ajuste { capa = trab.resCapa, gola = trab.resGola, tarefa = tarefa, trabalho = trab };
            lock (guardados) guardados[k] = registro;   // já guardado: a capa vestida ao sentar usa esta mesma tarefa
            var cronometro = System.Diagnostics.Stopwatch.StartNew();
            tarefa.ContinueWith(t =>
            {
                if (t.IsFaulted || t.IsCanceled)
                {
                    // ajuste pela metade não fica guardado: na próxima vez calcula de novo
                    lock (guardados) { if (guardados.TryGetValue(k, out var reg) && reg == registro) guardados.Remove(k); }
                    if (t.IsFaulted) Debug.LogWarning("Barbearia: ajuste da capa falhou: " + t.Exception);
                    return;
                }
                Debug.Log($"Barbearia: capa ajustada ao corpo vestido nos {nq} quadros em {cronometro.ElapsedMilliseconds / 1000f:0.0} s");
                if (arquivo == null) return;
                try { GravarAjusteNoDisco(arquivo, trab.resCapa, trab.resGola); }
                catch (Exception e) { Debug.LogWarning("Barbearia: ajuste da capa não foi gravado em disco: " + e.Message); }
            }, TaskContinuationOptions.ExecuteSynchronously);   // na Web a tarefa já vem pronta e não há thread para a continuação
            Debug.Log($"Barbearia: capa sendo ajustada ao corpo vestido ({rends.Count} malhas, {corpo.v[0].Length} vért, leitura das poses {msLeitura} ms, a partir do quadro {inicio})");
        }

        /// <summary>Impressão digital do corpo vestido nas 120 poses (+ capa gravada e versão do cálculo): nome do arquivo do ajuste.</summary>
        ulong HashCorpo(Corpo corpo)
        {
            ulong h = 14695981039346656037UL;
            void Mistura(int x) { unchecked { h ^= (uint)x; h *= 1099511628211UL; } }
            Mistura(VERSAO_AJUSTE); Mistura(nQuadros); Mistura(nCapa); Mistura(nGola);
            foreach (var t in corpo.tri) Mistura(t);
            foreach (var p in corpo.ponta) Mistura(p ? 1 : 0);
            foreach (var vq in corpo.v)
                foreach (var v in vq) { Mistura(Mathf.RoundToInt(v.x * 10000f)); Mistura(Mathf.RoundToInt(v.y * 10000f)); Mistura(Mathf.RoundToInt(v.z * 10000f)); }
            foreach (var A in quadros) for (int i = 0; i < A.Length; i += 7) Mistura(Mathf.RoundToInt(A[i] * 10000f));
            return h;
        }

        bool LerAjusteDoDisco(string arquivo, out Vector3[][] capa, out Vector3[][] gola)
        {
            capa = gola = null;
            if (!File.Exists(arquivo)) return false;
            var bytes = File.ReadAllBytes(arquivo);
            int porQuadro = nCapa + nGola;
            if (bytes.Length != 4 * 5 + (long)nQuadros * porQuadro * 12) return false;
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (new string(r.ReadChars(4)) != "CAPJ" || r.ReadInt32() != VERSAO_AJUSTE || r.ReadInt32() != nQuadros || r.ReadInt32() != nCapa || r.ReadInt32() != nGola) return false;
            }
            var f = new float[nQuadros * porQuadro * 3];
            Buffer.BlockCopy(bytes, 20, f, 0, f.Length * 4);
            capa = new Vector3[nQuadros][]; gola = new Vector3[nQuadros][];
            for (int q = 0, j = 0; q < nQuadros; q++)
            {
                var c = new Vector3[nCapa]; var g = new Vector3[nGola];
                for (int i = 0; i < nCapa; i++, j += 3) c[i] = new Vector3(f[j], f[j + 1], f[j + 2]);
                for (int i = 0; i < nGola; i++, j += 3) g[i] = new Vector3(f[j], f[j + 1], f[j + 2]);
                capa[q] = c; gola[q] = g;
            }
            try { File.SetLastWriteTimeUtc(arquivo, DateTime.UtcNow); } catch { }   // o mais usado fica
            return true;
        }

        /// <summary>Grava o ajuste pronto (fora da thread principal); guarda só os <see cref="MAX_ARQUIVOS"/> mais recentes.</summary>
        void GravarAjusteNoDisco(string arquivo, Vector3[][] capa, Vector3[][] gola)
        {
            var pasta = Path.GetDirectoryName(arquivo);
            Directory.CreateDirectory(pasta);
            string tmp = arquivo + ".tmp";
            using (var w = new BinaryWriter(File.Create(tmp)))
            {
                w.Write("CAPJ".ToCharArray()); w.Write(VERSAO_AJUSTE); w.Write(nQuadros); w.Write(nCapa); w.Write(nGola);
                for (int q = 0; q < nQuadros; q++)
                {
                    foreach (var v in capa[q]) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                    foreach (var v in gola[q]) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
                }
            }
            if (File.Exists(arquivo)) File.Delete(arquivo);
            File.Move(tmp, arquivo);
            var antigos = new List<FileInfo>(new DirectoryInfo(pasta).GetFiles("ajuste_*.bin"));
            antigos.Sort((x, y) => y.LastWriteTimeUtc.CompareTo(x.LastWriteTimeUtc));
            for (int i = MAX_ARQUIVOS; i < antigos.Count; i++) try { antigos[i].Delete(); } catch { }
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
                if (Application.isPlaying) Destroy(baked); else DestroyImmediate(baked);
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
