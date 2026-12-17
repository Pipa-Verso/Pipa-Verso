using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Trânsito da Reelo City por FAIXAS (07/10/2026, Eduardo: "carro andando em cima da calçada, sem rota nenhuma, desaparecendo
    /// do nada quando a câmera perde o foco deles, nada realista"). Dados: Resources/Trafego/rede_trafego.json (tools/malha/
    /// rede_trafego.py, feito do traçado aprovado): faixas da mão direita com a largura do padrão, conversões curvas dentro dos
    /// cruzamentos, rotatórias anti-horárias. Cada veículo:
    ///  • anda sempre dentro da faixa e, em cada cruzamento, escolhe a próxima (reto/direita/esquerda) — circula sem fim, nunca some;
    ///  • velocidade da via (avenida 60, coletora 40, local 30 km/h), reduz nas conversões (a lateral ≤ 2,5 m/s²);
    ///  • semáforo: para na linha de retenção no vermelho (e no amarelo se ainda dá para parar);
    ///  • PARE: para na linha, espera o cruzamento livre e segue; rotatória: dá a preferência a quem já está no anel;
    ///  • distância do carro da frente (2 s + 3 m) e para para pedestre/jogador na frente;
    ///  • altura pelo asfalto (pontos da faixa medidos no chão uma vez) e inclinação pelos dois eixos.
    /// O motorista visível (MotoristaVeiculo) lê <see cref="Motorista.v"/>.
    /// 08/10/2026 (Eduardo #7: "uns 200 carros transitando"): 200 veículos. Cada carro só olha os vizinhos pela grade espacial
    /// (<see cref="Vizinhos"/>, células de <see cref="CELULA"/> m refeitas a cada quadro, antes dos motoristas) em vez de todos os
    /// outros; carro longe da câmera (&gt; <see cref="LONGE"/> m) decide a cada 3 quadros (o movimento continua suave pelo dt somado).
    /// 09/10/2026 (Eduardo: "estão passando dentro dos carros parados… precisam desviar dos objetos parados, dos jogadores e npcs"):
    /// carros estacionados ganham colisão no formato real (uma casca convexa por peça); o motorista enxerga o que está parado na
    /// faixa e contorna (pela esquerda, olhando a contramão) ou para atrás; prevê pedestres/jogador com tempo de reação humano e
    /// desvia quando não dá para frear; um carro nunca entra no outro.
    /// 15/10/2026 (Eduardo: "precisa arrumar o tráfego, tem que ficar igual ao do GTA, ainda está tendo engarrafamento") — trânsito v2,
    /// regras do GTA IV (relatório tools/gta4/importar/10_transito_sem_engarrafamento.md):
    ///  • NÃO BLOQUEAR O CRUZAMENTO: só passa da linha se houver espaço para o carro inteiro do outro lado (<see cref="CaixaLivre"/>) e
    ///    se ninguém estiver dentro numa conversão que cruza/junta com a sua (reserva do cruzamento por fluxo: <see cref="Trecho.conflitos"/>);
    ///  • densidade com teto por faixa (<see cref="Teto"/>) e espaçamento mínimo no nascer (<see cref="ESPACO_NASCER"/>);
    ///  • sumir/reaparecer SÓ FORA DA VISTA (<see cref="Reciclar"/>): carro travado de verdade e carro muito longe vão para trechos livres
    ///    à frente do jogador; nunca na frente da câmera nem a menos de <see cref="PERTO_NUNCA"/> m;
    ///  • carro do trânsito parado sem motivo (quebrado, preso) vira obstáculo: quem está atrás buzina e contorna pela faixa ao lado/
    ///    contramão livre (o mesmo contorno dos estacionados);
    ///  • ciclo de espera mútua (A espera B que espera … A) é achado e desfeito (<see cref="DesfazerCiclos"/>).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TrafegoCidade : MonoBehaviour
    {
        public static bool Ativo = true;
        public static TrafegoCidade Instancia;
        /// <summary>Chuva etapa 4 (ChuvaTransito): limite de velocidade dos trechos × isto (1 seco, ~0,82 na tempestade) e folga ao
        /// carro da frente (3 m + 1,2 s × v) × isto (1 seco, ~1,6 na tempestade).</summary>
        public static float FatorVelocidadeClima = 1f, FatorDistanciaClima = 1f;
        /// <summary>Acelerações (m/s²): arrancada, freada normal, freada de emergência (ABS em asfalto seco ≈ 0,75 g), lateral nas curvas.</summary>
        public const float ALong = 1.8f, AFreio = 3.0f, AEmerg = 7.5f, ALateral = 2.5f;
        /// <summary>Quantos veículos circulam (todos ao mesmo tempo, sempre).</summary>
        // 23/11/2026 (P06, Eduardo pela 5ª vez: "engarrafamento enorme" perto da Arena; regra dele: NO MÁXIMO 6 carros no campo de visão,
        // trânsito fluido, nada de carro surgindo à toa): 200 → 28 carros na cidade (a densidade de 200/60 enchia a vista de dezenas de
        // carros). O teto de 6 na vista é garantido quadro a quadro pelo OrcamentoVistaCarros.
        public int Quantidade = 28;
        public const float CELULA = 64f, LONGE = 160f;   // 20/10/2026 (60 fps): decide a cada 3 quadros além de 160 m (antes 300)
        readonly Dictionary<long, List<Motorista>> grade = new Dictionary<long, List<Motorista>>();
        readonly Stack<List<Motorista>> listasLivres = new Stack<List<Motorista>>();
        public static Vector3 Olho;
        /// <summary>Planos da câmera do jogo (o isVisible do Renderer conta também a janela Scene do editor).</summary>
        public static readonly Plane[] PlanosCamera = new Plane[6];
        public static int Quadro;

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        // ---- 15/10/2026: trânsito v2 (GTA IV)
        /// <summary>Contadores para o medidor de fluxo (MedidorFluxoTransito) — só sobem.</summary>
        public static int CiclosDesfeitos, Reciclagens, ReciclagensTravados, ReciclagensLonge, Contornos, Buzinas, CaixaSegurou;
        /// <summary>Espaçamento mínimo (m) entre carros ao nascer/reaparecer e metros de faixa por carro no teto de densidade.</summary>
        public const float ESPACO_NASCER = 18f, METROS_POR_CARRO = 22f;
        /// <summary>Reciclagem: parado há mais que isto (s) sem espera legítima = travado; além de RECICLAR_ALEM m = longe; reaparece
        /// no anel ANEL_MIN–ANEL_MAX m em volta da câmera, fora do quadro; nada some a menos de PERTO_NUNCA m da câmera.</summary>
        public const float RECICLAR_TRAVADO = 20f, RECICLAR_ALEM = 380f, ANEL_MIN = 130f, ANEL_MAX = 280f, PERTO_NUNCA = 50f;
        /// <summary>Rotatória: um carro no anel só segura a entrada se estiver a menos disto (m) dela — o mesmo alcance do Livre().</summary>
        public const float ROT_PERTO_ENTRADA = 12f;
        /// <summary>Quantos carros acordados o anel de ANEL_MAX m em volta do jogador deve ter (de dia; à noite × fração do PopCiclo).</summary>
        public int alvoPerto = 14;   // 23/11/2026 (P06): 60 → 14 no anel de ANEL_MAX m (o Reciclar trazia 60 carros para perto do jogador)
        /// <summary>Teto de carros numa faixa (o GTA limita carros por nó/rua): 1 a cada METROS_POR_CARRO m.</summary>
        public static int Teto(Trecho t) => Mathf.Max(1, Mathf.FloorToInt(t.L / METROS_POR_CARRO));
        /// <summary>Carros dentro de cada cruzamento ou comprometidos com ele (nó → carros), refeito a cada quadro.</summary>
        readonly Dictionary<int, List<Motorista>> dentro = new Dictionary<int, List<Motorista>>();
        readonly List<Trecho> tocados = new List<Trecho>();
        readonly List<Motorista> cadeia = new List<Motorista>(), vizR = new List<Motorista>();
        readonly List<Vector3> postosQuadro = new List<Vector3>();
        static readonly Collider[] bufLugar = new Collider[16];
        float proxCiclos, proxRecicla; int giroRecicla;

        /// <summary>Refaz a grade espacial (antes dos motoristas, que rodam depois por ordem de execução).</summary>
        void Update()
        {
            foreach (var l in grade.Values) { l.Clear(); listasLivres.Push(l); }
            grade.Clear();
            foreach (var l in dentro.Values) l.Clear();
            foreach (var t in tocados) { t.nCarros = 0; t.nParados = 0; t.livreIni = float.MaxValue; t.livreV = 0f; t.entrando = 0f; t.ultimo = null; t.tocado = false; }
            tocados.Clear(); postosQuadro.Clear();
            foreach (var m in motoristas)
            {
                // 09/10/2026 (e1, NoiteCidade): à noite carros fora da vista são desligados (SetActive false) — fora da grade, senão os
                // outros freiam (e a trava de colisão para) diante de um carro invisível
                if (m == null || !m.isActiveAndEnabled) continue;
                var k = Chave(Mathf.FloorToInt(m.pos.x / CELULA), Mathf.FloorToInt(m.pos.z / CELULA));
                if (!grade.TryGetValue(k, out var l)) { l = listasLivres.Count > 0 ? listasLivres.Pop() : new List<Motorista>(); grade[k] = l; }
                l.Add(m);
                Contar(m);
            }
            var cam = Camera.main; if (cam != null) { Olho = cam.transform.position; GeometryUtility.CalculateFrustumPlanes(cam, PlanosCamera); }
            Quadro = Time.frameCount;
            if (motoristas.Count == 0) return;
            if (Time.time >= proxCiclos) { proxCiclos = Time.time + 1f; DesfazerCiclos(); }
            if (Time.time >= proxRecicla) { proxRecicla = Time.time + 0.5f; Reciclar(); }
        }

        void Tocar(Trecho t) { if (!t.tocado) { t.tocado = true; tocados.Add(t); } }

        /// <summary>Ocupação de cada faixa (carros, parados, onde começa o espaço livre) e quem está dentro de cada cruzamento.</summary>
        void Contar(Motorista m)
        {
            var a = m.Atual; if (a == null) return;
            Tocar(a); a.nCarros++; if (m.v < 0.5f) a.nParados++;
            float tras = m.s - m.MeioComprimento;
            if (tras < a.livreIni) { a.livreIni = tras; a.livreV = m.v; a.ultimo = m; }
            var c = m.ConReservada;
            if (c == null) return;
            // quem está numa conversão (ou já decidiu entrar nela) vai ocupar o começo da faixa de saída
            if (c.saidas.Count > 0) { var d = c.saidas[0]; Tocar(d); d.entrando += 2f * m.MeioComprimento + 1.5f; if (d.ultimo == null) d.ultimo = m; }
            if (c.no < 0) return;
            if (!dentro.TryGetValue(c.no, out var l)) { l = new List<Motorista>(); dentro[c.no] = l; }
            l.Add(m);
        }

        /// <summary>
        /// "Não bloquear o cruzamento" (GTA IV): a conversão <paramref name="con"/> pode ser iniciada agora? (1) ninguém dentro do cruzamento
        /// numa conversão que cruza ou junta com ela — fluxos que não se cruzam (os dois retos opostos) passam juntos; (2) do outro lado,
        /// na faixa de saída, cabe o carro inteiro + 2,5 m (contando quem já está entrando nela). <paramref name="quem"/> = por quem espera.
        /// </summary>
        public bool CaixaLivre(Trecho con, Motorista eu, out Motorista quem)
        {
            quem = null;
            if (con == null || !con.conexao) return true;
            if (con.no >= 0 && con.conflitos.Count > 0 && dentro.TryGetValue(con.no, out var l))
                foreach (var o in l)
                {
                    if (o == eu || o.ConReservada == null || o.ConReservada == con || eu.Ignora(o)) continue;
                    if (!con.conflitos.Contains(o.ConReservada)) continue;
                    // 16/10 — CONSERTO (medição por nó: rotatória 125 com esperas de 21–25 s na entrada, motivo Caixa, esperando carros
                    // ANDANDO no anel do outro lado): numa rotatória quase toda conversão passa pelo anel, então "ninguém dentro numa
                    // conversão que cruza a minha" virava "rotatória vazia" — só um fluxo por vez. Como na rotatória de verdade (e no
                    // Livre() da preferência), só bloqueia quem está no anel perto da MINHA entrada; o resto segue pelo anel.
                    if (con.tipo == "rot" && o.ConReservada.tipo == "rot")
                    {
                        var dEnt = o.pos - con.p[0]; dEnt.y = 0f;
                        if (dEnt.sqrMagnitude > ROT_PERTO_ENTRADA * ROT_PERTO_ENTRADA) continue;
                    }
                    quem = o; return false;
                }
            if (con.saidas.Count == 0) return true;
            var dst = con.saidas[0];
            float precisa = 2f * eu.MeioComprimento + 2.5f;
            // 16/10 — CONSERTO (cruzamentos 43 e 58: carro parado até 23 s NO FIM da conversão): a faixa de saída do 43 tem 1 m e
            // termina no semáforo do 59 — vazia, ela contava "cabe" (L + 30 m), o carro entrava e ficava no meio do 43 esperando o
            // sinal do 59. Faixa de saída mais curta que o carro e que termina em semáforo: só entra com aquele sinal VERDE; senão
            // espera na linha de antes (caixa livre, como no IV). Faixa curta que termina em PARE fica como antes (senão nunca entra).
            if (dst.L < precisa && dst.grupo >= 0 && Semaforos.Instancia != null && Semaforos.Instancia.Estado(dst.noFim, dst.grupo) != Semaforos.Cor.Verde)
            {
                quem = dst.ultimo == eu ? null : dst.ultimo;
                return false;
            }
            // faixa de saída vazia: o comprimento dela + o que vem depois (a próxima linha de retenção segura o resto)
            float livre = dst.livreIni == float.MaxValue ? dst.L + 30f : dst.livreIni + Mathf.Min(dst.livreV, 8f) * 1.2f;
            livre -= dst.entrando;
            if (livre >= precisa) return true;
            quem = dst.ultimo == eu ? null : dst.ultimo;
            return dst.ultimo == eu;
        }

        static bool Escondido(Vector3 p) => PipaVerse.GTA4.VistaCamera.Escondido(p, PERTO_NUNCA, 9999f, 6f);

        /// <summary>
        /// Espera mútua (GTA IV não deixa a rua travar para sempre): segue "quem espera por quem" (<see cref="Motorista.EsperaPor"/>) a
        /// partir de cada carro parado; se a corrente volta a um carro dela, é um ciclo. Fora da vista: um do ciclo é reciclado. Na vista: o
        /// que está dentro do cruzamento (ou espera há mais tempo) recebe passe por 6 s (segue ignorando aquele por quem esperava — a trava
        /// de colisão continua: se estiver encostado nele, o outro dá ré).
        /// </summary>
        void DesfazerCiclos()
        {
            foreach (var m in motoristas)
            {
                if (m == null || !m.isActiveAndEnabled || m.Parado < 4f || m.EsperaPor == null || m.PasseAtivo) continue;
                cadeia.Clear(); var x = m;
                for (int k = 0; k < 24 && x != null; k++)
                {
                    cadeia.Add(x);
                    var y = x.EsperaPor;
                    if (y == null || !y.isActiveAndEnabled || y.Parado < 2f || y.PasseAtivo) break;
                    int i0 = cadeia.IndexOf(y);
                    if (i0 >= 0) { Quebrar(i0); break; }
                    x = y;
                }
            }
        }

        void Quebrar(int i0)
        {
            for (int i = i0; i < cadeia.Count; i++)
                if (Escondido(cadeia[i].pos) && Reposicionar(cadeia[i], true)) { CiclosDesfeitos++; Reciclagens++; ReciclagensTravados++; return; }
            Motorista esc = null; float melhor = float.MinValue;
            for (int i = i0; i < cadeia.Count; i++)
            {
                var c = cadeia[i]; float w = c.Parado + (c.Atual != null && c.Atual.conexao ? 1000f : 0f);
                if (w > melhor) { melhor = w; esc = c; }
            }
            if (esc == null) return;
            var alvo = esc.EsperaPor;
            esc.DarPasse(alvo, 6f);
            if (alvo != null && esc.MotivoParada == Motorista.Motivo.Bate) alvo.ForcarRe();
            CiclosDesfeitos++;
        }

        /// <summary>
        /// Sumir/reaparecer como no GTA IV, sempre FORA DA VISTA (fora do quadro da câmera e a mais de <see cref="PERTO_NUNCA"/> m):
        /// (1) carro travado de verdade (<see cref="Motorista.TravadoDeVerdade"/>) ou quebrado; (2) carro além de <see cref="RECICLAR_ALEM"/> m
        /// quando o anel do jogador tem menos que o alvo. Reaparece num trecho livre à frente do jogador (<see cref="Reposicionar"/>).
        /// Até 3 por meio segundo.
        /// </summary>
        void Reciclar()
        {
            int perto = 0;
            foreach (var m in motoristas) if (m != null && m.isActiveAndEnabled && (m.pos - Olho).sqrMagnitude < ANEL_MAX * ANEL_MAX) perto++;
            float frac = PipaVerse.GTA4.DiretorPopulacao.Instancia != null ? PipaVerse.GTA4.DiretorPopulacao.Instancia.FracaoCarros(PipaVerse.GTA4.DiretorPopulacao.Instancia.BairroCamera) : 1f;
            int alvo = Mathf.RoundToInt(alvoPerto * frac);
            int feitos = 0, n = motoristas.Count;
            for (int k = 0; k < n && feitos < 3; k++)
            {
                var m = motoristas[(giroRecicla + k) % n];
                if (m == null || !m.isActiveAndEnabled) continue;
                bool travado = m.TravadoDeVerdade();
                bool longe = !travado && perto < alvo && (m.pos - Olho).sqrMagnitude > RECICLAR_ALEM * RECICLAR_ALEM;
                if ((!travado && !longe) || !Escondido(m.pos)) continue;
                if (!Reposicionar(m, travado)) continue;
                feitos++; Reciclagens++;
                if (travado) ReciclagensTravados++; else { ReciclagensLonge++; perto++; }
            }
            giroRecicla = (giroRecicla + 17) % Mathf.Max(1, n);
        }

        /// <summary>
        /// Leva o carro para um trecho livre: faixa (não cruzamento) com menos carros que o teto e sem fila, longe das pontas, sem
        /// ninguém a <see cref="ESPACO_NASCER"/> m, fora do quadro da câmera; de preferência no anel <see cref="ANEL_MIN"/>–
        /// <see cref="ANEL_MAX"/> m À FRENTE do jogador. <paramref name="qualquerLugar"/>: aceita também fora do anel (mais longe).
        /// </summary>
        public bool Reposicionar(Motorista m, bool qualquerLugar)
        {
            if (m == null || faixas.Count == 0) return false;
            var cam = Camera.main;
            Vector3 fw = cam != null ? cam.transform.forward : Vector3.forward; fw.y = 0f; fw = fw.sqrMagnitude > 1e-6f ? fw.normalized : Vector3.forward;
            float total = 0f; foreach (var f in faixas) total += f.L;
            for (int tent = 0; tent < 60; tent++)
            {
                bool anel = tent < 40;
                if (!anel && !qualquerLugar) break;
                float x = Random.value * total; Trecho f = faixas[faixas.Count - 1];
                foreach (var g in faixas) { if (x < g.L) { f = g; break; } x -= g.L; }
                if (f.L < 31f || f.nCarros >= Teto(f) || f.nParados > 0) continue;
                if (m.Onibus && f.classe != "avenida" && f.classe != "coletora" && f.classe != "coletora2") continue;
                float s0 = 8f + Random.value * (f.L - 23f);
                var p = f.Ponto(s0);
                var dO = p - Olho; dO.y = 0f; float d = dO.magnitude;
                if (anel)
                {
                    if (d < ANEL_MIN || d > ANEL_MAX) continue;
                    if (tent < 25 && Vector3.Dot(dO / Mathf.Max(d, 1e-3f), fw) < 0f) continue;   // à frente do jogador primeiro
                }
                else if (d < ANEL_MIN) continue;
                if (!PipaVerse.GTA4.VistaCamera.Escondido(p, 80f, 9999f, 8f)) continue;
                if (!LugarLivre(p, m, f, s0)) continue;
                m.Reiniciar(f, s0);
                postosQuadro.Add(p);
                return true;
            }
            return false;
        }

        /// <summary>Ninguém do trânsito a <see cref="ESPACO_NASCER"/> m, nada parado no corpo do carro (cenário, objeto) nem gente perto.</summary>
        public bool LugarLivre(Vector3 p, Motorista eu, Trecho f, float s0)
        {
            Vizinhos(p, vizR);
            foreach (var o in vizR) if (o != eu && (o.pos - p).sqrMagnitude < ESPACO_NASCER * ESPACO_NASCER) return false;
            foreach (var q in postosQuadro) if ((q - p).sqrMagnitude < ESPACO_NASCER * ESPACO_NASCER) return false;
            var dirF = f.Ponto(Mathf.Min(f.L, s0 + 1f)) - f.Ponto(Mathf.Max(0f, s0 - 1f)); dirF.y = 0f;
            if (dirF.sqrMagnitude < 1e-6f) return false;
            int n = Physics.OverlapBoxNonAlloc(p + Vector3.up * 0.95f, new Vector3(1.4f, 0.6f, eu != null && eu.Onibus ? 7f : 3f), bufLugar,
                                               Quaternion.LookRotation(dirF.normalized), Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (eu == null || !bufLugar[i].transform.IsChildOf(eu.transform)) return false;
            return !Physics.CheckSphere(p + Vector3.up, 4f, (1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador), QueryTriggerInteraction.Ignore);
        }

        /// <summary>O carro pode ser religado (ReguladorTransito) onde ficou? Numa faixa, longe das pontas, sem fila e com lugar livre.</summary>
        public bool PodeAcordarAqui(Motorista m)
        {
            var a = m != null ? m.Atual : null;
            if (a == null || a.conexao || m.s < 6f || m.s > a.L - 12f || a.nCarros >= Teto(a) || a.nParados > 0) return false;
            if (!LugarLivre(m.pos, m, a, m.s)) return false;
            postosQuadro.Add(m.pos);
            return true;
        }

        /// <summary>
        /// Pares de conversões do mesmo cruzamento que não podem estar ocupadas ao mesmo tempo: as que se cruzam (eixos a menos de 2,4 m,
        /// dois carros lado a lado não cabem) e as que entram na mesma faixa. Conversões da mesma faixa de chegada não conflitam (um vai
        /// atrás do outro — a distância de seguimento cuida).
        /// </summary>
        void Conflitos() { var e = ConflitosFatias(null); while (e.MoveNext()) { } }

        /// <summary>
        /// 05/11/2026 (agente FF, ativação travada): o mesmo <see cref="Conflitos"/> em fatias — era uma etapa só de 2,2–2,3 s (editor)
        /// com a barra parada. Mesma ordem dos laços, mesmo resultado; para no fim de um cruzamento quando <paramref name="cheio"/>.
        /// </summary>
        System.Collections.IEnumerator ConflitosFatias(System.Func<bool> cheio)
        {
            var porNo = new Dictionary<int, List<Trecho>>();
            foreach (var c in conexoes) if (c.no >= 0) { if (!porNo.TryGetValue(c.no, out var l)) porNo[c.no] = l = new List<Trecho>(); l.Add(c); }
            int pares = 0;
            foreach (var l in porNo.Values)
            {
                if (cheio != null && cheio()) yield return null;
                for (int i = 0; i < l.Count; i++)
                    for (int j = i + 1; j < l.Count; j++)
                    {
                        var a = l[i]; var b = l[j];
                        if (a.origem != null && a.origem == b.origem) continue;
                        bool junta = a.saidas.Count > 0 && b.saidas.Count > 0 && a.saidas[0] == b.saidas[0];
                        if (junta || DistMin(a, b) < 2.4f) { a.conflitos.Add(b); b.conflitos.Add(a); pares++; }
                    }
            }
            Debug.Log($"[Trafego] cruzamentos: {porNo.Count} com reserva por fluxo, {pares} pares de conversões que se cruzam/juntam");
        }

        /// <summary>
        /// 16/10/2026: cruzamentos com semáforo ligados por uma faixa curta (&lt; 12 m) ficavam fora de fase (cada um começa num ponto
        /// sorteado do ciclo) — quem sai de um esperava o verde do outro parado na linha (até 29 s, cruzamento 21) ou no meio da caixa
        /// (43). Alinha o sinal do de baixo com o de cima para o movimento RETO que entra na faixa curta (onda verde). Cada cruzamento
        /// é alinhado no máximo uma vez (o primeiro par manda; não há corrente que se contradiga).
        /// </summary>
        void AlinharSemaforosColados()
        {
            var sem = Semaforos.Instancia; if (sem == null) return;
            var feitos = new HashSet<int>(); int n = 0;
            foreach (var c in conexoes)
            {
                if (c.tipo != "reto" || c.origem == null || c.saidas.Count == 0) continue;
                var dst = c.saidas[0];
                if (dst.L >= 12f || dst.grupo < 0 || c.origem.grupo < 0 || dst.noFim < 0 || c.origem.noFim < 0 || dst.noFim == c.origem.noFim) continue;
                if (feitos.Contains(dst.noFim)) continue;
                if (sem.Alinhar(c.origem.noFim, c.origem.grupo, dst.noFim, dst.grupo)) { feitos.Add(dst.noFim); feitos.Add(c.origem.noFim); n++; }
            }
            if (n > 0) Debug.Log($"[Trafego] {n} pares de semáforos colados alinhados (onda verde)");
        }

        static float DistMin(Trecho a, Trecho b)
        {
            float m = float.MaxValue;
            for (int i = 1; i < a.p.Length; i++)
            {
                var a0 = new Vector2(a.p[i - 1].x, a.p[i - 1].z); var a1 = new Vector2(a.p[i].x, a.p[i].z);
                for (int j = 1; j < b.p.Length; j++)
                {
                    var b0 = new Vector2(b.p[j - 1].x, b.p[j - 1].z); var b1 = new Vector2(b.p[j].x, b.p[j].z);
                    if (Cruzam(a0, a1, b0, b1)) return 0f;
                    m = Mathf.Min(m, Mathf.Min(Mathf.Min(DistPS(a0, b0, b1), DistPS(a1, b0, b1)), Mathf.Min(DistPS(b0, a0, a1), DistPS(b1, a0, a1))));
                }
            }
            return m;
        }

        static float DistPS(Vector2 q, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (a + ab * t - q).magnitude;
        }

        static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
        static bool Cruzam(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            float d1 = Cross(q2 - q1, p1 - q1), d2 = Cross(q2 - q1, p2 - q1), d3 = Cross(p2 - p1, q1 - p1), d4 = Cross(p2 - p1, q2 - p1);
            return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
        }

        /// <summary>Motoristas nas 9 células em volta de p (até ~CELULA m em qualquer direção).</summary>
        public void Vizinhos(Vector3 p, List<Motorista> saida)
        {
            saida.Clear();
            int cx = Mathf.FloorToInt(p.x / CELULA), cz = Mathf.FloorToInt(p.z / CELULA);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (grade.TryGetValue(Chave(cx + dx, cz + dz), out var l)) saida.AddRange(l);
        }

        [System.Serializable] class FaixaJ { public int id; public float[][] pts; public string classe; public int lado; public int? no_ini, no_fim; public float vmax; public bool pare; public int grupo; public bool preferencia; }
        [System.Serializable] class ConJ { public int de, para; public float[][] pts; public string tipo; public int? no; }
        [System.Serializable] public class NoJ { public int id; public float[] p; public float raio; public float? rot; public bool semaforo; }
        [System.Serializable] public class PosteJ { public float[] p; public float[] olha; public int no, grupo; public string tipo; }
        [System.Serializable] class RedeJ { public FaixaJ[] faixas; public ConJ[] conexoes; public NoJ[] nos; public PosteJ[] postes; }

        public class Trecho
        {
            public int id; public bool conexao; public string classe, tipo;
            public Vector3[] p; public float[] s; public float L, vmax;
            public int noFim = -1, grupo = -1; public bool pare, preferencia;
            public float raio = 999f;   // GTA4 VEI-07/12: raio da conversão (m)
            public readonly List<Trecho> saidas = new List<Trecho>();
            // 15/10/2026 (trânsito v2): cruzamento da conversão, faixa de chegada e conversões do mesmo nó que se cruzam/juntam com ela
            public int no = -1; public Trecho origem;
            public readonly List<Trecho> conflitos = new List<Trecho>();
            /// <summary>Ocupação refeita a cada quadro (TrafegoCidade.Contar): carros com este trecho como atual, parados, onde começa o
            /// espaço livre (traseira do último carro, m do início), velocidade dele, comprimento já reservado por quem está entrando.</summary>
            [System.NonSerialized] public int nCarros, nParados;
            [System.NonSerialized] public float livreIni = float.MaxValue, livreV, entrando;
            [System.NonSerialized] public Motorista ultimo;
            [System.NonSerialized] public bool tocado;
            public Vector3 Ponto(float d)
            {
                d = Mathf.Clamp(d, 0f, L);
                int lo = 0, hi = s.Length - 1;
                while (hi - lo > 1) { int m = (lo + hi) / 2; if (s[m] <= d) lo = m; else hi = m; }
                float t = (d - s[lo]) / Mathf.Max(1e-4f, s[hi] - s[lo]);
                return Vector3.Lerp(p[lo], p[hi], t);
            }
        }

        public readonly List<Trecho> faixas = new List<Trecho>();
        public readonly List<Trecho> conexoes = new List<Trecho>();
        public readonly Dictionary<int, Vector3> nos = new Dictionary<int, Vector3>();
        public readonly Dictionary<int, float> raioNo = new Dictionary<int, float>();
        readonly List<Motorista> motoristas = new List<Motorista>();
        public IReadOnlyList<Motorista> Motoristas => motoristas;
        static readonly string[] Carros = { "Chevette", "Kia", "Fusca", "Chevette", "Kia", "Fusca" };

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("TrafegoCidade.Iniciar", IniciarNaCarga);
        static void IniciarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("TrafegoCidade").AddComponent<TrafegoCidade>();
        }

        void Awake()
        {
            Instancia = this; montando = true; tMontar = Time.realtimeSinceStartup; EstacionadosArrumados = false;
            gameObject.AddComponent<OrcamentoVistaCarros>();   // 23/11/2026 (P06): no máximo 6 carros no campo de visão, nada surge à vista
        }
        /// <summary>12/11/2026 (o12c): as etapas dos carros parados (tirar das faixas, SoOndeCabe, colisão) já rodaram nesta carga —
        /// o EstacionadosPerto só põe modelo depois disso (antes punha modelos em carros que esta etapa apagaria).</summary>
        public static bool EstacionadosArrumados;

        // 05/11/2026 (agente I, ativação travada): o Start montava a rede, os semáforos, os estacionados e os 200 carros num quadro só
        // — dentro do quadro da ativação da cidade (editor: 5,4 s de 82 s). Agora é uma corrotina em etapas, por baixo da tela de
        // carregamento (JogoDemo.Carregamento espera Montando = false). Mesma ordem, mesmos sorteios (System.Random 17).
        static bool montando; static float tMontar;
        /// <summary>O trânsito ainda está sendo montado (Start em etapas). Falso de novo se a montagem passar de 30 s (guarda).</summary>
        public static bool Montando => montando && Instancia != null && Time.realtimeSinceStartup - tMontar < 30f;
        /// <summary>Tempo de quadro (ms) por etapa da montagem antes de passar ao quadro seguinte.</summary>
        const float FATIA_MS = 12f;
        static readonly Unity.Profiling.ProfilerMarker mkMontar = new Unity.Profiling.ProfilerMarker("PV.TrafegoCidade.Montar");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarMontagem() { montando = false; }

        void OnDestroy() { if (Instancia == this) { montando = false; } }

        /// <param name="continuar">true: o piso mais perto de <paramref name="padrao"/> (altura do ponto anterior da faixa) — numa rua
        /// que passa por baixo de um viaduto o mais alto era o tabuleiro de cima (08/10/2026); false: o mais alto.</param>
        static float AlturaChao(float x, float z, float padrao, bool continuar = false)
        {
            var hs = Physics.RaycastAll(new Vector3(x, 200f, z), Vector3.down, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue, dmin = float.MaxValue;
            foreach (var h in hs)
            {
                if (h.collider.attachedRigidbody != null) continue; if (h.normal.y < 0.7f || h.point.y >= 40f) continue;
                if (continuar) { float d = Mathf.Abs(h.point.y - padrao); if (d < dmin) { dmin = d; melhor = h.point.y; } }
                else if (h.point.y > melhor) melhor = h.point.y;
            }
            return melhor > float.MinValue ? melhor : padrao;
        }

        static Trecho Montar(float[][] pts, int id, bool conexao)
        {
            var t = new Trecho { id = id, conexao = conexao, p = new Vector3[pts.Length], s = new float[pts.Length] };
            for (int i = 0; i < pts.Length; i++) t.p[i] = new Vector3(pts[i][0], 0f, pts[i][1]);
            return t;
        }

        System.Collections.IEnumerator Start()
        {
            // 05/11/2026 (agente FF, ativação travada): nada do trânsito no quadro em que a cidade é ativada (a 1ª fatia — leitura do
            // JSON e montagem das faixas, ~250 ms — caía nele); Montando já é true desde o Awake, a tela de carregamento espera
            yield return null;
            float t0 = Time.realtimeSinceStartup, tFatia = t0; int fatias = 0;
            // passa ao próximo quadro quando a etapa já gastou FATIA_MS (a barra de carregamento anda entre as etapas)
            bool Cheio() => (Time.realtimeSinceStartup - tFatia) * 1000f >= FATIA_MS;
            mkMontar.Begin();
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego");
            if (ta == null) { mkMontar.End(); montando = false; Debug.LogWarning("[Trafego] sem rede_trafego"); yield break; }
            var R = Newtonsoft.Json.JsonConvert.DeserializeObject<RedeJ>(ta.text);
            var porId = new Dictionary<int, Trecho>();
            foreach (var n in R.nos) { nos[n.id] = new Vector3(n.p[0], 0f, n.p[1]); raioNo[n.id] = n.raio; }
            foreach (var f in R.faixas)
            {
                var t = Montar(f.pts, f.id, false); t.classe = f.classe; t.vmax = f.vmax; t.noFim = f.no_fim ?? -1; t.pare = f.pare; t.grupo = f.grupo; t.preferencia = f.preferencia;
                faixas.Add(t); porId[f.id] = t;
            }
            foreach (var c in R.conexoes)
            {
                if (!porId.TryGetValue(c.de, out var de) || !porId.TryGetValue(c.para, out var para)) continue;
                var t = Montar(c.pts, 100000 + conexoes.Count, true); t.tipo = c.tipo; t.classe = para.classe; t.noFim = -1;
                t.no = c.no ?? de.noFim; t.origem = de;   // 15/10/2026: reserva do cruzamento por fluxo
                t.saidas.Add(para); de.saidas.Add(t); conexoes.Add(t);
            }
            // altura de cada ponto pelo asfalto (uma vez) e comprimentos — em fatias
            Physics.SyncTransforms();
            foreach (var t in faixas)
            {
                Medir(t);
                if (Cheio()) { mkMontar.End(); yield return null; mkMontar.Begin(); tFatia = Time.realtimeSinceStartup; fatias++; Physics.SyncTransforms(); }
            }
            foreach (var t in conexoes)
            {
                Medir(t);
                // curva: raio ≈ comprimento / ângulo; v = √(a_lat · R)
                var d0 = t.p[1] - t.p[0]; var d1 = t.p[t.p.Length - 1] - t.p[t.p.Length - 2]; d0.y = d1.y = 0f;
                float ang = Vector3.Angle(d0, d1) * Mathf.Deg2Rad;
                float raio = ang > 0.05f ? t.L / ang : 999f;
                t.raio = raio;   // GTA4 VEI-07/12
                t.vmax = Mathf.Clamp(Mathf.Sqrt(ALateral * raio), 3.5f, t.saidas.Count > 0 ? t.saidas[0].vmax : 11f);
                if (t.tipo == "rot") t.vmax = Mathf.Min(t.vmax, 7f);
                if (Cheio()) { mkMontar.End(); yield return null; mkMontar.Begin(); tFatia = Time.realtimeSinceStartup; fatias++; Physics.SyncTransforms(); }
            }
            // as etapas seguintes são uma por quadro (cada uma depende da anterior, como antes)
            {
                float tc = Time.realtimeSinceStartup; int qc = 0;
                var cf = ConflitosFatias(Cheio);
                while (cf.MoveNext()) { mkMontar.End(); yield return null; mkMontar.Begin(); tFatia = Time.realtimeSinceStartup; fatias++; qc++; }
                MedidorAtivacao.Sistema($"Trafego.Conflitos (em {qc + 1} quadros, total)", (Time.realtimeSinceStartup - tc) * 1000f);
            }
            var etapas = new System.Action[]
            {
                () => gameObject.AddComponent<Semaforos>().Carregar(R.nos, R.postes),
                AlinharSemaforosColados,
                TirarEstacionadosDasFaixas,
                EncostarNoMeioFio,
                SoOndeCabe,
                ColisaoEstacionados,
            };
            // 05/11/2026 (agente FF): nome e tempo de cada etapa no Player.log ([Ativacao] sistema Trafego.<etapa>, só ≥ 15 ms) — no
            // editor um quadro do trânsito passou de 2 s na tela de carregamento; a build mostra qual etapa é
            string[] nomesEtapas = { "Semaforos", "AlinharSemaforos", "TirarEstacionados", "EncostarNoMeioFio", "SoOndeCabe", "ColisaoEstacionados" };
            for (int ie = 0; ie < etapas.Length; ie++)
            {
                if (Cheio()) { mkMontar.End(); yield return null; mkMontar.Begin(); tFatia = Time.realtimeSinceStartup; fatias++; }
                float te = Time.realtimeSinceStartup;
                etapas[ie]();
                MedidorAtivacao.Sistema("Trafego." + nomesEtapas[ie], (Time.realtimeSinceStartup - te) * 1000f);
            }
            mkMontar.End();
            EstacionadosArrumados = true;   // 12/11 (o12c)
            StartCoroutine(CarrosDasCenas());   // 06/11/2026 (agente QQ): carros parados que chegam com as cenas de setor
            yield return null; tFatia = Time.realtimeSinceStartup; fatias++;
            var povoar = Povoar(Cheio);
            while (true)
            {
                mkMontar.Begin();
                float tp = Time.realtimeSinceStartup;
                bool falta = povoar.MoveNext();
                MedidorAtivacao.Sistema("Trafego.Povoar (um passo)", (Time.realtimeSinceStartup - tp) * 1000f);
                mkMontar.End();
                if (!falta) break;
                yield return null; tFatia = Time.realtimeSinceStartup; fatias++;
            }
            montando = false;
            Debug.Log($"[Trafego] montado em {fatias + 1} quadros, {(Time.realtimeSinceStartup - t0):F1} s (por baixo da tela de carregamento)");
        }

        static void Medir(Trecho t)
        {
            // 08/10/2026: faixa reta vinha só com as 2 pontas; em rampa (paredão da Laje Nova) a altura interpolada em linha reta
            // passava até 1,6 m por cima ou 0,9 m por dentro do tabuleiro curvo. Pontos a cada 3 m antes de medir o chão.
            var dens = new List<Vector3> { t.p[0] };
            for (int i = 1; i < t.p.Length; i++)
            {
                var a = t.p[i - 1]; var b = t.p[i]; int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 3f));
                for (int k = 1; k <= n; k++) dens.Add(Vector3.Lerp(a, b, k / (float)n));
            }
            if (dens.Count != t.p.Length) { t.p = dens.ToArray(); t.s = new float[t.p.Length]; }
            for (int i = 0; i < t.p.Length; i++) t.p[i].y = AlturaChao(t.p[i].x, t.p[i].z, i > 0 ? t.p[i - 1].y : 0.05f, i > 0);
            for (int i = 1; i < t.p.Length; i++) t.s[i] = t.s[i - 1] + Vector3.Distance(t.p[i - 1], t.p[i]);
            t.L = t.s[t.p.Length - 1];
        }

        /// <summary>Os carros que circulam. 05/11/2026: em fatias — devolve (yield) quando <paramref name="cheio"/> diz que o quadro já gastou a fatia.</summary>
        System.Collections.IEnumerator Povoar(System.Func<bool> cheio)
        {
            var rnd = new System.Random(17);
            float total = 0f; foreach (var f in faixas) total += f.L;
            var postos = new List<Vector3>();
            int criados = 0, tent = 0;
            var contagem = new Dictionary<string, int>();   // GTA4 VEI-13: quantos de cada modelo já circulam
            var porFaixa = new Dictionary<Trecho, int>();    // 15/10/2026: teto por faixa (GTA: limite por rua)
            // 20/10/2026 (60 fps em placa de 2 GB): na máquina fraca, 90 carros circulando (60 → 30 por perto)
            if (Demo.MenuInicial.MaquinaFraca) { Quantidade = Mathf.Min(Quantidade, 20); alvoPerto = Mathf.Min(alvoPerto, 10); }   // 23/11 (P06): 90/30 → 20/10
            // 06/11/2026 (agente RR): perfil mínimo (placa até 1 GB ou RAM até 6 GB): 50 carros, 18 por perto
            if (PipaVerse.Mundo.OrcamentoVideo.Minimo) { Quantidade = Mathf.Min(Quantidade, 12); alvoPerto = Mathf.Min(alvoPerto, 8); }   // 23/11 (P06): 30/12 → 12/8
#if UNITY_WEBGL && !UNITY_EDITOR
            // 27/10/2026 (Web, WASM numa thread só): 25 carros perto do jogador, 60 no total. 10/11/2026 (Eduardo: "não vejo
            // motoristas"): a build Windows otimizada (PV_OTIMIZADO) também caía aqui e o PC forte ficava com 60 carros na cidade
            // inteira; agora ela segue os cortes por perfil acima (PC fraco 90/30, mínimo 30/12) e o PC forte tem o trânsito todo
            Quantidade = Mathf.Min(Quantidade, 60); alvoPerto = Mathf.Min(alvoPerto, 25);
#endif
#if PV_OTIMIZADO && !UNITY_EDITOR
            // 10/11/2026: na build otimizada o PC fraco continua com os 60/25 de antes (medidos nas metas de memória da b10–b12)
            if (Demo.MenuInicial.MaquinaFraca) { Quantidade = Mathf.Min(Quantidade, 60); alvoPerto = Mathf.Min(alvoPerto, 25); }
#endif
            while (criados < Quantidade && tent++ < Quantidade * 40)
            {
                // faixa sorteada pelo comprimento
                float x = (float)rnd.NextDouble() * total; Trecho f = faixas[0];
                foreach (var g in faixas) { if (x < g.L) { f = g; break; } x -= g.L; }
                // 15/10/2026: nunca nos 15 m antes da linha de retenção (nascia dentro da fila/da boca do cruzamento) e no máximo Teto(f) por faixa
                if (f.L < 31f || (porFaixa.TryGetValue(f, out var naFaixa) ? naFaixa : 0) >= Teto(f)) continue;
                // GTA4 VEI-13: modelo pela tabela de geração do IV (bairro, hora, via larga, máximo por modelo)
                bool viaLarga = f.classe == "avenida" || f.classe == "coletora" || f.classe == "coletora2";
                var linha = PipaVerse.GTA4.GeracaoTrafego.Sortear(PipaVerse.GTA4.GeracaoTrafego.BairroEm(f.Ponto(0f)), CicloDiaNoite.Hora, viaLarga, contagem, rnd);
                string modelo = linha != null ? linha.modelo : Carros[criados % Carros.Length];
                bool onibus = modelo == "Onibus";
                if (onibus && f.classe != "avenida" && f.classe != "coletora" && f.classe != "coletora2") continue;   // ônibus nasce nas vias largas
                float s0 = 8f + (float)rnd.NextDouble() * (f.L - 23f);
                var pos = f.Ponto(s0);
                bool perto = false; foreach (var q in postos) if ((q - pos).sqrMagnitude < ESPACO_NASCER * ESPACO_NASCER) { perto = true; break; }
                if (perto) continue;
                // 09/10/2026: nunca nasce dentro de algo parado na faixa (carro estacionado, objeto)
                var dirF = f.Ponto(Mathf.Min(f.L, s0 + 1f)) - f.Ponto(Mathf.Max(0f, s0 - 1f)); dirF.y = 0f;
                if (dirF.sqrMagnitude > 1e-6f && Physics.CheckBox(pos + Vector3.up * 0.95f, new Vector3(1.4f, 0.6f, onibus ? 7f : 3f), Quaternion.LookRotation(dirF.normalized), Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                var pf = Resources.Load<GameObject>("Trafego/Veiculos/" + modelo); if (pf == null) continue;
                var go = Instantiate(pf, transform); go.name = $"Trafego_{modelo}_{criados:00}";
                var m = go.AddComponent<Motorista>(); m.Configurar(this, f, s0, onibus, rnd.Next());
                motoristas.Add(m); postos.Add(pos); criados++; porFaixa[f] = naFaixa + 1;
                contagem[modelo] = (contagem.TryGetValue(modelo, out var jaTem) ? jaTem : 0) + 1;   // GTA4 VEI-13
#if GENIES_SDK
                if (MotoristaVeiculo.Tem(modelo)) go.AddComponent<MotoristaVeiculo>().Configurar(m, modelo);
#endif
                if (cheio()) yield return null;
            }
            Debug.Log($"[Trafego] {criados} veículos circulando em {faixas.Count} faixas e {conexoes.Count} conversões");
        }

        /// <summary>Carros estacionados (PovoarCidade) em cima de uma faixa de rolamento atrapalham o trânsito: saem.</summary>
        void TirarEstacionadosDasFaixas()
        {
            var pov = GameObject.Find("PovoamentoCidade"); if (pov == null) return;
            int n = 0, vaga = 0;
            foreach (Transform c in pov.GetComponentsInChildren<Transform>(true))
            {
                if (c == null || !c.name.StartsWith("carro_")) continue;
                if (c.parent != null && c.parent.name.StartsWith("carro_")) continue;
                bool fora = false;
                var q = new Vector2(c.position.x, c.position.z);
                foreach (var f in faixas.Concat(conexoes))
                {
                    for (int i = 1; i < f.p.Length && !fora; i++)
                    {
                        var a = new Vector2(f.p[i - 1].x, f.p[i - 1].z); var b = new Vector2(f.p[i].x, f.p[i].z); var ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                        if ((a + ab * t - q).sqrMagnitude < 2.6f * 2.6f) fora = true;
                    }
                    if (fora) break;
                }
                if (!fora) continue;
                // 13/11/2026 (o12c, decisão do coordenador; 65 de 66 sumiam aqui): o lugar de estacionado não é apagado — procura a vaga
                // fora da faixa quando o jogador chegar perto (EstacionadosPerto + VagasEstacionados, com o cenário de lá carregado)
                var ce = c.GetComponent<CarroEstacionado>();
                if (ce != null) { ce.PrecisaVaga(); vaga++; continue; }
                Destroy(c.gameObject); n++;
            }
            if (n > 0) Debug.Log($"[Trafego] {n} carros estacionados tirados de cima das faixas");
            if (vaga > 0) Debug.Log($"[Trafego] {vaga} carros estacionados em cima das faixas vão para uma vaga fora delas quando o jogador chegar perto");
        }

        /// <summary>
        /// 12/10/2026 (Eduardo: "alguns carros não conseguem desviar dos carros parados; deixe-os só onde a rua tem lugar para estacionar,
        /// fora da rota do tráfego"): o teste antigo olhava só o CENTRO do carro (&gt; 2,6 m do eixo da faixa) e sobrava lateral invadindo a
        /// faixa. Agora o contorno inteiro do carro parado (15 pontos da caixa) precisa ficar a pelo menos <see cref="FOLGA_ESTACIONADO"/> m
        /// do eixo de qualquer faixa ou conversão (meia-largura do ônibus + folga): quem passa nunca encosta nele. Quem não cabe é
        /// desligado (não apagado). Vale para os estacionados do PovoarCidade e para os carros_* de ModelosCenario.
        /// </summary>
        void SoOndeCabe()
        {
            int n = 0, ficam = 0;
            var segs = new List<Vector4>();
            foreach (var f in faixas.Concat(conexoes))
                for (int i = 1; i < f.p.Length; i++) segs.Add(new Vector4(f.p[i - 1].x, f.p[i - 1].z, f.p[i].x, f.p[i].z));
            foreach (var nomeRaiz in new[] { "PovoamentoCidade", "ModelosCenario" })
            {
                var raiz = GameObject.Find(nomeRaiz); if (raiz == null) continue;
                foreach (var c in raiz.GetComponentsInChildren<Transform>(false))
                {
                    if (c == null || !c.name.StartsWith("carro_") || (c.parent != null && c.parent.name.StartsWith("carro_"))) continue;
                    var ceL = c.GetComponent<CarroEstacionado>();
                    if (ceL != null && ceL.precisaVaga) continue;   // 13/11 (o12c): a vaga ainda vai ser escolhida (já fora das faixas)
                    // 13/11 (o12c, prova v2: o carro_Centro_1 que "ficava" estava a 2 m de uma esquina): todo estacionado do PovoarCidade passa
                    // pelas regras da vaga (calçada no meio da quadra), não só os que estavam em cima da faixa
                    if (ceL != null) { ceL.PrecisaVaga(); n++; continue; }
                    // 12/11/2026 (o12c): estacionado sem modelo carregado mede pela caixa do modelo (CarroEstacionado), igual aos Renderers
                    if (!CarroEstacionado.Limites(c, out var b)) continue;
                    bool invade = false;
                    for (int ix = 0; ix <= 2 && !invade; ix++)
                        for (int iz = 0; iz <= 4 && !invade; iz++)
                        {
                            var q = new Vector2(Mathf.Lerp(b.min.x, b.max.x, ix / 2f), Mathf.Lerp(b.min.z, b.max.z, iz / 4f));
                            foreach (var sg in segs)
                            {
                                var a = new Vector2(sg.x, sg.y); var ab = new Vector2(sg.z, sg.w) - a;
                                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                                if ((a + ab * t - q).sqrMagnitude < FOLGA_ESTACIONADO * FOLGA_ESTACIONADO) { invade = true; break; }
                            }
                        }
                    if (invade && ceL != null) { ceL.PrecisaVaga(); n++; }   // 13/11 (o12c): vai para a vaga, não desliga
                    else if (invade) { c.gameObject.SetActive(false); n++; } else ficam++;
                }
            }
            Debug.Log($"[Trafego] estacionados: {ficam} ficam (fora da rota do tráfego), {n} desligados por invadir uma faixa");
        }

        // ------------------------------------------------------------ 06/11/2026 (agente QQ, streaming): carros parados nas cenas de setor
        // Os carro_* de ModelosCenario agora vão para a cena da célula deles e chegam/saem com ela. Quando uma cena entra
        // (StreamingSetores.CenaMudou), os carros dela recebem o mesmo que os do núcleo recebiam na partida: encostar no meio-fio,
        // desligar se invadem uma faixa e ganhar colisão. Depois o evento CarrosProntos avisa o ReguladorTransito (vagas) e o
        // GerenteCenarios (cenários de veículo); na saída eles soltam o que guardaram dos carros da cena.

        static readonly Queue<string> cenasComCarros = new Queue<string>();
        /// <summary>Os carros parados da cena <c>s</c> já foram arrumados (meio-fio, faixa, colisão).</summary>
        public static event System.Action<Scene> CarrosProntos;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarCarrosCenas() { cenasComCarros.Clear(); CarrosProntos = null; Mundo.StreamingSetores.CenaMudou -= AoMudarCena; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InscreverCarrosCenas() { Mundo.StreamingSetores.CenaMudou -= AoMudarCena; Mundo.StreamingSetores.CenaMudou += AoMudarCena; }
        static void AoMudarCena(string endereco, bool entrou) { if (entrou) cenasComCarros.Enqueue(endereco); }

        /// <summary>Carros parados de uma cena de setor (não aninhados em outro carro_).</summary>
        public static List<Transform> CarrosParadosDe(Scene s)
        {
            var l = new List<Transform>();
            if (!s.IsValid() || !s.isLoaded || !s.name.StartsWith("Perto_")) return l;   // só a cena perto tem o carro de verdade (o médio é cópia de LOD)
            foreach (var r in s.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("carro_") && (t.parent == null || !t.parent.name.StartsWith("carro_"))) l.Add(t);
            return l;
        }

        System.Collections.IEnumerator CarrosDasCenas()
        {
            while (true)
            {
                while (cenasComCarros.Count > 0)
                {
                    var s = SceneManager.GetSceneByName(cenasComCarros.Dequeue());
                    var carros = CarrosParadosDe(s);
                    if (carros.Count == 0) continue;
                    var segs = new List<Vector4>();
                    foreach (var f in faixas.Concat(conexoes))
                        for (int i = 1; i < f.p.Length; i++) segs.Add(new Vector4(f.p[i - 1].x, f.p[i - 1].z, f.p[i].x, f.p[i].z));
                    foreach (var c in carros)
                    {
                        if (c == null) continue;
                        EncostarUm(c);
                        if (InvadeFaixa(c, segs)) c.gameObject.SetActive(false);
                        if (c.GetComponentInChildren<Collider>() == null) ColisaoUm(c);
                    }
                    CarrosProntos?.Invoke(s);
                }
                yield return null;
            }
        }

        static bool InvadeFaixa(Transform c, List<Vector4> segs)
        {
            var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return false;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            for (int ix = 0; ix <= 2; ix++)
                for (int iz = 0; iz <= 4; iz++)
                {
                    var q = new Vector2(Mathf.Lerp(b.min.x, b.max.x, ix / 2f), Mathf.Lerp(b.min.z, b.max.z, iz / 4f));
                    foreach (var sg in segs)
                    {
                        var a = new Vector2(sg.x, sg.y); var ab = new Vector2(sg.z, sg.w) - a;
                        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                        if ((a + ab * t - q).sqrMagnitude < FOLGA_ESTACIONADO * FOLGA_ESTACIONADO) return true;
                    }
                }
            return false;
        }

        /// <summary>O mesmo do <see cref="EncostarNoMeioFio"/> para um carro (o próprio carro é que não conta como guia).</summary>
        void EncostarUm(Transform c)
        {
            var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var q = b.center; float melhor = float.MaxValue; Vector3 pl = q, dir = Vector3.forward;
            foreach (var f in faixas)
                for (int i = 1; i < f.p.Length; i++)
                {
                    var a = f.p[i - 1]; var ab = f.p[i] - a; ab.y = 0f; if (ab.sqrMagnitude < 1e-6f) continue;
                    float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude);
                    var pp = a + ab * t; var d = q - pp; d.y = 0f;
                    if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; pl = pp; dir = ab.normalized; }
                }
            if (melhor > 4f * 4f) return;
            var direita = new Vector3(dir.z, 0f, -dir.x);
            float guia = -1f;
            for (float x = 0f; x <= 6f; x += 0.1f)
            {
                var o = pl + direita * x + Vector3.up * 3f; bool achou = false;
                foreach (var h in Physics.RaycastAll(o, Vector3.down, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                    if (h.collider.attachedRigidbody == null && !h.collider.transform.IsChildOf(c) && h.normal.y > 0.9f
                        && h.point.y > pl.y + 0.08f && h.point.y < pl.y + 0.4f) { achou = true; break; }
                if (achou) { guia = x; break; }
            }
            if (guia < 0f) return;
            var longo = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
            var localLongo = c.InverseTransformDirection(longo); var mundoLongo = c.TransformDirection(localLongo); mundoLongo.y = 0f;
            float meiaL = Mathf.Min(b.extents.x, b.extents.z);
            if (Vector3.Dot(mundoLongo, dir) < 0f) dir = -dir;
            float giro = Vector3.SignedAngle(mundoLongo, dir, Vector3.up);
            var centroNovo = pl + direita * (guia - 0.35f - meiaL); centroNovo.y = q.y;
            c.RotateAround(q, Vector3.up, giro);
            c.position += centroNovo - q;
        }

        /// <summary>O mesmo do <see cref="ColisaoEstacionados"/> para um carro.</summary>
        internal static void ColisaoUm(Transform c)   // 12/11 (o12c): também o EstacionadosPerto, ao pôr um modelo
        {
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null || (!m.isReadable && !ColisaoCaixa)) continue;
                var b = mf.GetComponent<Renderer>() is Renderer r ? r.bounds : new Bounds(mf.transform.position, Vector3.zero);
                if (b.size.x + b.size.y + b.size.z < 0.3f) continue;
                if (ColisaoCaixa) { var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = m.bounds.center; bc.size = m.bounds.size; }
                else { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = m; }
            }
        }

        /// <summary>Distância mínima (m) do contorno de um carro parado ao eixo de qualquer faixa: meia-largura do ônibus (1,25) + folga.</summary>
        public const float FOLGA_ESTACIONADO = 1.7f;   // 13/11 (o12c): público para o VagasEstacionados usar o mesmo critério

        /// <summary>
        /// 11/10/2026 (Eduardo: "pode"): os 6 carros parados de ModelosCenario estavam no MEIO da faixa (0–0,5 m do eixo) — o trânsito
        /// precisava de ~2 m de desvio e um ônibus esperando a contramão travava a rua do começo do jogo. Cada um vai para a direita da
        /// faixa mais perto, alinhado com ela, com o lado a 35 cm da guia (como se estaciona), na mesma altura.
        /// </summary>
        void EncostarNoMeioFio()
        {
            var raiz = GameObject.Find("ModelosCenario"); if (raiz == null) return;
            int n = 0;
            foreach (Transform c in raiz.transform)
            {
                if (!c.name.StartsWith("carro_")) continue;
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // faixa mais perto do centro do carro
                var q = b.center; float melhor = float.MaxValue; Vector3 pl = q, dir = Vector3.forward;
                foreach (var f in faixas)
                    for (int i = 1; i < f.p.Length; i++)
                    {
                        var a = f.p[i - 1]; var ab = f.p[i] - a; ab.y = 0f; if (ab.sqrMagnitude < 1e-6f) continue;
                        float t = Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude);
                        var pp = a + ab * t; var d = q - pp; d.y = 0f;
                        if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; pl = pp; dir = ab.normalized; }
                    }
                if (melhor > 4f * 4f) continue;
                var direita = new Vector3(dir.z, 0f, -dir.x);
                // guia: primeiro chão mais alto que o asfalto à direita da faixa
                float guia = -1f;
                for (float x = 0f; x <= 6f; x += 0.1f)
                {
                    // 11/10/2026: só chão plano 8–40 cm acima do asfalto é guia (a pedra de uma casa acima da rua contava e empurrou o Fusca
                    // 1,2 m para o lado errado)
                    var o = pl + direita * x + Vector3.up * 3f; bool achou = false;
                    foreach (var h in Physics.RaycastAll(o, Vector3.down, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                        if (h.collider.attachedRigidbody == null && !h.collider.transform.IsChildOf(raiz.transform) && h.normal.y > 0.9f
                            && h.point.y > pl.y + 0.08f && h.point.y < pl.y + 0.4f) { achou = true; break; }
                    if (achou) { guia = x; break; }
                }
                if (guia < 0f) continue;
                // eixo comprido do carro → direção da faixa (o sentido mais perto do atual)
                var longo = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
                var localLongo = c.InverseTransformDirection(longo); var mundoLongo = c.TransformDirection(localLongo); mundoLongo.y = 0f;
                float meiaL = Mathf.Min(b.extents.x, b.extents.z);
                if (Vector3.Dot(mundoLongo, dir) < 0f) dir = -dir;
                float giro = Vector3.SignedAngle(mundoLongo, dir, Vector3.up);
                var centroNovo = pl + direita * (guia - 0.35f - meiaL); centroNovo.y = q.y;
                c.RotateAround(q, Vector3.up, giro);
                c.position += centroNovo - q;
                n++;
            }
            if (n > 0) Debug.Log($"[Trafego] {n} carros parados encostados no meio-fio");
        }

        /// <summary>
        /// 09/10/2026: os carros parados da rua (ModelosCenario/carro_* e os estacionados do PovoarCidade) não tinham colisor
        /// nenhum — o trânsito, o jogador e os moradores passavam por dentro. Cada peça (lataria, rodas, vidros, para-choques) ganha
        /// uma casca convexa da própria malha: a colisão segue o formato real do carro, não uma caixa.
        /// </summary>
        /// <summary>
        /// 27/10/2026 (Web): uma caixa por peça (lataria, rodas, vidros) no lugar da casca convexa — o contorno fica o mesmo e a
        /// física do navegador (WASM numa thread só) pesa bem menos.
        /// </summary>
#if (UNITY_WEBGL || PV_OTIMIZADO) && !UNITY_EDITOR
        const bool ColisaoCaixa = true;
#else
        const bool ColisaoCaixa = false;
#endif

        void ColisaoEstacionados()
        {
            int pecas = 0, carros = 0;
            foreach (var nome in new[] { "ModelosCenario", "PovoamentoCidade" })
            {
                var raiz = GameObject.Find(nome); if (raiz == null) continue;
                foreach (Transform c in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (c == null || !c.name.StartsWith("carro_") || c.GetComponentInChildren<Collider>() != null) continue;
                    int antes = pecas;
                    foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var m = mf.sharedMesh; if (m == null || (!m.isReadable && !ColisaoCaixa)) continue;
                        var b = mf.GetComponent<Renderer>() is Renderer r ? r.bounds : new Bounds(mf.transform.position, Vector3.zero);
                        if (b.size.x + b.size.y + b.size.z < 0.3f) continue;          // parafuso, emblema: não muda o contorno
                        if (ColisaoCaixa) { var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = m.bounds.center; bc.size = m.bounds.size; }
                        else { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = m; }
                        pecas++;
                    }
                    if (pecas > antes) carros++;
                }
            }
            if (carros > 0) Debug.Log($"[Trafego] colisão no formato real em {carros} carros parados ({pecas} peças)");
        }
    }

    /// <summary>Dirige um veículo pela rede de faixas (ver TrafegoCidade).</summary>
    public class Motorista : MonoBehaviour
    {
        TrafegoCidade rede;
        /// <summary>Caminho à frente: o trecho atual e os próximos já escolhidos.</summary>
        readonly List<TrafegoCidade.Trecho> plano = new List<TrafegoCidade.Trecho>();
        public float s, v;
        float meioEntreEixos = 1.2f, meioComprimento = 2f, meiaLargura = 0.9f;
        /// <summary>Distância (m) da câmera a partir da qual o carro "dorme" (ver Update).</summary>
        const float DORMIR = 130f;   // 20/10/2026 (60 fps na alta): 200 → 130 m (os 200 carros continuam; longe só calculam menos vezes)
        float dtDormindo;
        bool onibus; System.Random rnd;
        int noLiberado = -1; float parado;
        static readonly int MascaraGente = (1 << Tri.CamadaMoradores) | (1 << Tri.CamadaJogador);
        public TrafegoCidade.Trecho Atual => plano.Count > 0 ? plano[0] : null;
        /// <summary>Posição e eixos do veículo (guardados no Posicionar: ler o transform de 200 carros por carro custava caro).</summary>
        [System.NonSerialized] public Vector3 pos, frenteV = Vector3.forward, direitaV = Vector3.right;
        readonly List<Motorista> viz = new List<Motorista>(), vizA = new List<Motorista>();
        float alvoG, aG = TrafegoCidade.AFreio; int idLod;
        PipaVerse.GTA4.DinamicaTrafego dinGTA;   // GTA4 VEI-04/07: acelerações por classe
        /// <summary>Quanto subir a origem para a base do pneu ficar no asfalto (m).</summary>
        float alturaRoda;

        // ---- 09/10/2026: desviar do que está parado, prever pedestres, nunca entrar em outro carro
        /// <summary>Deslocamento lateral do eixo dianteiro em relação ao eixo da faixa (m, + = esquerda).</summary>
        [System.NonSerialized] public float desvio;
        float desvioAlvo, sAbs, proxVarredura, proxGente, bloqueioAbs = float.MaxValue, limGente = float.MaxValue, gapGente = float.MaxValue, travaAte = float.MinValue;
        float tReacao, perigoDesde = -1f, ultimoPerigo = -99f, re, proxRe, latMax = 1.3f;
        bool emergencia;
        // 20/10/2026 (T8, Eduardo: "a ideia era eles desviarem quando tivessem devagar e bater somente quando tivessem muito rápido e não
        // desse para desviar"): gente encostada no carro (o Gente() marcou alguém a poucos metros) → o passo nunca entra na pessoa:
        // devagar o carro para; rápido (≥ V_ATROPELA) o atropelamento dispara NA HORA e o carro freia de emergência (sem empurrar a
        // pessoa 15–19 m nem ela subir por cima do capô — medido pelo T2).
        bool gentePerto; float freiaAte = -1f;
        const float V_ATROPELA = 2f;
        static readonly Dictionary<int, float> atropeladoEm = new Dictionary<int, float>();
        /// <summary>Atropelamentos disparados pelo passo do carro e paradas encostado em alguém (medição).</summary>
        public static int AtropelamentosPasso, ParadasPorGente;
        /// <summary>Carro do trânsito que impediu o último passo (Bate).</summary>
        Motorista barrado;
        float recuoEspera;
        // GTA4 TRA-14: troca de faixa (decisão em GTA4.RegrasTransito.AvaliarTroca)
        float proxTroca; bool trocando;
        BoxCollider bc;

        // ---- 15/10/2026: trânsito v2 (GTA IV) — por que está parado, por quem espera, cruzamento reservado, passe, contorno de travado
        public enum Motivo { Livre, Regra, Caixa, Fila, Cruzamento, Obstaculo, Gente, Bate, Quebrado }
        /// <summary>O que segura o carro agora (vale quando está parado ou quase).</summary>
        [System.NonSerialized] public Motivo MotivoParada;
        /// <summary>Carro do trânsito por quem este espera (fila, cruzamento, trava de colisão); null = sinal, PARE, gente, objeto.</summary>
        [System.NonSerialized] public Motorista EsperaPor;
        /// <summary>Conversão do próximo cruzamento com que o carro já se comprometeu (passou do ponto de decidir na linha).</summary>
        TrafegoCidade.Trecho conCompromisso;
        readonly List<Motorista> travadosPerto = new List<Motorista>();
        float passeAte; Motorista passeDe; bool buzinou, segurandoCaixa; Motorista obstaculoCarro;
        PipaVerse.GTA4.DanoVeiculo dano; float proxDano;
        /// <summary>Parado há tanto (s) por obstáculo/trava sem motivo de trânsito: os de trás tratam como obstáculo e contornam.</summary>
        const float T_TRAVADO = 6f, T_BUZINA = 2.5f;
        public float Parado => parado;
        public float MeioComprimento => meioComprimento;
        public float MeiaLargura => meiaLargura;
        public bool Onibus => onibus;
        /// <summary>Conversão ocupada/reservada por este carro (dentro do cruzamento, ou comprometido com ela).</summary>
        public TrafegoCidade.Trecho ConReservada => plano.Count == 0 ? null : plano[0].conexao ? plano[0] : conCompromisso;
        public bool PasseAtivo => Time.time < passeAte;
        /// <summary>Passe do desfazedor de ciclos: ignora <paramref name="o"/> no planejamento por <paramref name="t"/> s (a trava de colisão continua).</summary>
        public void DarPasse(Motorista o, float t) { passeDe = o; passeAte = Time.time + t; }
        public bool Ignora(Motorista o) => o != null && o == passeDe && Time.time < passeAte;
        public void ForcarRe() { if (re <= 0f && TrasLivre(0.8f)) { re = 2f; proxRe = Time.time + 8f; } }
        public bool Quebrado
        {
            get
            {
                // a lataria (VeiculosGTA4) chega depois do Configurar: procura de vez em quando até achar
                if (dano == null && Time.time >= proxDano) { dano = GetComponent<PipaVerse.GTA4.DanoVeiculo>(); proxDano = Time.time + 1f; }
                return dano != null && dano.Destruido;
            }
        }
        /// <summary>Parado sem motivo de trânsito (preso num obstáculo, encostado noutro carro, quebrado): obstáculo para os de trás.</summary>
        public bool Travado => Quebrado || (parado > T_TRAVADO && (MotivoParada == Motivo.Obstaculo || MotivoParada == Motivo.Bate || MotivoParada == Motivo.Livre));
        /// <summary>A espera é de trânsito normal? A cabeça da corrente "quem espera por quem" está num sinal/PARE/cruzamento ocupado ou
        /// esperando gente atravessar.</summary>
        public bool EsperaLegitima()
        {
            var x = this;
            for (int k = 0; k < 30 && x.EsperaPor != null && x.EsperaPor != this && x.EsperaPor.isActiveAndEnabled; k++) x = x.EsperaPor;
            return x.MotivoParada == Motivo.Regra || x.MotivoParada == Motivo.Gente || x.MotivoParada == Motivo.Caixa;
        }
        /// <summary>Reciclar (fora da vista): quebrado, parado &gt; 25 s sem espera legítima, ou &gt; 90 s de qualquer jeito.</summary>
        public bool TravadoDeVerdade()
        {
            if (Quebrado && parado > 3f) return true;
            if (parado < TrafegoCidade.RECICLAR_TRAVADO) return false;
            return true;   // 23/11/2026 (P06): parado há RECICLAR_TRAVADO (20 s) ou mais, por qualquer motivo, sai quando estiver fora da vista (antes: 25 s sem espera legítima ou 90 s)
        }

        /// <summary>Recomeça o carro em outro lugar (reciclagem fora da vista): trecho novo, velocidade de cruzeiro, tudo zerado; conserta a lataria.</summary>
        public void Reiniciar(TrafegoCidade.Trecho f, float s0)
        {
            plano.Clear(); plano.Add(f); s = s0; v = Mathf.Min(f.vmax, 8f); alvoG = v;
            desvio = 0f; desvioAlvo = 0f; rastro.Clear(); parado = 0f; re = 0f; bloqueioAbs = float.MaxValue; recuoEspera = 0f;
            trocando = false; emergencia = false; travaAte = float.MinValue; latMax = 1.3f; noLiberado = -1; conCompromisso = null; barrado = null;
            MotivoParada = Motivo.Livre; EsperaPor = null; passeDe = null; passeAte = 0f; buzinou = false; segurandoCaixa = false;
            limGente = float.MaxValue; gapGente = float.MaxValue; perigoDesde = -1f; dtDormindo = 0f; proxVarredura = 0f;
            if (Quebrado || (dano != null && dano.Vida < dano.vidaMax)) dano.Consertar();
            Planejar(120f);
            Posicionar(true);
        }
        /// <summary>Por onde o eixo dianteiro passou: (distância andada, desvio) — o traseiro segue o mesmo traço (bicicleta).</summary>
        readonly List<Vector2> rastro = new List<Vector2>();
        static readonly Collider[] bufObst = new Collider[16], bufGente = new Collider[24];
        static readonly Vector3[] escC = new Vector3[PipaVerse.GTA4.ContatoCorpo.MAX]; static readonly float[] escR = new float[PipaVerse.GTA4.ContatoCorpo.MAX]; static readonly bool[] escB = new bool[PipaVerse.GTA4.ContatoCorpo.MAX]; PipaVerse.GTA4.AtropelamentoTrafego atrop; float proxAtrop;
        /// <summary>Amostragem do corredor (m), base e altura da caixa de busca acima do asfalto (a guia tem 13–20 cm: não conta).</summary>
        const float PASSO = 2f, BASE_CAIXA = 0.35f, ALT_CAIXA = 1.2f, MEIO_CAIXA = 1.1f;
        /// <summary>Até onde contorna para a esquerda (≈ uma faixa) e para a direita (só ajeitar dentro da própria).</summary>
        const float ESQ_MAX = 4.5f, DIR_MAX = 1.5f;
        /// <summary>Velocidade máxima contornando algo parado (≈ 25 km/h).</summary>
        const float V_CONTORNO = 7f;

        /// <summary>25/11/2026 (P06): desce até a base da roda mais baixa cada roda montada mais alta no modelo (diferença &gt; 2 mm).</summary>
        public static int RodasNiveladas;
        void NivelarRodas(VeiculoRodas vr)
        {
            if (vr == null || vr.rodas == null || vr.rodas.Length < 2) return;
            float ref0 = float.MaxValue;
            foreach (var w in vr.rodas) if (w != null && w.roda != null) ref0 = Mathf.Min(ref0, transform.InverseTransformPoint(w.roda.position).y - w.raio);
            if (ref0 == float.MaxValue) return;
            foreach (var w in vr.rodas)
            {
                if (w == null || w.roda == null) continue;
                float d = transform.InverseTransformPoint(w.roda.position).y - w.raio - ref0;
                if (d > 0.002f && d < 0.05f) { w.roda.position -= transform.up * d; RodasNiveladas++; }
            }
        }

        public void Configurar(TrafegoCidade r, TrafegoCidade.Trecho f, float s0, bool eOnibus, int semente)
        {
            rede = r; onibus = eOnibus; rnd = new System.Random(semente); idLod = semente & 3;
            // tempo de percepção e reação de um motorista atento: 0,7–1,2 s (cada um o seu)
            tReacao = 0.7f + (float)rnd.NextDouble() * 0.5f;
            plano.Add(f); s = s0; v = Mathf.Min(f.vmax, 6f);
            var vr = GetComponent<VeiculoRodas>();
            if (vr != null && vr.rodas != null && vr.rodas.Length > 0)
            {
                float zmin = float.MaxValue, zmax = float.MinValue;
                foreach (var w in vr.rodas) { var l = transform.InverseTransformPoint(w.roda.position); zmin = Mathf.Min(zmin, l.z); zmax = Mathf.Max(zmax, l.z); }
                meioEntreEixos = (zmax - zmin) / 2f;
            }
            var bc = GetComponent<BoxCollider>();
            if (bc != null) { meioComprimento = bc.size.z / 2f; meiaLargura = bc.size.x / 2f; }
            // 08/10/2026 (Eduardo: "nada pode entrar no chão"): as rodas ficavam 4–13 cm dentro do asfalto — a origem dos modelos
            // não é a base do pneu. Mede, com o carro ainda na pose do modelo, quanto o ponto mais baixo das rodas fica abaixo da
            // origem e sobe isso ao posicionar (a altura da faixa é o topo do asfalto).
            // 25/11/2026 (P06, "nada flutua"): rodas no mesmo plano. O modelo do CaminhaoBau/Furgao92/Hatch95 tem a traseira esquerda
            // 0,9–1,3 cm mais alta que a direita (centro no .glb): com a carroceria nivelada ela ficava no ar (até 1,4 cm medido). Cada roda
            // cuja base (centro − raio, no espaço do carro) passa da mais baixa em mais de 2 mm desce até ela; giro e esterço não mudam.
            NivelarRodas(vr);
            float baixo = float.MaxValue;
            foreach (var rr in GetComponentsInChildren<Renderer>(true))
            {
                var nm = rr.name.ToLowerInvariant();
                if (nm.Contains("roda") || nm.Contains("wheel") || nm.Contains("pneu") || nm.Contains("tire")) baixo = Mathf.Min(baixo, rr.bounds.min.y - transform.position.y);
            }
            if (baixo == float.MaxValue) foreach (var rr in GetComponentsInChildren<Renderer>(true)) baixo = Mathf.Min(baixo, rr.bounds.min.y - transform.position.y);
            alturaRoda = baixo < 0.5f && baixo > -1f ? -baixo : 0f;
            Planejar(120f);
            Posicionar(true);
        }

        TrafegoCidade.Trecho Escolher(TrafegoCidade.Trecho t)
        {
            if (t.saidas.Count == 0) return null;
            if (t.conexao) return t.saidas[0];
            // pesos: reto 4, direita 2, esquerda 2, rotatória 3, retorno só se não houver outra
            float tot = 0f; var w = new float[t.saidas.Count];
            for (int i = 0; i < w.Length; i++)
            {
                var c = t.saidas[i];
                float p = c.tipo == "reto" ? 4f : c.tipo == "rot" ? 3f : c.tipo == "retorno" ? 0.001f : 2f;
                if (c.tipo == "reto") p *= PipaVerse.GTA4.CatalogoVeiculosTransito.Padrao.MultReto(PipaVerse.GTA4.CatalogoVeiculosTransito.ModeloDoObjeto(name));   // GTA4 TRA-09
                var destino = c.saidas.Count > 0 ? c.saidas[0] : null;
                if (onibus && destino != null && destino.classe != "avenida" && destino.classe != "coletora" && destino.classe != "coletora2") p *= 0.02f;   // ônibus fica nas vias largas
                if (dinGTA != null && !dinGTA.CabeNaCurva(c.raio)) p *= 0.02f;   // GTA4 VEI-07/12: não cabe na esquina (R = L/tan(Ts))
                if (onibus && c.tipo == "rot") p *= 0.02f;   // 11/10/2026: ônibus de 12 m embolava no anel pequeno — segue reto (se houver outra saída)
                if (destino != null && destino.saidas.Count == 0) p *= 0.01f;
                // 15/10/2026 (GTA IV: o trânsito ambiente se espalha): rua com fila parada ou no teto de carros quase não é escolhida
                if (destino != null && destino.nParados >= 3) p *= 0.15f;
                else if (destino != null && destino.nCarros >= TrafegoCidade.Teto(destino)) p *= 0.3f;
                w[i] = p; tot += p;
            }
            float x = (float)rnd.NextDouble() * tot;
            for (int i = 0; i < w.Length; i++) { if (x < w[i]) return t.saidas[i]; x -= w[i]; }
            return t.saidas[w.Length - 1];
        }

        void Planejar(float ate)
        {
            float soma = plano[0].L - s;
            for (int i = 1; i < plano.Count; i++) soma += plano[i].L;
            while (soma < ate)
            {
                var n = Escolher(plano[plano.Count - 1]); if (n == null) break;
                plano.Add(n); soma += n.L;
            }
        }

        /// <summary>Ponto a d metros do início do trecho atual (pode passar para os próximos).</summary>
        Vector3 Ponto(float d)
        {
            if (d < 0f) { var t0 = plano[0]; var a = t0.Ponto(0f); var b = t0.Ponto(1f); return a + (a - b).normalized * (-d); }
            for (int i = 0; i < plano.Count; i++)
            {
                if (d <= plano[i].L || i == plano.Count - 1) return plano[i].Ponto(d);
                d -= plano[i].L;
            }
            return plano[0].Ponto(0f);
        }

        /// <summary>Esquerda da faixa no ponto d (horizontal, unitária).</summary>
        Vector3 Esquerda(float d)
        {
            var f = Ponto(d + 1f) - Ponto(d - 1f); f.y = 0f;
            if (f.sqrMagnitude < 1e-6f) return -direitaV;
            f.Normalize(); return new Vector3(-f.z, 0f, f.x);
        }

        /// <summary>Ponto da faixa a d m, deslocado off m para a esquerda.</summary>
        Vector3 PontoD(float d, float off) => off == 0f ? Ponto(d) : Ponto(d) + Esquerda(d) * off;

        void Update()
        {
            if (plano.Count == 0) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (dinGTA == null && (TrafegoCidade.Quadro & 31) == 0) dinGTA = GetComponent<PipaVerse.GTA4.DinamicaTrafego>();   // GTA4 VEI-04/07
            float aLongC = dinGTA != null ? dinGTA.ALong(v) : TrafegoCidade.ALong;
            float aFreioC = dinGTA != null ? dinGTA.AFreio : TrafegoCidade.AFreio;
            float aEmergC = dinGTA != null ? dinGTA.AEmerg : TrafegoCidade.AEmerg;
            // 12/10/2026 (desempenho; Eduardo: "carregar conforme vamos aos lugares"): carro "dormindo" — a mais de DORMIR m da câmera
            // (fora da vista: Visivel só vale até 120 m) calcula 1 vez a cada 6 quadros com o tempo somado (máx. 0,5 s). Continua andando
            // pelas mesmas regras, em passos maiores que ninguém vê; ao chegar perto volta a cada quadro. Nada some nem surge do nada.
            bool dormindo = (pos - TrafegoCidade.Olho).sqrMagnitude > DORMIR * DORMIR;
            if (dormindo)
            {
                dtDormindo += dt;
                if ((TrafegoCidade.Quadro + (GetInstanceID() & 0x7fffffff)) % 6 != 0) return;   // espalhados pelos 6 quadros
                dt = Mathf.Min(dtDormindo, 0.5f); dtDormindo = 0f;
            }
            else dtDormindo = 0f;
            // longe da câmera: decide a cada 3 quadros; nos outros só anda com a última decisão (o movimento continua a cada quadro)
            // 12/10 (desempenho): também fora da vista a mais de 80 m (ninguém vê a decisão; o andar continua a cada quadro)
            float d2Olho = (pos - TrafegoCidade.Olho).sqrMagnitude;
            bool longe = d2Olho > TrafegoCidade.LONGE * TrafegoCidade.LONGE || (d2Olho > 80f * 80f && !Visivel());
            // dormindo já é 1 vez a cada 6 quadros: decide sempre que roda (12/10: com o pulo de 3 quadros por cima, 2 em cada 3 carros
            // dormindo nunca mais decidiam e o trânsito parava — no teste em Play só 13 de 200 andaram em 15 s)
            if (longe && !dormindo && (TrafegoCidade.Quadro + idLod) % 3 != 0)
            {
                v = Mathf.MoveTowards(v, Mathf.Max(0f, alvoG), aG * dt);
                Andar(dt, longe);
                return;
            }
            Planejar(v * v / (2f * aFreioC) + 60f);
            float olhar = v * v / (2f * aFreioC) + meioComprimento + 4f;
            // velocidade-alvo: limite dos trechos à frente, com espaço para frear até eles
            float fCurva = dinGTA != null ? Mathf.Sqrt(dinGTA.ALateral / TrafegoCidade.ALateral) : 1f;   // GTA4 VEI-07: v = √(aLat·R)
            float VmaxDe(TrafegoCidade.Trecho t) => (t.conexao ? t.vmax * fCurva : t.vmax) * TrafegoCidade.FatorVelocidadeClima;   // chuva etapa 4
            float alvo = VmaxDe(plano[0]), acum = plano[0].L - s;
            for (int i = 1; i < plano.Count && acum < olhar + 20f; i++) { alvo = Mathf.Min(alvo, Mathf.Sqrt(VmaxDe(plano[i]) * VmaxDe(plano[i]) + 2f * aFreioC * Mathf.Max(0f, acum - meioComprimento))); acum += plano[i].L; }
            // 15/10/2026: guarda o que segura o carro (motivo + por quem espera) — base do contorno de travados, da reciclagem e do ciclo
            Motivo mot = Motivo.Livre; Motorista quem = null;
            if (conCompromisso != null && plano[0] != conCompromisso && (plano.Count < 2 || plano[1] != conCompromisso)) conCompromisso = null;
            float limR = Regras(olhar, out var motR, out var quemR);
            if (limR < alvo) { alvo = limR; mot = motR; quem = quemR; }
            // veículo à frente (mesmo sentido, ou atravessando bem na frente)
            float lim = float.MaxValue; Motorista limQuem = null;
            rede.Vizinhos(pos, viz);
            // 11/10/2026: carro sólido (previsão de cruzamento, trava, ré) só NA VISTA da câmera (≤ 120 m). Fora dela o trânsito original,
            // que nunca engarrafa (medido: original 5–18 parados de 200 em 5 min; sólido em todo lugar passava de 100, nós a 450 m)
            bool ver = Visivel();
            bool noFora = parado > 15f && !ver;
            // contornando (desvio escolhido pelo Varrer): o carro do trânsito travado à frente é obstáculo, não fila (Varrer/Bate cuidam)
            bool contornando = Mathf.Abs(desvioAlvo) > 0.5f || Mathf.Abs(desvio) > 0.5f;
            foreach (var o in viz)
            {
                if (o == this) continue;
                if (Ignora(o)) continue;                                                    // passe do desfazedor de ciclos
                if (contornando && o.Travado) continue;
                // 11/10/2026: nó parado há mais de 15 s fora da vista (anel de rotatória cheio, cada um esperando o da frente): desfaz
                if (noFora && o.parado > 15f && !o.Visivel()) continue;
                // fora da vista, parado há mais de 30 s (fila que nunca acha brecha num cruzamento cheio): segue — ninguém vê
                if (!ver && parado > 30f && !o.Visivel()) continue;
                // desempate (08/10/2026: ônibus reto x carro virando, os dois parados no meio de um cruzamento sem semáforo, cada um
                // esperando o outro, e uma fila de 36 atrás; também na boca do cruzamento, nas faixas): os dois parados há mais de 3 s, perto
                // um do outro — o de id maior segue (ignora o outro no planejamento; mesmo assim nunca entra nele: ver Bate) e o de id
                // menor continua esperando e, se for preciso, dá ré (Re)
                if (parado > 3f && o.parado > 3f && GetInstanceID() > o.GetInstanceID()
                    && (o.pos - pos).sqrMagnitude < 12f * 12f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) continue;   // só trajetórias que se cruzam (fila normal não)
                // no mesmo caminho (trecho do meu plano): distância pelo trajeto — em curva (anel da rotatória) o carro da frente
                // fica de lado na reta e o teste geométrico não o via (batida por trás)
                var oa = o.Atual; float pelo = -1f;
                // 09/10/2026: um dos dois contornando (desvio lateral diferente, em outra "faixa"): não é fila no mesmo caminho — passa ao
                // lado (antes o que ultrapassava parava atrás do que esperava, e este esperava aquele: travavam os dois)
                bool ladoALado = Mathf.Abs(o.desvio - desvio) > meiaLargura + o.meiaLargura + 0.2f;
                if (oa != null && !ladoALado) { float ac2 = -s; for (int k = 0; k < plano.Count && ac2 < 60f; k++) { if (plano[k] == oa) { pelo = ac2 + o.s; break; } ac2 += plano[k].L; } }
                // colados (entraram juntos na mesma faixa): quem está atrás espera o da frente abrir espaço (09/10/2026: antes o de id
                // maior "ignorava" o outro e passava por dentro dele)
                if (oa != null && pelo != -1f && Mathf.Abs(pelo) < meioComprimento + o.meioComprimento)
                {
                    // 23/11/2026 (P06): a mesma regra na vista e fora dela (fora, o de id maior passava por dentro do outro)
                    if (pelo > 0f || (pelo == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; }
                    continue;
                }
                if (pelo > 0f && pelo < 60f)
                {
                    float folga2 = pelo - meioComprimento - o.meioComprimento - (3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima - (o.Travado ? 4f : 0f);   // 15/10: atrás de travado para mais longe (espaço para esterçar e contornar)
                    { float x2 = Mathf.Sqrt(Mathf.Max(0f, o.v * o.v + 2f * aFreioC * Mathf.Max(0f, folga2))); if (x2 < lim) { lim = x2; limQuem = o; } }
                    continue;
                }
                var d = o.pos - pos; d.y = 0f;
                float frente = Vector3.Dot(d, frenteV);
                float lado = Mathf.Abs(Vector3.Dot(d, direitaV));
                bool mesmoSentido = Vector3.Dot(o.frenteV, frenteV) > 0.3f;
                // um dentro do outro pela geometria (mesmo sentido): quem está atrás espera
                if (mesmoSentido && Mathf.Abs(frente) < meioComprimento + o.meioComprimento && lado < meiaLargura + o.meiaLargura)
                {
                    if (frente > 0f || (frente == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; }   // 23/11 (P06): sempre
                    continue;
                }
                if (frente <= 0f || frente > 45f) continue;
                if (ladoALado && mesmoSentido && lado > meiaLargura + o.meiaLargura + 0.1f) continue;      // passando ao lado
                if (mesmoSentido ? lado > (frente < 7f ? 2.4f : 1.5f) : (lado > meiaLargura + o.meiaLargura + 0.6f || frente > 12f)) continue;
                float folga = frente - meioComprimento - o.meioComprimento - (mesmoSentido ? (3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima : 2f) - (mesmoSentido && o.Travado ? 4f : 0f);
                float vo = mesmoSentido ? o.v : 0f;
                { float x2 = Mathf.Sqrt(Mathf.Max(0f, vo * vo + 2f * aFreioC * Mathf.Max(0f, folga))); if (x2 < lim) { lim = x2; limQuem = o; } }
            }
            if (lim < alvo) { alvo = lim; mot = Motivo.Fila; quem = limQuem; }
            // GTA4 TRA-14: troca para a faixa paralela (≥ 2 faixas no sentido, > 30 m do cruzamento, folga 2 s / 1,5 s). O desvio passa a
            // ser medido da faixa nova e anda até 0 pelo Andar (lateral ≤ 0,4·v, ≤ 1,3 m/s → 2–3 s), com as travas de colisão de sempre.
            if (!longe && !trocando && Time.time >= proxTroca && plano.Count > 0 && Mathf.Abs(desvio) < 0.2f && desvioAlvo == 0f && !emergencia)
            {
                proxTroca = Time.time + 0.1f;
                if (PipaVerse.GTA4.RegrasTransito.AvaliarTroca(this, plano[0].vmax, rnd, out var nova, out var sNova))
                {
                    var frenteVelha = Ponto(s + meioEntreEixos);
                    float sF = PipaVerse.GTA4.RegrasTransito.Projetar(nova, frenteVelha);
                    var fN = nova.Ponto(sF + 1f) - nova.Ponto(sF - 1f); fN.y = 0f; fN.Normalize();
                    var esqN = new Vector3(-fN.z, 0f, fN.x);
                    float D = Vector3.Dot(frenteVelha - nova.Ponto(sF), esqN);          // + = a faixa velha fica à esquerda da nova
                    for (int i = 0; i < rastro.Count; i++) rastro[i] = new Vector2(rastro[i].x, rastro[i].y + D);
                    plano.Clear(); plano.Add(nova); s = sNova; desvio += D; desvioAlvo = 0f;
                    Planejar(v * v / (2f * aFreioC) + 60f);
                    trocando = true; proxTroca = Time.time + 8f;
                }
            }
            if (trocando && Mathf.Abs(desvio) < 0.1f) trocando = false;
            if (ver) { float limC = Cruzamento(out var quemC); if (limC < alvo) { alvo = limC; mot = Motivo.Cruzamento; quem = quemC; } }
            // o que está parado na faixa (carro estacionado, objeto, bike largada, gente parada, carro do trânsito travado): contorna ou para atrás
            if (Time.time >= proxVarredura) { Varrer(); proxVarredura = Time.time + (longe ? 1f : 0.15f) + 0.03f * idLod; }
            if (bloqueioAbs < float.MaxValue)
            {
                float limB = Mathf.Sqrt(2f * aFreioC * Mathf.Max(0f, bloqueioAbs - sAbs - (MEIO_CAIXA - 0.2f) - 1.5f - recuoEspera - meioComprimento));
                if (limB < alvo) { alvo = limB; mot = Motivo.Obstaculo; quem = obstaculoCarro; }
            }
            if (!trocando && (Mathf.Abs(desvio) > 0.6f || Mathf.Abs(desvioAlvo - desvio) > 0.3f)) alvo = Mathf.Min(alvo, emergencia ? float.MaxValue : V_CONTORNO);
            // pedestres e jogador (previsão + tempo de reação + desvio de emergência)
            if (!longe && Time.time >= proxGente) { limGente = Gente(); proxGente = Time.time + 0.08f; }
            else if (longe) { limGente = float.MaxValue; gentePerto = false; }
            if (limGente < alvo) { alvo = limGente; mot = Motivo.Gente; quem = null; }
            if (Time.time < freiaAte) { alvo = 0f; mot = Motivo.Gente; quem = null; }   // T8: atropelou alguém — freia de emergência
            // carro quebrado (GTA IV: carro destruído para) — os de trás contornam; fora da vista é reciclado
            if (Quebrado) { alvo = 0f; mot = Motivo.Quebrado; quem = null; }
            if (alvo < 0.5f) { MotivoParada = mot; EsperaPor = quem; }
            else if (v > 0.5f) { MotivoParada = Motivo.Livre; EsperaPor = null; }
            // buzina (GTA IV HornSounded): parado atrás de algo que não sai — depois buzina, depois contorna (Varrer)
            if (ver && !buzinou && parado > T_BUZINA && (mot == Motivo.Obstaculo || mot == Motivo.Bate || (mot == Motivo.Fila && quem != null && quem.parado > T_TRAVADO && !quem.EsperaLegitima())))
            {
                buzinou = true; TrafegoCidade.Buzinas++;
                PipaVerse.Audio.SonsCidade.Buzina(pos);
                PipaVerse.GTA4.EventosUrbanos.Anunciar(PipaVerse.GTA4.TipoEvento.BuzinaLonga, pos, gameObject);
            }
            if (buzinou && v > 3f) buzinou = false;
            // freada: normal, ou de emergência quando a normal não basta para parar antes do perigo
            float a = alvo > v ? aLongC : aFreioC;
            if (alvo < v && limGente < v) a = Mathf.Clamp(v * v / (2f * Mathf.Max(0.05f, gapGente)), aFreioC, aEmergC);
            if (Time.time < freiaAte) a = aEmergC;
            if (alvo < v && bloqueioAbs < float.MaxValue)
            {
                float gap = bloqueioAbs - sAbs - MEIO_CAIXA - meioComprimento;
                if (gap > 0.1f && v * v / (2f * gap) > aFreioC) a = Mathf.Min(aEmergC, v * v / (2f * gap));
            }
            v = Mathf.MoveTowards(v, Mathf.Max(0f, alvo), a * dt);
            alvoG = alvo; aG = a;
            Re(dt);
            Andar(dt, longe);
        }

        // ------------------------------------------------------------------ o que está parado na faixa

        /// <summary>Algo parado no corpo do carro com o centro a d m da faixa e desvio off (cenário, carro estacionado, bike largada,
        /// pessoa parada). Carros do trânsito não contam (são tratados pela distância de seguimento); a guia da calçada fica abaixo.</summary>
        bool Ocupado(float d, float off, float folgaLado)
        {
            var c = PontoD(d, off);
            var f = Ponto(d + 1f) - Ponto(d - 1f); f.y = 0f; if (f.sqrMagnitude < 1e-6f) f = frenteV;
            var rot = Quaternion.LookRotation(f.normalized, Vector3.up);
            var meia = new Vector3(meiaLargura + folgaLado, ALT_CAIXA / 2f, MEIO_CAIXA);
            var centro = c + Vector3.up * (BASE_CAIXA + ALT_CAIXA / 2f);
            int n = Physics.OverlapBoxNonAlloc(centro, meia, bufObst, rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufObst[i]; var rb = k.attachedRigidbody;
                if (rb != null && rb.GetComponent<Motorista>() != null) continue;
                var bike = k.GetComponentInParent<Bicicleta>(); if (bike != null && bike.Montada) continue;   // bike andando: é gente
                if (Mathf.Abs(off) < 0.3f && DoMapa(k)) continue;
                var qb = k.GetComponentInParent<PipaVerse.GTA4.Quebravel>(); if (qb != null && qb.Leve && !qb.Solto) continue;   // GTA4 VEI-19: item leve não faz o carro parar
                return true;
            }
            // 15/10/2026 (GTA IV): carro do trânsito TRAVADO (quebrado, preso, parado sem motivo de trânsito) também é obstáculo — antes os
            // de trás ficavam na fila dele para sempre. Planta do carro × caixa de busca (independe da camada do colisor)
            var c2 = new Vector2(c.x, c.z); var f2 = new Vector2(f.x, f.z).normalized;
            foreach (var o in travadosPerto)
            {
                if ((o.pos - c).sqrMagnitude > 100f) continue;
                if (Sobrepoe(c2, f2, meia.x, MEIO_CAIXA, new Vector2(o.pos.x, o.pos.z), new Vector2(o.frenteV.x, o.frenteV.z).normalized, o.meiaLargura, o.meioComprimento) > 0f)
                { obstaculoCarro = o; return true; }
            }
            // gente parada no meio da rua conta como obstáculo (contorna devagar, com folga); quem anda é previsto em Gente()
            meia.x += 0.3f;
            n = Physics.OverlapBoxNonAlloc(centro, meia, bufObst, rot, MascaraGente, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (bufObst[i].GetComponentInParent<Motorista>() == null && VelocidadeDe(bufObst[i]).sqrMagnitude < 0.35f * 0.35f) return true;
            return false;
        }

        /// <summary>
        /// Estrutura fixa do mapa (asfalto, calçada, guarda-corpo, escadaria). 10/10/2026: na própria faixa ela não é obstáculo — as faixas
        /// foram traçadas dentro do asfalto, mas em 3 pontos (viaduto e rampa da Laje Nova, escadaria leste) o guarda-corpo encosta na
        /// caixa do carro e todos paravam ali para sempre; em rampa a caixa encostava no próprio asfalto. Fora da faixa (contornando) conta.
        /// </summary>
        // 06/11/2026 (agente QQ): o cenário que foi para uma cena de setor (streaming) também é do mapa (raiz com SetorConteudo)
        static bool DoMapa(Collider k) { var r = k.transform.root; return r.name == "ReeloCityBairros" || r.GetComponent<PipaVerse.Mundo.SetorConteudo>() != null; }

        /// <summary>Asfalto (sem degrau) sob as duas bordas do carro deslocado off: não sobe na calçada nem no canteiro, não sai do viaduto.</summary>
        bool Pista(float d, float off)
        {
            var c = Ponto(d); var esq = Esquerda(d);
            for (int k = -1; k <= 1; k += 2)
            {
                var p = c + esq * (off + k * (meiaLargura + 0.15f));
                int n = Physics.RaycastNonAlloc(new Vector3(p.x, c.y + 0.8f, p.z), Vector3.down, raios, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                float dmin = float.MaxValue;
                for (int i = 0; i < n; i++) { var h = raios[i]; if (h.collider.attachedRigidbody != null || h.normal.y < 0.9f) continue; dmin = Mathf.Min(dmin, Mathf.Abs(h.point.y - c.y)); }
                if (dmin > 0.09f) return false;
            }
            return true;
        }

        /// <summary>Desvio do traço que leva de <see cref="desvio"/> até alvo: o carro só anda de lado andando para a frente
        /// (esterço ≤ ~20°: 2,5 m para cada metro de lado, e não mais que latMax m/s de lado).</summary>
        float DesvioEm(float d, float alvo)
        {
            float delta = alvo - desvio; if (Mathf.Abs(delta) < 1e-3f) return alvo;
            float trans = Mathf.Abs(delta) * Mathf.Max(2.5f, Mathf.Max(v, 2f) / latMax);
            return desvio + delta * Mathf.Clamp01((d - (s + meioEntreEixos)) / trans);
        }

        /// <summary>
        /// Algum carro do trânsito (parado ou devagar) no traço que leva até alvo? Só para trocar de "faixa" — voltando do contorno ou
        /// saindo para ultrapassar (09/10/2026: o ônibus voltou para a faixa em cima de um Fusca que esperava atrás do estacionado).
        /// </summary>
        bool CarroNoTraco(float d0, float d1, float alvo)
        {
            rede.Vizinhos(pos, vizA);
            for (float d = d0 - meioComprimento - meioEntreEixos; d <= d1; d += PASSO)
            {
                float off = DesvioEm(d, alvo);
                var p = PontoD(d, off); var f3 = Ponto(d + 1f) - Ponto(d - 1f); var f = new Vector2(f3.x, f3.z);
                if (f.sqrMagnitude < 1e-6f) continue; f.Normalize();
                foreach (var o in vizA)
                {
                    if (o == this || (o.pos - p).sqrMagnitude > 20f * 20f) continue;
                    // 11/10/2026: quem vem atrás de mim no mesmo sentido me segue, não está no caminho (o Kia não contornava o caminhão
                    // estacionado por causa do ônibus atrás dele: 272 s parado)
                    if (Vector3.Dot(o.pos - pos, frenteV) + o.meioComprimento < 0f) continue;   // a frente dele está atrás do meu meio: ele que espere
                    // quem anda é tratado pela brecha (Conflito); aqui só parado/lento (fluxo contínuo na faixa ao lado travava para sempre)
                    if (o.v > 1f) continue;
                    // onde ele estará quando eu chegar nessa amostra
                    float tt = Mathf.Max(0f, d - s) / Mathf.Max(v, 2f);
                    var po = o.pos + o.frenteV * (o.v * Mathf.Min(tt, 3f));
                    if (Sobrepoe(new Vector2(p.x, p.z), f, meiaLargura + 0.3f, MEIO_CAIXA + 0.3f, new Vector2(po.x, po.z), new Vector2(o.frenteV.x, o.frenteV.z).normalized, o.meiaLargura, o.meioComprimento) > 0f) return true;
                }
            }
            return false;
        }

        /// <summary>Primeira amostra (distância pela faixa) bloqueada no traço até alvo, de d0 a d1; MaxValue se livre.</summary>
        float Bloqueio(float d0, float d1, float alvo, float folga)
        {
            for (float d = d0; d <= d1; d += PASSO)
            {
                float off = DesvioEm(d, alvo);
                if (Ocupado(d, off, folga)) return d;
                if (Mathf.Abs(off) > 0.3f && !Pista(d, off)) return d;
            }
            return float.MaxValue;
        }

        /// <summary>
        /// Olha a faixa à frente (distância de frenagem + 16 m): se algo parado ocupa o caminho, escolhe por onde passar — o menor
        /// desvio livre, primeiro pela esquerda (como se ultrapassa no Brasil), depois um ajuste para a direita; invadindo outra faixa,
        /// só se não vier ninguém (<see cref="Conflito"/>). Sem passagem: para atrás (bloqueioAbs). Volta para a faixa quando ela está
        /// livre e a traseira já passou.
        /// </summary>
        void Varrer()
        {
            float alcance = Mathf.Max(20f, v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 16f);
            float ini = s + meioEntreEixos + 0.5f, fim = s + alcance;
            float melhorAlvo = desvioAlvo, melhorB = -1f, cEspera = 0f, alvoAntes = desvioAlvo;
            obstaculoCarro = null;
            // carros do trânsito travados por perto (o Ocupado olha só estes — normalmente nenhum)
            travadosPerto.Clear();
            foreach (var o in viz) if (o != this && o.isActiveAndEnabled && o.Travado && (o.pos - pos).sqrMagnitude < 70f * 70f) travadosPerto.Add(o);
            bool travado = sAbs < travaAte;                                   // desvio de emergência em curso: não volta ainda
            // 11/10/2026: a contramão só precisa estar livre pelo tempo de passar o obstáculo (onde ele acaba + o carro + folga), não por
            // tudo o que o motorista enxerga — antes exigia ~150 m livres e a fila atrás do caminhão parado nunca andava
            float ateConf = fim, b0 = Bloqueio(ini, fim, 0f, 0.3f);
            var obsB0 = obstaculoCarro;   // 29/10 T30: o que o b0 achou (o candidato 0 abaixo é a MESMA chamada: reaproveita, resultado idêntico)
            if (b0 < float.MaxValue)
            {
                float fo = b0; while (fo < b0 + 30f && Ocupado(fo, 0f, 0.3f)) fo += PASSO;
                ateConf = Mathf.Min(fim, fo + meioComprimento + 3f);
            }
            // candidatos: faixa (0), o desvio atual, depois a esquerda e a direita em passos de 0,5 m
            for (int i = 0; i < 2 + 9 + 3; i++)
            {
                float c = i == 0 ? 0f : i == 1 ? desvioAlvo : i < 11 ? 0.5f * (i - 1) : -0.5f * (i - 10);
                if (i == 0 && travado) continue;
                if (i == 1 && desvioAlvo == 0f) continue;
                if (i > 1 && Mathf.Abs(c - desvioAlvo) < 0.01f) continue;
                // 20/10 (T8): no desvio de emergência (até DIR_MAX + 0,5 à direita) o alvo atual vale — antes o Varrer o descartava por
                // passar de DIR_MAX e jogava o carro de volta para cima da pessoa (simulado: batia a 19 km/h)
                if ((c > ESQ_MAX || c < -DIR_MAX) && !(i == 1 && travado && emergencia)) continue;
                // 29/10 T30 (CPU): o candidato 0 é Bloqueio(ini, fim, 0f, 0.3f) — exatamente o b0 de cima, no mesmo quadro, sem nada mudar
                // entre as duas (física, travadosPerto e o carro são os mesmos). Reaproveita o resultado e o obstaculoCarro que ele achou;
                // era metade dos OverlapBox do Varrer no carro em fluxo livre (Deep Profile: Ocupado 600 chamadas/quadro).
                float b; if (i == 0) { b = b0; if (obsB0 != null) obstaculoCarro = obsB0; } else b = Bloqueio(ini, fim, c, 0.3f);
                bool jaNaManobra = Mathf.Abs(desvio) > 1f && Mathf.Sign(desvio) == Mathf.Sign(c) && Mathf.Abs(c) >= Mathf.Abs(desvio) - 0.3f;   // começou: termina
                bool vem = b == float.MaxValue && !jaNaManobra && Conflito(c, ateConf);
                if (vem && cEspera == 0f) cEspera = Mathf.Abs(c - desvio);
                bool livre = b == float.MaxValue && !vem && (Mathf.Abs(c - desvio) < 0.3f || !CarroNoTraco(ini, fim, c));
                if (livre) { melhorAlvo = c; melhorB = float.MaxValue; break; }
                if (b != float.MaxValue && b > melhorB && (i <= 1)) { melhorB = b; melhorAlvo = c; }
            }
            // sem caminho livre: fica onde está (na faixa ou no desvio atual) e para antes do que bloqueia
            var travadoNaFrente = obstaculoCarro;
            desvioAlvo = melhorAlvo;
            if (travadoNaFrente != null && Mathf.Abs(alvoAntes) < 0.01f && Mathf.Abs(desvioAlvo) > 0.5f) TrafegoCidade.Contornos++;   // começou a contornar um carro travado
            // esperando a contramão abrir para contornar: para mais atrás, com espaço para esterçar depois (≈ 2,5 m por metro de lado)
            recuoEspera = melhorB == float.MaxValue ? 0f : 2.5f * Mathf.Max(cEspera, 2f);
            if (melhorB == float.MaxValue) bloqueioAbs = float.MaxValue;
            else
            {
                float b = Bloqueio(ini, fim, desvioAlvo, 0.3f);
                bloqueioAbs = b == float.MaxValue ? float.MaxValue : sAbs + (b - s);
            }
            if (!emergencia) latMax = 1.3f;
        }

        /// <summary>
        /// Quem vem pela outra faixa (contramão ou mesmo sentido) no trecho que o desvio ocupa fora da minha faixa, até "ate":
        /// a contramão precisa estar longe o bastante para eu passar o obstáculo e voltar antes de ela chegar.
        /// </summary>
        bool Conflito(float alvo, float ate)
        {
            if (Mathf.Abs(alvo) < 0.6f) return false;
            var esq = -direitaV;
            float lo = alvo > 0f ? 1.0f : alvo - meiaLargura - 0.6f, hi = alvo > 0f ? alvo + meiaLargura + 0.6f : -1.0f;
            float distPassar = ate - s + meioComprimento + 4f;
            // tempo para passar: andando, pela velocidade de contorno; parado, arrancando (d = a·t²/2) até V_CONTORNO
            float vc = Mathf.Min(v, V_CONTORNO);
            float tPassar = vc > 2f ? distPassar / vc : Mathf.Sqrt(2f * distPassar / TrafegoCidade.ALong) + 0.5f;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this) continue;
                var d = o.pos - pos; d.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Vector3.Dot(d, esq) + desvio;
                if (fr < -40f || fr > distPassar + 80f) continue;
                if (la + o.meiaLargura < lo || la - o.meiaLargura > hi) continue;
                float sentido = Vector3.Dot(o.frenteV, frenteV);
                // 11/10/2026: a contramão PARADA (esperando eu terminar a manobra) não impede — se estiver no caminho, CarroNoTraco/Bate
                // seguram; antes um esperava o outro para sempre (ônibus meio na contramão, 216 s parado)
                if (sentido < -0.3f && o.v < 0.5f) continue;
                if (sentido < -0.3f)
                {
                    // paciência (11/10/2026): esperando há mais de 8 s, vai quando quem vem consegue frear com folga antes do ponto da
                    // manobra (como na rua: o outro reduz e deixa) — a previsão de cruzamento dele cede a vez a quem já está nela
                    if (parado > 8f) { if (fr > -(meioComprimento + o.meioComprimento) && fr < distPassar + o.v * o.v / (2f * TrafegoCidade.AFreio) + 8f) return true; continue; }
                    if (fr > -(meioComprimento + o.meioComprimento) && fr - o.v * tPassar < distPassar + o.meioComprimento + 6f) return true;
                }
                else if (sentido > 0.3f)
                {
                    if (o.v < 0.5f) continue;     // 11/10/2026: parado na outra faixa (fila de sinal) não vem — se estiver no caminho, CarroNoTraco segura
                    if (fr > -(meioComprimento + o.meioComprimento + 2f + o.v * 1.5f) && fr < distPassar) return true;
                }
                else if (Mathf.Abs(fr) < 25f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ pedestres e jogador

        static readonly Dictionary<int, NavegacaoNpc> navPorColisor = new Dictionary<int, NavegacaoNpc>();
        /// <summary>11/11/2026: o dono do colisor está esperando na beira da pista ou atravessando (NavegacaoNpc.NaTravessia)?</summary>
        static bool PedestreNaTravessia(Collider k)
        {
            int id = k.GetInstanceID();
            if (!navPorColisor.TryGetValue(id, out var n)) { if (navPorColisor.Count > 4000) navPorColisor.Clear(); n = k.GetComponentInParent<NavegacaoNpc>(); navPorColisor[id] = n; }
            return n != null && n.NaTravessia;
        }

        static Vector3 VelocidadeDe(Collider k)
        {
            // 11/11/2026 (item 8): o colisor do morador é do corpo (ossos com Rigidbody cinemático, velocidade 0): o agente fica no
            // pai. Antes o motorista via todo pedestre como PARADO — quem atravessava andando "não cruzava" o caminho e era atropelado
            var ag = k.GetComponentInParent<NavMeshAgent>();
            if (ag != null && ag.enabled && ag.isOnNavMesh && ag.velocity.sqrMagnitude > 0.0001f) return ag.velocity;
            if (k is CharacterController cc) return cc.velocity;
            return k.attachedRigidbody != null ? k.attachedRigidbody.linearVelocity : Vector3.zero;
        }

        /// <summary>
        /// Pedestres e jogador à frente: onde cada um vai estar (pela velocidade atual) quando o carro chegar. Em rota de colisão, o
        /// motorista só reage depois do tempo de percepção dele (0,7–1,2 s, como gente de verdade); aí freia — normal se dá, de
        /// emergência (ABS ≈ 0,75 g) se não dá — e, se nem assim para a tempo, joga o carro para o lado livre (sem subir na
        /// calçada, olhando a contramão). Quem pula na frente de um carro rápido pode ser atingido, como na rua.
        /// Devolve o limite de velocidade.
        /// </summary>
        float Gente()
        {
            float frenagem = v * v / (2f * TrafegoCidade.AFreio);
            float alcance = Mathf.Max(14f, frenagem + meioComprimento + 12f);
            var esq = -direitaV;
            int n = Physics.OverlapSphereNonAlloc(pos + frenteV * (alcance * 0.5f), alcance * 0.5f + 4f, bufGente, MascaraGente, QueryTriggerInteraction.Ignore);
            float lim = float.MaxValue; bool perigo = false; float pior = float.MaxValue, laPior = 0f, frPior = 0f;
            // 20/10 (T8): lado do centro do carro em relação à faixa (o eixo dianteiro tem "desvio", o traseiro o rastro) — o traço do
            // desvio (DesvioEm) é medido na faixa; a pessoa, a partir do centro do carro
            float cOff = 0.5f * (desvio + DesvioNoRastro(sAbs - meioEntreEixos));
            gentePerto = false;
            for (int i = 0; i < n; i++)
            {
                var k = bufGente[i];
                if (!(k is CharacterController) && k.GetComponent<CharacterController>() == null && k.attachedRigidbody == null) continue;
                if (k.GetComponentInParent<Motorista>() != null) continue;                 // motorista sentado num carro
                var d = k.transform.position - pos; d.y = 0f;
                var vp = VelocidadeDe(k); vp.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Vector3.Dot(d, esq);
                // T8: alguém a poucos metros do corpo do carro → o Andar confere o passo contra a pessoa (TocaGente)
                if (Mathf.Abs(fr) < meioComprimento + 3f + v * 0.3f && Mathf.Abs(la) < meiaLargura + 3f) gentePerto = true;
                if (fr < -meioComprimento) continue;                                   // já ficou para trás
                const float raio = 0.35f;
                float meia = meiaLargura + raio + 0.4f;                                // folga de quem dirige com cuidado
                float vf = Vector3.Dot(vp, frenteV), vl = Vector3.Dot(vp, esq);
                float vRel = Mathf.Max(0.5f, v - vf);
                float tCheg = Mathf.Max(0f, (fr - meioComprimento - raio) / vRel);
                float laF = la + vl * Mathf.Min(tCheg, 4f);                            // de lado, quando o carro chegar
                // onde o carro vai estar de lado QUANDO A FRENTE CHEGAR À PESSOA (traço do desvio em curso, DesvioEm). 20/10 (T8): antes
                // valia o alvo final do desvio — o carro achava que já passava ao lado e seguia a 4 m/s por dentro da pessoa (empurrava)
                // (atrás do eixo dianteiro: o traço por onde ele já passou — o traseiro segue o mesmo rastro)
                float frE = Mathf.Min(fr, v * tCheg + meioComprimento + raio);       // onde a frente encontra a pessoa (quem vem contra encurta)
                float laCarro = (frE > meioEntreEixos ? DesvioEm(s + frE, desvioAlvo) : DesvioNoRastro(sAbs + frE)) - cOff, laAgora = desvio - cOff;
                bool parada = vp.sqrMagnitude < 0.35f * 0.35f;
                // 11/11/2026 (item 8): pedestre na beira da pista ou atravessando, perto do caminho do carro: dá passagem se consegue parar
                // com freada tranquila (a mesma conta que o pedestre faz antes de ir — NavegacaoNpc.CarroPodeCeder); para ~3 m antes
                if (fr > meioComprimento && fr < 45f && Mathf.Abs(la - laAgora) < meiaLargura + 4.5f && PedestreNaTravessia(k)
                    && NavegacaoNpc.CarroPodeCeder(v, fr - meioComprimento))
                    lim = Mathf.Min(lim, Mathf.Sqrt(2f * NavegacaoNpc.FREIO_CEDER * Mathf.Max(0f, fr - meioComprimento - 3f)));
                bool cruza = Mathf.Abs(laF - laCarro) < meia || (fr > meioEntreEixos && Mathf.Abs(la - laAgora) < meia && fr < meioComprimento + raio + 1.5f);
                // quem atravessa: se no tempo de chegar ele já passou do corredor, não é perigo
                if (!cruza)
                {
                    // contornando/desviando com gente ao lado do traço: passa devagar (parada ≈ 15 km/h; andando ≈ 25 km/h)
                    if ((Mathf.Abs(desvioAlvo) > 0.3f || Mathf.Abs(desvio) > 0.3f) && Mathf.Abs(laF - laCarro) < meia + 1.2f && fr < 30f)
                        lim = Mathf.Min(lim, parada ? 4f : V_CONTORNO);
                    continue;
                }
                perigo = true;
                float gap = fr - meioComprimento - raio - 1.0f;                        // para 1 m antes
                if (gap < pior) { pior = gap; laPior = laF; frPior = frE; }
            }
            if (!perigo)
            {
                gapGente = float.MaxValue;
                if (Time.time - ultimoPerigo > 1f) perigoDesde = -1f;
                if (emergencia && sAbs >= travaAte) emergencia = false;
                return lim;
            }
            ultimoPerigo = Time.time; gapGente = pior;
            if (perigoDesde < 0f) perigoDesde = Time.time;
            // percebeu o perigo agora: ainda não reagiu (o pé só sai do acelerador depois do tempo de reação)
            if (Time.time - perigoDesde < tReacao && pior > 0.5f) return lim;
            lim = Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, pior));
            // 20/10 (T8, pedido do Eduardo): não para com a freada NORMAL (v²/2·gap > AFreio) → desvia, se houver para onde (pista dos
            // dois lados do traço, sem subir na calçada, sem contramão vindo) E se o traço já tirar o carro da pessoa quando a frente
            // chegar nela; senão freia de emergência (ABS) e — rápido demais e perto demais — bate. Antes só desviava quando nem o ABS
            // parava (e conferia só o alvo final, não o traço): devagar o carro vinha freando até encostar e empurrava a pessoa.
            float precisa = pior > 0.05f ? v * v / (2f * pior) : float.MaxValue;
            if (precisa > TrafegoCidade.AFreio && v > 2f && !emergencia)
            {
                float meia = meiaLargura + 0.35f + 0.5f;
                float melhor = float.NaN;
                float laPiorFaixa = laPior + cOff;                                   // lado da pessoa medido na faixa
                // lado oposto ao da pessoa primeiro
                float sinal = laPiorFaixa - desvio >= 0f ? -1f : 1f;
                float latAntes = latMax;
                for (int t = 0; t < 2 && float.IsNaN(melhor); t++, sinal = -sinal)
                    for (float off = 0.5f; off <= 3.5f; off += 0.5f)
                    {
                        float alvoOff = desvio + sinal * off;
                        if (Mathf.Abs(alvoOff - laPiorFaixa) < meia) continue;
                        if (alvoOff > ESQ_MAX || alvoOff < -DIR_MAX - 0.5f) continue;
                        latMax = 3.0f;                                                 // esterço brusco
                        // o traço já está ao lado da pessoa quando a frente chega nela?
                        if (Mathf.Abs(DesvioEm(s + frPior, alvoOff) - laPiorFaixa) < meia) { latMax = latAntes; continue; }
                        float fimD = s + frPior + meioComprimento + 2f;
                        if (Bloqueio(s + meioEntreEixos + 0.5f, fimD, alvoOff, 0.2f) != float.MaxValue || Conflito(alvoOff, fimD)) { latMax = latAntes; continue; }
                        melhor = alvoOff; break;
                    }
                if (!float.IsNaN(melhor))
                {
                    desvioAlvo = melhor; emergencia = true; travaAte = sAbs + frPior + meioComprimento * 2f;
                    proxVarredura = Time.time + 0.5f;
                }
            }
            return lim;
        }

        // ------------------------------------------------------------------ andar sem nunca entrar em outro carro

        /// <summary>Quanto dois retângulos (planta dos carros) se sobrepõem: a menor sobreposição entre os 4 eixos (≤ 0 = separados).</summary>
        /// <summary>23/11/2026 (P06 v3): folga de segurança (m) somada à meia-largura e ao meio-comprimento de cada carro na trava carro x carro.</summary>
        const float FOLGA_LADO = 0.15f, FOLGA_PONTA = 0.3f;
        static float Sobrepoe(Vector2 ca, Vector2 fa, float wa, float la, Vector2 cb, Vector2 fb, float wb, float lb)
        {
            var ra = new Vector2(fa.y, -fa.x); var rb = new Vector2(fb.y, -fb.x); var d = cb - ca;
            float Eixo(Vector2 u) => wa * Mathf.Abs(Vector2.Dot(ra, u)) + la * Mathf.Abs(Vector2.Dot(fa, u)) + wb * Mathf.Abs(Vector2.Dot(rb, u)) + lb * Mathf.Abs(Vector2.Dot(fb, u)) - Mathf.Abs(Vector2.Dot(d, u));
            return Mathf.Min(Mathf.Min(Eixo(fa), Eixo(ra)), Mathf.Min(Eixo(fb), Eixo(rb)));
        }

        /// <summary>Andar ds pela faixa faria o carro entrar (mais) em outro carro do trânsito?</summary>
        bool Bate(float ds, float desvioNovo, bool sempre = false)
        {
            barrado = null;
            var c0 = new Vector2(pos.x, pos.z); var f0 = new Vector2(frenteV.x, frenteV.z).normalized;
            var p1 = Ponto(s + ds); var e1 = Esquerda(s + ds) * desvioNovo;
            var c1 = new Vector2(p1.x + e1.x, p1.z + e1.z);
            var df = Ponto(s + ds + 1f) - Ponto(s + ds - 1f); var f1 = new Vector2(df.x, df.z); f1 = f1.sqrMagnitude > 1e-6f ? f1.normalized : f0;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this || (o.pos - pos).sqrMagnitude > 14f * 14f) continue;
                var co = new Vector2(o.pos.x, o.pos.z); var fo = new Vector2(o.frenteV.x, o.frenteV.z).normalized;
                // 23/11/2026 (P06 v3): com folga de segurança (FOLGA_LADO/FOLGA_PONTA) — nunca encosta no colisor do outro
                float antes = Sobrepoe(c0, f0, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);
                float depois = Sobrepoe(c1, f1, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);
                if (depois <= 0.02f || depois <= antes + 1e-4f) continue;
                // na vista da câmera nunca entra mais no outro (presos um no outro, quem cede dá ré — Re); fora da vista, regra original
                // 23/11/2026 (P06): sólido em todo lugar — antes, fora da vista, "regra original" (entrava no outro)
                barrado = o; return true;
            }
            return false;
        }

        /// <summary>
        /// O corpo do carro (o BoxCollider dele: da altura do para-choque, 35 cm, até o teto — a guia da calçada fica abaixo), deslocado
        /// por "passo", entraria mais em algo parado (carro estacionado, muro, poste, bike largada)? Mede a penetração antes e depois.
        /// </summary>
        bool BateParado(Vector3 passo)
        {
            if (bc == null) { bc = GetComponent<BoxCollider>(); if (bc == null) return false; }
            var rot = transform.rotation; var p0 = transform.position; var p1 = p0 + passo;
            var meia = Vector3.Scale(bc.size * 0.5f, transform.lossyScale);
            int n = Physics.OverlapBoxNonAlloc(p1 + rot * Vector3.Scale(bc.center, transform.lossyScale), meia, bufObst, rot, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var k = bufObst[i];
                if (k == bc || k.transform.IsChildOf(transform)) continue;
                var rb = k.attachedRigidbody; if (rb != null && rb.GetComponent<Motorista>() != null) continue;   // trânsito: Bate()
                var bike = k.GetComponentInParent<Bicicleta>(); if (bike != null && bike.Montada) continue;
                if (DoMapa(k)) continue;
                if (v > 2f && PipaVerse.GTA4.Quebravel.TentarDerrubar(k, frenteV * v, dinGTA != null ? dinGTA.ficha.massa : 1200f, gameObject)) continue;   // GTA4 VEI-19: cavalete/lixeira: derruba e segue
                if (!Physics.ComputePenetration(bc, p1, rot, k, k.transform.position, k.transform.rotation, out _, out var d1) || d1 < 0.01f) continue;
                Physics.ComputePenetration(bc, p0, rot, k, k.transform.position, k.transform.rotation, out _, out var d0);
                if (d1 > d0 + 1e-4f) return true;
            }
            return false;
        }

        /// <summary>
        /// Trajetórias que se cruzam (conversões, entradas na mesma faixa, cruzamento sem semáforo): onde vou estar nos próximos metros
        /// (pela minha faixa) bate onde o outro vai estar no mesmo instante (pela faixa dele, na velocidade dele)? Então freia para
        /// parar antes do ponto de conflito. Devolve o limite de velocidade.
        /// </summary>
        float Cruzamento(out Motorista quem)
        {
            quem = null;
            float alcance = Mathf.Max(6f, v * v / (2f * TrafegoCidade.AFreio) + meioComprimento + 3f);
            float lim = float.MaxValue;
            foreach (var o in viz)
            {
                if (o == this || o.plano.Count == 0 || (o.pos - pos).sqrMagnitude > (alcance + 25f) * (alcance + 25f)) continue;
                if (Ignora(o) || o.Travado) continue;   // 15/10/2026: passe do ciclo; travado é obstáculo (Varrer contorna, Bate segura)
                var d = o.pos - pos; d.y = 0f;
                if (Vector3.Dot(d, frenteV) < -meioComprimento) continue;                                   // atrás de mim: ele que cuide
                if (parado > 3f && o.parado > 3f && GetInstanceID() > o.GetInstanceID() && d.sqrMagnitude < 144f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) continue;   // desempate (ver Update)
                for (float dd = 1.5f; dd <= alcance; dd += 1.5f)
                {
                    float tt = v > 1f ? dd / v : Mathf.Sqrt(2f * dd / TrafegoCidade.ALong);
                    var pm = PontoD(s + dd, desvio); var fm3 = Ponto(s + dd + 1f) - Ponto(s + dd - 1f);
                    float so = o.s + o.v * Mathf.Min(tt, 4f);
                    var po = o.PontoD(so, o.desvio); var fo3 = o.Ponto(so + 1f) - o.Ponto(so - 1f);
                    var fm = new Vector2(fm3.x, fm3.z); var fo = new Vector2(fo3.x, fo3.z);
                    if (fm.sqrMagnitude < 1e-6f || fo.sqrMagnitude < 1e-6f) continue;
                    if (Sobrepoe(new Vector2(pm.x, pm.z), fm.normalized, meiaLargura + 0.25f, meioComprimento + 0.5f, new Vector2(po.x, po.z), fo.normalized, o.meiaLargura, o.meioComprimento) > 0f)
                    {
                        // 09/10/2026 (Eduardo: "todos os carros estão parados"): os dois cediam a vez um ao outro e ninguém andava. Só cede
                        // quem chega DEPOIS ao ponto de encontro (o outro está mais perto dele); empate: o de id menor
                        var dpo = pm - o.pos; dpo.y = 0f; float dOutro = dpo.magnitude;
                        bool euPrimeiro = dd < dOutro - 0.5f || (Mathf.Abs(dd - dOutro) <= 0.5f && GetInstanceID() > o.GetInstanceID());
                        if (euPrimeiro) break;
                        float x2 = Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, dd - 1.5f));
                        if (x2 < lim) { lim = x2; quem = o; }
                        break;
                    }
                }
            }
            return lim;
        }

        /// <summary>
        /// Ré (09/10/2026): parado há mais de 4 s cara a cara com outro carro parado (trajetórias que se cruzam) e sendo o que cede (id
        /// menor), ou parado colado demais num obstáculo que dá para contornar se recuar — recua até 3 m devagar, se atrás estiver livre.
        /// </summary>
        void Re(float dt)
        {
            if (re > 0f)
            {
                re -= dt;
                if (TrasLivre(0.5f) && !BateParado(-frenteV * (1.0f * dt)) && !Bate(-1.0f * dt, desvio, true)) { s -= 1.0f * dt; sAbs -= 1.0f * dt; } else re = 0f;   // ré também nunca entra em outro carro
                v = 0f;
                return;
            }
            if (parado < 4f || Time.time < proxRe) return;
            bool cede = false;
            foreach (var o in viz)
            {
                if (o == this || o.parado < 3f || GetInstanceID() > o.GetInstanceID()) continue;
                if ((o.pos - pos).sqrMagnitude < 9f * 9f && Vector3.Dot(o.frenteV, frenteV) < 0.7f) { cede = true; break; }
            }
            // 10/10/2026: presos um no outro (cada um barrado pelo outro): o de id menor recua 2 m para abrir espaço
            if (barrado != null && barrado.parado > 2f && (barrado.barrado == this || barrado.v < 0.2f) && GetInstanceID() < barrado.GetInstanceID()) cede = true;
            if (barrado != null && barrado.barrado == this && parado > 8f) cede = true;     // o outro não conseguiu recuar: recuo eu
            // 11/10/2026: parado mais perto do obstáculo do que precisa para esterçar e sair (ao lado livre, mas sem espaço): recua
            bool coladoNoObstaculo = bloqueioAbs < float.MaxValue && bloqueioAbs - sAbs - meioComprimento < Mathf.Max(2.5f, 1.5f + recuoEspera);
            if ((cede || coladoNoObstaculo) && TrasLivre(0.8f)) { re = 3f; proxRe = Time.time + 12f; }
        }

        Renderer rendVis;
        /// <summary>Alguma câmera está vendo o carro?</summary>
        bool Visivel()
        {
            if (rendVis == null) { foreach (var r in GetComponentsInChildren<Renderer>()) if (rendVis == null || r.bounds.size.sqrMagnitude > rendVis.bounds.size.sqrMagnitude) rendVis = r; }
            if (rendVis == null || (pos - TrafegoCidade.Olho).sqrMagnitude > 120f * 120f) return false;
            return GeometryUtility.TestPlanesAABB(TrafegoCidade.PlanosCamera, rendVis.bounds);
        }

        bool TrasLivre(float folga)
        {
            foreach (var o in viz)
            {
                if (o == this) continue;
                var d = o.pos - pos; d.y = 0f;
                float fr = Vector3.Dot(d, frenteV), la = Mathf.Abs(Vector3.Dot(d, direitaV));
                if (fr < 0f && -fr < meioComprimento + o.meioComprimento + folga && la < meiaLargura + o.meiaLargura + 0.3f) return false;
            }
            // gente ou objeto logo atrás
            var c = pos - frenteV * (meioComprimento + folga * 0.5f) + Vector3.up * (BASE_CAIXA + ALT_CAIXA / 2f);
            return !Physics.CheckBox(c, new Vector3(meiaLargura, ALT_CAIXA / 2f, folga * 0.5f), transform.rotation, MascaraGente, QueryTriggerInteraction.Ignore);
        }

        void Andar(float dt, bool longe)
        {
            parado = v < 0.2f ? parado + dt : 0f;
            float ds = v * dt;
            // de lado só andando para a frente (o carro não anda de lado parado)
            float latV = Mathf.Min(latMax, 0.4f * Mathf.Max(v, 0f));
            float desvioNovo = Mathf.MoveTowards(desvio, desvioAlvo, latV * dt);
            // 09/10/2026 (Eduardo: "os carros tem que ser sólidos, tá parecendo carro fantasma"): nunca entra em nada — outro carro do
            // trânsito, carro estacionado, muro, poste. Se o passo entraria, o carro para ali (bateu), em todos os carros, perto ou longe
            if ((ds > 0f || desvioNovo != desvio) && (Bate(ds, desvioNovo) || BateParado(frenteV * ds + direitaV * -(desvioNovo - desvio))))
            {
                MotivoParada = barrado != null ? Motivo.Bate : Motivo.Obstaculo; EsperaPor = barrado;   // 15/10: preso no corpo de alguém/algo
                if (v > 3f) { var dn = GetComponent<PipaVerse.GTA4.DanoVeiculo>(); if (dn != null) dn.RegistrarImpacto(pos + frenteV * meioComprimento + Vector3.up * 0.5f, -frenteV * v, barrado != null ? barrado.gameObject : null); }   // GTA4 VEI-11
                v = 0f; ds = 0f; desvioNovo = desvio;
            }
            // 20/10/2026 (T8): o passo nunca entra numa pessoa. Rápido: atropela agora (corpo físico) e freia; devagar: para encostado.
            if (gentePerto && !longe && ds > 0f && TocaGente(frenteV * ds + direitaV * -(desvioNovo - desvio), out var pessoaG, out var pontoG))
            {
                bool fisico = v >= V_ATROPELA && Atropelar(pessoaG, pontoG);
                if (fisico) freiaAte = Time.time + 2f;
                else { v = 0f; ds = 0f; desvioNovo = desvio; ParadasPorGente++; MotivoParada = Motivo.Gente; EsperaPor = null; }
            }
            // 10/10/2026: confere a pose REAL depois do passo (na curva o carro gira um pouco atrasado e a previsão de Bate errava alguns cm
            // por quadro — um Fusca entrou 0,6 m num Chevette em 10 s). Se entrou mais em algum carro, desfaz o passo
            float sA = s, sAbsA = sAbs, desvioA = desvio; var tpA = transform.position; var trA = transform.rotation; var posA = pos; var fA = frenteV; var dA = direitaV;
            float antes = PiorContato(out _);   // 23/11/2026 (P06): a conferência da pose real vale também longe/fora da vista
            s += ds; sAbs += ds;
            desvio = desvioNovo;
            Posicionar(false);
            if ((ds != 0f || desvio != desvioA) && PiorContato(out var com) > Mathf.Max(0.02f, antes + 1e-3f))
            {
                s = sA; sAbs = sAbsA; desvio = desvioA; transform.SetPositionAndRotation(tpA, trA); pos = posA; frenteV = fA; direitaV = dA;
                v = 0f; barrado = com;
                MotivoParada = Motivo.Bate; EsperaPor = com;
            }
            if (rastro.Count == 0 || sAbs + meioEntreEixos - rastro[rastro.Count - 1].x > 0.25f || Mathf.Abs(desvio - rastro[rastro.Count - 1].y) > 0.05f)
                rastro.Add(new Vector2(sAbs + meioEntreEixos, desvio));
            while (rastro.Count > 2 && rastro[1].x < sAbs - meioEntreEixos - 1f) rastro.RemoveAt(0);
            while (plano.Count > 1 && s > plano[0].L) { s -= plano[0].L; plano.RemoveAt(0); }
            if (plano.Count == 1 && s > plano[0].L) s = plano[0].L;
        }

        /// <summary>
        /// 20/10/2026 (T8): o corpo do carro (BoxCollider), deslocado por "passo", entraria (mais) numa pessoa (camadas Moradores/Jogador)?
        /// Pessoa = cilindro vertical pelos bounds do colisor dela; conta no referencial do carro (um OverlapBox só com as camadas de
        /// gente, e só quando o Gente() viu alguém a poucos metros).
        /// </summary>
        bool TocaGente(Vector3 passo, out GameObject pessoa, out Vector3 ponto)
        {
            pessoa = null; ponto = pos;
            if (bc == null) { bc = GetComponent<BoxCollider>(); if (bc == null) return false; }
            if (atrop == null && Time.time >= proxAtrop) { atrop = GetComponent<PipaVerse.GTA4.AtropelamentoTrafego>(); proxAtrop = Time.time + 1f; }
            var t = transform; var rot = t.rotation;
            var meia = Vector3.Scale(bc.size * 0.5f, t.lossyScale); meia = new Vector3(Mathf.Abs(meia.x), Mathf.Abs(meia.y), Mathf.Abs(meia.z));
            var c0 = t.position + rot * Vector3.Scale(bc.center, t.lossyScale); var c1 = c0 + passo;
            int n = Physics.OverlapBoxNonAlloc(c1, meia + new Vector3(0.6f, 0.3f, 0.6f), bufObst, rot, MascaraGente, QueryTriggerInteraction.Ignore);
            var inv = Quaternion.Inverse(rot);
            float melhor = 0f;
            for (int i = 0; i < n; i++)
            {
                var k = bufObst[i];
                if (k.transform.IsChildOf(t)) continue;
                if (!(k is CharacterController) && k.attachedRigidbody == null) continue;
                if (k.GetComponentInParent<Motorista>() != null) continue;
                var b = k.bounds; float r = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z), 0.15f, 0.5f);
                float p1 = PenGente(inv * (b.center - c1), meia, r, b.extents.y); if (p1 <= 0.005f) continue;
                float p0 = PenGente(inv * (b.center - c0), meia, r, b.extents.y); if (p1 <= p0 + 1e-4f) continue;   // o passo não entra mais nela
                var g = k.attachedRigidbody != null ? k.attachedRigidbody.gameObject : k.gameObject;
                var pontoK = b.center;
                // 28/10/2026 (Eduardo: "quando um carro passa perto do avatar ele já colide e derruba"): a cápsula (raio 0,32 m) é
                // mais larga que o corpo — ela só separa os candidatos; o contato vale no corpo de verdade (ContatoCorpo)
                var dono = PipaVerse.GTA4.GatilhosCorpo.ResolverPessoa(g, b.center);
                int ne = PipaVerse.GTA4.ContatoCorpo.Esferas(dono != null ? dono : g, escC, escR, escB);
                if (ne > 0)
                {
                    p1 = -1f; p0 = -1f;
                    for (int e = 0; e < ne; e++)
                    {
                        // 29/10/2026 (T29): rápido, o braço que raspa não atropela (o AtropelamentoTrafego dá o empurrão do raspão);
                        // devagar o braço conta (o carro para encostado em vez de passar por dentro da mão)
                        if (escB[e] && v >= V_ATROPELA) continue;
                        // 29/10 (T29): rápido, só atropela quem a LATARIA alcança (a caixa tem cantos retos; o bico é arredondado)
                        if (v >= V_ATROPELA && atrop != null && !atrop.ToqueReal(escC[e], escR[e], passo)) continue;
                        float q1 = PipaVerse.GTA4.ContatoCorpo.Penetracao(inv * (escC[e] - c1), meia, escR[e]);
                        if (q1 > p1) { p1 = q1; pontoK = escC[e]; }
                        p0 = Mathf.Max(p0, PipaVerse.GTA4.ContatoCorpo.Penetracao(inv * (escC[e] - c0), meia, escR[e]));
                    }
                    if (p1 <= 0.005f || p1 <= p0 + 1e-4f) continue;
                }
                if (p1 > melhor) { melhor = p1; pessoa = g; ponto = pontoK; }
            }
            return pessoa != null;
        }

        /// <summary>Penetração (m) de um cilindro vertical (centro l no referencial da caixa, raio r, meia altura h) na caixa de meias medidas m.</summary>
        static float PenGente(Vector3 l, Vector3 m, float r, float h)
        {
            if (Mathf.Abs(l.y) > m.y + h) return -1f;                                    // acima/abaixo do carro
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - m.x), dz = Mathf.Max(0f, Mathf.Abs(l.z) - m.z);
            float fora = Mathf.Sqrt(dx * dx + dz * dz);
            if (fora > 0f) return r - fora;
            return r + Mathf.Min(m.x - Mathf.Abs(l.x), m.z - Mathf.Abs(l.z));               // centro dentro da caixa
        }

        /// <summary>T8: atropelamento disparado pelo passo do carro (o mesmo caminho do AtropelamentoTrafego: corpo físico + evento).</summary>
        bool Atropelar(GameObject g, Vector3 ponto)
        {
            var pessoa = PipaVerse.GTA4.GatilhosCorpo.ResolverPessoa(g, ponto); if (pessoa == null) pessoa = g;
            int id = pessoa.GetInstanceID();
            if (atropeladoEm.TryGetValue(id, out var t0) && Time.time - t0 < 2f) return true;   // já foi atingida (o corpo cuida)
            var V = frenteV * v;
            if (!PipaVerse.GTA4.GatilhosCorpo.Atropelar(pessoa, gameObject, ponto - Vector3.up * 0.5f, V)) return false;
            atropeladoEm[id] = Time.time; AtropelamentosPasso++;
            PipaVerse.GTA4.RegistroAtropelamento.PassoContato = Time.fixedTime; PipaVerse.GTA4.RegistroAtropelamento.QuadroContato = Time.frameCount;
            PipaVerse.GTA4.RegistroAtropelamento.VelocidadeCarro = v; PipaVerse.GTA4.RegistroAtropelamento.Pessoa = pessoa; PipaVerse.GTA4.RegistroAtropelamento.Carro = gameObject;
            PipaVerse.GTA4.EventosUrbanos.Anunciar(PipaVerse.GTA4.TipoEvento.Atropelamento, ponto, gameObject, pessoa);
            var dn = GetComponent<PipaVerse.GTA4.DanoVeiculo>(); if (dn != null) dn.RegistrarImpacto(ponto, -frenteV * Mathf.Min(v * 0.2f, 3f), pessoa);
            return true;
        }

        /// <summary>Maior sobreposição (planta, m) da pose atual com um carro do trânsito com que a trava vale (ver Bate).</summary>
        float PiorContato(out Motorista com)
        {
            com = null; float pior = 0f;
            var c0 = new Vector2(pos.x, pos.z); var f0 = new Vector2(frenteV.x, frenteV.z).normalized;
            rede.Vizinhos(pos, vizA);
            foreach (var o in vizA)
            {
                if (o == this || (o.pos - pos).sqrMagnitude > 14f * 14f) continue;
                var co = new Vector2(o.pos.x, o.pos.z); var fo = new Vector2(o.frenteV.x, o.frenteV.z).normalized;
                float sob = Sobrepoe(c0, f0, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);   // P06 v3
                if (sob <= pior) continue;
                pior = sob; com = o;   // 23/11/2026 (P06): vale fora da vista também
            }
            return pior;
        }

        /// <summary>Desvio que o eixo dianteiro tinha ao passar pela distância x (o traseiro passa pelo mesmo traço).</summary>
        float DesvioNoRastro(float x)
        {
            if (rastro.Count == 0) return desvio;
            if (x <= rastro[0].x) return rastro[0].y;
            for (int i = 1; i < rastro.Count; i++)
                if (x <= rastro[i].x) return Mathf.Lerp(rastro[i - 1].y, rastro[i].y, (x - rastro[i - 1].x) / Mathf.Max(1e-4f, rastro[i].x - rastro[i - 1].x));
            return rastro[rastro.Count - 1].y;
        }

        /// <summary>
        /// Limite de velocidade pelas regras do próximo fim de faixa: semáforo, PARE, preferência na rotatória e (15/10/2026, GTA IV)
        /// "não bloquear o cruzamento": mesmo no verde/liberado, só passa da linha se <see cref="TrafegoCidade.CaixaLivre"/> (espaço do
        /// outro lado para o carro inteiro e nenhum fluxo que cruza com o meu dentro do cruzamento). Perto da linha, decidido passar, o carro
        /// se compromete com a conversão (reserva) e não reavalia — quem já não consegue parar também passa (como no amarelo).
        /// </summary>
        float Regras(float olhar, out Motivo mot, out Motorista quem)
        {
            mot = Motivo.Regra; quem = null;
            float acum = -s;
            for (int i = 0; i < plano.Count; i++)
            {
                var t = plano[i]; acum += t.L;
                if (t.conexao) continue;
                float d = acum - meioComprimento - 0.5f;                 // da frente do carro até a linha de retenção
                if (d < -1f) continue;
                if (d > olhar + 25f) break;
                var con = i + 1 < plano.Count && plano[i + 1].conexao ? plano[i + 1] : null;
                if (con != null && con == conCompromisso) return float.MaxValue;   // já decidiu entrar
                float naLinhaLim = Mathf.Sqrt(2f * TrafegoCidade.AFreio * Mathf.Max(0f, d));
                bool podeParar = d > v * v / (2f * TrafegoCidade.AEmerg) + 0.3f;
                if (t.grupo >= 0 && Semaforos.Instancia != null)
                {
                    var cor = Semaforos.Instancia.Estado(t.noFim, t.grupo);
                    bool passa = cor == Semaforos.Cor.Verde || (cor == Semaforos.Cor.Amarelo && d < v * v / (2f * TrafegoCidade.AFreio) * 0.9f);
                    if (!passa) { segurandoCaixa = false; return naLinhaLim; }
                    return Passar(con, d, podeParar, naLinhaLim, ref mot, ref quem);
                }
                if (t.pare || t.preferencia)
                {
                    if (noLiberado == t.noFim) return Passar(con, d, podeParar, naLinhaLim, ref mot, ref quem);
                    bool naLinha = d < 1.5f;
                    var entrada = t.p[t.p.Length - 1];
                    bool caixaOk = rede.CaixaLivre(con, this, out var qPare);
                    if (naLinha && (t.preferencia || parado > 1.0f) && Livre(t.noFim, t.preferencia, entrada) && caixaOk) { noLiberado = t.noFim; return Passar(con, d, podeParar, naLinhaLim, ref mot, ref quem); }
                    if (t.preferencia && d < 12f && Livre(t.noFim, true, entrada) && caixaOk) { noLiberado = t.noFim; return Passar(con, d, podeParar, naLinhaLim, ref mot, ref quem); }   // rotatória vazia: entra sem parar
                    if (!caixaOk && naLinha) { mot = Motivo.Caixa; quem = qPare; }
                    return naLinhaLim;
                }
                return Passar(con, d, podeParar, naLinhaLim, ref mot, ref quem);
            }
            return float.MaxValue;
        }

        /// <summary>Liberado pela regra: confere a caixa do cruzamento (não bloquear) e, perto da linha, se compromete com a conversão.</summary>
        float Passar(TrafegoCidade.Trecho con, float d, bool podeParar, float naLinhaLim, ref Motivo mot, ref Motorista quem)
        {
            if (con == null) return float.MaxValue;
            if (podeParar && !rede.CaixaLivre(con, this, out var q))
            {
                if (!segurandoCaixa) { segurandoCaixa = true; TrafegoCidade.CaixaSegurou++; }
                mot = Motivo.Caixa; quem = q;
                return naLinhaLim;
            }
            segurandoCaixa = false;
            if (d < 3f + 0.6f * v || !podeParar) conCompromisso = con;
            return float.MaxValue;
        }

        /// <summary>Cruzamento livre: nenhum outro veículo dentro dele nem chegando pela preferencial a menos de 25 m.</summary>
        bool Livre(int no, bool rotatoria, Vector3 entrada)
        {
            if (!rede.nos.TryGetValue(no, out var c)) return true;
            float r = rede.raioNo.TryGetValue(no, out var rr) ? rr + 4f : 14f;
            float alcance = parado > 8f ? 10f : 22f;                                          // paciência: depois de 8 s aceita brecha menor
            rede.Vizinhos(c, vizA);
            foreach (var o in vizA)
            {
                if (o == this) continue;
                var po = o.pos;
                if (rotatoria)
                {
                    // rotatória: quem está no anel chegando perto da minha entrada (até 12 m) tem a preferência
                    var at0 = o.Atual;
                    if (at0 != null && at0.conexao && at0.tipo == "rot" && (po - entrada).sqrMagnitude < 12f * 12f && o.v > 0.5f) return false;
                    if ((po - entrada).sqrMagnitude < 5f * 5f && o.v > 0.3f) return false;
                    continue;
                }
                var d = po - c; d.y = 0f; float dist = d.magnitude;
                if (dist < r && o.v > 0.3f) return false;                                     // alguém atravessando
                var at = o.Atual;
                if (at != null && !at.conexao && at.noFim == no && !at.pare && !at.preferencia && dist < r + alcance && o.v > 1f) return false;   // preferencial chegando
            }
            return true;
        }

        static readonly RaycastHit[] raios = new RaycastHit[8];

        /// <summary>
        /// Piso de verdade sob o ponto da faixa: entre os pisos (normal para cima, sem corpo rígido) a até 0,8 m da altura guardada
        /// na faixa, o MAIS PERTO dela (o mais alto pegava topo de muro/mureta na beira: traseira 1,57 m no ar). Sem piso, a faixa.
        /// </summary>
        static float ChaoReal(Vector3 p)
        {
            // 24/11/2026 (P06, item 9 "física única"): a mesma máscara de chão do mundo (ChaoMundo, P09); regra e raios iguais
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.8f, Vector3.down, raios, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore); ChaoMundo.Raios++;
            float melhor = p.y, dmin = float.MaxValue;
            for (int i = 0; i < n; i++) { var h = raios[i]; if (h.collider.attachedRigidbody != null || h.normal.y < 0.6f) continue; float d = Mathf.Abs(h.point.y - p.y); if (d < dmin) { dmin = d; melhor = h.point.y; } }
            return melhor;
        }

        void Posicionar(bool inicio)
        {
            if (noLiberado >= 0 && plano.Count > 0 && plano[0].conexao == false && plano[0].noFim != noLiberado) noLiberado = -1;
            // 09/10/2026: cada eixo com o próprio desvio lateral — o dianteiro o atual, o traseiro o que o dianteiro tinha quando passou
            // ali (bicicleta): contornando, o carro aponta para onde vai em vez de escorregar de lado
            float offF = desvio, offT = inicio ? desvio : DesvioNoRastro(sAbs - meioEntreEixos);
            var tras = PontoD(s - meioEntreEixos, offT); var frente = PontoD(s + meioEntreEixos, offF);
            // 08/10/2026 ("nada pode entrar no chão"): a altura guardada nos pontos da faixa (medida uma vez, interpolada entre pontos
            // esparsos) errava em rampa, viaduto e passagem por baixo — rodas até 52 cm dentro do chão ou 62 cm no ar. Agora cada eixo
            // pisa o chão de verdade embaixo dele (raio curto a partir de 1 m acima da faixa: não pega o tabuleiro de um viaduto acima)
            tras.y = ChaoReal(tras); frente.y = ChaoReal(frente);
            var dir = frente - tras; if (dir.sqrMagnitude < 1e-6f) return;
            var pos = (frente + tras) / 2f + Vector3.up * alturaRoda;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.SetPositionAndRotation(pos, inicio ? rot : Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-Time.deltaTime * 20f)));
            this.pos = pos; frenteV = transform.forward; direitaV = transform.right;
        }
    }
}
