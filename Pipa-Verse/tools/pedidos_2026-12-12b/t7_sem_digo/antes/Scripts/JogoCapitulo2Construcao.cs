using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Missão 2.2 "Mede direito" (Bíblia Mestra P1, Capítulo 2; roteiro APROVADO pelo Eduardo em 17/10/2026):
    /// a Bia orienta, mas quem faz é o jogador. Escolhas (formato, vareta, papel em duas cores, rabiola) com a prévia da pipa e,
    /// na bancada da oficina, as etapas manuais simples — medir (régua), cortar, amarrar a cruz, passar a linha em cada ponta,
    /// alinhar/cortar/colar o papel, amarrar o cabresto e a rabiola. O que sai torto fica torto (ImperfeicoesPipa, na malha).
    /// No fim a pipa vira a PRIMEIRA PIPA do jogador: nível 1, origem "campanha" (protegida, nunca perdida), equipada.
    /// As escolhas e os erros ficam gravados na campanha (cap2_pipa_*), para retomar a missão do meio.
    /// </summary>
    public partial class Jogo
    {
        OficinaUI oficinaUI;
        GameObject pipaBancada;
        /// <summary>Cores do papel de seda (as escolhas da Bia em duas perguntas: 4 + "outras cores").</summary>
        static readonly (string nome, Color cor)[] CoresSeda =
        {
            ("Vermelho", new Color(0.80f, 0.07f, 0.06f)), ("Azul", new Color(0.06f, 0.25f, 0.78f)), ("Amarelo", new Color(0.97f, 0.78f, 0.08f)),
            ("Verde", new Color(0.12f, 0.58f, 0.22f)), ("Laranja", new Color(0.95f, 0.42f, 0.05f)), ("Roxo", new Color(0.42f, 0.12f, 0.62f)),
            ("Branco", new Color(0.95f, 0.95f, 0.93f)), ("Preto", new Color(0.12f, 0.12f, 0.13f)), ("Rosa", new Color(0.93f, 0.35f, 0.6f)),
        };
        static readonly (string nome, Color a, Color b)[] CoresRabiolaOp =
        {
            ("Vermelho e branco", new Color(0.85f, 0.08f, 0.08f), new Color(0.95f, 0.95f, 0.95f)),
            ("Amarelo e azul", new Color(0.97f, 0.86f, 0.10f), new Color(0.06f, 0.27f, 0.82f)),
            ("Verde e amarelo", new Color(0.12f, 0.58f, 0.22f), new Color(0.97f, 0.86f, 0.10f)),
            ("Preto e branco", new Color(0.18f, 0.18f, 0.18f), new Color(0.95f, 0.95f, 0.95f)),
        };
        // 11/11/2026 (Eduardo): só a quadrada de 3 varetas (a clássica, a comprida e a raia hexagonal saíram)
        static readonly Dictionary<string, float> AlturaFormato = new Dictionary<string, float> { { "quadrada", 0.69f } };

        void RegistrarEventosConstrucao()
        {
            var ev = historia.eventos;
            ev["oficina_dia2"] = (p, ok) => { OficinaDia2(); ok(); };
            ev["construcao_escolhas"] = (p, ok) => StartCoroutine(EscolhasDaPipa(ok));
            ev["construcao"] = (p, ok) => StartCoroutine(Construcao(ok));
            ev["primeira_pipa"] = (p, ok) => { PrimeiraPipa(); ok(); };
            historia.AoReiniciarMissao += () => { if (oficinaUI != null) oficinaUI.Cancelar(); if (pipaBancada != null) Destroy(pipaBancada); LimparLargados(); };
            historia.AoConcluirMissao += mid => { if (mid == "2.2") hud.Toast("Missão concluída · Mede direito", "bom", 4f); };
        }

        OficinaUI Oficina()
        {
            if (oficinaUI == null)
            {
                var g = new GameObject("OficinaUI");
                g.transform.SetParent(transform, false);
                oficinaUI = g.AddComponent<OficinaUI>();
                oficinaUI.Configurar(hud.canvas);
            }
            return oficinaUI;
        }

        /// <summary>O dia seguinte na oficina: a pipa rasgada da encomenda já foi entregue; Digo e Bia na oficina.</summary>
        void OficinaDia2()
        {
            if (pipaConserto != null) { Destroy(pipaConserto); pipaConserto = null; remendo = null; }
            BiaPerto();
            var d = missao.digo;
            if (d != null)
            {
                d.gameObject.SetActive(true); d.Configurar(); d.travaAnim = false;
                if (Vector3.Distance(d.transform.position, P("oficina_digo")) > 3f)
                {
                    var alvo = NoNavMesh(P("oficina_digo"), 3f);
                    if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(alvo); else d.transform.position = alvo;
                }
            }
            if (Vector3.Distance(jogador.Posicao, P("oficina_conserto")) > 6f) jogador.Teleportar(NoNavMesh(P("oficina_conserto") + new Vector3(0f, 0f, -1.2f), 3f));
            StartCoroutine(Olhares());
        }

        // ---------------------------------------------------------------- escolhas
        string Esc(string k) => estado.campanha.Escolha("cap2_pipa_" + k);
        void Grav(string k, string v) => estado.campanha.Gravar("cap2_pipa_" + k, v);
        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        static Color DeHex(string h, Color padrao) => ColorUtility.TryParseHtmlString(h, out var c) ? c : padrao;

        IEnumerator Perguntar(string pergunta, string[] opcoes, System.Action<int> ao)
        {
            var esc = GetComponent<EscolhaUI>();
            if (esc == null) { esc = gameObject.AddComponent<EscolhaUI>(); esc.Configurar(hud.canvas, entrada); }
            int r = -1;
            esc.Perguntar("Bia", pergunta, opcoes, k => r = k);
            while (r < 0) yield return null;
            ao(r);
        }

        /// <summary>Prévia com o que já foi escolhido (o resto no padrão).</summary>
        void AtualizarPrevia()
        {
            string f = Esc("formato"), v = Esc("vareta");
            var cima = DeHex(Esc("cima"), Color.white); var baixo = DeHex(Esc("baixo"), cima);
            var ra = DeHex(Esc("rab_a"), new Color(0.85f, 0.08f, 0.08f)); var rb = DeHex(Esc("rab_b"), new Color(0.95f, 0.95f, 0.95f));
            string comp = Esc("rabiola");
            float escRab = comp == "curta" ? 0.35f : comp == "longa" ? 0.75f : 0.55f;
            var g = PipaRealista.Construir(cima, baixo, true, new[] { ra, rb, ra }, escRab, PipaRealista.Modelo(f, v));
            Oficina().MostrarPrevia(g, "Sua pipa");
        }

        IEnumerator EscolherCor(string pergunta, System.Action<Color> ao)
        {
            int k = -1;
            yield return Perguntar(pergunta, new[] { "Vermelho", "Azul", "Amarelo", "Verde", "Outras cores..." }, r => k = r);
            if (k < 4) { ao(CoresSeda[k].cor); yield break; }
            yield return Perguntar(pergunta, new[] { "Laranja", "Roxo", "Branco", "Preto", "Rosa" }, r => k = r);
            ao(CoresSeda[4 + k].cor);
        }

        IEnumerator EscolhasDaPipa(System.Action ok)
        {
            hud.Objetivo("Escolha como vai ser a sua pipa", true);
            while (true)
            {
                AtualizarPrevia();
                // 11/11/2026 (Eduardo: pipa de 3 varetas é a da vida real): o formato é sempre a quadrada — sem a pergunta
                Grav("formato", PipaRealista.NormalizarFormato(Esc("formato")));
                AtualizarPrevia();
                yield return Perguntar("Qual vareta?", new[] { "Bambu fino (responde mais rápido)", "Bambu grosso (aguenta mais)" },
                    k => Grav("vareta", PipaRealista.Varetas[k]));
                AtualizarPrevia();
                yield return EscolherCor("Papel de seda de cima: qual cor?", c => { Grav("cima", Hex(c)); Grav("baixo", Hex(c)); });
                AtualizarPrevia();
                yield return EscolherCor("E o papel de baixo?", c => Grav("baixo", Hex(c)));
                AtualizarPrevia();
                yield return Perguntar("Rabiola de sacola: qual tamanho?", new[] { "Curta (pipa mais solta)", "Média", "Longa (mais estável)" },
                    k => Grav("rabiola", k == 0 ? "curta" : k == 2 ? "longa" : "media"));
                AtualizarPrevia();
                var ops = new string[CoresRabiolaOp.Length + 1];
                for (int i = 0; i < CoresRabiolaOp.Length; i++) ops[i] = CoresRabiolaOp[i].nome;
                ops[CoresRabiolaOp.Length] = "Da cor da pipa";
                yield return Perguntar("E as cores da rabiola?", ops, k =>
                {
                    if (k < CoresRabiolaOp.Length) { Grav("rab_a", Hex(CoresRabiolaOp[k].a)); Grav("rab_b", Hex(CoresRabiolaOp[k].b)); }
                    else { Grav("rab_a", Esc("cima")); Grav("rab_b", Esc("baixo")); }
                });
                AtualizarPrevia();
                bool fechou = false;
                yield return Perguntar("Fica assim?", new[] { "Fechou, bora fazer", "Quero escolher de novo" }, k => fechou = k == 0);
                if (fechou) break;
            }
            estado.Salvar();
            Oficina().EsconderPrevia();
            hud.Objetivo("", false);
            ok();
        }

        // ---------------------------------------------------------------- construção na bancada
        ImperfeicoesPipa ImperfAtual() => new ImperfeicoesPipa
        {
            assimetria = float.TryParse(Esc("assimetria"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0f,
            rugas = float.TryParse(Esc("rugas"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 0f,
            cola = float.TryParse(Esc("cola"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var c) ? c : 0f,
        };
        void GravF(string k, float v) => Grav(k, v.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>A pipa na bancada (caixote da oficina) na etapa pedida: Soltas, Cruz, Armacao, Papel, Cabresto.</summary>
        void Bancada(string etapa)
        {
            if (pipaBancada != null) Destroy(pipaBancada);
            string f = Esc("formato");
            var cima = DeHex(Esc("cima"), Color.white); var baixo = DeHex(Esc("baixo"), cima);
            var ra = DeHex(Esc("rab_a"), Color.red); var rb = DeHex(Esc("rab_b"), Color.white);
            pipaBancada = PipaRealista.Montagem(PipaRealista.Modelo(f, Esc("vareta")), cima, baixo, new[] { ra, rb, ra }, ImperfAtual(), Esc("simbolo"));
            if (pipaBancada == null) return;
            pipaBancada.name = "Pipa_bancada";
            float alt = AlturaFormato.TryGetValue(PipaRealista.NormalizarFormato(f), out var h) ? h : 0.69f;
            // deitada no caixote como a encomenda da 2.1: bico para o fundo da oficina (+Z), frente para cima
            pipaBancada.transform.SetPositionAndRotation(P("oficina_conserto") + new Vector3(0f, 0.004f, -alt * 0.5f),
                Quaternion.LookRotation(Vector3.up, Vector3.forward));
            int nivel = etapa == "Soltas" ? 0 : etapa == "Cruz" ? 1 : etapa == "Armacao" ? 2 : etapa == "Papel" ? 3 : 4;
            foreach (Transform t in pipaBancada.transform)
            {
                bool liga = t.name switch
                {
                    "Soltas" => nivel == 0,
                    "Cruz" => nivel == 1,
                    "Armacao" => nivel >= 2,
                    "Papel" => nivel >= 3,
                    "Cabresto" => nivel >= 4,
                    _ => false,   // a rabiola (2 m) não fica esticada no ar em cima do caixote
                };
                t.gameObject.SetActive(liga);
            }
            // apoiada no ponto mais baixo: com a linha da armação a vareta de través arqueia e as pontas descem (até 4,5 cm);
            // nada entra na borda do engradado
            float menor = float.MaxValue;
            foreach (var r in pipaBancada.GetComponentsInChildren<Renderer>()) menor = Mathf.Min(menor, r.bounds.min.y);
            if (menor < float.MaxValue) pipaBancada.transform.position += Vector3.up * (P("oficina_conserto").y + 0.002f - menor);
            // 21/10 (T15): a etapa flutuava 6–8 cm acima do engradado (topo 0,2723): desce até encostar (medido na malha do jogo)
            if (QUEDA_BANCADA.TryGetValue(etapa, out var queda)) pipaBancada.transform.position += Vector3.down * queda;
            // 30/10 (T15 ponto 3): da cruz em diante a pipa fica onde a amarrar_cruz aprovada amarra a cruz (sem salto no fim dela)
            if (nivel >= 1) pipaBancada.transform.position += DESLOC_BANCADA;
            if (nivel >= 4) RabiolaNaBancada();   // 30/10: a rabiola amarrada fica presa na pipa (não some no fim da animação)
        }

        IEnumerator Medir(string titulo, float vel, System.Action<float> ao)
        {
            bool feito = false;
            Oficina().Regua(titulo, vel, e => { ao(e); feito = true; });
            while (!feito) yield return null;
        }

        /// <summary>Passar a cola segurando E: soltar na faixa certa; segurar demais deixa cola sobrando (mancha que fica).</summary>
        IEnumerator PassarCola(Vector3 ponto)
        {
            const float TEMPO = 2.4f;                // 0 → 100 %
            const int CERTO_MIN = 55, CERTO_MAX = 80;
            while (true)
            {
                bool comecou = false;
                var i = Interativos.Criar("cap2_cola", ponto, "passar cola na aba (segure E e solte no ponto)", 2.2f, () => comecou = true);
                interativosCap2.Add(i);
                while (!comecou) yield return null;
                i.aoInteragir = null;
                var anim = TrabalhoComecar("passar cola na aba", pipaBancada);   // T15: a animação anda com a barra (faixa certa 55–80 %)
                float tempo = anim != null ? Mathf.Max(TEMPO, anim.duracao / 0.68f) : TEMPO;   // a animação termina em 68 % (meio da faixa certa)
                float t = 0f; bool segurando = true;
                while (segurando)
                {
                    bool perto = Vector3.Distance(jogador.Posicao, ponto) < 2.6f;
                    segurando = (perto && entrada.Tecla(UnityEngine.InputSystem.Key.E)) || SegurarTeste;
                    if (segurando) t += Time.deltaTime;
                    int pc = Mathf.Min(100, Mathf.RoundToInt(100f * t / tempo));
                    i.rotulo = $"passar cola  {BarraCola(pc, CERTO_MIN, CERTO_MAX)}  {pc}%  (solte entre {CERTO_MIN} e {CERTO_MAX}%)";
                    TrabalhoQuadro(anim, t / (0.68f * tempo), Time.deltaTime);   // passou de 68 %: fica no último quadro (cola sobrando)
                    yield return null;
                }
                TrabalhoTerminar(anim);
                int fim = Mathf.Min(100, Mathf.RoundToInt(100f * t / tempo));
                interativosCap2.Remove(i); Destroy(i.gameObject);
                if (fim < CERTO_MIN - 15)
                {
                    yield return Falar(F("Bia", "Pouca. Assim não pega. Passa mais."));   // (proposta)
                    continue;
                }
                GravF("cola", Mathf.Clamp01((fim - CERTO_MAX) / 20f));
                yield break;
            }
        }

        static string BarraCola(int pc, int a, int b)
        {
            var s = new System.Text.StringBuilder();
            for (int k = 0; k < 10; k++)
            {
                int ini = k * 10;
                s.Append(pc > ini ? '■' : (ini >= a && ini < b ? '▣' : '□'));
            }
            return s.ToString();
        }

        IEnumerator Construcao(System.Action ok)
        {
            string f = Esc("formato");
            // 11/11/2026: vazio ou formato que saiu (save de antes) → quadrada
            if (PipaRealista.NormalizarFormato(f) != f) { f = PipaRealista.NormalizarFormato(f); Grav("formato", f); }
            if (string.IsNullOrEmpty(Esc("vareta"))) Grav("vareta", "fina");
            var meio = P("oficina_conserto") + Vector3.up * 0.05f;
            // quadrada: vertical + 2 travessas; a linha passa nas 6 pontas (as 4 das travessas, o bico e a ponta de cima da vertical)
            int nVaretas = f == "quadrada" || f == "raia" ? 3 : 2, nPontas = f == "quadrada" || f == "raia" ? 6 : 4;
            GravF("assimetria", 0f); GravF("rugas", 0f); GravF("cola", 0f);

            // 1) medir e cortar
            hud.Objetivo("Meça as varetas na régua", true);
            Grav("rab_amarrada", "");          // 30/10: pipa nova, rabiola ainda não amarrada
            Bancada("Soltas");
            yield return Falar(F("Bia", "Mede duas vezes, corta uma."));
            float soma = 0f;
            for (int k = 1; k <= nVaretas; k++)
            {
                float e = 0f;
                yield return Medir($"Medir a vareta {k} de {nVaretas}", 0.85f + 0.2f * k, x => e = x);
                if (k > 1) soma += e;                       // a de través (ou as diagonais) é que fica com um lado mais comprido
            }
            GravF("assimetria", Mathf.Clamp(0.035f * soma / (nVaretas - 1), -0.04f, 0.04f));
            hud.Objetivo("Corte as varetas no risco", true);
            yield return Segurar(meio, "cortar as varetas no risco", 1.5f, pipaBancada);
            Bancada("Soltas");
            // 2) a cruz
            hud.Objetivo("Amarre as varetas no meio", true);
            yield return Segurar(meio, f == "quadrada" ? "amarrar as travessas na vertical" : nVaretas == 3 ? "amarrar as três varetas no meio" : "amarrar as varetas em cruz", 2.0f, pipaBancada);
            Bancada("Cruz");
            // 3) a linha da armação, ponta por ponta
            for (int k = 1; k <= nPontas; k++)
            {
                hud.Objetivo($"Passe a linha nas pontas ({k - 1}/{nPontas})", true);
                yield return Apertar(meio, $"passar a linha no entalhe da ponta {k} de {nPontas}");
            }
            Bancada("Armacao");
            // 4) o papel: alinhar, cortar com sobra, colar
            hud.Objetivo("Alinhe a folha de seda", true);
            float erroPapel = 0f;
            yield return Medir("Alinhar a folha de seda na armação", 1.15f, x => erroPapel = x);
            GravF("rugas", Mathf.Clamp01(Mathf.Abs(erroPapel) * 1.2f));
            hud.Objetivo("Corte o papel com sobra", true);
            yield return Segurar(meio, "cortar o papel com sobra para a aba", 1.4f, pipaBancada, pipaBancada != null ? pipaBancada.transform : null);   // a folha cortada fica na armação até a cola (animação desligada até a aprovação)
            hud.Objetivo("Cole a aba do papel", true);
            yield return PassarCola(meio);
            Bancada("Papel");
            // 5) cabresto
            hud.Objetivo("Amarre o cabresto", true);
            yield return Apertar(meio, "amarrar a perna de cima do cabresto");
            yield return Apertar(meio, "amarrar a perna de baixo do cabresto");
            Bancada("Cabresto");
            yield return Falar(F("Bia", "Depois a gente vê se ficou certo."));
            // 6) rabiola
            hud.Objetivo("Amarre a rabiola", true);
            yield return Segurar(meio, "amarrar as tiras da rabiola", 2.0f);
            Grav("rab_amarrada", "1"); Bancada("Cabresto");   // 30/10: a linha e as tiras ficam presas na pipa no lugar do último quadro
            estado.Salvar();
            hud.Objetivo("", false);
            ok();
        }

        /// <summary>A pipa pronta vira a primeira pipa do jogador (nível 1, origem campanha, protegida) e é equipada.</summary>
        void PrimeiraPipa()
        {
            var e = estado.equip;
            if (!string.IsNullOrEmpty(Esc("item")) && Equip.De(e, Esc("item")) != null) { AplicarPipaEquipada(); return; }   // já criada
            var p = Equip.CriarPipa(e, 1, "campanha", "bag", "Primeira pipa");
            p.protegido = true;
            foreach (var c in Equip.ComponentesDe(e, p)) c.protegido = true;
            p.formato = Esc("formato"); p.vareta = Esc("vareta");
            p.corCima = Esc("cima"); p.corBaixo = Esc("baixo"); p.corRabA = Esc("rab_a"); p.corRabB = Esc("rab_b");
            p.rabiola = Esc("rabiola");
            p.imperf = ImperfAtual();
            Grav("item", p.uid);
            // a pipa de antes continua na bag (é a "uma pipa extra" da regra da bag)
            if (!Equip.EquiparPipa(e, p, out var motivo)) hud.Toast("Primeira pipa guardada na bag. " + motivo, "neutro", 4f);
            estado.Salvar();
            AplicarPipaEquipada();
            if (pipaBancada != null) Destroy(pipaBancada);
            hud.Toast("Primeira pipa pronta! Nível 1 · protegida · equipada", "bom", 4f);
        }
    }
}
