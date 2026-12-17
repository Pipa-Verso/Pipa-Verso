using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Missão 2.5 "Primeiro desafio" (Bíblia Mestra P1, Capítulo 2; roteiro APROVADO pelo Eduardo em 18/10/2026): na Pracinha,
    /// logo depois do primeiro voo, o Bruninho e Os da Vila (fichas Genies hist_bruninho e hist_vila_1..4) chegam empinando e
    /// provocam a dupla. Aceitar = amistoso melhor de três (sem desgaste de linha nem Coins): o Bruninho corta na 1ª (linha
    /// frouxa não corta), o jogador corta na 2ª (quem puxa no contato serra) e o Bruninho corta na 3ª (veio por cima): 2 × 1.
    /// Só empinar = a pipa de um deles encosta na do jogador e rasga o papel, sem cortar. Nos dois casos o papel fica rasgado
    /// para o conserto da resenha. O resultado é roteirizado pelos lados que podem cortar em cada rodada (canCutLines/canBeCut).
    /// </summary>
    public partial class Jogo
    {
        class CriancaVila { public PersonagemMovel movel; public Rival rival; public Vector3 posto; }
        readonly List<CriancaVila> vila = new List<CriancaVila>();
        CriancaVila bruninho;
        readonly CombateLinha combateDesafio = new CombateLinha();
        Coroutine vilaEmpinando;
        UI.RotulosMundo.Rotulo rotuloBruninho;
        bool cortouJogador, cortouBruninho, puxadaAntes;
        /// <summary>Teste por gancho: segura a puxada da linha (clique esquerdo) durante o amistoso.</summary>
        public static bool BaixarTeste;

        void RegistrarEventosDesafio()
        {
            var ev = historia.eventos;
            ev["vila_chega"] = (p, ok) => StartCoroutine(VilaChega(ok));
            ev["amistoso"] = (p, ok) => StartCoroutine(Amistoso(ok));
            ev["so_empinar"] = (p, ok) => StartCoroutine(SoEmpinar(ok));
            historia.AoReiniciarMissao += LimparDesafio;
            historia.AoConcluirMissao += mid =>
            {
                if (mid != "2.5") return;
                FimDoDesafio();
                hud.Toast("Missão concluída · Primeiro desafio", "bom", 4f);
                StartCoroutine(VilaVaiEmbora());
            };
        }

        void FimDoDesafio()
        {
            combateDesafio.tempoMaxCruzado = -1f;
            pipa.canBeCut = pipa.canCutLines = true;
            pipa.requiresActivePull = puxadaAntes;
            missao.MolecadaCorta(true);
            BaixarTeste = false;
            hud.Objetivo("", false);
        }

        void LimparDesafio()
        {
            if (vilaEmpinando != null) { StopCoroutine(vilaEmpinando); vilaEmpinando = null; }
            foreach (var c in vila) { if (c.rival != null) c.rival.kite.Sumir(); if (c.movel != null) Destroy(c.movel.gameObject); }
            vila.Clear(); bruninho = null;
            if (rotuloBruninho != null) { rotulos.Remove(rotuloBruninho); rotuloBruninho = null; }
            if (missao != null) missao.MolecadaCorta(true);
        }

        // ---------------------------------------------------------------- crianças da Vila (fichas aprovadas em 16/10)
        PersonagemMovel CriarCriancaHist(string slug, string nome, Vector3 pos)
        {
            var velho = GameObject.Find(nome); if (velho != null) Destroy(velho);
            var ficha = Resources.Load<TextAsset>("GeniesNpcs/" + slug);
            if (ficha == null) { Debug.LogError("[Cap2] falta Resources/GeniesNpcs/" + slug); return null; }
            var g = AvatarProprio.MontadorAvatar.Montar(ficha.text, nome, null, false);
            if (g == null) return null;
            g.layer = Tri.CamadaMoradores;
            g.transform.position = pos;
            var vis = Resources.Load<TextAsset>("GeniesNpcs/" + slug + "_visual");
            if (vis != null) Avatares.NpcsGenies.AplicarVisual(g.transform, g.GetComponentInChildren<Animator>(), JsonUtility.FromJson<Avatares.NpcsGenies.Visual>(vis.text));
            var pj = jogador.GetComponent<Personagem>();
            var pers = g.AddComponent<Personagem>();
            if (pj != null) pers.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso");
            var m = g.AddComponent<PersonagemMovel>();
            m.Configurar();
            Objetos.Carretel(g.transform, missao.carretel?.Invoke());
            return m;
        }

        /// <summary>Lugar de cada um: o Bruninho 7 m ao lado do jogador (mesma frente de vento), Os da Vila atrás dele.</summary>
        Vector3 PostoVila(int i)
        {
            var w = DirVento(); var lado = Vector3.Cross(Vector3.up, w).normalized;
            var base0 = P("pracinha_voo") + lado * 7f;
            if (i == 0) return NoNavMesh(base0, 4f);
            var atras = -w * (1.8f + 0.6f * (i % 2)) + lado * (i - 2.5f) * 1.6f;
            return NoNavMesh(base0 + atras, 4f);
        }

        IEnumerator VilaChega(System.Action ok)
        {
            LimparDesafio();
            puxadaAntes = pipa.requiresActivePull;
            missao.MolecadaCorta(false);
            pipa.canBeCut = pipa.canCutLines = false;
            // retomada da missão longe da Pracinha: o Digo leva até lá
            var destino = P("pracinha_voo");
            if (Vector3.Distance(jogador.Posicao, destino) > 20f)
            {
                bool fim = false;
                StartCoroutine(SeguirDigo(destino + new Vector3(-1.5f, 0f, 1.5f), "Vá com o Digo até a Pracinha", () => fim = true));
                while (!fim) yield return null;
                hud.Objetivo("", false);
            }
            if (bia == null) BiaPerto();
            if (bia != null && Vector3.Distance(bia.transform.position, destino) > 8f)
            {
                var a = NoNavMesh(destino + new Vector3(2.5f, 0f, 1.5f), 4f);
                if (bia.agente != null && bia.agente.isOnNavMesh) bia.agente.Warp(a); else bia.transform.position = a;
            }
            // 20/10/2026: cutscene 25 (a turma descendo a escadaria e o Bruninho vendo a pipa nova) antes de eles aparecerem
            if (!CutsceneIntroVista("25")) yield return EsperarCutsceneIntro("25");
            // chegam de trás do Bruninho, contra o vento, andando
            var w = DirVento();
            string[] slugs = { "hist_bruninho", "hist_vila_1", "hist_vila_2", "hist_vila_3", "hist_vila_4" };
            string[] nomes = { "Bruninho", "Vila_1", "Vila_2", "Vila_3", "Vila_4" };
            var cores = new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.2f, 0.6f, 0.95f), new Color(0.15f, 0.7f, 0.35f), new Color(0.85f, 0.25f, 0.6f), new Color(0.95f, 0.45f, 0.15f) };
            for (int i = 0; i < slugs.Length; i++)
            {
                var posto = PostoVila(i);
                var m = CriarCriancaHist(slugs[i], nomes[i], NoNavMesh(posto - w * 14f + Vector3.Cross(Vector3.up, w) * (i - 2) * 1.2f, 6f));
                if (m == null) continue;
                var p = m.GetComponent<Personagem>();
                var kite = new Pipa(vento, cores[i]) { owner = nomes[i], tail = true };
                // 11/11/2026 (agente 1A, Eduardo: "Fica somente o formato" quadrado): as cores do roteiro ficam, na quadrada de 3 varetas
                // de vela lisa (npc_distribuicao.quadradaHistoria) tingida na cor de cada um; a rabiola é a do próprio modelo
                PipasModelos.AplicarNpc(kite, new PipasModelos.EscolhaNpc { modelo = PipasModelos.Distribuicao.quadradaHistoria, tingir = true,
                    cor = cores[i], rabiolaA = cores[i], rabiolaB = new Color(0.98f, 0.97f, 0.94f) });
                kite.CoresRabiola(cores[i], new Color(0.98f, 0.97f, 0.94f));
                kite.canCutLines = false; kite.canBeCut = false;   // ninguém corta fora das rodadas
                { var ajc = AjustesCorteLinha.Atual; kite.NivelERitmoDoNome(nomes[i], ajc.nivelCriancaMin, ajc.nivelCriancaMax, ajc.puxadaCriancaMin, ajc.puxadaCriancaMax); }   // 07/12/2026
                var r = new Rival(p, kite, vento) { aggression = 0f, assist = 10f, alcance = 18f + 3f * i, altura = 14f + 2f * i, desvio = (i - 2) * 4f };
                // 20/10/2026 (Eduardo: "Tem que ser idêntico"): clipes, poses e carretel do jogador; o corpo Genies é o próprio objeto
                m.gameObject.AddComponent<EmpinarComoJogador>().Configurar(r, m.transform);
                var c = new CriancaVila { movel = m, rival = r, posto = posto };
                vila.Add(c);
                if (i == 0) bruninho = c;
                m.Ir(posto, 2.6f);
            }
            hud.Toast("Tem gente chegando na Pracinha...", "neutro", 2.5f);
            float lim = 14f;
            while (lim > 0f && vila.Exists(c => c.movel != null && c.movel.Andando)) { lim -= Time.deltaTime; yield return null; }
            foreach (var c in vila) if (c.movel != null)
            {
                if (Vector3.Distance(c.movel.transform.position, c.posto) > 1.5f)
                {
                    if (c.movel.agente != null && c.movel.agente.isOnNavMesh) c.movel.agente.Warp(c.posto); else c.movel.transform.position = c.posto;
                }
                c.movel.Parar(); c.movel.travaAnim = true;   // daqui em diante quem anima é o Rival (empinar/puxar)
            }
            vilaEmpinando = StartCoroutine(VilaEmpinando());
            yield return new WaitForSeconds(2.5f);   // as pipas deles sobem
            if (bruninho != null) bruninho.movel.OlharPara(jogador.Posicao);
            ok();
        }

        /// <summary>As pipas da Vila no céu e o combate só entre elas e a do jogador (a molecada da praça fica de fora).</summary>
        IEnumerator VilaEmpinando()
        {
            var pipas = new List<Pipa>();
            while (true)
            {
                float dt = Time.deltaTime;
                pipas.Clear(); pipas.Add(pipa);
                if (rotuloBruninho != null && bruninho != null) { rotuloBruninho.position = bruninho.rival.kite.position; rotulos.SetVisible(rotuloBruninho, bruninho.rival.kite.Active); }
                foreach (var c in vila)
                {
                    if (c.rival == null || c.movel == null) continue;
                    c.rival.contact = combateDesafio.EmContato(c.rival.kite);
                    c.rival.Update(dt, pipa);
                    c.rival.kite.Update(dt, c.rival.hand, c.rival.controls);
                    // falando: corpo e cabeça para o jogador (o Rival vira para a pipa a cada passo)
                    if (dialogo.Ativo && FalaAtual() == c.movel.name)
                    {
                        var para = jogador.Posicao - c.movel.transform.position; para.y = 0f;
                        if (para.sqrMagnitude > 1e-4f) c.movel.transform.rotation = Quaternion.LookRotation(para);
                        c.rival.model.alvoOlhar = jogador.Posicao + Vector3.up * 1.2f;
                    }
                    pipas.Add(c.rival.kite);
                }
                foreach (var e in combateDesafio.Update(dt, pipas.ToArray()))
                {
                    if (!e.corte || e.loser == null) continue;
                    PipaVerse.Audio.SomPlim.Tocar();   // 29/10/2026 (item 9): "plim" do corte
                    if (e.loser == pipa) cortouJogador = true;
                    else if (bruninho != null && e.loser == bruninho.rival.kite) cortouBruninho = true;
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- amistoso melhor de três (2 × 1 roteirizado)
        IEnumerator Amistoso(System.Action ok)
        {
            if (bruninho == null) { ok(); yield break; }
            var br = bruninho.rival; var bk = br.kite;
            int voce = 0, ele = 0;
            // no céu cheio de pipas: qual é a do Bruninho
            if (rotuloBruninho == null) rotuloBruninho = rotulos.Add("pessoa", "Bruninho", bk.position, 0.6f);
            if (!pipa.Active) yield return EsperarSoltar("Solte a pipa (F)");
            for (int rodada = 1; rodada <= 3; rodada++)
            {
                bool jogadorCorta = rodada == 2;
                pipa.canCutLines = jogadorCorta; pipa.canBeCut = !jogadorCorta;
                pipa.requiresActivePull = true;            // só serra quem está puxando
                bk.canCutLines = !jogadorCorta; bk.canBeCut = jogadorCorta;
                bk.requiresActivePull = false;
                // 11/11/2026 (Eduardo): na rodada em que o jogador corta, a linha cruzada demora mais a ceder sozinha (aprender a serrar)
                combateDesafio.tempoMaxCruzado = jogadorCorta ? AjustesCorteLinha.Atual.tempoMaxCruzadoDesafioSerrar : -1f;
                br.aggression = 1f;                        // ele vem atrás da linha do jogador
                cortouJogador = cortouBruninho = false;
                hud.Objetivo($"Amistoso · {rodada}ª rodada · Você {voce} × {ele} Bruninho", true);
                if (rodada == 2) hud.Toast("Cruze a linha na do Bruninho, na mesma altura da pipa dele, e segure o clique esquerdo para serrar", "neutro", 5f);
                float t = 0f; bool avisouLinha = false, avisouContato = false;
                while (!(jogadorCorta ? cortouBruninho : cortouJogador))
                {
                    t += Time.deltaTime;
                    // o Bruninho só caça uma pipa com linha dada (Rival: mais de 18 m)
                    // 06/12/2026 (Eduardo, item 4): só corta/é cortada acima de linhaMinCorte (30 m de linha) — vale no amistoso também
                    float minCorte = AjustesCorteLinha.Atual.linhaMinCorte;
                    if (!avisouLinha && t > 6f && pipa.lineLength < minCorte) { avisouLinha = true; hud.Toast($"Dê linha (botão direito) até {minCorte:0} m para a disputa valer", "neutro", 3f); }
                    if (jogadorCorta && !avisouContato && combateDesafio.EmContato(pipa)) { avisouContato = true; hud.Toast("Encostou! Segure o clique esquerdo", "neutro", 2.5f); }
                    // rodadas que o Bruninho ganha: sem contato em 30 s, o corte acontece do mesmo jeito (o roteiro manda)
                    if (!jogadorCorta && t > 30f && pipa.Active && pipa.lineLength >= minCorte) { Debug.Log($"[Corte] desafio Cap.2: Bruninho corta (roteiro) linha={pipa.lineLength:0.0}"); pipa.Cortar(); cortouJogador = true; }
                    // a pipa guardada no meio da rodada: espera soltar de novo (não conta ponto para ninguém)
                    if (!pipa.InWorld) yield return EsperarSoltar("Solte a pipa de novo (F)");
                    yield return null;
                }
                br.aggression = 0f;
                combateDesafio.tempoMaxCruzado = -1f;
                pipa.canBeCut = pipa.canCutLines = false; bk.canBeCut = bk.canCutLines = false;
                if (jogadorCorta)
                {
                    voce++;
                    RecompensaCorte();
                    hud.Toast($"Você cortou o Bruninho! {TextoRecompensaCorte}", "bom", 2.5f);
                    jogador.personagem?.Tocar("comemorar");
                    br.AoCortar(true);
                }
                else
                {
                    ele++;
                    hud.Toast("O Bruninho cortou a sua!", "ruim", 2.5f);
                    br.AoCortar(false);
                }
                hud.Objetivo($"Amistoso · Você {voce} × {ele} Bruninho", true);
                yield return new WaitForSeconds(2.5f);   // a cortada vai com o vento
                if (jogadorCorta) bk.Sumir(); else { empinando = false; pipa.Sumir(); }
                // a lição de cada rodada (Bia; proposta aprovada)
                if (rodada == 1) yield return Falar(F("Bia", "Linha frouxa não corta, só apanha. Quando encostar, puxa."));
                else if (rodada == 2) yield return Falar(F("Bia", "Isso! Quem puxa no contato serra a outra."));
                else yield return Falar(F("Bia", "Ele veio por cima. Por cima tem vantagem."));
                if (rodada < 3)
                {
                    if (!jogadorCorta) hud.Toast("O Digo trouxe a sua pipa de volta", "neutro", 2.5f);
                    if (!pipa.Active) yield return EsperarSoltar("Solte a pipa de novo (F)");
                }
            }
            if (rotuloBruninho != null) { rotulos.Remove(rotuloBruninho); rotuloBruninho = null; }
            // o Bruninho vem até o jogador (2 × 1); a pipa voltou com o papel rasgado
            hud.Toast("O Digo trouxe a sua pipa: o papel rasgou na queda", "neutro", 3f);
            estado.campanha.Gravar("cap2_papel_rasgado", "amistoso"); estado.Salvar();
            yield return BruninhoVem();
            hud.Objetivo("", false);
            ok();
        }

        /// <summary>O Bruninho larga a linha (pipa recolhida), anda até perto do jogador e acena: joga limpo.</summary>
        IEnumerator BruninhoVem()
        {
            if (bruninho == null || bruninho.movel == null) yield break;
            var m = bruninho.movel;
            bruninho.rival.kite.Sumir();
            var c = bruninho; bruninho = null;   // o VilaEmpinando para de pilotar o Bruninho
            vila.Remove(c); c.rival = null; vila.Add(c);
            m.travaAnim = false;
            var alvo = NoNavMesh(jogador.Posicao + (m.transform.position - jogador.Posicao).normalized * 1.8f, 2f);
            bool chegou = false;
            m.Ir(alvo, 2.2f, () => chegou = true);
            float lim = 8f;
            while (!chegou && lim > 0f) { lim -= Time.deltaTime; yield return null; }
            m.Parar(); m.OlharPara(jogador.Posicao);
            m.travaAnim = true;
            m.GetComponent<Personagem>()?.Tocar("acenar", 0.2f);
            yield return new WaitForSeconds(0.6f);
        }

        // ---------------------------------------------------------------- só empinar: a pipa de um deles encosta e rasga o papel
        IEnumerator SoEmpinar(System.Action ok)
        {
            var c = vila.Find(x => x != bruninho && x.rival != null);
            if (!pipa.Active) yield return EsperarSoltar("Solte a pipa (F)");
            if (c != null)
            {
                c.rival.aggression = 1f;   // vem para cima, mas ninguém corta (os dois lados com canCutLines = false)
                float t = 0f;
                while (!combateDesafio.EmContato(pipa) && t < 30f) { t += Time.deltaTime; yield return null; }
                c.rival.aggression = 0f;
            }
            hud.Toast("A pipa dele encostou na sua e rasgou o papel", "ruim", 3f);
            estado.campanha.Gravar("cap2_papel_rasgado", "relou"); estado.Salvar();
            yield return new WaitForSeconds(1.5f);
            ok();
        }

        /// <summary>Fim da 2.5: Os da Vila recolhem as pipas e vão embora.</summary>
        IEnumerator VilaVaiEmbora()
        {
            yield return new WaitForSeconds(6f);
            if (vilaEmpinando != null) { StopCoroutine(vilaEmpinando); vilaEmpinando = null; }
            var w = DirVento();
            foreach (var c in vila)
            {
                if (c.rival != null) c.rival.kite.Sumir();
                if (c.movel == null) continue;
                c.movel.travaAnim = false;
                c.movel.Ir(NoNavMesh(c.movel.transform.position - w * 25f, 8f), 2.4f);
            }
            yield return new WaitForSeconds(12f);
            LimparDesafio();
        }
    }
}
