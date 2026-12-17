using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M03 "Pipa da Vila" (documento "Tutorial e Missões do Otávio"): o Otávio espera no ponto de preparação (o lugar
    /// da roda, escolhido na M02; na Vila não há bancada). As opções de cor da pipa que abre a roda aparecem com a prévia da estampa:
    /// cada opção mostra as duas cores no cartão e, escolhida, a pipa de prévia aparece no chão na frente do jogador com essas cores.
    /// O jogador confirma ou volta para a escolha. Confirmou: a estampa fica no save, vira cosmético do jogador (skin de pipa, sem
    /// atributo: os atributos seguem o equipamento usado) e a pipa do Otávio usa a mesma estampa na M06.
    /// </summary>
    public partial class Jogo
    {
        Pipa previaEstampa;

        IEnumerator MissaoEstampa()
        {
            var r = RV;
            var centro = otavio != null ? otavio.transform.position : jogador.Posicao;
            AreaRoda(centro, 60f);
            if (otavio != null) otavio.OlharPara(jogador.Posicao);
            hud.Objetivo("Escolha a estampa da pipa que abre a roda", true);
            var nomes = new string[RodaVila.Estampas.Length];
            for (int i = 0; i < nomes.Length; i++)
            {
                var e = RodaVila.Estampas[i];
                nomes[i] = $"<color=#{ColorUtility.ToHtmlStringRGB(e.cima)}>■</color><color=#{ColorUtility.ToHtmlStringRGB(e.baixo)}>■</color>  {e.nome}";
            }
            string escolhida = null;
            while (escolhida == null)
            {
                int k = -1;
                EscolhaRoda().Perguntar("Estampa da roda", "Escolha as cores da pipa que abre a roda", nomes, x => k = x);
                while (k < 0) { PassoPrevia(); yield return null; }
                var est = RodaVila.Estampas[Mathf.Clamp(k, 0, RodaVila.Estampas.Length - 1)];
                MostrarPrevia(est);
                int c = -1;
                EscolhaRoda().Perguntar("Estampa da roda", $"{est.nome}: é essa?", new[] { "Confirmar", "Voltar e escolher outra" }, x => c = x);
                while (c < 0) { PassoPrevia(); yield return null; }
                if (c == 0) escolhida = est.id;
            }
            r.estampa = escolhida; r.objetivo = 1;
            SalvarProgressoRoda(3, false);
            if (otavio != null) otavio.OlharPara(jogador.Posicao);
            yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.M03_FIM));
            if (previaEstampa != null) { previaEstampa.Sumir(); previaEstampa = null; }
            yield return ConcluirMissaoRoda(3);
        }

        /// <summary>A pipa de prévia no chão, na frente do jogador (entre ele e o Otávio), com as cores da estampa.</summary>
        void MostrarPrevia(RodaVila.Estampa est)
        {
            var frente = jogador.transform.forward; frente.y = 0f;
            if (otavio != null) { var para = otavio.transform.position - jogador.Posicao; para.y = 0f; if (para.sqrMagnitude > 1f) frente = para.normalized; }
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
            var p = jogador.Posicao + frente.normalized * 2.2f;
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p = h.point;
            if (previaEstampa != null) previaEstampa.Sumir();
            previaEstampa = Pipa.PousarCaida(vento, est.cima, MaterialPipa.Papel, p);
            previaEstampa.SetCores(est.cima, est.baixo);
            previaEstampa.CoresRabiola(est.cima, est.baixo);
        }

        void PassoPrevia()
        {
            if (previaEstampa != null) previaEstampa.Update(Time.deltaTime, previaEstampa.position, null);
        }
    }
}
