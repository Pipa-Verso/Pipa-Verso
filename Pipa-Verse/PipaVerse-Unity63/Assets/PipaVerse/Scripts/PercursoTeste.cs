using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Percurso de teste repetível (04/11/2026, plano de otimização, etapas 1 e 2): com <c>-percurso</c> na linha de comando
    /// (no Android: <c>adb shell am start -n &lt;pacote&gt;/com.unity3d.player.UnityPlayerActivity -e unity "-percurso"</c>) o jogo
    /// entra sozinho pelo "Continuar" (04/11/2026: do menu inicial leve, cena Abertura, sem a cidade), fica parado no início, atravessa os seis bairros (a <see cref="VELOCIDADE"/> m/s, como de
    /// bike), abre e fecha o mapa, volta pelo mesmo caminho, abre o menu de pausa, repete a ida e volta, REINICIA a partida
    /// (volta ao menu leve — a cidade sai da memória — e entra de novo) e faz uma última perna. A 2ª volta e a perna depois do reinício mostram se a memória
    /// continua subindo. Cada trecho vira uma linha em <c>percurso.txt</c> (ao lado do executável; Android/Web: pasta de dados).
    /// Não grava o save. No fim fecha o jogo. Este objeto sobrevive à recarga da cena (DontDestroyOnLoad).
    /// <para>06/11/2026 (agente RR, 12 GB no PC de 2 GB de vídeo, já no quarto): <c>-percurso-novo</c> começa pelo NOVO JOGO (o mesmo
    /// botão "Começar de novo" do menu; com o teste o save não é apagado nem gravado), mede o vídeo da Cutscene 1 e o quarto do prólogo
    /// parado <see cref="QUARTO_S"/> s, volta ao menu (reinício do processo) e no processo novo entra pelo Continuar e faz uma volta
    /// pelos seis bairros. Cada trecho tem também a memória segundo o Windows e a placa (<see cref="Mundo.MemoriaVideo"/>): working
    /// set e commit do processo, vídeo dedicado/orçamento e compartilhado (fim e pico do trecho).</para>
    /// </summary>
    public class PercursoTeste : MonoBehaviour
    {
        const float VELOCIDADE = 10f;
        /// <summary>Ordem do plano: Vila do Alto → Centro Reelo → Praça do Vento → Laje Nova → Parque do Salto → Arena Reelo (centros de PovoarCidade).</summary>
        static readonly (string nome, Vector2 xz)[] Bairros =
        {
            ("Vila do Alto", new Vector2(0f, -50f)), ("Centro Reelo", new Vector2(371f, 371.5f)), ("Praça do Vento", new Vector2(771f, 40f)),
            ("Laje Nova", new Vector2(-10f, 323f)), ("Parque do Salto", new Vector2(778f, 354f)), ("Arena Reelo", new Vector2(371f, 49f)),
        };

        public static bool Pedido => Arg("-percurso") || Arg("-percurso-curto") || Arg("-conferir") || Arg(NOVO);
        /// <summary>Começa pelo Novo Jogo (quarto do prólogo) e não pelo Continuar (06/11/2026, agente RR).</summary>
        const string NOVO = "-percurso-novo", DEPOIS_QUARTO = "-percurso-depois-do-quarto";
        const float QUARTO_S = 60f;
        /// <summary><c>-percurso-curto</c>: uma perna (Vila ↔ Centro), mapa 3×, pausa e o reinício da partida (~7 min; comparação do mapa).</summary>
        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
        static PercursoTeste atual;
        bool curto, comReinicio;
        readonly StringBuilder linhas = new StringBuilder();
        MedidorTrecho m;

        /// <summary>Começa uma vez por execução (a recarga da cena não cria outro). <paramref name="curto"/> = só a 1ª perna, sem reinício (editor).</summary>
        public static void Comecar(bool curto)
        {
            if (atual != null) return;
            Demo.EstadoDemo.SemGravar = true;   // o teste não grava o save do jogador
            var go = new GameObject("PercursoTeste");
            DontDestroyOnLoad(go);
            atual = go.AddComponent<PercursoTeste>();
            atual.curto = curto || Arg("-percurso-curto");
            atual.comReinicio = !curto;
        }

        static Jogo J => FindFirstObjectByType<Jogo>();
        /// <summary>No menu inicial: o leve (cena Abertura) ou, no editor com a cidade aberta, o menu por cima da cidade.</summary>
        static bool NoMenu => Demo.TelaAbertura.MenuAberto || (J != null && J.PercursoNoMenu);

        /// <summary>Processo novo depois do reinício (ReinicioMenu): continua o percurso da 2ª parte.</summary>
        static bool Retomar => Arg("-percurso-retomar");
        const string PARTE1 = "percurso_parte1.txt";
        /// <summary>Hora (UTC, ms) em que o percurso começou — no processo novo, a do processo anterior.</summary>
        long inicioMs;
        static long AgoraMs => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        IEnumerator Start()
        {
            m = new MedidorTrecho();
            float t0 = Time.realtimeSinceStartup;
            inicioMs = AgoraMs - (long)(t0 * 1000f);
            if (Retomar) { yield return Retomada(); yield break; }
            if (Arg("-conferir")) { yield return Entrar("abertura (até o menu)", t0); yield return Conferir(); Fechar(); yield break; }   // não grava o percurso.txt
            if (Arg(NOVO)) { yield return NovoJogo(t0); yield break; }
            yield return Entrar("abertura (até o menu)", t0);
            yield return Esperar("parado no início", curto ? 3f : 20f);

            int voltas = curto ? 1 : 2;
            for (int volta = 1; volta <= voltas; volta++) yield return Volta($"v{volta}", curto ? 2 : Bairros.Length);

            if (comReinicio)
            {
                // reinício da partida: volta ao menu leve (a cidade descarrega) e entra de novo pelo Continuar (a foto do mapa e os
                // sistemas se recriam). Sem a cena Abertura no build: recarrega a cidade, como antes.
                bool leve = SceneUtility.GetBuildIndexByScenePath(Demo.TelaAbertura.CAMINHO) >= 0;
                // 05/11/2026 (agente N): na build Windows a volta ao menu REINICIA o processo (Demo.ReinicioMenu) — esta parte
                // fica gravada em percurso_parte1.txt (e num percurso.txt parcial) e o processo novo continua em Retomada()
                if (leve && Demo.ReinicioMenu.Disponivel)
                {
                    linhas.AppendLine($"reinício: voltar ao menu → salvar e reiniciar o processo (pid {System.Diagnostics.Process.GetCurrentProcess().Id}; memória alocada pela Unity ao sair {MedidorTrecho.RamAgoraMb():F0} MB)");
                    Gravar(t0, " (PARCIAL: o processo novo continua o percurso)");
                    try { File.WriteAllText(Path.Combine(Pasta(), PARTE1), linhas.ToString()); } catch (System.Exception e) { Debug.LogWarning("[Percurso] parte 1: " + e.Message); }
                }
                m.Comecar(leve ? "reinício: voltar ao menu leve (cidade descarregada)" : "reinício: recarregar a cidade até o menu");
                float tR = Time.realtimeSinceStartup;
                if (leve) Demo.ReinicioMenu.VoltarAoMenu("-percurso-retomar", "-percurso-inicio-ms", inicioMs.ToString(), "-percurso-reinicio-ms", AgoraMs.ToString());
                else CargaCidade.Recarregar();   // 06/11 (agente QQ): cidade pelo Addressables na build otimizada
                yield return null;
                while (!NoMenu) { m.Quadro(); yield return null; }
                linhas.AppendLine(m.Fechar($" | {Time.realtimeSinceStartup - tR:F1} s"));
                if (leve) yield return Esperar("menu leve depois do reinício", 5f);
                yield return Entrar(null, 0f);
                yield return Esperar("parado depois do reinício", 20f);
                yield return Volta("v3 (após reinício)", 2);
            }

            Gravar(t0);
            Fechar();
        }

        void Fechar()
        {
            m.Liberar();
            if (!Application.isEditor) Application.Quit();
            else { atual = null; Destroy(gameObject); }
        }

        /// <summary>
        /// 2ª parte no processo novo (05/11/2026, agente N): junta as linhas da 1ª (percurso_parte1.txt), mede o processo novo até
        /// o menu leve (o tempo conta desde o pedido no processo anterior: escurecer + fechar + abrir) e segue como antes.
        /// </summary>
        IEnumerator Retomada()
        {
            var arq1 = Path.Combine(Pasta(), PARTE1);
            try { if (File.Exists(arq1)) { linhas.Append(File.ReadAllText(arq1)); File.Delete(arq1); } else linhas.AppendLine("(sem " + PARTE1 + ": a 1ª parte não foi gravada)"); }
            catch (System.Exception e) { linhas.AppendLine("(" + PARTE1 + ": " + e.Message + ")"); }
            if (long.TryParse(Demo.ReinicioMenu.Valor("-percurso-inicio-ms"), out long i0)) inicioMs = i0;
            long.TryParse(Demo.ReinicioMenu.Valor("-percurso-reinicio-ms"), out long pedido);
            m.Comecar("reinício: processo novo até o menu leve");
            while (!NoMenu) { m.Quadro(); yield return null; }
            float desdePedido = pedido > 0 ? (AgoraMs - pedido) / 1000f : -1f;
            linhas.AppendLine(m.Fechar($" | {desdePedido:F1} s desde o pedido no processo anterior (este abriu há {Time.realtimeSinceStartup:F1} s; pid {System.Diagnostics.Process.GetCurrentProcess().Id})"));
            yield return Esperar("menu leve depois do reinício", 5f);
            yield return Entrar(null, 0f);
            bool depoisQuarto = Arg(DEPOIS_QUARTO);
            yield return Esperar(depoisQuarto ? "cidade pelo Continuar, parado" : "parado depois do reinício", 20f);
            yield return Volta(depoisQuarto ? "v1 (depois do quarto)" : "v3 (após reinício)", depoisQuarto ? Bairros.Length : 2);
            Gravar(Time.realtimeSinceStartup - (AgoraMs - inicioMs) / 1000f);
            Fechar();
        }

        /// <summary>
        /// Conferência visual na build (05/11/2026, agente W): <c>-conferir &lt;arquivo&gt;</c> entra pelo "Continuar" (save só lido, nunca
        /// gravado) e segue o roteiro do arquivo, uma ordem por linha (# = comentário; "-" no y = no chão):
        /// <c>foto NOME peX peY peZ olhaX olhaY olhaZ [espera_s=6] [dist_câmera=0 → 1ª pessoa]</c>,
        /// <c>rosto NOME [dist=2.3] [espera_s=3]</c> (câmera de frente para o jogador), <c>ir peX peY peZ</c>, <c>esperar S</c>.
        /// As fotos são do próprio jogo (ScreenCapture, sem câmera extra) em <c>conferir/</c> ao lado do .exe, e cada uma vira uma
        /// linha em <c>conferir/conferir.txt</c> com a posição e o estado das roupas tingidas (TingirRoupas.Diagnostico).
        /// </summary>
        IEnumerator Conferir()
        {
            var arq = Demo.ReinicioMenu.Valor("-conferir");
            var dir = Path.Combine(Pasta(), "conferir");
            Directory.CreateDirectory(dir);
            var log = new StringBuilder();
            string[] roteiro;
            try { roteiro = File.ReadAllLines(arq); }
            catch (System.Exception e) { linhas.AppendLine("conferir: sem roteiro (" + arq + "): " + e.Message); yield break; }
            float F(string[] p, int i, float padrao) => i < p.Length && p[i] != "-" && float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : padrao;
            var j = J;
            for (int n = 0; n < roteiro.Length; n++)
            {
                var l = roteiro[n].Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                var p = l.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                switch (p[0])
                {
                    case "esperar":
                        for (float t = 0, s = F(p, 1, 1f); t < s; t += Time.unscaledDeltaTime) yield return null;
                        break;
                    case "ir":
                        j.ConferirPor(new Vector3(F(p, 1, 0f), F(p, 2, float.NaN), F(p, 3, 0f)));
                        break;
                    case "foto":
                    case "rosto":
                    {
                        bool rosto = p[0] == "rosto";
                        string nome = p.Length > 1 ? p[1] : "foto_" + n;
                        Vector3 olha = Vector3.zero; float espera, dist;
                        if (rosto) { dist = F(p, 2, 2.3f); espera = F(p, 3, 3f); }
                        else
                        {
                            j.ConferirPor(new Vector3(F(p, 2, 0f), F(p, 3, float.NaN), F(p, 4, 0f)));
                            olha = new Vector3(F(p, 5, 0f), F(p, 6, 0f), F(p, 7, 0f));
                            espera = F(p, 8, 6f); dist = F(p, 9, 0f);
                        }
                        // espera o bairro/LOD carregar com a câmera já apontada (cada quadro: a assistência puxaria de volta)
                        for (float t = 0; t < espera; t += Time.unscaledDeltaTime) { j.ConferirOlhar(olha, rosto, dist); yield return null; }
                        j.ConferirOlhar(olha, rosto, dist);
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, nome + ".png"));
                        var cam = Camera.main;
                        log.AppendLine($"{nome} | jogador {j.PercursoPosicao.ToString("F2")} | câmera {(cam != null ? cam.transform.position.ToString("F2") : "-")} | olha {olha.ToString("F2")} | t {Time.realtimeSinceStartup:F0} s | {Avatares.TingirRoupas.Diagnostico()}");
                        yield return new WaitForSecondsRealtime(0.4f);
                        break;
                    }
                    // 08/12/2026 (pente fino de design, Claude): "ui ALVO [arg]" abre uma tela para conferir o layout e
                    // "tela NOME [espera_s=1.5]" fotografa sem mexer no jogador nem na câmera (ver AbrirTela)
                    case "ui":
                        log.AppendLine(AbrirTela(p));
                        break;
                    case "tela":
                    {
                        string nome = p.Length > 1 ? p[1] : "tela_" + n;
                        for (float t = 0, s = F(p, 2, 1.5f); t < s; t += Time.unscaledDeltaTime) yield return null;
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, nome + ".png"));
                        log.AppendLine($"{nome} | tela {Screen.width}x{Screen.height} | t {Time.realtimeSinceStartup:F0} s");
                        yield return new WaitForSecondsRealtime(0.4f);
                        break;
                    }
                    case "censo":
                        log.AppendLine(Censo(p.Length > 1 ? p[1] : "censo", j.PercursoPosicao, F(p, 2, 60f)));
                        break;
                    default:
                        log.AppendLine("linha " + (n + 1) + " não entendida: " + l);
                        break;
                }
            }
            j.ConferirFim();
            try { File.WriteAllText(Path.Combine(dir, "conferir.txt"), log.ToString()); } catch (System.Exception e) { Debug.LogWarning("[Conferir] " + e.Message); }
            linhas.Append(log);
            Debug.Log("[Conferir] fotos em " + dir + "\n" + log);
        }

        /// <summary>
        /// 08/12/2026 (pente fino de design, Claude): <c>ui ALVO [arg]</c> no roteiro do -conferir (save só lido) abre uma tela para a
        /// foto <c>tela</c>. ALVO: <c>loja pipas|roupas|bicicletaria|skate|barbearia|bau</c>, <c>bag</c>, <c>mapa</c>,
        /// <c>menu pausa|inicio</c>, <c>config</c>, <c>dialogo</c>, <c>pergunta</c>, <c>escolha</c>, <c>fechar</c> (fecha todas).
        /// </summary>
        static string AbrirTela(string[] p)
        {
            string alvo = p.Length > 1 ? p[1] : "", arg = p.Length > 2 ? p[2] : null;
            var inv = FindFirstObjectByType<Demo.Inventario>();
            var mapa = FindFirstObjectByType<UI.GpsMapa>();
            var menu = FindFirstObjectByType<Demo.MenuInicial>();
            var dlg = FindFirstObjectByType<Demo.Dialogo>();
            var esc = FindFirstObjectByType<Historia.EscolhaUI>();
            switch (alvo)
            {
                case "loja":
                    if (inv == null) return "ui loja: sem Inventario";
                    inv.Abrir(arg); return "ui loja " + arg;
                case "bag":
                    if (inv == null) return "ui bag: sem Inventario";
                    inv.Abrir(); return "ui bag";
                case "mapa":
                    if (mapa == null) return "ui mapa: sem GpsMapa";
                    mapa.Abrir(true); return "ui mapa";
                case "menu":
                    if (menu == null) return "ui menu: sem MenuInicial";
                    menu.Mostrar(true, arg != "inicio", true); return "ui menu " + (arg ?? "pausa");
                case "config":
                {
                    if (menu == null) return "ui config: sem MenuInicial";
                    if (!menu.Aberto) menu.Mostrar(true, true, true);
                    var abrir = typeof(Demo.MenuInicial).GetMethod("AbrirConfig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (abrir == null) return "ui config: sem AbrirConfig";
                    abrir.Invoke(menu, new object[] { true }); return "ui config";
                }
                case "dialogo":
                    if (dlg == null) return "ui dialogo: sem Dialogo";
                    dlg.Falar(null, Demo.Dialogo.F("Digo", "Fala aí! Essa é uma fala comprida de teste, para ver se o texto quebra a linha certinho dentro do balão e não encosta na borda nem no botão de continuar."));
                    return "ui dialogo";
                case "pergunta":
                    if (dlg == null) return "ui pergunta: sem Dialogo";
                    dlg.Perguntar("Digo", "Pergunta de teste com duas respostas: as duas cabem nos botões?", "Bora, partiu!", null, "Agora não, depois", null);
                    return "ui pergunta";
                case "escolha":
                    if (esc == null) return "ui escolha: sem EscolhaUI";
                    esc.Perguntar("Digo", "Escolha de teste com três respostas de tamanhos diferentes:", new[] { "Curta", "Uma resposta de tamanho médio", "Uma resposta bem mais comprida que as outras para ver a quebra" }, null);
                    return "ui escolha";
                case "fechar":
                    if (inv != null && inv.Aberto) inv.Fechar();
                    if (mapa != null && mapa.open) mapa.Abrir(false);
                    if (menu != null)
                    {
                        typeof(Demo.MenuInicial).GetMethod("AbrirConfig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(menu, new object[] { false });
                        if (menu.Aberto) menu.Mostrar(false);
                    }
                    if (dlg != null) dlg.Cancelar();
                    if (esc != null) esc.Cancelar();
                    return "ui fechar";
                default:
                    return "ui: alvo não entendido: " + alvo;
            }
        }

        /// <summary>
        /// Novo Jogo (06/11/2026, agente RR): do menu leve aperta "Começar de novo" (o save fica intacto: SemGravar), mede o
        /// carregamento com o vídeo da Cutscene 1 até o controle no quarto, o quarto parado, e volta ao menu (reinício do processo)
        /// para o processo novo seguir pela cidade (<see cref="Retomada"/> com <see cref="DEPOIS_QUARTO"/>).
        /// </summary>
        IEnumerator NovoJogo(float t0)
        {
            m.Comecar("abertura (até o menu)");
            while (!NoMenu) { m.Quadro(); yield return null; }
            linhas.AppendLine(m.Fechar($" | desde o início do app {Time.realtimeSinceStartup:F1} s"));
            yield return Esperar("menu parado", 5f);
            m.Comecar("Novo Jogo: carregamento + Cutscene 1 até o controle no quarto");
            float tA = Time.realtimeSinceStartup;
            var mi = Demo.TelaAbertura.MenuAberto ? FindFirstObjectByType<Demo.MenuInicial>() : null;
            if (mi != null && mi.aoReiniciar != null) mi.aoReiniciar();   // "Começar de novo" (Novo Jogo); o teste não apaga o save
            else if (mi != null) mi.aoComecar?.Invoke();
            while ((J == null || !J.PercursoNoJogo) && Time.realtimeSinceStartup - tA < 300f) { m.Quadro(); yield return null; }
            linhas.AppendLine(m.Fechar($" | {Time.realtimeSinceStartup - tA:F1} s até o controle | cena {SceneManager.GetActiveScene().name}"));
            yield return Esperar("quarto do prólogo parado", QUARTO_S);
            if (Demo.ReinicioMenu.Disponivel)
            {
                linhas.AppendLine("quarto → menu: reiniciar o processo e seguir pela cidade (Continuar)");
                Gravar(t0, " (PARCIAL: o processo novo continua pela cidade)");
                try { File.WriteAllText(Path.Combine(Pasta(), PARTE1), linhas.ToString()); } catch (System.Exception e) { Debug.LogWarning("[Percurso] parte 1: " + e.Message); }
                Demo.ReinicioMenu.VoltarAoMenu("-percurso-retomar", DEPOIS_QUARTO, "-percurso-inicio-ms", inicioMs.ToString(), "-percurso-reinicio-ms", AgoraMs.ToString());
                yield break;
            }
            Gravar(t0);
            Fechar();
        }

        /// <summary>
        /// 10/11/2026 (Centro vazio só na build): <c>censo NOME [raio=60]</c> no roteiro do -conferir — quantos moradores há a até
        /// <paramref name="raio"/> m do jogador e em que estado (ativo, recolhido, em casa, montado, malha ligada), a cena de cada um
        /// e os 5 mais perto.
        /// </summary>
        static string Censo(string nome, Vector3 pj, float raio)
        {
            int tot = 0, ativo = 0, rec = 0, casa = 0, mont = 0, malha = 0, todos = 0, inativos = 0, naFoto = 0;
            var cenas = new Dictionary<string, int>(); var perto = new List<(float d, string s)>();
            foreach (var m in Object.FindObjectsByType<Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                todos++; if (!m.gameObject.activeInHierarchy) inativos++;
                float d = Vector3.Distance(m.transform.position, pj);
                var av = m.GetComponent<Avatares.AvatarJogador>();
                bool lig = false;
                if (av != null && av.Raiz != null) foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled && r.gameObject.activeInHierarchy) { lig = true; break; }
                bool re = m.GetComponent<GTA4.ControleMorador.Recolhido>() != null;
                var ag = m.GetComponent<AgendaNpc>(); bool ca = ag != null && ag.Escondido;
                // onde a malha está de verdade (centro dos bounds das SkinnedMeshRenderer) e o que há entre a câmera e ela
                string onde = "";
                if (av != null && av.Raiz != null)
                {
                    var bb = new Bounds(); bool tem = false; int vis = 0;
                    foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!tem) { bb = r.bounds; tem = true; } else bb.Encapsulate(r.bounds); if (r.isVisible) vis++; }
                    var cam = Camera.main;
                    string tapa = "-";
                    if (cam != null && tem && Physics.Linecast(cam.transform.position, bb.center, out var hl, ~0, QueryTriggerInteraction.Ignore) && !hl.transform.IsChildOf(m.transform))
                        tapa = hl.collider.name + " a " + hl.distance.ToString("F0") + " m";
                    if (vis > 0 && tapa == "-" && d <= raio) naFoto++;
                    onde = $" pos {m.transform.position:F1} malha {(tem ? bb.center.ToString("F1") + " tam " + bb.size.ToString("F1") : "-")} raiz {av.Raiz.position:F1} visível {vis} tapa {tapa}";
                }
                perto.Add((d, $"{m.name} {d:F0} m {(m.gameObject.activeInHierarchy ? "" : "INATIVO ")}{(av != null && av.Raiz != null ? "montado" : "sem avatar")}{(lig ? "" : " malha desligada")}{(re ? " recolhido" : "")}{(ca ? " em casa" : "")}{onde}"));
                if (d > raio) continue;
                tot++; if (m.gameObject.activeInHierarchy) ativo++; if (re) rec++; if (ca) casa++;
                if (av != null && av.Raiz != null) mont++; if (lig) malha++;
                var cn = m.gameObject.scene.name; cenas[cn] = cenas.TryGetValue(cn, out var k) ? k + 1 : 1;
            }
            perto.Sort((a, b) => a.d.CompareTo(b.d));
            var sb = new StringBuilder($"{nome} | jogador {pj:F0} | moradores no mundo {todos} (inativos {inativos}) | a {raio:F0} m: {tot}, ativos {ativo}, recolhidos {rec}, em casa {casa}, montados {mont}, malha ligada {malha}, NA FOTO (na tela e sem nada na frente) {naFoto} | cenas:");
            foreach (var kv in cenas) sb.Append($" {kv.Key} {kv.Value}");
            sb.Append(" | mais perto:");
            for (int i = 0; i < Mathf.Min(12, perto.Count); i++) sb.Append(" [" + perto[i].s + "]");
            Debug.Log("[Censo] " + sb);
            return sb.ToString();
        }

        static string Pasta() => Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? Application.persistentDataPath : Path.GetDirectoryName(Application.dataPath) ?? ".";

        /// <summary>Espera o menu (se <paramref name="abertura"/> não é nulo, mede desde o início do app) e entra pelo "Continuar".</summary>
        IEnumerator Entrar(string abertura, float t0)
        {
            if (J != null && J.PercursoNoJogo) yield break;   // editor: o teste começou já dentro do jogo
            if (abertura != null)
            {
                m.Comecar(abertura);
                while (!NoMenu) { m.Quadro(); yield return null; }
                linhas.AppendLine(m.Fechar($" | desde o início do app {Time.realtimeSinceStartup:F1} s ({(Demo.TelaAbertura.MenuAberto ? "menu leve, sem a cidade" : "menu por cima da cidade")})"));
                yield return Esperar("menu parado", 5f);
            }
            m.Comecar("ativação da cidade (Continuar → controle)");
            float tA = Time.realtimeSinceStartup;
            if (Demo.TelaAbertura.MenuAberto) Demo.TelaAbertura.PercursoContinuar();   // carrega a cidade a partir daqui
            else J.PercursoContinuar();
            while (J == null || !J.PercursoNoJogo) { m.Quadro(); yield return null; }
            linhas.AppendLine(m.Fechar($" | {Time.realtimeSinceStartup - tA:F1} s até o controle"));
        }

        /// <summary>Ida pelos <paramref name="nBairros"/> primeiros bairros, mapa 3×, volta e menu de pausa.</summary>
        IEnumerator Volta(string v, int nBairros)
        {
            for (int i = 1; i < nBairros; i++)
            {
                yield return Andar($"{v} ida {Bairros[i - 1].nome} → {Bairros[i].nome}", Bairros[i].xz);
                yield return Esperar($"{v} parado em {Bairros[i].nome}", 8f);
                yield return Girar($"{v} girando a câmera 2 voltas em {Bairros[i].nome}", 8f);
            }
            m.Comecar($"{v} mapa aberto/fechado 3×");
            for (int k = 0; k < 3; k++)
            {
                J.PercursoMapa(); for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { m.Quadro(); yield return null; }
                J.PercursoMapa(); for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { m.Quadro(); yield return null; }
            }
            linhas.AppendLine(m.Fechar(""));
            for (int i = nBairros - 2; i >= 0; i--) yield return Andar($"{v} volta → {Bairros[i].nome}", Bairros[i].xz);
            m.Comecar($"{v} menu de pausa");
            J.PercursoPausa(true);
            for (float t = 0; t < 5f; t += Time.unscaledDeltaTime) { m.Quadro(); yield return null; }
            J.PercursoPausa(false);
            linhas.AppendLine(m.Fechar(""));
            yield return Esperar($"{v} parado depois do menu", 10f);
        }

        /// <summary>
        /// 06/11/2026 (agente QQ, streaming por campo de visão): parado, a câmera dá 2 voltas inteiras em <paramref name="s"/> s — mede
        /// a carga/descarga das células que entram e saem do campo de visão (memória e picos ao girar).
        /// </summary>
        IEnumerator Girar(string nome, float s)
        {
            m.Comecar(nome);
            var campo = typeof(Jogo).GetField("rig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var rig = campo != null && J != null ? campo.GetValue(J) as CameraRig : null;
            for (float t = 0; t < s; t += Time.unscaledDeltaTime)
            {
                if (rig != null) rig.yaw += 4f * Mathf.PI * Time.unscaledDeltaTime / s;
                m.Quadro(); yield return null;
            }
            linhas.AppendLine(m.Fechar(rig == null ? " | sem câmera" : ""));
        }

        IEnumerator Esperar(string nome, float s)
        {
            m.Comecar(nome);
            for (float t = 0; t < s; t += Time.unscaledDeltaTime) { m.Quadro(); yield return null; }
            linhas.AppendLine(m.Fechar(""));
        }

        /// <summary>Leva o jogador até o centro do bairro (caminho do NavMesh; onde ele se parte, em linha reta).</summary>
        IEnumerator Andar(string nome, Vector2 destino)
        {
            m.Comecar(nome);
            var j = J;
            var de = j.PercursoPosicao;
            var pontos = j.PercursoCaminho(de, destino, out string tipo);
            float metros = 0f;
            for (int i = 1; i < pontos.Count; i++)
            {
                var p0 = pontos[i - 1]; var p1 = pontos[i];
                float d = Vector3.Distance(new Vector3(p0.x, 0, p0.z), new Vector3(p1.x, 0, p1.z));
                for (float s = 0f; s < d; )
                {
                    s = Mathf.Min(d, s + VELOCIDADE * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
                    J.PercursoMover(Vector3.Lerp(p0, p1, d > 0 ? s / d : 1f), p1 - p0);
                    m.Quadro(); yield return null;
                }
                metros += d;
            }
            linhas.AppendLine(m.Fechar($" | {metros:F0} m em {pontos.Count - 1} trechos ({tipo})"));
        }

        void Gravar(float t0, string marca = "")
        {
            var args = System.Environment.GetCommandLineArgs();
            var sb = new StringBuilder();
            sb.AppendLine($"Pipa Verse — percurso de teste, {System.DateTime.Now:dd/MM/yyyy HH:mm}, versão {Application.version}");
            sb.AppendLine($"Placa: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), vídeo {SystemInfo.graphicsMemorySize} MB | CPU {SystemInfo.processorType} ({SystemInfo.processorCount} núcleos, {SystemInfo.processorFrequency} MHz) | RAM {SystemInfo.systemMemorySize} MB | {SystemInfo.operatingSystem}");
            sb.AppendLine($"Tela {Screen.width}x{Screen.height} | qualidade {QualitySettings.names[QualitySettings.GetQualityLevel()]} | máquina fraca {Demo.MenuInicial.MaquinaFraca} | mapa {(UI.FotoAerea.CapturaAoVivo ? "captura ao vivo" : "imagem pronta")} | args {string.Join(" ", args, 1, args.Length - 1)}");
            sb.AppendLine(MedidorTrecho.Cabecalho);
            sb.Append(linhas);
            sb.AppendLine($"total {Time.realtimeSinceStartup - t0:F0} s{marca}");
            var arq = Path.Combine(Pasta(), "percurso.txt");
            try { File.WriteAllText(arq, sb.ToString()); } catch { arq = Path.Combine(Application.persistentDataPath, "percurso.txt"); File.WriteAllText(arq, sb.ToString()); }
            Debug.Log("[Percurso] gravado em " + arq + "\n" + sb);
        }

        /// <summary>Junta as medidas de um trecho: tempos de quadro, FrameTiming (CPU/GPU) e memória (ProfilerRecorder, válidos no Release).</summary>
        sealed class MedidorTrecho
        {
            public const string Cabecalho = "trecho | s | fps | quadro p50/p95/p99/máx ms | picos >50/>100 ms | CPU ms | GPU ms | RAM usada MB (fim/pico) | GC MB | texturas MB | malhas MB | desenhos | info | Windows: RAM ws fim/pico MB | commit fim/pico MB | vídeo dedicada fim/pico/orçamento MB | compartilhada fim/pico MB";
            readonly List<float> ms = new List<float>(4096);
            readonly FrameTiming[] ft = new FrameTiming[1];
            ProfilerRecorder rSis = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory"),
                rTot = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory"),
                rGc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory"),
                rMalha = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Mesh Memory"),
                rDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            string nome; float inicio; double cpu, gpu, draws; int nT, nD; long picoRam;

            // 06/11/2026 (agente RR): memória pelo Windows e pela placa (MemoriaVideo), lida a cada 0,25 s
            Mundo.MemoriaVideo.Leitura mem; float picoWs, picoCommit, picoVid, picoComp, proxMem;

            public void Comecar(string n) { nome = n; inicio = Time.realtimeSinceStartup; ms.Clear(); cpu = gpu = draws = 0; nT = nD = 0; picoRam = 0; picoWs = picoCommit = picoVid = picoComp = 0; LerMem(); }

            void LerMem()
            {
                mem = Mundo.MemoriaVideo.Ler(); proxMem = Time.realtimeSinceStartup + 0.25f;
                picoWs = Mathf.Max(picoWs, mem.wsMb); picoCommit = Mathf.Max(picoCommit, mem.commitMb);
                picoVid = Mathf.Max(picoVid, mem.vidLocalMb); picoComp = Mathf.Max(picoComp, mem.vidNaoLocalMb);
            }

            long Ram() => rSis.Valid && rSis.LastValue > 0 ? rSis.LastValue : rTot.Valid ? rTot.LastValue : 0;

            /// <summary>RAM usada agora (MB), para a linha do reinício.</summary>
            public static float RamAgoraMb() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);

            public void Quadro()
            {
                ms.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; gpu += ft[0].gpuFrameTime; nT++; }
                if (rDraw.Valid) { draws += rDraw.LastValue; nD++; }
                picoRam = System.Math.Max(picoRam, Ram());
                if (Time.realtimeSinceStartup >= proxMem) LerMem();
            }

            public string Fechar(string info)
            {
                LerMem();
                float dur = Time.realtimeSinceStartup - inicio;
                var o = new List<float>(ms); o.Sort();
                float P(float q) => o.Count == 0 ? 0 : o[Mathf.Clamp(Mathf.CeilToInt(q * o.Count) - 1, 0, o.Count - 1)];
                int p50 = 0, p100 = 0; foreach (var v in ms) { if (v > 50f) p50++; if (v > 100f) p100++; }
                float Mb(long b) => b / (1024f * 1024f);
                return $"{nome} | {dur:F1} | {(dur > 0 ? ms.Count / dur : 0):F0} | {P(0.5f):F1}/{P(0.95f):F1}/{P(0.99f):F1}/{(o.Count > 0 ? o[o.Count - 1] : 0):F0} | {p50}/{p100} | " +
                       $"{(nT > 0 ? cpu / nT : 0):F1} | {(nT > 0 ? gpu / nT : 0):F1} | {Mb(Ram()):F0}/{Mb(picoRam):F0} | {(rGc.Valid ? Mb(rGc.LastValue) : 0):F0} | " +
                       $"{Mb((long)Texture.totalTextureMemory):F0} | {(rMalha.Valid ? Mb(rMalha.LastValue) : 0):F0} | {(nD > 0 ? draws / nD : 0):F0}{info} | {Mundo.StreamingSetores.Estado} | câmeras ligadas {Camera.allCamerasCount} | " +
                       $"{mem.wsMb:F0}/{picoWs:F0} | {mem.commitMb:F0}/{picoCommit:F0} | {mem.vidLocalMb:F0}/{picoVid:F0}/{mem.vidLocalOrcMb:F0} | {mem.vidNaoLocalMb:F0}/{picoComp:F0}";
            }

            public void Liberar() { rSis.Dispose(); rTot.Dispose(); rGc.Dispose(); rMalha.Dispose(); rDraw.Dispose(); }
        }
    }
}
