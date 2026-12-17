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
            // o caminho do jogo até a Cena 2 (criança): falas (E) e os pontos de E na ordem (caixa, foto, carretel).
            // 02/12/2026: o quarto é um só; TesteNoQuartoCrianca = o branco do carretel passou (não mais o nome da sala)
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

            // 11/11/2026 (item 9): na frente da mesa o E pega o CADERNO (nada feito ainda); bem perto do guarda-roupa, o guarda-roupa
            yield return CasoCaderno(j, "C1_caderno_nada_feito");
            yield return CasoPertoGuardaRoupa(j, "C2_perto_do_guarda_roupa_nada_feito");
            // 18/11/2026 (T10, Eduardo: "tudo em um só menu… só na primeira vez ele escolhe as características físicas"):
            // nunca a pergunta 1 roupa / 2 visual; 1ª vez = menu único (físico + roupas); depois = só roupas, no espelho também.
            // caso A: nada feito, E na frente do guarda-roupa → MENU ÚNICO direto (Voltar: nada fica escolhido)
            yield return Caso(j, "A_1a_vez_E_no_guarda_roupa_menu_unico", true, Abre.Completo);
            // caso 0: nada feito, E na frente do espelho → MENU ÚNICO; confirma (físico escolhido, como o jogador de verdade)
            yield return Caso(j, "0_1a_vez_E_no_espelho_menu_unico_confirma", false, Abre.Completo, true);
            Linha($"físico escolhido depois do menu único: {j.TesteFisicoEscolhido}");
            if (!j.TesteFisicoEscolhido) { falhas++; Linha("FALHA: confirmar o menu único não marcou o físico como escolhido"); }
            // caso 1: 2ª ida, E em frente ao guarda-roupa → SÓ ROUPAS (sem pergunta); confirma
            yield return Caso(j, "1_2a_vez_E_no_guarda_roupa_so_roupas", true, Abre.Roupas, true);
            // caso 2: 3ª ida ao guarda-roupa → SÓ ROUPAS
            yield return Caso(j, "2_3a_vez_E_no_guarda_roupa_so_roupas", true, Abre.Roupas);
            // caso 3: depois da 1ª vez o espelho também não abre mais o físico → SÓ ROUPAS
            yield return Caso(j, "3_2a_vez_E_no_espelho_so_roupas", false, Abre.Roupas);
            Linha(falhas == 0 ? "RESULTADO: PASSOU (5 de 5)" : $"RESULTADO: FALHOU ({falhas} de 5)");
            // 11/11/2026 (item 9): depois de trocar de roupa (os dois feitos), na frente da mesa o E continua pegando o caderno
            j.TesteEspelhoFeito(true);
            yield return CasoCaderno(j, "C3_caderno_depois_de_trocar_roupa");
            yield return CasoPertoGuardaRoupa(j, "C4_perto_do_guarda_roupa_depois_de_trocar");
            Linha(falhasCaderno == 0 ? "CADERNO: PASSOU (4 de 4)" : $"CADERNO: FALHOU ({falhasCaderno} de 4)");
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

        int falhasCaderno;

        /// <summary>11/11/2026 (item 9): o lugar livre (cabe a cápsula do jogador) mais perto de <paramref name="alvo"/>, procurado
        /// numa grade de 5 cm até 1,2 m em volta, do lado de dentro do quarto — onde o jogador de verdade consegue chegar.</summary>
        static Vector3 LugarLivreMaisPerto(Vector3 alvo, Vector3 centroSala, Transform jogador)
        {
            Vector3 melhor = alvo; float md = float.MaxValue;
            for (float dx = -1.2f; dx <= 1.2f; dx += 0.05f)
                for (float dz = -1.2f; dz <= 1.2f; dz += 0.05f)
                {
                    var pe = new Vector3(alvo.x + dx, centroSala.y + 0.02f, alvo.z + dz);
                    bool livre = true;
                    foreach (var h in Physics.OverlapCapsule(pe + Vector3.up * 0.34f, pe + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore))
                        if (!h.transform.IsChildOf(jogador)) { livre = false; break; }
                    if (!livre) continue;
                    // do lado de dentro: o ponto não pode estar mais longe do meio do quarto que o alvo (senão é atrás da parede)
                    if (new Vector2(pe.x - centroSala.x, pe.z - centroSala.z).magnitude > new Vector2(alvo.x - centroSala.x, alvo.z - centroSala.z).magnitude + 0.05f) continue;
                    float d = new Vector2(pe.x - alvo.x, pe.z - alvo.z).magnitude;
                    if (d < md) { md = d; melhor = pe; }
                }
            return melhor;
        }

        static Demo.Interativo PontoDoCaderno()
        {
            foreach (var i in Demo.Interativo.Todos) if (i != null && i.name == "interativo_prologo_Caderno_Capa") return i;
            return null;
        }

        /// <summary>11/11/2026 (item 9): jogador no lugar livre mais perto do caderno — o E (o mais próximo, como no jogo) tem que
        /// pegar o caderno. Foto com a dica "E · escrever o nome no caderno" na tela (não abre o caderno).</summary>
        IEnumerator CasoCaderno(Jogo j, string nome)
        {
            yield return new WaitForSecondsRealtime(1f);
            var cad = PontoDoCaderno();
            if (cad == null) { falhasCaderno++; Linha($"{nome}: FALHA — ponto de E do caderno não existe"); yield break; }
            var jog = j.TesteJogador;
            var lugar = LugarLivreMaisPerto(cad.transform.position, j.TesteCentroDaSala(), jog.transform);
            jog.Teleportar(lugar);
            jog.transform.rotation = Quaternion.LookRotation(new Vector3(cad.transform.position.x - lugar.x, 0f, cad.transform.position.z - lugar.z)); jog.facing = Tri.YawDe(jog.transform.forward);
            yield return new WaitForSecondsRealtime(1.5f);
            var perto = j.InterativoDoE();   // o mesmo que o E do jogo (JogoDemo)
            var roupa = j.TesteInterativo(true);
            bool ok = perto == cad;
            if (!ok) falhasCaderno++;
            yield return new WaitForEndOfFrame();
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — jogador {jog.Posicao:F2} olha {jog.transform.forward:F2} | caderno {cad.transform.position:F2} a {Vector3.Distance(cad.transform.position, jog.Posicao):F2} m (alcance {cad.alcance:F2}) | " +
                  $"guarda-roupa {(roupa != null ? roupa.transform.position.ToString("F2") + " a " + Vector3.Distance(roupa.transform.position, jog.Posicao).ToString("F2") + " m (alcance " + roupa.alcance.ToString("F2") + ", ativo " + roupa.ativo + ")" : "-")} | " +
                  $"E pega: {(perto != null ? perto.name + " (" + perto.rotulo + ")" : "nada")} | foto {Path.GetFileName(foto)}");
        }

        /// <summary>11/11/2026 (item 9): jogador 0,6 m na frente do ponto de E do guarda-roupa — o E pega o guarda-roupa (foto com a dica).</summary>
        IEnumerator CasoPertoGuardaRoupa(Jogo j, string nome)
        {
            yield return new WaitForSecondsRealtime(1f);
            var alvo = j.TesteInterativo(true);
            if (alvo == null) { falhasCaderno++; Linha($"{nome}: FALHA — ponto de E do guarda-roupa não existe"); yield break; }
            var jog = j.TesteJogador;
            var pa = alvo.transform.position; var cs = j.TesteCentroDaSala();
            var dentro = new Vector3(cs.x - pa.x, 0f, cs.z - pa.z);
            var frente = pa + (dentro.sqrMagnitude > 1e-4f ? dentro.normalized : Vector3.forward) * 0.6f;
            jog.Teleportar(new Vector3(frente.x, pa.y, frente.z));
            jog.transform.rotation = Quaternion.LookRotation(-dentro); jog.facing = Tri.YawDe(jog.transform.forward);
            yield return new WaitForSecondsRealtime(1.5f);
            var perto = j.InterativoDoE();   // o mesmo que o E do jogo (JogoDemo)
            bool ok = perto == alvo;
            if (!ok) falhasCaderno++;
            yield return new WaitForEndOfFrame();
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — jogador {jog.Posicao:F2} olha {jog.transform.forward:F2} | guarda-roupa {pa:F2} a {Vector3.Distance(pa, jog.Posicao):F2} m (alcance {alvo.alcance:F2}) | " +
                  $"E pega: {(perto != null ? perto.name + " (" + perto.rotulo + ")" : "nada")} | foto {Path.GetFileName(foto)}");
        }

        /// <summary>18/11/2026 (T10): o que o E tem que abrir — o menu único da 1ª vez (físico + roupas) ou só as roupas.</summary>
        enum Abre { Completo, Roupas }

        /// <summary>Põe o jogador no ponto de E de <paramref name="frenteDoGuardaRoupa"/> (guarda-roupa ou espelho), aperta o E do
        /// jeito do jogo (o interativo mais próximo) e confere qual tela abriu (<paramref name="espera"/>). 18/11/2026 (T10): abrir
        /// a pergunta "1 roupa / 2 visual" é FALHA (o Eduardo quer um menu só).</summary>
        IEnumerator Caso(Jogo j, string nome, bool frenteDoGuardaRoupa, Abre espera, bool confirmar = false)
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
            jog.transform.rotation = Quaternion.LookRotation(-dentro); jog.facing = Tri.YawDe(jog.transform.forward);   // 11/11/2026 (item 9): de frente para o móvel, como quem aperta o E (facing: o Jogador gira para ele a cada quadro)
            yield return new WaitForSecondsRealtime(1.5f);
            var perto = j.InterativoDoE();   // o mesmo que o E do jogo (JogoDemo)
            string info = $"jogador {jog.Posicao:F2} olha {jog.transform.forward:F2} | alvo {alvo.name} {alvo.transform.position:F2} ativo {alvo.ativo} | outro " +
                          (outro != null ? $"{outro.name} {outro.transform.position:F2} ativo {outro.ativo} a {Vector3.Distance(outro.transform.position, jog.Posicao):F2} m" : "-") +
                          $" | E pega: {(perto != null ? perto.name + " (" + perto.rotulo + ")" : "nada")}";
            if (perto == null) { falhas++; Linha($"{nome}: FALHA — E não pega nada | {info}"); yield break; }
            perto.aoInteragir?.Invoke();   // o mesmo que o E do jogo (JogoDemo: perto.aoInteragir)
            yield return new WaitForSecondsRealtime(1f);
            bool perguntou = j.TestePerguntando;
            if (perguntou) { Linha($"{nome}: FALHA — abriu a pergunta (roupa ou visual) em vez do menu"); j.TesteEscolher(1); yield return new WaitForSecondsRealtime(1f); }
            yield return new WaitForSecondsRealtime(2f);
            var c = j.TesteCriacao;
            bool aberta = c != null && c.EtapaAberta, roupas = c != null && c.EtapaDeRoupas, completa = c != null && c.EtapaCompleta;
            string abriu = !aberta ? "nada" : completa ? "MENU ÚNICO (físico + roupas)" : roupas ? "SÓ ROUPAS" : "SÓ FÍSICO";
            string foto = Path.Combine(pasta, "teste_guarda_roupa_" + nome + ".png");
            ScreenCapture.CaptureScreenshot(foto);
            yield return new WaitForSecondsRealtime(1f);
            bool ok = !perguntou && aberta && (espera == Abre.Completo ? completa : roupas && !completa);
            if (!ok) falhas++;
            Linha($"{nome}: {(ok ? "OK" : "FALHA")} — abriu {abriu} (aba {(c != null ? c.AbaAtual : "-")}), esperado {(espera == Abre.Completo ? "MENU ÚNICO (físico + roupas)" : "SÓ ROUPAS")} | {info} | foto {Path.GetFileName(foto)}");
            if (aberta) { if (confirmar) c.TesteConfirmar(); else c.TesteVoltar(); }
            yield return new WaitForSecondsRealtime(2f);
            for (int k = 0; k < 6 && j.TesteDialogoAtivo; k++) { j.TesteAvancarDialogo(); yield return new WaitForSecondsRealtime(1f); }
            yield return new WaitForSecondsRealtime(2f);
        }
#endif
    }
}
