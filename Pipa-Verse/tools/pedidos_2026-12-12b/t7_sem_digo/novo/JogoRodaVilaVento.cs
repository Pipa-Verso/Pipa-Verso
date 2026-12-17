using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 — M02 "Onde bate o vento" (documento "Tutorial e Missões do Otávio"): o Otávio espera perto de dois pontos de
    /// lançamento na Vila. Cada ponto tem uma fita que aponta para onde o vento que a pipa recebe lá em cima está indo (FitaVento lê
    /// o vento na altura da pipa). Um dos pontos tem saída livre na direção da fita; o outro dá numa parede/fio. O jogador escolhe,
    /// solta a pipa e faz o voo de teste: no ponto livre, a pipa no ar e firme sem tocar em nada confirma; esbarrou ou caiu antes, o
    /// Otávio avisa e o jogador relança ali mesmo. Confirmado: o ponto vira o ponto da roda (save) e a M03 fica liberada.
    /// Os pontos saem de uma medição de espaço livre feita na hora (raios na direção do vento) em volta do mirante; o ponto exato fica
    /// para a calibração no Unity.
    /// </summary>
    public partial class Jogo
    {
        Vector3 m02Livre, m02Fechado;
        const float M02_PERTO = 6f, M02_FIRME = 4f, M02_ALTURA = 8f;

        IEnumerator MissaoVento()
        {
            var r = RV;
            EscolherPontosM02(RodaVila.CENTRO_M02, out m02Livre, out m02Fechado);
            AreaRoda((m02Livre + m02Fechado) * 0.5f, 90f);
            // as fitas e as marcas dos dois pontos
            CriarPontoLancamento(m02Livre, "A");
            CriarPontoLancamento(m02Fechado, "B");
            if (otavio != null) { otavio.OlharPara(m02Livre); }
            gps.MarcarMundo(m02Livre);
            hud.Objetivo("Olhe as fitas, escolha um ponto de lançamento e faça um voo de teste", true);
            hud.Dica("A fita aponta para onde o vento leva a pipa: ela precisa de espaço livre para aquele lado.");

            var antes = pipa.state;
            bool valendo = false, suja = false; Vector3 lancou = Vector3.zero; float firme = 0f, avisoForaT = 0f, avisoFechadoT = 0f;
            float enroscouAntes = pipa.EnroscouEm;
            while (true)
            {
                yield return null;
                float dt = Time.deltaTime;
                var st = pipa.state;
                // perdida, cortada ou enroscada: volta para a mão e o jogador relança no lugar (sem perder linha: RodaSemPerdaDeCorte)
                if (st == EstadoPipa.Cortada || st == EstadoPipa.Perdida) { pipa.Sumir(); empinando = false; st = pipa.state; }
                // começou uma tentativa: soltou (ou puxou de volta para o ar depois de cair)
                if (st == EstadoPipa.Voando && antes != EstadoPipa.Voando)
                {
                    valendo = true; suja = false; firme = 0f; lancou = jogador.Posicao; enroscouAntes = pipa.EnroscouEm;
                }
                // esbarrou (caiu batendo em algo ou enroscou num fio/poste) antes de confirmar
                bool esbarrou = valendo && ((antes == EstadoPipa.Voando && st == EstadoPipa.Caida) || pipa.EnroscouEm != enroscouAntes);
                if (esbarrou && !suja)
                {
                    suja = true; valendo = false; firme = 0f;
                    FalaSoltaOtavio(RodaVila.M02_ERRO);
                    hud.Dica(st == EstadoPipa.Caida ? DicaCaida() + " Ou recolha e solte de novo daqui." : DicaRelancar());
                }
                antes = st;
                if (!valendo || st != EstadoPipa.Voando) { firme = 0f; continue; }
                float dLivre = Plano(lancou - m02Livre), dFechado = Plano(lancou - m02Fechado);
                if (dLivre > M02_PERTO && dFechado > M02_PERTO)
                {
                    if (Time.time > avisoForaT) { avisoForaT = Time.time + 8f; hud.Dica("Solte a pipa de um dos dois pontos marcados (A ou B)."); }
                    continue;
                }
                bool alta = pipa.AlturaAcimaDaMao() > M02_ALTURA && !pipa.slack;
                firme = alta ? firme + dt : 0f;
                if (firme < M02_FIRME) continue;
                if (dFechado <= M02_PERTO && dFechado < dLivre)
                {
                    // ficou no ar no ponto sem saída: não vale como lugar da roda (a calibração deixa esse caso raro)
                    if (Time.time > avisoFechadoT) { avisoFechadoT = Time.time + 10f; hud.Dica("Daqui a pipa fica sem saída para o lado da fita. Tente o outro ponto."); }
                    continue;
                }
                break;   // voo de teste válido no ponto livre
            }
            hud.Dica("");
            r.pontoRoda = m02Livre; r.temPontoRoda = true; r.objetivo = 1;
            SalvarProgressoRoda(2, false);
            if (otavio != null) otavio.OlharPara(jogador.Posicao);
            yield return FalarRoda(F(RodaVila.OTAVIO, RodaVila.M02_CERTO));
            yield return ConcluirMissaoRoda(2);
        }

        static float Plano(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>Marca de chão + fita do vento + letra no mundo (some com a cena da missão).</summary>
        void CriarPontoLancamento(Vector3 p, string letra)
        {
            var g = new GameObject("RodaVila_Ponto_" + letra);
            g.transform.position = p;
            var fita = g.AddComponent<FitaVento>();
            fita.vento = vento;
            rodaObjetos.Add(g);
            var anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(anel.GetComponent<Collider>());
            anel.name = "marca";
            anel.transform.SetParent(g.transform, false);
            anel.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            anel.transform.localScale = new Vector3(2.2f, 0.02f, 2.2f);
            anel.GetComponent<Renderer>().sharedMaterial = MateriaisBase.Unlit(new Color(1f, 0.55f, 0.15f, 0.45f), true);
            rotulosRoda.Add(rotulos.Add("lugar", "Ponto " + letra, p, 2.6f));
        }

        /// <summary>Rótulos de mundo da missão (somem com a cena).</summary>
        readonly List<RotulosMundo.Rotulo> rotulosRoda = new List<RotulosMundo.Rotulo>();

        /// <summary>
        /// Os dois pontos da M02 em volta do centro: o livre é o que tem mais espaço na direção do vento (raios da mão até 35 m, subindo
        /// como a linha), o fechado é um ponto perto com uma parede/fio logo na frente. Sem fechado medido: o pior dos candidatos.
        /// </summary>
        void EscolherPontosM02(Vector3 centro, out Vector3 livre, out Vector3 fechado)
        {
            var w = DirVento();
            var cand = new List<(Vector3 p, float folga)>();
            for (int anel = 0; anel <= 3; anel++)
            {
                int n = anel == 0 ? 1 : 8;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    var q = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (anel * 9f);
                    var p = NoNavMesh(q, 4f);
                    if (Plano(p - q) > 3.5f || Mathf.Abs(p.y - centro.y) > 6f) continue;
                    cand.Add((p, Folga(p, w)));
                }
            }
            if (cand.Count == 0) { livre = NoNavMesh(centro, 8f); fechado = NoNavMesh(centro - Vector3.Cross(Vector3.up, w) * 12f, 8f); return; }
            cand.Sort((x, y) => y.folga.CompareTo(x.folga));
            livre = cand[0].p;
            fechado = cand[cand.Count - 1].p;
            float melhor = float.MaxValue;
            foreach (var c in cand)
            {
                float d = Plano(c.p - livre);
                if (d < 9f || d > 32f || c.folga > 14f) continue;
                if (Mathf.Abs(d - 16f) < melhor) { melhor = Mathf.Abs(d - 16f); fechado = c.p; }
            }
            Debug.Log($"[RodaVila] M02: livre {livre} (folga {cand[0].folga:0} m) · fechado {fechado}");
        }

        /// <summary>Quanto a pipa anda livre saindo daqui com o vento: o menor dos raios (10°, 25° e 40° acima do chão) até bater.</summary>
        static float Folga(Vector3 p, Vector3 w)
        {
            const float ALCANCE = 35f;
            var mao = p + Vector3.up * 1.5f;
            float menor = ALCANCE;
            foreach (float graus in new[] { 10f, 25f, 40f })
            {
                var dir = (w * Mathf.Cos(graus * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(graus * Mathf.Deg2Rad)).normalized;
                float livre = ALCANCE;
                if (Physics.SphereCast(mao, 0.8f, dir, out var h, ALCANCE, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) livre = h.distance;
                if (ObstaculosPipa.Toca(mao, mao + dir * livre, 0.8f, out var ponto, out _)) livre = Mathf.Min(livre, Vector3.Distance(mao, ponto));
                menor = Mathf.Min(menor, livre);
            }
            return menor;
        }
    }
}
