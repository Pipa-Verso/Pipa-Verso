using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace PipaVerse
{
    /// <summary>
    /// Personalidade e convivência de cada morador com o Pipeiro (08/10/2026, Eduardo: "npcs com personalidade, que interajam com o
    /// jogador de diversas formas, que cumprimentem, que conversem, que xinguem, que chamem, que queiram bater no jogador em alguns
    /// casos"). Ficha à mão de cada um em design/npcs/fichas-moradores.md → Resources/Npcs/fichas.json (traços 0–1: soc sociável,
    /// sim simpatia, pav pavio curto, cor coragem, cur curiosidade, ene energia; falas por situação; o que faz quando apanha).
    ///
    /// Percebe o jogador a cada 0,2 s e decide, pelos traços:
    ///  • olhar: espiadas de 1–3 s quando ele está perto e na frente (não encara o tempo todo);
    ///  • cumprimentar: uma vez por encontro, quando ele passa a menos de 4,5 m;
    ///  • chamar: de 8–14 m, só os muito sociáveis, uma vez por encontro;
    ///  • conversar: o jogador para de frente a menos de 2,2 m → o morador para, vira para ele e fala as falas de conversa;
    ///  • provocação acumula irritação (esbarrão, bike rente, encarar parado, violência perto) e escala:
    ///    reclamar (≥0,3) → xingar (≥0,6) → ameaçar (≥0,85) → bater (≥1, só cor ≥ 0,6 e pav ≥ 0,6) ou fugir gritando.
    /// A irritação baixa com o tempo (−0,04/s). As falas aparecem num balão em cima da cabeça (e a boca mexe), com intervalo mínimo.
    /// </summary>
    public class VidaNpc : MonoBehaviour
    {
        // ------------------------------------------------------------ fichas
        [System.Serializable] public class Falas { public string[] cumprimento, chamar, conversa, reclamar, xingar, ameacar, grito, pipa, bike; }
        [System.Serializable] public class Ficha { public string slug, apelido, apanhar; public float soc, sim, pav, cor, cur, ene; public Falas falas; }
        [System.Serializable] class Arquivo { public Ficha[] fichas; }
        static Dictionary<string, Ficha> porSlug;

        /// <summary>02/12/2026 (item 08): até quando (Time.time) há um morador perto, de frente, que responderia ao "Q falar". A roda a pé
        /// (JogoManobras, modo "ape") não usa o Q enquanto valer.</summary>
        static float MoradorOuveQAte = -1f;
        public static bool MoradorOuveQ => Time.time <= MoradorOuveQAte;

        public static Ficha FichaDe(string slug)
        {
            if (porSlug == null)
            {
                porSlug = new Dictionary<string, Ficha>();
                var ta = Resources.Load<TextAsset>("Npcs/fichas");
                if (ta != null) foreach (var f in JsonUtility.FromJson<Arquivo>(ta.text).fichas) porSlug[f.slug] = f;
            }
            return porSlug.TryGetValue(slug, out var x) ? x : null;
        }

        public Ficha ficha;
        Morador m; Personagem p; NavegacaoNpc nav; Jogador jog; GestosNpc gestos; bool apontouNestaConversa; Avatares.ExpressaoFacial rosto;
        float irritacao, proximaPercepcao, proximaFala, tEncarado, tConversa, proximaEspiada, fimEspiada, proximaConversaFala;
        bool cumprimentou, chamou, conversando, fugindo, emEncontro; int iConversa;
        Vector3 jogAnt; float jogVel;
        readonly System.Random rnd = new System.Random();

        public float Irritacao => irritacao;
        /// <summary>Para onde olha quando não está olhando o jogador (a vitrine, o parceiro de conversa — AgendaNpc).</summary>
        public Vector3? olharPadrao;
        public bool Conversando => conversando;

        public void Configurar(Ficha f)
        {
            ficha = f;
            m = GetComponent<Morador>(); p = GetComponent<Personagem>(); nav = GetComponent<NavegacaoNpc>(); gestos = GetComponent<GestosNpc>();
            var av = GetComponent<Avatares.AvatarJogador>(); if (av != null && av.Raiz != null) rosto = av.Raiz.GetComponent<Avatares.ExpressaoFacial>();
            proximaFala = Time.time + 2f;
        }

        string Uma(string[] l) => l != null && l.Length > 0 ? l[rnd.Next(l.Length)] : null;

        /// <summary>Fala (balão + boca). Respeita o intervalo, a não ser que seja urgente (xingar/gritar/ameaçar).</summary>
        public bool Falar(string texto, bool urgente = false, float dur = 3f)
        {
            if (string.IsNullOrEmpty(texto)) return false;
            if (!urgente && Time.time < proximaFala) return false;
            float voz = Audio.VozNpc.Tocar(ficha != null ? ficha.slug : null, texto, transform);   // fala gravada (15/10)
            if (voz > 0f) dur = Mathf.Max(dur, voz + 0.4f);
            UI.BalaoCartoon.Mostrar(transform, texto, dur, ficha != null ? ficha.apelido : null);
            if (rosto != null) { rosto.falando = true; CancelInvoke(nameof(Calar)); Invoke(nameof(Calar), dur * 0.8f); }
            proximaFala = Time.time + dur + Mathf.Lerp(10f, 4f, ficha.soc) + (float)rnd.NextDouble() * 3f;
            return true;
        }
        void Calar() { if (rosto != null) rosto.falando = false; }

        bool Ocupado => (GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) || (GetComponent<RevideNpc>() is RevideNpc v && v.Ativo);

        void Update()
        {
            if (ficha == null || m == null) return;
            if (jog == null) { jog = Jogador.Atual; if (jog == null) return; jogAnt = jog.transform.position; }
            float dt = Time.deltaTime;
            irritacao = Mathf.Max(0f, irritacao - 0.04f * dt);
            if (Ocupado) { conversando = false; return; }
            if (Time.time < proximaPercepcao) { Olhar(); return; }
            float dtp = 0.2f; proximaPercepcao = Time.time + dtp;
            var pj = jog.transform.position; var meu = transform.position;
            var vj = (pj - jogAnt) / dtp; vj.y = 0f; jogVel = Mathf.Lerp(jogVel, vj.magnitude, 0.5f); jogAnt = pj;
            var d = pj - meu; d.y = 0f; float dist = d.magnitude;
            var frenteMeu = Tri.Frente(m.Yaw); var frenteJog = Tri.Frente(jog.facing);
            bool jogOlhaParaMim = dist > 0.1f && Vector3.Dot(frenteJog, -d / dist) > 0.8f;
            bool estouDeFrente = dist > 0.1f && Vector3.Dot(frenteMeu, d / dist) > -0.2f;
            bool deBike = (jog.GetComponent<Pedalar>() is Pedalar pd && pd.Ativo) || (jog.GetComponent<Skate>() is Skate sk && sk.Ativo);

            // encontro: zera cumprimento/chamado quando o jogador se afasta de vez
            if (dist > 18f) { emEncontro = false; cumprimentou = chamou = false; }
            else emEncontro = true;

            if (fugindo) { Fugir(pj, dist); return; }
            if (gestos != null)
            {
                bool emburrado = irritacao >= 0.3f && irritacao < 0.85f && dist < 8f;
                if (emburrado && (gestos.Livre || gestos.Atual == GestosNpc.Gesto.Cruzar)) gestos.Tocar(GestosNpc.Gesto.Cruzar, 2.5f);
                else if (!emburrado && gestos.Atual == GestosNpc.Gesto.Cruzar && irritacao < 0.2f) gestos.Parar();
                if (irritacao >= 0.85f && gestos.Atual != GestosNpc.Gesto.Nenhum) gestos.Parar();       // ameaçando: braços livres
            }

            // ---------- provocações
            if (dist < 0.75f && jogVel > 1.6f) Provocar(deBike ? 0.45f : 0.35f, deBike ? Uma(ficha.falas.bike) ?? Uma(ficha.falas.reclamar) : Uma(ficha.falas.reclamar));
            else if (deBike && dist < 1.4f && jogVel > 3.5f) Provocar(0.15f, Uma(ficha.falas.bike) ?? Uma(ficha.falas.reclamar));
            // encarar: parado de frente, perto, sem conversa — quem tem pavio curto e pouca simpatia não gosta
            if (dist < 2.2f && jogVel < 0.3f && jogOlhaParaMim && ficha.pav > 0.6f && ficha.sim < 0.6f)
            {
                tEncarado += dtp;
                if (tEncarado > 5f) { Provocar(0.25f, Uma(ficha.falas.reclamar)); tEncarado = 3f; }   // olhar confortável 2–5 s (pesquisa)
            }
            else tEncarado = Mathf.Max(0f, tEncarado - dtp);

            // ---------- tecla Q (falar com quem está perto): calmo → conversa já; irritado → pedido de desculpa
            // 22/11/2026 (T28): de bike, de skate ou empinando o Q é a vaga 1 das manobras (Entrada.TECLAS_MANOBRAS): o Q falar fica só a pé
            var kb = PipaVerse.Entrada.Digitando ? null : UnityEngine.InputSystem.Keyboard.current;
            // 02/12/2026 (item 08): a pé, perto de um morador que ouve o Q, a tecla Q é "falar" e não a provocação da roda a pé
            if (!EsporteTeclas.Ocupadas && dist < 2.8f && jogOlhaParaMim && MaisPertoDoJogador(dist)) MoradorOuveQAte = Time.time + 0.35f;
            if (kb != null && kb.qKey.wasPressedThisFrame && !EsporteTeclas.Ocupadas && !EsporteTeclas.Manobras && dist < 2.8f && jogOlhaParaMim && MaisPertoDoJogador(dist))
            {
                if (irritacao >= 0.3f) Desculpa();
                else { tConversa = 2f; if (Falar(Uma(ficha.falas.cumprimento), true)) gestos?.Tocar(GestosNpc.Gesto.Acenar); }
            }

            // ---------- conversa
            bool querConversa = dist < 2.2f && jogVel < 0.35f && jogOlhaParaMim && irritacao < 0.3f && ficha.soc > 0.25f;
            if (querConversa) tConversa += dtp; else tConversa = 0f;
            if (!conversando && tConversa > 1.2f) { conversando = true; apontouNestaConversa = false; iConversa = rnd.Next(100); proximaConversaFala = 0f; if (nav != null) nav.Pausar(true); }
            if (conversando)
            {
                if (dist > 3.2f || irritacao >= 0.3f) { conversando = false; if (nav != null) nav.Pausar(false); }
                else
                {
                    Virar(d);
                    if (Time.time >= proximaConversaFala)
                    {
                        var l = ficha.falas.conversa; string fala = l != null && l.Length > 0 ? l[iConversa++ % l.Length] : null;
                        if (Falar(fala, true, 3.2f))
                        {
                            proximaConversaFala = Time.time + 4.5f + (float)rnd.NextDouble() * 2f;
                            // fala com as mãos (mais quem é sociável); de vez em quando aponta para algum lugar ("é ali, ó")
                            if (!apontouNestaConversa && rnd.NextDouble() < 0.18f + ficha.cur * 0.15f) { apontouNestaConversa = true; gestos?.Tocar(GestosNpc.Gesto.Apontar); }
                            else if (rnd.NextDouble() < 0.35f + ficha.soc * 0.55f) gestos?.Tocar(GestosNpc.Gesto.Gesticular, 3.4f);
                        }
                    }
                }
                return;
            }

            // ---------- cumprimentar / chamar / comentar
            if (!cumprimentou && dist < 4.5f && estouDeFrente && ficha.soc > 0.35f && irritacao < 0.3f)
            {
                cumprimentou = true;
                if (rnd.NextDouble() < 0.35f + ficha.soc * 0.6f) { if (Falar(Uma(ficha.falas.cumprimento))) gestos?.Tocar(GestosNpc.Gesto.Acenar); Espiar(2.5f); }
            }
            if (!chamou && dist > 8f && dist < 14f && ficha.soc >= 0.7f && ficha.falas.chamar != null && ficha.falas.chamar.Length > 0 && irritacao < 0.2f)
            {
                chamou = true;
                if (rnd.NextDouble() < 0.5f) { if (Falar(Uma(ficha.falas.chamar))) gestos?.Tocar(GestosNpc.Gesto.Acenar); Espiar(3f); }
            }
            if (dist < 10f && ficha.falas.pipa != null && ficha.falas.pipa.Length > 0 && JogoPipaNoAr() && rnd.NextDouble() < 0.02f * ficha.cur) Falar(Uma(ficha.falas.pipa));

            // ---------- olhar natural: espiadas curtas quando perto e na frente (curiosos olham mais)
            if (dist < 7f && estouDeFrente && Time.time > proximaEspiada && rnd.NextDouble() < 0.15f + ficha.cur * 0.4f) Espiar(1f + (float)rnd.NextDouble() * 2f);
            Olhar();
        }

        static Jogo jogo; static System.Reflection.FieldInfo campoPipa;
        static bool JogoPipaNoAr()
        {
            if (jogo == null) { jogo = FindFirstObjectByType<Jogo>(); campoPipa = typeof(Jogo).GetField("pipa", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); }
            return jogo != null && campoPipa != null && campoPipa.GetValue(jogo) is Pipa pp && pp.Active;
        }

        void Espiar(float dur) { fimEspiada = Time.time + dur; proximaEspiada = fimEspiada + 2f + (float)rnd.NextDouble() * 5f; }

        void Olhar()
        {
            if (p == null || jog == null) return;
            bool olhar = conversando || Time.time < fimEspiada || irritacao >= 0.6f;
            p.alvoOlhar = olhar ? jog.transform.position + Vector3.up * 1.4f : olharPadrao;
        }

        void Virar(Vector3 d)
        {
            if (d.sqrMagnitude < 1e-4f) return;
            // 29/11/2026 (i11, foto da menina "sentada no banco fora do lugar"): sentado no banco o corpo NÃO gira para o jogador — girar a
            // raiz do sentado (que fica atrás do quadril, no referencial do assento) tirava o corpo do banco e punha as pernas no tampo.
            // Sentado, quem olha é só a cabeça (Olhar → alvoOlhar), como gente sentada conversando.
            if (m.NoBanco) return;
            float alvo = Tri.YawDe(d);
            float y = Mathf.LerpAngle(m.Yaw * Mathf.Rad2Deg, alvo * Mathf.Rad2Deg, 0.35f) * Mathf.Deg2Rad;
            m.Reposicionar(transform.position, y);
        }

        /// <summary>Só o morador mais perto do jogador responde à tecla Q.</summary>
        bool MaisPertoDoJogador(float dist)
        {
            foreach (var o in FindObjectsByType<VidaNpc>(FindObjectsSortMode.None))
                if (o != this && o.jog != null && (o.transform.position - o.jog.transform.position).sqrMagnitude < dist * dist) return false;
            return true;
        }

        /// <summary>
        /// O jogador pediu desculpa: a irritação cai (mais em quem é simpático e tem pavio longo). Quem já estava a ponto de
        /// brigar só aceita se a simpatia for boa — o resto continua de cara fechada (pesquisa: desculpa funciona até o confronto).
        /// </summary>
        public void Desculpa()
        {
            float aceita = 0.35f + ficha.sim * 0.5f - ficha.pav * 0.25f;
            bool tarde = irritacao >= 0.85f && ficha.sim < 0.5f;
            if (tarde) { Falar(Uma(ficha.falas.ameacar) ?? Uma(ficha.falas.xingar), true); irritacao = Mathf.Max(0f, irritacao - 0.1f); return; }
            irritacao = Mathf.Max(0f, irritacao - aceita);
            string[] ok = ficha.sim >= 0.65f ? new[] { "Tá bom, tá bom.", "Tudo bem, deixa pra lá.", "Beleza, sem problema." }
                        : ficha.sim >= 0.45f ? new[] { "Tá, tá, beleza.", "Hm. Tá certo.", "Firmeza, mas presta atenção." }
                        : new[] { "Some daqui.", "Tá, vai embora.", "Desculpa não resolve, não." };
            Falar(ok[rnd.Next(ok.Length)], true);
        }

        /// <summary>Provocação: soma irritação (mais no pavio curto) e reage no nível alcançado.</summary>
        public void Provocar(float quanto, string falaLeve)
        {
            irritacao = Mathf.Min(1.2f, irritacao + quanto * (0.5f + ficha.pav));
            Espiar(3f);
            if (irritacao >= 1f) { Explodir(); return; }
            if (irritacao >= 0.85f) { Falar(Uma(ficha.falas.ameacar) ?? Uma(ficha.falas.xingar), true); return; }
            if (irritacao >= 0.6f) { Falar(Uma(ficha.falas.xingar) ?? falaLeve, true); return; }
            Falar(falaLeve, irritacao >= 0.3f);
        }

        /// <summary>Passou do limite: briga (coragem e pavio altos) ou foge gritando.</summary>
        /// <summary>Criança (abaixo de 1,5 m) ou idoso nunca partem para a briga (design/research/comportamento-humano-npcs.md).</summary>
        bool PodeBrigar
        {
            get
            {
                var av = GetComponent<Avatares.AvatarJogador>();
                bool crianca = av != null && av.alturaAlvo > 0.5f && av.alturaAlvo < 1.5f;
                bool idoso = ficha.ene <= 0.3f && ficha.cor <= 0.3f;
                return !crianca && !idoso && ficha.cor >= 0.6f && ficha.pav >= 0.6f;
            }
        }

        void Explodir()
        {
            if (PodeBrigar)
            {
                Falar(Uma(ficha.falas.ameacar) ?? Uma(ficha.falas.xingar), true);
                var rv = GetComponent<RevideNpc>(); if (rv == null) rv = gameObject.AddComponent<RevideNpc>();
                rv.Comecar(jog);
                irritacao = 0.7f;
            }
            else { fugindo = true; Falar(Uma(ficha.falas.grito), true); }
        }

        /// <summary>19/11/2026 (T21): quem apanhou do jogador sempre revida (false = pela ficha, como antes).</summary>
        public static bool RevidarSempre = true;

        /// <summary>Chamado pela ReacaoNpc quando termina de apanhar (de pé). Devolve true se ele vai revidar.</summary>
        public bool DepoisDeApanhar()
        {
            irritacao = 1f;
            // 19/11/2026 (T21, Eduardo no vídeo "Lutas erradas": "ela não reage, ela deveria estar brigando" — Ketlen, ficha "foge"):
            // quem APANHA do jogador briga de volta (RevideNpc), qualquer ficha; a ficha só escolhe a fala. Ver de longe (ViuViolencia)
            // continua pela ficha (medroso foge, corajoso se irrita).
            if (RevidarSempre)
            {
                Falar(Uma(ficha.falas.ameacar) ?? Uma(ficha.falas.xingar) ?? Uma(ficha.falas.grito), true);
                fugindo = false;
                return true;
            }
            switch (ficha.apanhar)
            {
                case "revida": Falar(Uma(ficha.falas.ameacar) ?? Uma(ficha.falas.xingar), true); return PodeBrigar || ficha.cor >= 0.6f && !(GetComponent<Avatares.AvatarJogador>() is Avatares.AvatarJogador a && a.alturaAlvo > 0.5f && a.alturaAlvo < 1.5f);
                case "empurra": Falar(Uma(ficha.falas.xingar), true); return false;
                default: fugindo = true; Falar(Uma(ficha.falas.grito), true); return false;
            }
        }

        /// <summary>Alguém apanhou perto: corajoso se irrita com o jogador, medroso foge.</summary>
        public void ViuViolencia(Vector3 onde)
        {
            if ((onde - transform.position).sqrMagnitude > 12f * 12f) return;
            if (ficha.cor < 0.4f) { fugindo = true; Falar(Uma(ficha.falas.grito), true); }
            else Provocar(0.25f, Uma(ficha.falas.reclamar));
        }

        float fimFuga;
        void Fugir(Vector3 pj, float dist)
        {
            if (fimFuga == 0f) fimFuga = Time.time + 8f;
            if (nav != null && nav.Ativa)
            {
                var longe = transform.position + (transform.position - pj).normalized * 18f;
                if (NavMesh.SamplePosition(longe, out var h, 6f, NavMesh.AllAreas)) nav.Fugir(h.position);
            }
            if (Time.time > fimFuga && dist > 15f) { fugindo = false; fimFuga = 0f; irritacao = 0.4f; if (nav != null) nav.Fugir(null); }
        }
    }

    /// <summary>Balão de fala em cima da cabeça: agora o balão de cartoon da UI nova (<see cref="UI.BalaoCartoon"/>).</summary>
    public static class Balao
    {
        public static void Mostrar(Transform dono, string msg, float dur) => UI.BalaoCartoon.Mostrar(dono, msg, dur);

    }
}
