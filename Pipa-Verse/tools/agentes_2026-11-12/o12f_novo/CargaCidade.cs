using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Iniciadores da ReeloCity que rodam UMA vez a cada carga da cidade (04/11/2026, plano de otimização: "recriar sistemas ao
    /// voltar sem duplicar objetos, recompensas ou eventos").
    ///
    /// O [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] da Unity só dispara na 1ª cena aberta: se o jogo abre pelo menu (cena
    /// leve) ou se a cidade é recarregada ("Começar de novo", teste), quem só confia nele não roda de novo — ou roda duas vezes,
    /// quando alguém chama os AfterSceneLoad por reflexão e o sistema também se inscreveu no sceneLoaded.
    /// <see cref="Sempre"/> resolve os dois casos: guarda a ação, roda na carga ativa (se for a cidade) e em toda carga seguinte
    /// da ReeloCity, sempre na mesma ordem em que os sistemas se registraram e no máximo uma vez por carga (pelo handle da cena).
    /// Chamar de novo (reflexão, outro sceneLoaded) não duplica nada.
    /// </summary>
    public static class CargaCidade
    {
        /// <summary>Nome da cena da cidade.</summary>
        public const string CENA = "ReeloCity";

        static readonly Dictionary<string, int> feitoNaCarga = new Dictionary<string, int>();   // chave → handle da carga em que rodou
        static readonly List<KeyValuePair<string, System.Action>> registro = new List<KeyValuePair<string, System.Action>>();
        static bool inscrito;
        static readonly List<KeyValuePair<string, System.Action>> aoSair = new List<KeyValuePair<string, System.Action>>();
        static bool inscritoSair;
        /// <summary>Desligar só para medir o "antes" (teste de memória): a cidade sai sem soltar os caches.</summary>
        public static bool SoltarAoSair = true;

        /// <summary>Quantas vezes cada chave já rodou nesta sessão (conferência em teste).</summary>
        public static readonly Dictionary<string, int> Rodadas = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            feitoNaCarga.Clear(); registro.Clear(); Rodadas.Clear(); aoSair.Clear(); Soltas.Clear();
            SceneManager.sceneLoaded -= AoCarregar;
            SceneManager.sceneUnloaded -= AoDescarregar;
            inscrito = inscritoSair = false;
            SoltarAoSair = true;
        }

        /// <summary>
        /// 06/11/2026 (agente QQ, streaming de verdade): na build otimizada a ReeloCity é uma cena Addressables (o pipeline tira ela das
        /// cenas do build): assim o que ela divide com as cenas de setor fica num bundle só, sem cópia duplicada na memória. true quando
        /// o catálogo tem o endereço <see cref="CENA"/> (o Addressables precisa estar iniciado: <see cref="Iniciar"/>).
        /// </summary>
        public static bool Enderecavel
        {
            get
            {
                if (enderecavel.HasValue) return enderecavel.Value;
#if UNITY_EDITOR
                // 12/11/2026 (o12f): no editor o Play pode abrir a cidade em pedaços (núcleo gerado em Assets/PipaVerse/Gerado/Cidade, mesmo
                // streaming da build) ou inteira como antes — quem decide é o menu Pipa Verse › Cidade (Editor/Cidade/PlayCidade.cs).
                if (!UnityEditor.SessionState.GetBool("PipaVerse.Cidade.UsarSetores", true))
                {
                    enderecavel = false;
                    Debug.Log("[Carga] ReeloCity inteira (editor: Pipa Verse › Cidade › Play com a cidade inteira, ou derivados ausentes/desatualizados)");
                    return false;
                }
#endif
                bool tem = false;
                try
                {
                    // sem filtrar pelo tipo: na build de 06/11 o Locate com typeof(SceneInstance) não achava a cena (o catálogo guarda outro tipo)
                    foreach (var loc in UnityEngine.AddressableAssets.Addressables.ResourceLocators)
                        if (loc.Locate(CENA, null, out var l) && l != null)
                            foreach (var x in l) if (x.InternalId != null && x.InternalId.EndsWith(".unity")) { tem = true; break; }
                }
                catch (System.Exception e) { Debug.LogWarning("[Carga] catálogo Addressables: " + e.Message); }
                if (!tem)
                    try
                    {
                        var h = UnityEngine.AddressableAssets.Addressables.LoadResourceLocationsAsync(CENA);
                        h.WaitForCompletion();
                        tem = h.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded && h.Result != null && h.Result.Count > 0;
                        UnityEngine.AddressableAssets.Addressables.Release(h);
                    }
                    catch (System.Exception e) { Debug.LogWarning("[Carga] locais Addressables: " + e.Message); }
                enderecavel = tem;
                int nLoc = 0; try { foreach (var _ in UnityEngine.AddressableAssets.Addressables.ResourceLocators) nLoc++; } catch { }
                Debug.Log("[Carga] ReeloCity " + (tem ? "por Addressables (cenas de setor sem duplicata)" : "nas cenas do build") + $" ({nLoc} catálogos Addressables)");
                return tem;
            }
        }
        static bool? enderecavel;

        /// <summary>Inicia o Addressables (catálogo) — esperar o handle antes de ler <see cref="Enderecavel"/>.</summary>
        public static UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle Iniciar() =>
            UnityEngine.AddressableAssets.Addressables.InitializeAsync(true);

        /// <summary>
        /// Carga de uma cena principal (cidade ou outra cena do build) pelo caminho certo: a ReeloCity pelo Addressables quando
        /// <see cref="Enderecavel"/>, o resto pelas cenas do build. Começa sem ativar; <see cref="Progresso"/> vai até 0,9 e
        /// <see cref="Ativar"/> devolve a operação da ativação (esperar isDone). Usada pela TelaAbertura (menu → cidade/quarto).
        /// Chamar depois de esperar <see cref="Iniciar"/>.
        /// </summary>
        public sealed class Carga
        {
            readonly AsyncOperation op;
            readonly UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<UnityEngine.ResourceManagement.ResourceProviders.SceneInstance> h;
            readonly bool ender;
            public readonly string cena;
            public Carga(string cena, LoadSceneMode modo)
            {
                this.cena = cena;
                ender = cena == CENA && Enderecavel;
                if (ender) h = UnityEngine.AddressableAssets.Addressables.LoadSceneAsync(cena, modo, false);
                else { op = SceneManager.LoadSceneAsync(cena, modo); op.allowSceneActivation = false; }
            }
            /// <summary>0..0,9 enquanto lê; 0,9 = pronta para ativar.</summary>
            public float Progresso => ender ? (h.IsDone ? 0.9f : h.PercentComplete * 0.9f) : op.progress;
            /// <summary>Ativa a cena lida (o quadro seguinte monta a cena). Esperar o isDone da operação devolvida.</summary>
            public AsyncOperation Ativar()
            {
                if (!ender) { op.allowSceneActivation = true; return op; }
                if (h.Status != UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded) Debug.LogError("[Carga] " + cena + " não carregou pelo Addressables: " + h.OperationException);
                return h.Result.ActivateAsync();
            }
        }

        /// <summary>Recarrega a cidade do zero (Começar de novo, teste): pelas cenas do build ou pelo Addressables.</summary>
        public static void Recarregar()
        {
            var a = SceneManager.GetActiveScene();
            if (a.buildIndex >= 0) { SceneManager.LoadScene(a.buildIndex); return; }
            Iniciar().WaitForCompletion();
            if (Enderecavel) UnityEngine.AddressableAssets.Addressables.LoadSceneAsync(CENA, LoadSceneMode.Single);
            else SceneManager.LoadScene(CENA);
        }

        /// <summary>A cidade é a cena ativa agora?</summary>
        public static bool NaCidade => SceneManager.GetActiveScene().name == CENA;

        /// <summary>
        /// true só na 1ª chamada com esta <paramref name="chave"/> nesta carga da ReeloCity (false fora da cidade ou se já rodou).
        /// </summary>
        public static bool Primeira(string chave)
        {
            var cena = SceneManager.GetActiveScene();
            if (cena.name != CENA) return false;
            if (feitoNaCarga.TryGetValue(chave, out var h) && h == cena.handle) return false;
            feitoNaCarga[chave] = cena.handle;
            Rodadas.TryGetValue(chave, out var n); Rodadas[chave] = n + 1;
            return true;
        }

        /// <summary>
        /// Registra <paramref name="criar"/> para rodar uma vez em cada carga da ReeloCity — já agora, se a cidade estiver ativa.
        /// Chamar de novo com a mesma chave só troca a ação (não duplica nem muda a ordem).
        /// </summary>
        public static void Sempre(string chave, System.Action criar)
        {
            int i = registro.FindIndex(kv => kv.Key == chave);
            if (i >= 0) registro[i] = new KeyValuePair<string, System.Action>(chave, criar);
            else registro.Add(new KeyValuePair<string, System.Action>(chave, criar));
            if (!inscrito) { SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar; inscrito = true; }
            Rodar(chave, criar);
        }

        static readonly Dictionary<string, Unity.Profiling.ProfilerMarker> marcadores = new Dictionary<string, Unity.Profiling.ProfilerMarker>();

        /// <summary>
        /// 05/11/2026 (agente FF): sistemas que saem do quadro da ativação da cidade e rodam pela <see cref="FilaCarga"/>
        /// (medido no editor: PeladaPES.Awake 254 ms e CortePorTamanho 196 ms dentro do quadro de 16 s; na build 212 + 101 ms).
        /// Nenhum outro sistema lê o resultado deles no começo: a pelada só começa com moradores prontos (segundos depois) e o
        /// corte por tamanho só muda o que é desenhado longe. Quem NÃO pode entrar aqui: PovoarCidade (o Jogo.Start pega os
        /// MoradorInfo que ele cria), NavegacaoNpc, Trafego, CicloDiaNoite (o Jogo usa no Start).
        /// </summary>
        // 06/11/2026 (agente JJ): gatos e galinhas também (65 + 43 ms na build 05/11g, quase tudo Resources.Load dos prefabs) — cada
        // um tem o próprio sorteio (System.Random com semente fixa) e ninguém os procura no começo (ChuvaAnimais lista de 5 em 5 s)
        static readonly HashSet<string> Adiar = new HashSet<string> { "PeladaPES.Iniciar", "CortePorTamanho.Aplicar", "GatosMundo.Iniciar", "GalinhasMundo.Iniciar" };
        static readonly HashSet<string> AdiarJJ = new HashSet<string> { "GatosMundo.Iniciar", "GalinhasMundo.Iniciar" };   // -entrada-antes: no quadro da ativação

        static void Rodar(string chave, System.Action criar)
        {
            if (!Primeira(chave)) return;
            RodarJa(chave, criar);
        }

        static void RodarJa(string chave, System.Action criar)
        {
            if (!NaCidade) return;   // saiu da cidade antes da vez (adiado)
            // 05/11/2026 (agente I, ativação travada): cada sistema com marcador próprio no Profiler ("PV.Carga.<chave>") e o tempo
            // no Player.log quando passa de 15 ms — a próxima build mostra quem pesa no quadro da ativação da cidade
            if (!marcadores.TryGetValue(chave, out var mk)) marcadores[chave] = mk = new Unity.Profiling.ProfilerMarker("PV.Carga." + chave);
            float t0 = Time.realtimeSinceStartup;
            mk.Begin();
            try { criar(); }
            catch (System.Exception e) { Debug.LogException(e); }
            finally { mk.End(); }
            MedidorAtivacao.Sistema(chave, (Time.realtimeSinceStartup - t0) * 1000f);
        }

        /// <summary>Quantas vezes cada chave de <see cref="AoSair"/> já rodou nesta sessão (conferência em teste).</summary>
        public static readonly Dictionary<string, int> Soltas = new Dictionary<string, int>();

        /// <summary>
        /// 04/11/2026 (agente F, memória): registra <paramref name="soltar"/> para rodar toda vez que a ReeloCity sai (voltar ao menu
        /// leve, recarregar a cidade). É onde os caches estáticos da cidade (texturas tingidas, peças de avatar pré-carregadas, malhas
        /// recortadas...) soltam o que seguravam: sem isto o <c>Resources.UnloadUnusedAssets</c> não consegue jogar nada fora e o
        /// menu leve ficava com a RAM da cidade. Roda depois que os objetos da cena foram destruídos (sceneUnloaded) e antes do
        /// <c>UnloadUnusedAssets</c> do menu/da nova carga. Mesma chave de novo só troca a ação.
        /// </summary>
        public static void AoSair(string chave, System.Action soltar)
        {
            int i = aoSair.FindIndex(kv => kv.Key == chave);
            if (i >= 0) aoSair[i] = new KeyValuePair<string, System.Action>(chave, soltar);
            else aoSair.Add(new KeyValuePair<string, System.Action>(chave, soltar));
            if (!inscritoSair) { SceneManager.sceneUnloaded -= AoDescarregar; SceneManager.sceneUnloaded += AoDescarregar; inscritoSair = true; }
        }

        static void AoDescarregar(Scene cena)
        {
            if (cena.name != CENA || !SoltarAoSair) return;
            foreach (var kv in aoSair.ToArray())
            {
                try { kv.Value(); }
                catch (System.Exception e) { Debug.LogException(e); }
                Soltas.TryGetValue(kv.Key, out var n); Soltas[kv.Key] = n + 1;
            }
            try { RefsMortas = SoltarRefsMortas(); }
            catch (System.Exception e) { Debug.LogException(e); }
            Debug.Log($"[Memoria] saída da cidade: {aoSair.Count} caches soltos, {RefsMortas} referências estáticas a objetos destruídos anuladas");
        }

        /// <summary>Quantas referências estáticas a objetos destruídos a última saída da cidade anulou (conferência).</summary>
        public static int RefsMortas { get; private set; }

        /// <summary>
        /// 05/11/2026 (agente P, sobras depois de sair da cidade): campos estáticos do jogo (singletons <c>Instancia</c>, caches
        /// <c>static Jogo jogo</c>, <c>Dialogo.missaoCache</c>...) e delegados estáticos (<c>Pedalar.MultPeca</c>,
        /// <c>Skate.ManobraNaVaga</c>, <c>PeladaPES.Avisar</c>...) que ainda apontam para componentes da cidade já destruídos.
        /// O objeto nativo some, mas o C# dele continua alcançável pelo estático — e com ele tudo o que os campos dele seguram
        /// (o Jogo segura <c>jogaveis</c>/<c>cachorro</c>: as malhas <c>char1</c> e <c>Cachorro</c> que sobravam no menu).
        /// Só anula o que JÁ está destruído (== null da Unity); objeto vivo (DontDestroyOnLoad, asset) não é tocado, e quem usa
        /// esses campos já os busca de novo quando estão null — a 2ª entrada na cidade recria tudo como na 1ª.
        /// </summary>
        /// <returns>Quantas referências foram anuladas.</returns>
        /// <example><code>int n = CargaCidade.SoltarRefsMortas();   // roda sozinho no sceneUnloaded da ReeloCity</code></example>
        public static int SoltarRefsMortas()
        {
            int n = 0;
            System.Type[] tipos;
            try { tipos = typeof(CargaCidade).Assembly.GetTypes(); }
            catch (System.Reflection.ReflectionTypeLoadException e) { tipos = System.Array.FindAll(e.Types, x => x != null); }
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            foreach (var t in tipos)
            {
                if (t.ContainsGenericParameters) continue;
                System.Reflection.FieldInfo[] campos;
                try { campos = t.GetFields(F); } catch { continue; }
                foreach (var c in campos)
                {
                    if (c.IsLiteral || c.IsInitOnly) continue;
                    bool unity = typeof(Object).IsAssignableFrom(c.FieldType), deleg = typeof(System.Delegate).IsAssignableFrom(c.FieldType);
                    if (!unity && !deleg) continue;
                    try
                    {
                        var v = c.GetValue(null);
                        if (v == null) continue;
                        if (unity)
                        {
                            var o = (Object)v;
                            if (o == null) { c.SetValue(null, null); n++; }   // destruído: o wrapper C# segurava os campos dele
                            continue;
                        }
                        var d = (System.Delegate)v;
                        System.Delegate novo = null; bool mudou = false;
                        foreach (var item in d.GetInvocationList())
                        {
                            if (AlvoMorto(item.Target)) { mudou = true; continue; }
                            novo = System.Delegate.Combine(novo, item);
                        }
                        if (mudou) { c.SetValue(null, novo); n++; }
                    }
                    catch { }
                }
            }
            return n;
        }

        /// <summary>O alvo do delegado é (ou o fecho captura, via <c>this</c>) um objeto da Unity já destruído?</summary>
        static bool AlvoMorto(object alvo)
        {
            if (alvo == null) return false;
            if (alvo is Object o) return o == null;
            var tp = alvo.GetType();
            if (!tp.Name.Contains("<")) return false;   // só fechos gerados pelo compilador (lambda que usa this/locais)
            foreach (var f in tp.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                if (!typeof(Object).IsAssignableFrom(f.FieldType)) continue;
                var v = f.GetValue(alvo) as Object;
                if (!ReferenceEquals(v, null) && v == null) return true;
            }
            return false;
        }

        static void AoCarregar(Scene cena, LoadSceneMode modo)
        {
            if (cena.name != CENA) return;
            MedidorAtivacao.Marcar("cena integrada (leitura final + Awake/OnEnable dos objetos da cidade)");
            MedidorAtivacao.Integrada();
            if (SceneManager.GetActiveScene() != cena) SceneManager.SetActiveScene(cena);
            var copia = registro.ToArray();   // uma ação pode registrar outra
            foreach (var kv in copia)
            {
                // 05/11/2026 (agente FF, ativação travada): os sistemas de ADIAR não são pré-requisito de ninguém no quadro da
                // ativação — vão para a FilaCarga (quadros seguintes, por baixo da tela de carregamento), uma vez por carga como antes
                if (Adiar.Contains(kv.Key) && !(FilaCarga.EntradaComoAntes && AdiarJJ.Contains(kv.Key))) { if (Primeira(kv.Key)) { var acao = kv.Value; var chave = kv.Key; FilaCarga.Pedir(null, chave, () => RodarJa(chave, acao)); } }
                else Rodar(kv.Key, kv.Value);
            }
            MedidorAtivacao.Marcar($"sistemas da cidade (CargaCidade, {copia.Length})");
        }
    }

    /// <summary>
    /// 05/11/2026 (agente I, plano de otimização: "ativação da cidade" com quadro de 4,5–6 s). Linhas <c>[Ativacao]</c> no
    /// Player.log do "Continuar" até o controle: tempo de cada etapa do quadro em que a cena da cidade é ativada (integração,
    /// sistemas da <see cref="CargaCidade"/>, iniciadores, Start dos objetos), os sistemas que passam de 15 ms e, no fim, o maior
    /// quadro e quantos passaram de 100 ms. Só mede (não muda nada no jogo); ligado por <see cref="Comecar"/> (TelaAbertura) e
    /// fechado por <see cref="Fim"/> (JogoDemo.Carregamento).
    /// </summary>
    public static class MedidorAtivacao
    {
        static bool ativo;
        static float t0, tUlt, maior; static int acima100, quadros, ultimoQuadro = -1; static string ondeMaior = "";
        // 05/11/2026 (agente FF): hora do começo do quadro em curso (último Quadro() chamado) e quadros longos com o que rodou neles
        static float tQuadroAnterior; static int quadrosLeitura, acima500;
        /// <summary>Quadro da tela de carregamento acima disto (ms) ganha uma linha própria no log.</summary>
        public const float QUADRO_LONGO_MS = 250f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { ativo = false; }

        /// <summary>Começa a contar (o quadro que ativa a cena vem logo depois).</summary>
        public static void Comecar(string etapa)
        {
            ativo = true; t0 = tUlt = tQuadroAnterior = Time.realtimeSinceStartup; maior = 0f; acima100 = 0; acima500 = 0; quadros = 0; quadrosLeitura = 0; ondeMaior = "";
            Debug.Log($"[Ativacao] {etapa}");
        }

        /// <summary>Fim de uma etapa: tempo desde a marca anterior e desde o começo.</summary>
        public static void Marcar(string etapa)
        {
            if (!ativo) return;
            float t = Time.realtimeSinceStartup;
            Debug.Log($"[Ativacao] {etapa}: {(t - tUlt) * 1000f:F0} ms (desde o começo {(t - t0) * 1000f:F0} ms)");
            tUlt = t;
        }

        /// <summary>
        /// 05/11/2026 (agente FF): dentro do sceneLoaded — separa a leitura em segundo plano (quadros com a barra andando) da
        /// integração que a Unity faz no próprio quadro da ativação (Awake/OnEnable de todos os objetos da cidade).
        /// </summary>
        public static void Integrada()
        {
            if (!ativo) return;
            float t = Time.realtimeSinceStartup;
            Debug.Log($"[Ativacao] cena integrada: {(t - t0) * 1000f:F0} ms desde o Continuar; {quadrosLeitura} quadros de leitura antes; " +
                      $"integração dentro do quadro da ativação (Awake/OnEnable) {(t - tQuadroAnterior) * 1000f:F0} ms");
            tUlt = t;
        }

        /// <summary>05/11/2026 (agente FF): um trabalho da <see cref="FilaCarga"/> terminou (tempo total, maior pedaço num quadro, quadros).</summary>
        public static void Adiado(string nome, float ms, float maiorQuadro, int nQuadros)
        {
            if (ativo && ms >= 15f) Debug.Log($"[Ativacao]   adiado {nome}: {ms:F0} ms em {nQuadros} quadro(s), maior pedaço {maiorQuadro:F0} ms (t={Time.realtimeSinceStartup - t0:F1} s)");
        }

        /// <summary>Um sistema da <see cref="CargaCidade"/> levou <paramref name="ms"/> (só registra os ≥ 15 ms).</summary>
        public static void Sistema(string chave, float ms) { if (ativo && ms >= 15f) Debug.Log($"[Ativacao]   sistema {chave}: {ms:F0} ms"); }

        /// <summary>Um quadro da tela de carregamento (o tempo de quadro, sem limite).</summary>
        public static void Quadro(string onde)
        {
            if (!ativo || Time.frameCount == ultimoQuadro) return;   // dois medidores no mesmo quadro contam uma vez
            ultimoQuadro = Time.frameCount;
            // 05/11/2026 (agente FF): tempo real entre duas chamadas (uma por quadro, no mesmo ponto do quadro) — o unscaledDeltaTime
            // do quadro logo depois da carga da cena vinha errado no editor (7953 ms num quadro que durou 1,3 s)
            float agora = Time.realtimeSinceStartup;
            float ms = (agora - tQuadroAnterior) * 1000f; quadros++;
            if (onde == "ativação da cena") quadrosLeitura++;
            tQuadroAnterior = agora;
            if (ms > 100f) acima100++;
            if (ms > 500f) acima500++;
            if (ms > maior) { maior = ms; ondeMaior = onde; }
            // 05/11/2026 (agente FF): cada quadro longo com o número e a hora, para casar com as linhas "adiado"/"sistema" do log
            if (ms > QUADRO_LONGO_MS) Debug.Log($"[Ativacao]   quadro longo {ms:F0} ms ({onde}, quadro {Time.frameCount}, t={Time.realtimeSinceStartup - t0:F1} s, fila {FilaCarga.Pendentes})");
        }

        /// <summary>Controle entregue ao jogador: resumo e para de medir.</summary>
        public static void Fim()
        {
            if (!ativo) return;
            ativo = false;
            Debug.Log($"[Ativacao] FIM: controle {(Time.realtimeSinceStartup - t0):F1} s depois do Continuar; maior quadro da tela de carregamento " +
                      $"{maior:F0} ms ({ondeMaior}); {acima100} de {quadros} quadros acima de 100 ms, {acima500} acima de 500 ms");
        }
    }
}
