using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo: "quero também que alguns cachorros comecem a correr atrás do jogador de vez em quando quando ele tiver
    /// correndo a pé e passar por um cachorro e toda vez que ele tiver de bike ou de skate e passar perto de um cachorro os cachorros
    /// vão correr atrás dele por uns 50 metros e aí desistirem de perseguir o jogador"). A cada passagem perto de um cão de rua
    /// (<see cref="AjustesPerseguicao.CaoJogador.raioPassar"/>): de bike ou skate o cão SEMPRE corre atrás; a pé correndo, com a chance
    /// <see cref="AjustesPerseguicao.CaoJogador.chanceAPe"/> (sorteada uma vez por passagem). Ele late, corre ao lado/atrás (nunca
    /// encosta nem prende: <see cref="CaoAtras.PerseguirJogador"/>) e desiste a <see cref="AjustesPerseguicao.CaoJogador.distanciaMax"/>
    /// m do ponto onde começou (ou em <see cref="AjustesPerseguicao.CaoJogador.maxSegundos"/> s), voltando ao lugar. Sem dano (não
    /// existe mordida no jogo). Fica no mesmo objeto do <see cref="PerseguicaoPipas"/>. Um MonoBehaviour só neste arquivo.
    /// </summary>
    public class CaesAtrasDoJogador : MonoBehaviour
    {
        // ---- para o teste em Play
        public static int Perseguicoes, Desistencias;
        public static float UltimaDistancia;   // m do ponto de início quando o último desistiu
        public static string UltimoModo = "";

        Jogo jogo; float procurarJogo, tPasso, tLista;
        readonly List<CaoDeRua> caes = new List<CaoDeRua>();
        readonly Dictionary<CaoDeRua, bool> naPassagem = new Dictionary<CaoDeRua, bool>();
        readonly Dictionary<CaoDeRua, float> esperaAte = new Dictionary<CaoDeRua, float>();
        readonly List<CaoAtras> perseguindo = new List<CaoAtras>();
        readonly Dictionary<CaoAtras, float> inicioT = new Dictionary<CaoAtras, float>();
        Vector3 posAnt; float velJog; bool temPosAnt;

        AjustesPerseguicao.CaoJogador A => AjustesPerseguicao.Atual.caoJogador;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Perseguicoes = Desistencias = 0; UltimaDistancia = 0f; UltimoModo = ""; }

        /// <summary>Velocidade real do jogador no chão (m/s), suavizada — vale a pé, de bike e de skate.</summary>
        public float VelocidadeJogador => velJog;

        void Update()
        {
            var j = PerseguicaoPipas.AcharJogo(ref jogo, ref procurarJogo);
            if (j == null || !AjustesPerseguicao.Atual.ligado) return;
            var jog = j.JogadorAtual; if (jog == null) return;
            float dt = Time.deltaTime;
            var p = jog.Posicao;
            if (temPosAnt && dt > 1e-4f)
            {
                var d = p - posAnt; d.y = 0f;
                float v = d.magnitude / dt; if (v > 30f) v = 0f;   // teleporte
                velJog = Mathf.Lerp(velJog, v, 1f - Mathf.Exp(-6f * dt));
            }
            posAnt = p; temPosAnt = true;

            // quem está perseguindo: desiste a distanciaMax do início ou no tempo máximo
            for (int i = perseguindo.Count - 1; i >= 0; i--)
            {
                var c = perseguindo[i];
                if (c == null || c.ModoAtual != CaoAtras.Modo.PerseguirJogador) { perseguindo.RemoveAt(i); continue; }
                float t = Time.time - (inicioT.TryGetValue(c, out var t0) ? t0 : Time.time);
                var atras = c.transform.position - p; atras.y = 0f;   // 11/11 (db): ficou muito para trás (bike mais rápida): desiste também
                if (c.DistDoInicio >= A.distanciaMax || t > A.maxSegundos || atras.magnitude > A.distLargar || !j.MundoLivreParaCaes)
                {
                    UltimaDistancia = c.DistDoInicio; Desistencias++;
                    Debug.Log($"[Perseguicao] cão desistiu do jogador a {c.DistDoInicio:F1} m do início ({t:F1} s)");
                    var cd = c.GetComponent<CaoDeRua>(); if (cd != null) esperaAte[cd] = Time.time + A.esperaCao;
                    c.Voltar(); perseguindo.RemoveAt(i); inicioT.Remove(c);
                }
            }

            tLista -= dt;
            if (tLista <= 0f) { tLista = 3f; caes.Clear(); caes.AddRange(FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)); }
            tPasso -= dt;
            if (tPasso > 0f) return;
            tPasso = 0.15f;
            if (!j.MundoLivreParaCaes) return;
            bool rodas = j.JogadorDeBike || j.JogadorDeSkate;
            bool correndo = !rodas && jog.grounded && velJog >= A.velCorrendoAPe;
            string modo = j.JogadorDeBike ? "bike" : j.JogadorDeSkate ? "skate" : correndo ? "a pé correndo" : "";
            float r2 = A.raioPassar * A.raioPassar, sai2 = (A.raioPassar + 3f) * (A.raioPassar + 3f);
            foreach (var cd in caes)
            {
                if (cd == null) continue;
                var d = cd.transform.position - p; d.y = 0f; float d2 = d.sqrMagnitude;
                bool dentro = naPassagem.TryGetValue(cd, out var v0) && v0;
                if (d2 > sai2) { if (dentro) naPassagem[cd] = false; continue; }
                if (dentro || d2 > r2) continue;
                if (Mathf.Abs(cd.transform.position.y - p.y) > 2f) continue;
                naPassagem[cd] = true;   // uma decisão por passagem
                if (modo == "" || perseguindo.Count >= A.maxJuntos) continue;
                if (esperaAte.TryGetValue(cd, out var ate) && Time.time < ate) continue;
                if (!rodas && Random.value > A.chanceAPe) continue;
                if (!CaoAtras.Pode(cd)) continue;
                var c = CaoAtras.De(cd);
                c.PerseguirJogador(() => Jogador.Atual != null ? Jogador.Atual.Posicao : p, () => velJog);
                perseguindo.Add(c); inicioT[c] = Time.time;
                Perseguicoes++; UltimoModo = modo;
                Debug.Log($"[Perseguicao] cão {cd.name} correu atrás do jogador ({modo}, {velJog:F1} m/s)");
            }
        }
    }
}
