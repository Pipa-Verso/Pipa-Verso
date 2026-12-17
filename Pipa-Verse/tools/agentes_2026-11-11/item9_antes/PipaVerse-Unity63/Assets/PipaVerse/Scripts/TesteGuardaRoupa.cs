using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Teste do guarda-roupa do quarto do Prólogo (10/11/2026). Com <c>-teste-guarda-roupa</c>: no menu leve aperta "Começar"
    /// (sem gravar o save), pula as cutscenes, e no quarto faz o caminho do Eduardo — aparência feita no espelho, depois o E em
    /// frente ao guarda-roupa — e confere QUAL tela abriu (roupas ou aparência), com foto. Repete com os dois já feitos, em frente
    /// a cada um. Resultado em <c>teste_guarda_roupa.txt</c> e fotos <c>teste_guarda_roupa_*.png</c> ao lado do executável.
    /// </summary>
    public class TesteGuardaRoupa : MonoBehaviour
    {
        string pasta, arquivo;
        readonly StringBuilder sb = new StringBuilder();
        int falhas;

        static bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Iniciar()
        {
            if (!Arg("-teste-guarda-roupa")) return;
            Demo.EstadoDemo.SemGravar = true;   // o teste nunca grava o save do jogador
            var go = new GameObject("TesteGuardaRoupa");
            DontDestroyOnLoad(go);
            go.AddComponent<TesteGuardaRoupa>();
        }

        void Awake()
        {
            if (FindObjectsByType<TesteGuardaRoupa>(FindObjectsSortMode.None).Length > 1) { Destroy(gameObject); return; }   // um teste só
            pasta = Path.GetDirectoryName(Application.dataPath) ?? ".";
            arquivo = Path.Combine(pasta, "teste_guarda_roupa.txt");
            Application.runInBackground = true;
        }

        void Linha(string s)
        {
            Debug.Log("[TesteGuardaRoupa] " + s);
            sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} | {s}");
            try { File.WriteAllText(arquivo, sb.ToString(), Encoding.UTF8); } catch { }
        }

        IEnumerator Start()
        {
#if GENIES_SDK
            Jogo.PularCutscenesTeste = true;
            float t = 0f;
            while (!Demo.TelaAbertura.MenuAberto && t < 90f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(3f);
            Demo.TelaAbertura.PercursoComecar();
            Jogo j = null; t = 0f;
            while (t < 180f)
            {
                j = FindFirstObjectByType<Jogo>();
                if (j != null && j.EmPrologo && j.TesteNoQuarto) break;
                t += Time.unscaledDeltaTime; yield return null;
            }
            if (j == null || !j.TesteNoQuarto) { Linha("FALHA: não chegou ao quarto"); Application.Quit(); yield break; }
            Linha($"no quarto ({t:F1} s)");
            // o caminho do jogo até o quarto da criança: falas (E) e os pontos de E na ordem (caixa, foto, carretel)
            t = 0f;
            while (!j.TesteNoQuartoCrianca && t < 240f)
            {
                if (j.TesteDialogoAtivo) j.TesteAvancarDialogo();
                else
                {
                    var i = j.TestePrimeiroInterativo();
                    if (i != null)
                    {
                        Linha("E em " + i.name);
                        bool carretel = i.name.Contains("Carretel");
                        i.aoInteragir?.Invoke();
                        if (carretel) yield return FotosCarretel(j);
                    }
                }
                yield return new WaitForSecondsRealtime(1.2f); t += 1.2f;
            }
            if (!j.TesteNoQuartoCrianca) { Linha("FALHA: não chegou ao quarto da criança"); Application.Quit(); yield break; }
            // as falas do quarto da criança até aparecerem os pontos de E (espelho, guarda-roupa, caderno)
            t = 0f;
            while (j.TesteInterativo(true) == null && t < 60f) { if (j.TesteDialogoAtivo) j.TesteAvancarDialogo(); yield return new WaitForSecondsRealtime(1.2f); t += 1.2f; }
            Linha($"quarto da criança: espelho {(j.TesteInterativo(false) != null)} guarda-roupa {(j.TesteInterativo(true) != null)}");
            // o avatar precisa estar pronto para o guarda-roupa abrir
            yield return new WaitForSecondsRealtime(10f);

            // caso A: nada feito, E na frente do guarda-roupa → pergunta → 1 = ROUPAS (Voltar)
            yield return Caso(j, "A_nada_feito_E_no_guarda_roupa", true, true);
            // caso 0: E no espelho abre a APARÊNCIA; confirma de verdade (como o Eduardo: "configuro a aparência")
            yield return Caso(j, "0_E_no_espelho_confirma", false, false, true);
            // caso 1 (o do Eduardo): aparência feita, roupa não; E em frente ao guarda-roupa tem que abrir as ROUPAS
            yield return Caso(j, "1_aparencia_feita_E_no_guarda_roupa", true, true);
            // caso 2: os dois feitos; E em frente ao guarda-roupa = roupas; em frente ao espelho = aparência
            j.TesteEspelhoFeito(true);
            yield return Caso(j, "2_dois_feitos_E_no_guarda_roupa", true, true);
            j.TesteEspelhoFeito(true);
            yield return Caso(j, "3_dois_feitos_E_no_espelho", false, false);
            Linha(falhas == 0 ? "RESULTADO: PASSOU (5 de 5)" : $"RESULTADO: FALHOU ({falhas} de 5)");
            yield return new WaitForSecondsRealtime(2f);
#else
            Linha("sem GENIES_SDK: nada a testar");
            yield return null;
#endif
            Application.Quit();
        }

#if GENIES_SDK
        /// <summary>Girando o carretel: foto a cada 0,4 s e onde estão a câmera e a cabeça (câmera tem que estar nos olhos).</summary>
        IEnumerator FotosCarretel(Jogo j)
        {
            for (int k = 0; k < 24; k++)
            {
                yield return new WaitForEndOfFrame();
                var cam = Camera.main; var cab = j.TesteCabeca;
                string nome = $"carretel_{k:00}";
                ScreenCapture.CaptureScreenshot(Path.Combine(pasta, "teste_" + nome + ".png"));
                Linha($"{nome}: girando {j.TesteGirandoCarretel} | câmera {(cam != null ? cam.transform.position.ToString("F3") + " olha " + cam.transform.forward.ToString("F2") : "-")} | " +
                      $"carretel {j.TesteCarretelPos:F3} ângulo {(cam != null ? Vector3.Angle(cam.transform.forward, j.TesteCarretelPos - cam.transform.position).ToString("F0") : "-")}° | " + $"cabeça {(cab != null ? cab.position.ToString("F3") + " a " + (cam != null ? Vector3.Distance(cam.transform.position, cab.position).ToString("F3") : "-") + " m" : "-")}");
                if (!j.TesteGirandoCarretel && k > 2) break;
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        /// <summary>Põe o jogador no ponto de E de <paramref name="frenteDoGuardaRoupa"/> (guarda-roupa ou espelho), aperta o E do
        /// jeito do jogo (o interativo mais próximo) e confere se abriu a tela de roupas (<paramref name="esperaRoupas"/>).</summary>
        IEnumerator Caso(Jogo j, string nome, bool frenteDoGuardaRoupa, bool esperaRoupas, bool confirmar = false, int resposta = 0)
        {
            yield return new WaitForSecondsRealtime(1f);
            var alvo = j.TesteInterativo(frenteDoGuardaRoupa);
            var outro = j.TesteInterativo(!frenteDoGuardaRoupa);
            if (alvo == null) { falhas++; Linha($"{nome}: FALHA — ponto de E {(frenteDoGuardaRoupa ? "do guarda-roupa" : "do espelho")} não existe"); yield break; }
            var jog = j.TesteJogador;
            // de pé na frente do móvel, do lado de dentro do quarto (como o jogador chega), a 0,6 m do ponto de E
            var pa = alvo.transform.position; var cs = j.TesteCentroDaSala();
            var dentro = new Vector3(cs.x - pa.x, 0f, cs.z - pa.z);
            var frente = pa + (dentro.sqrMagnitude > 1e-4f ? dentro.normalized : Vector3.forward) * 0.6f;
            jog.Teleportar(new Vector3(frente.x, pa.y, frente.z));
            yield return new WaitForSecondsRealtime(1.5f);
            var perto = Demo.Interativos.MaisProximo(jog.Posicao);
            string info = $"jogador {jog.Posicao:F2} | alvo {alvo.name} {alvo.transform.position:F2} ativo {alvo.ativo} | outro " +
                          (outro != null ? $"{outro.name} {outro.transform.position:F2} ativo {outro.ativo} a {Vector3.Distance(outro.transform.position, jog.Posicao):F2} m" : "-") +
                          $" | E pega: {(perto != null ? perto.name + " (" + perto.rotulo + ")" : "nada")}";
            if (perto == null) { falhas++; Linha($"{nome}: FALHA — E não pega nada | {info}"); yield break; }
            perto.aoInteragir?.Invoke();   // o mesmo que o E do jogo (JogoDemo: perto.aoInteragir)
            yield return new WaitForSecondsRealtime(1f);
            if (j.TestePerguntando) { Linha($"{nome}: pergunta aberta, resposta {(resposta > 0 ? resposta : (esperaRoupas ? 1 : 2))}"); j.TesteEscolher(resposta > 0 ? resposta : (esperaRoupas ? 1 : 2)); }
            yield return new WaitForSecondsRealtime(2f);
            var c = j.TesteCriacao;
            bool aberta = c != null && c.EtapaAberta, roupas = c != null && c.EtapaDeRoupas;
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            bool ok = aberta && roupas == esperaRoupas;
            if (!ok) falhas++;
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — abriu {(aberta ? (roupas ? "ROUPAS" : "APARÊNCIA") : "nada")} (aba {(c != null ? c.AbaAtual : "-")}), esperado {(esperaRoupas ? "ROUPAS" : "APARÊNCIA")} | {info} | foto {Path.GetFileName(foto)}");
            if (aberta) { if (confirmar) c.TesteConfirmar(); else c.TesteVoltar(); }
            yield return new WaitForSecondsRealtime(2f);
            for (int k = 0; k < 6 && j.TesteDialogoAtivo; k++) { j.TesteAvancarDialogo(); yield return new WaitForSecondsRealtime(1f); }
            yield return new WaitForSecondsRealtime(2f);
        }
#endif
    }
}
