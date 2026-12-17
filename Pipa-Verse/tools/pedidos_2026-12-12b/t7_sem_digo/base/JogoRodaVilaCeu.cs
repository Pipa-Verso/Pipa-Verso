using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M06 "Céu da Vila" (documento "Tutorial e Missões do Otávio"): o Otávio espera no ponto de largada (o da roda, M02)
    /// com a pipa na estampa escolhida na M03. O jogador solta a pipa e o Otávio solta a dele logo depois, em ritmo previsível, como
    /// parceiro (só sobe com a do jogador no ar). As duas no ar juntas e firmes por um tempo = lançamento confirmado; se uma cair antes,
    /// o lançamento recomeça ali mesmo (o Otávio recolhe e espera a do jogador subir de novo).
    /// Depois, os convidados da M04 soltam as pipas, um de cada vez: Tuca, Mel e o piazinho dos pontos da M05, a Lia do lado do
    /// piazinho. O piazinho solta por último e ganha o momento dele (a pipa lá em cima, a fala dele e a do Otávio). Fim: o último prêmio
    /// e o jogo livre; a molecada continua empinando ali até o jogador se afastar.
    /// </summary>
    public partial class Jogo
    {
        const float M06_PERTO = 9f, M06_ALTURA = 12f, M06_FIRME = 5f, M06_PIAZINHO_ALTURA = 10f;
        /// <summary>A cena final (NPCs da roda empinando) fica depois da missão até o jogador se afastar.</summary>
        readonly List<GameObject> cenaFinalRoda = new List<GameObject>();
        readonly List<Pipa> pipasFinalRoda = new List<Pipa>();

        /// <summary>A pipa do Otávio com a estampa da M03 (na M06 e depois do arco).</summary>
        void AplicarEstampaOtavio()
        {
            var r = RV; if (otavioRival == null || r == null) return;
            var est = RodaVila.EstampaDe(r.estampa);
            if (est == null) return;
            otavioRival.kite.SetCores(est.cima, est.baixo);
            otavioRival.kite.CoresRabiola(est.cima, est.baixo);
        }

        IEnumerator MissaoCeu()
        {
            var r = RV;
            var largada = r.temPontoRoda ? r.pontoRoda : NoNavMesh(RodaVila.CENTRO_M02, 8f);
            AreaRoda(largada, 70f);
            var w = DirVento(); var lado = Vector3.Cross(Vector3.up, w).normalized;
            AplicarEstampaOtavio();

            // os convidados esperando nos pontos da M05 (a Lia do lado do piazinho)
            var posicoes = r.posicoes != null && r.posicoes.Count >= 3 ? r.posicoes : new List<Vector3> { largada + lado * 7f, largada + lado * 14f, largada - lado * 7f };
            var npcs = new PersonagemMovel[4]; var pilotos = new Rival[4];
            Color[] cores = { new Color(0.95f, 0.78f, 0.1f), new Color(0.85f, 0.2f, 0.55f), new Color(0.2f, 0.75f, 0.35f), new Color(0.55f, 0.35f, 0.9f) };
            for (int i = 0; i < 4; i++)
            {
                bool lia = i == 3;
                var p = lia ? posicoes[2] - w * 3f - lado * 2f : posicoes[i];
                if (lia && !r.convite2) continue;
                if (!lia && i < 2 && !r.convite1) continue;
                if (i == 2 && !r.convite2) continue;
                npcs[i] = CriarEmpinadorRoda(lia ? RodaVila.FICHA_LIA : RodaVila.FichasRoda[i], lia ? RodaVila.LIA : RodaVila.NomesRoda[i], p, cores[i], false);
                if (npcs[i] != null) pilotos[i] = pilotosRoda[pilotosRoda.Count - 1];
            }

            // 1) subir junto com o Otávio
            if (r.objetivo < 1)
            {
                if (otavio != null) { otavio.Parar(); otavio.OlharPara(largada + w * 3f); }
                OtavioEmpinar(true);
                otavioRival.esperarCeu = true;   // ele só solta depois da do jogador
                gps.MarcarMundo(largada);
                float firme = 0f, soltaOtavio = -1f;
                while (true)
                {
                    yield return null;
                    float dt = Time.deltaTime;
                    var st = pipa.state;
                    if (st == EstadoPipa.Cortada || st == EstadoPipa.Perdida) { pipa.Sumir(); empinando = false; st = pipa.state; }
                    bool pertoLargada = Plano(jogador.Posicao - largada) <= M06_PERTO;
                    bool jogadorNoAr = st == EstadoPipa.Voando && pertoLargada;
                    var k = otavioRival.kite;
                    if (!jogadorNoAr)
                    {
                        // ainda não subiu, caiu ou saiu da largada: o lançamento recomeça (o Otávio recolhe e espera)
                        otavioRival.esperarCeu = true; soltaOtavio = -1f; firme = 0f;
                        hud.Objetivo(pertoLargada ? "Solte a pipa junto com o Otávio" : "Volte para o ponto de largada, do lado do Otávio", true);
                        if (st == EstadoPipa.Caida) hud.Dica(DicaCaida() + " Ou recolha e solte de novo daqui.");
                        else if (!pipa.InWorld && pertoLargada) hud.Dica(DicaSoltar());
                        else hud.Dica("");
                        continue;
                    }
                    hud.Dica("");
                    // o parceiro: solta 1 s depois da do jogador subir
                    if (soltaOtavio < 0f) soltaOtavio = Time.time + 1f;
                    if (Time.time >= soltaOtavio) otavioRival.esperarCeu = false;
                    bool duasNoAr = k.state == EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > M06_ALTURA && k.AlturaAcimaDaMao() > M06_ALTURA;
                    if (k.InWorld && k.state != EstadoPipa.Voando && Time.time > soltaOtavio + 2f) { otavioRival.esperarCeu = true; soltaOtavio = Time.time + 1.5f; }   // a dele caiu: recolhe e solta de novo
                    firme = duasNoAr ? firme + dt : 0f;
                    hud.Objetivo(duasNoAr ? $"Segura as duas no alto… {Mathf.Max(0f, M06_FIRME - firme):0}" : "Suba a pipa junto com a do Otávio", true);
                    if (firme >= M06_FIRME) break;
                }
                r.objetivo = 1;
                SalvarProgressoRoda(6, false);
                hud.Toast("Lançamento confirmado! Agora é a vez da molecada.", "bom", 3f);
                FalaSoltaOtavio(RodaVila.M06_FIRMOU);   // 10/12/2026: falas inventadas da M06 (o "toque pros outros" da fala de início)
            }
            else OtavioEmpinar(true);

            // 2) os convidados soltam, um de cada vez; o piazinho por último
            hud.Objetivo("A roda da Vila está começando", true);
            hud.Dica("");
            int[] ordem = { 0, 1, 3, 2 };
            foreach (int i in ordem)
            {
                if (pilotos[i] == null) continue;
                yield return new WaitForSeconds(1.4f);
                pilotos[i].esperarCeu = false;
                string solta = RodaVila.M06_SOLTA[i];
                if (solta != null && npcs[i] != null) FalaSoltaNpc(npcs[i].transform, i == 3 ? RodaVila.LIA : RodaVila.NomesRoda[i], solta);
            }
            // 3) o momento do piazinho: a pipa dele lá em cima
            var pz = pilotos[2];
            if (pz != null)
            {
                float t = 0f, alto = 0f;
                while (t < 40f && alto < 3f)
                {
                    t += Time.deltaTime;
                    alto = pz.kite.state == EstadoPipa.Voando && pz.kite.AlturaAcimaDaMao() > M06_PIAZINHO_ALTURA ? alto + Time.deltaTime : 0f;
                    yield return null;
                }
                if (alto >= 3f)
                {
                    FalaSoltaNpc(npcs[2] != null ? npcs[2].transform : null, RodaVila.NomesRoda[2], RodaVila.M06_PIAZINHO);
                    yield return new WaitForSeconds(4f);
                    FalaSoltaOtavio(RodaVila.M06_OTAVIO);
                    yield return new WaitForSeconds(4.5f);
                }
            }
            else yield return new WaitForSeconds(3f);
            // o Otávio entrega o emblema (fala inventada em 10/12/2026); o prêmio entra no ConcluirMissaoRoda
            if (otavio != null) otavio.OlharPara(jogador.Posicao);
            yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.M06_FIM));

            // 4) fim: a cena fica (a molecada empinando) até o jogador se afastar; o prêmio e o jogo livre
            foreach (var g in rodaObjetos) if (g != null) cenaFinalRoda.Add(g);
            rodaObjetos.Clear();
            pipasFinalRoda.AddRange(rodaPipas); rodaPipas.Clear();
            pilotosFinal.AddRange(pilotosRoda); pilotosRoda.Clear();
            StartCoroutine(DesfazerCenaFinal(largada));
            yield return ConcluirMissaoRoda(6);
        }

        /// <summary>Empinadores da cena final (depois da M06), pilotados até a cena sumir.</summary>
        readonly List<Rival> pilotosFinal = new List<Rival>();

        IEnumerator DesfazerCenaFinal(Vector3 centro)
        {
            float t = 0f;
            while (t < 240f && Plano(jogador.Posicao - centro) < 120f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            foreach (var k in pipasFinalRoda) if (k != null) k.Sumir();
            pipasFinalRoda.Clear();
            pilotosFinal.Clear();
            foreach (var g in cenaFinalRoda) if (g != null) Destroy(g);
            cenaFinalRoda.Clear();
        }
    }
}
