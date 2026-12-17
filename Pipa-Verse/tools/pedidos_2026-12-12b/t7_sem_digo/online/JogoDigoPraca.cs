using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 12/12/2026 — o Digo na Praça do Vento, só como NPC (Eduardo: "o digo fica só na porra da praça do vento, não é pra ter tutorial
    /// nem missão nenhuma com ele"). Sai do antigo JogoDesafioDigo.cs (10/12/2026), APAGADO: o relô/aposta, o cartão aceitar/recusar,
    /// a pipa dele e o marcador no mapa foram embora. Fica o que ele já fazia antes de chamar para o relô:
    ///  • fora das cenas e das missões do Otávio, o Digo fica sozinho na borda da Praça do Vento de onde vem o vento; ele só muda de
    ///    lugar fora da vista do jogador (o mesmo posto de antes: AcharPostoDigoPraca);
    ///  • chegando perto: saudação + uma fala solta (os áudios gravados por ele, Resources/VozDigo, com o balão no texto exato do áudio),
    ///    como os outros NPCs que falam no balão. Nada começa missão. Saiu (DD_REARMAR) e voltou: fala de novo.
    /// 13/12/2026: vale também no online (o modo do jogador desde o lobby da T3): lá ele é só este NPC da praça.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Centro da Praça do Vento (o mesmo de Missao.PRACA_VENTO).</summary>
        static readonly Vector3 PRACA_DIGO = new Vector3(775f, 0.4f, 36f);
        const float DD_CHEGAR = 9f, DD_REARMAR = 20f, DD_DESISTIU = 16f, DD_MUDAR_LONGE = 30f;

        bool digoPracaLigado, digoFalando, digoArmado = true;
        bool digoNaPraca;
        Vector3? digoPostoPraca;

        /// <summary>Liga o Digo da Praça do Vento (chamado com os marcadores de missão; história e online).</summary>
        void LigarDigoPraca()
        {
            if (digoPracaLigado) return;
            digoPracaLigado = true;
            StartCoroutine(LacoDigoPraca());
        }

        IEnumerator LacoDigoPraca()
        {
            var espera = new WaitForSeconds(0.25f);
            while (true)
            {
                yield return espera;
                try { AtualizarDigoPraca(); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>O Digo pode ficar na praça: mundo livre, sem cena, sem missão nem relô do Otávio.</summary>
        bool DigoLivreParaPraca()
        {
            return tela == TelaDemo.Jogo && !EmCena && rodaMissao == 0 && !dueloAtivo && missao != null && missao.digo != null && npcDigo != null;
        }

        void AtualizarDigoPraca()
        {
            if (digoFalando || jogador == null) return;
            var d = missao != null ? missao.digo : null;
            if (d == null || !DigoLivreParaPraca()) return;
            var pj = jogador.Posicao;
            // ainda na praça mas fora do posto: o posto passa a ser onde ele está
            if (digoNaPraca && digoPostoPraca.HasValue && (d.transform.position - digoPostoPraca.Value).sqrMagnitude > 9f
                && Plano(d.transform.position - PRACA_DIGO) < 60f)
                digoPostoPraca = d.transform.position;
            // fora da praça: vai para lá quando ninguém vê (nem o lugar de onde sai nem o posto)
            if (!digoNaPraca || !digoPostoPraca.HasValue || (d.transform.position - digoPostoPraca.Value).sqrMagnitude > 9f)
            {
                if (Plano(d.transform.position - pj) < DD_MUDAR_LONGE || !DigoEscondido(d.transform.position)) return;
                var posto = AcharPostoDigoPraca();
                if (!posto.HasValue || !DigoEscondido(posto.Value)) return;
                digoPostoPraca = posto;
                d.gameObject.SetActive(true);
                WarpDigo(d, posto.Value);
                d.OlharPara(posto.Value + DirVento() * 10f);
                digoNaPraca = true;
                digoArmado = true;
                Debug.Log($"[DigoPraca] Digo na Praça do Vento em {posto.Value}");
                return;
            }
            float dj = Plano(pj - d.transform.position);
            if (dj > DD_REARMAR) digoArmado = true;
            bool livre = !dialogo.Ativo && !EscolhaUI.AlgumaAtiva && !DentroDeLoja && !(pedalar != null && pedalar.Ativo) && !(skate != null && skate.Ativo);
            if (livre && digoArmado && dj < DD_CHEGAR)
            {
                digoArmado = false;
                StartCoroutine(SaudacaoDigo());
            }
        }

        static bool DigoEscondido(Vector3 p) => GTA4.VistaCamera.Escondido(p + Vector3.up, 30f);

        static void WarpDigo(PersonagemMovel d, Vector3 pos)
        {
            // 12/12/2026: sem os capítulos, ninguém configura o Digo antes (era o JogoCapitulo1): o agente nasce aqui
            if (d.agente == null || !d.agente.isOnNavMesh) d.Configurar();
            d.Parar();
            if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pos); else d.transform.position = pos;
        }

        /// <summary>Posto do Digo: borda da praça de onde vem o vento (a pipa sobe por cima dela), chão de verdade (nunca rua/calçada),
        /// NavMesh, céu aberto para a pipa (EspacoPipas.TemCeu) e a 6 m de qualquer outra pessoa.</summary>
        Vector3? AcharPostoDigoPraca()
        {
            var w = DirVento(); var contra = -w; var lado = Vector3.Cross(Vector3.up, w).normalized;
            var pessoas = FindObjectsByType<Personagem>(FindObjectsSortMode.None);
            float[] fundos = { 10f, 16f, 4f, 22f, 28f };
            float[] lados = { 0f, 8f, -8f, 16f, -16f, 24f, -24f, 32f, -32f };
            foreach (var f in fundos)
                foreach (var l in lados)
                {
                    var c = PRACA_DIGO + contra * f + lado * l;
                    if (!Physics.Raycast(new Vector3(c.x, c.y + 60f, c.z), Vector3.down, out var chao, 120f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (chao.normal.y < 0.8f || !NavMesh.SamplePosition(chao.point, out var hv, 1.5f, NavMesh.AllAreas) || Mathf.Abs(hv.position.y - chao.point.y) > 0.6f) continue;
                    var nc = chao.collider.name.ToLowerInvariant();
                    if (nc.Contains("asfalto") || nc.Contains("rua") || nc.Contains("calcada") || nc.Contains("calçada") || nc.Contains("guia") || nc.Contains("estrada") || nc.Contains("pista")) continue;
                    var pos = hv.position;
                    if (!EspacoPipas.TemCeu(pos + Vector3.up * 1.3f, w)) continue;
                    bool ocupado = false;
                    foreach (var o in pessoas)
                    {
                        if (o == null || o == npcDigo || !o.isActiveAndEnabled) continue;
                        if (Plano(o.transform.position - pos) < 6f) { ocupado = true; break; }
                    }
                    if (!ocupado) return pos;
                }
            return null;
        }

        // ---------------------------------------------------------------- a fala (balão, como os outros NPCs)
        void BalaoDigo(string texto)
        {
            if (string.IsNullOrEmpty(texto) || missao?.digo == null) return;
            UI.BalaoCartoon.Mostrar(missao.digo.transform, texto, 3.8f, "Digo");
        }

        IEnumerator EsperarVozDigo(VozDigo voz, float max)
        {
            yield return null;
            float t = 0f;
            while (voz != null && voz.Falando && t < max) { t += Time.deltaTime; OlharDigoJogador(); yield return null; }
            yield return new WaitForSeconds(0.25f);
        }

        void OlharDigoJogador()
        {
            var d = missao?.digo; if (d == null || jogador == null) return;
            d.OlharPara(jogador.Posicao);
            if (npcDigo != null) npcDigo.alvoOlhar = jogador.Posicao + Vector3.up * 1.5f;
        }

        bool ConversaSegue()
        {
            var d = missao?.digo;
            return d != null && DigoLivreParaPraca() && Plano(jogador.Posicao - d.transform.position) < DD_DESISTIU;
        }

        /// <summary>Chegou perto: saudação e uma fala solta gravadas do Digo, no balão. Nada começa missão.</summary>
        IEnumerator SaudacaoDigo()
        {
            digoFalando = true;
            var d = missao.digo;
            var voz = VozDigo.Em(d.gameObject);
            d.Parar();
            OlharDigoJogador();
            int s = voz.Saudacao();
            BalaoDigo(VozDigo.TextoSaudacao[s]);
            yield return EsperarVozDigo(voz, 4f);
            if (ConversaSegue())
            {
                int a = VozDigo.FalaSoltaConfirmada();
                if (voz.FalaSolta(a)) { BalaoDigo(VozDigo.TextoAleatorias[a]); yield return EsperarVozDigo(voz, 5f); }
            }
            digoFalando = false;
        }
    }
}
