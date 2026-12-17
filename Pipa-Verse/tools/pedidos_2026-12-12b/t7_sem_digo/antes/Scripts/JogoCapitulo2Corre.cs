using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Missão 2.4 "Corre!" (Bíblia Mestra P1, Capítulo 2; roteiro APROVADO pelo Eduardo em 17/10/2026, tropeço = animação nova do Digo):
    /// na Pracinha da Vila, o primeiro voo falha (o Digo corre com a pipa, tropeça e culpa o vento; a pipa roda e cai: o cabresto
    /// amarrado na 2.2 está desregulado), a Bia pergunta por que ela rodou e ajusta o nó do cabresto, a segunda cai na calmaria
    /// (faltou recolher linha) e a terceira pega o vento: a interface some por alguns segundos, o Digo fica em silêncio e depois
    /// diz "Aí. Agora voltou." As falhas são roteirizadas (parâmetros da pipa e do vento); na terceira a pipa é ajudada a ficar no ar.
    /// </summary>
    public partial class Jogo
    {
        GameObject pipaNaMaoDigo, pipaAjuste;
        /// <summary>Teste por gancho: pula a espera do F nas tentativas 2 e 3 (o gancho solta a pipa como o F faz).</summary>
        public static bool LancarTeste;
        /// <summary>04/12/2026: velocidade (m/s) da corrida curta do Digo no lance sem o clipe do tropeço (era o 4,5 escrito no laço).</summary>
        const float VEL_LANCE_DIGO = 4.5f;
        const float SOLTA_NO_QUADRO = 28f / 135f;   // fração do clipe "tropecar" em que o pé engancha (quadro 28 de 135 da digo_tropecar_APROVADA)

        void RegistrarEventosCorre()
        {
            var ev = historia.eventos;
            ev["ir_pracinha"] = (p, ok) => StartCoroutine(IrPracinha(ok));
            ev["tentativa1"] = (p, ok) => StartCoroutine(Tentativa1(ok));
            ev["pergunta_cabresto"] = (p, ok) => StartCoroutine(PerguntaCabresto(ok));
            ev["ajuste_cabresto"] = (p, ok) => StartCoroutine(AjusteCabresto(ok));
            ev["tentativa2"] = (p, ok) => StartCoroutine(Tentativa2(ok));
            ev["tentativa3"] = (p, ok) => StartCoroutine(Tentativa3(ok));
            historia.AoReiniciarMissao += () => { LimparCorre(); };
            historia.AoConcluirMissao += mid =>
            {
                if (mid != "2.4") return;
                pipa.assistActive = false;
                pipa.canBeCut = pipa.canCutLines = true;
                hud.Toast("Missão concluída · Corre!", "bom", 4f);
            };
        }

        void LimparCorre()
        {
            if (pipaNaMaoDigo != null) Destroy(pipaNaMaoDigo);
            if (pipaAjuste != null) Destroy(pipaAjuste);
            olharesDoRoteiro = false;
            MostrarInterface(true);
            pipa.assistActive = false;
            pipa.canBeCut = pipa.canCutLines = true;
            vento.velocidade = ventoNormal > 0f ? ventoNormal : vento.velocidade;
            if (cameraClose != null) cameraClose.alvo = null;
        }

        // ---------------------------------------------------------------- ida até a Pracinha (os três)
        IEnumerator IrPracinha(System.Action ok)
        {
            // na Pracinha tem a molecada empinando: a estreia não vira disputa de corte (a 2.5 é que apresenta o corte)
            pipa.canBeCut = pipa.canCutLines = false;
            OficinaDia2();
            if (pipaBancada != null) Destroy(pipaBancada);
            LimparLargados();                                  // 30/10: tesoura/tubo largados no engradado na 2.3
            var destino = P("pracinha_voo");
            if (bia != null) bia.Ir(NoNavMesh(destino + new Vector3(2.5f, 0f, 1.5f), 4f), 2.8f);
            bool fim = false;
            StartCoroutine(SeguirDigo(destino + new Vector3(-1.5f, 0f, 1.5f), "Vá com o Digo e a Bia até a Pracinha", () => fim = true));
            while (!fim) yield return null;
            if (bia != null && Vector3.Distance(bia.transform.position, destino) > 6f)
            {
                var a = NoNavMesh(destino + new Vector3(2.5f, 0f, 1.5f), 4f);
                if (bia.agente != null && bia.agente.isOnNavMesh) bia.agente.Warp(a); else bia.transform.position = a;
            }
            ok();
        }

        // ---------------------------------------------------------------- 1ª tentativa: o Digo corre, tropeça; a pipa roda e cai
        Vector3 DirVento() { var w = vento.DirecaoBase(); w.y = 0f; return w.sqrMagnitude > 1e-4f ? w.normalized : Vector3.forward; }

        /// <summary>A primeira pipa do jogador em tamanho real (para o Digo carregar e para o ajuste do cabresto).</summary>
        GameObject PipaRealDoJogador(bool montagem)
        {
            string f = Esc("formato"); var cima = DeHex(Esc("cima"), Color.white); var baixo = DeHex(Esc("baixo"), cima);
            var ra = DeHex(Esc("rab_a"), Color.red); var rb = DeHex(Esc("rab_b"), Color.white);
            string modelo = PipaRealista.Modelo(f, Esc("vareta"));
            if (montagem) return PipaRealista.Montagem(modelo, cima, baixo, new[] { ra, rb, ra }, ImperfAtual(), Esc("simbolo"));
            var g = PipaRealista.Construir(cima, baixo, false, null, 1f, modelo, ImperfAtual(), Esc("simbolo"));
            g.transform.localScale = Vector3.one * 0.608f;   // o Corpo tem 1 m na escala de sempre (0,608 m entre as pontas da armação de referência)
            return g;
        }

        Transform OssoMao(Transform dono, string lado) => Osso(dono, lado + "Hand");

        /// <summary>Osso pelo nome, só entre os objetos ativos (ignora o esqueleto antigo desligado dentro do Digo).</summary>
        static Transform Osso(Transform dono, string nome)
        {
            foreach (var t in dono.GetComponentsInChildren<Transform>(false))
                if (t.name == nome || t.name.EndsWith(":" + nome)) return t;
            return null;
        }

        IEnumerator Tentativa1(System.Action ok)
        {
            var d = missao.digo;
            var w = DirVento();
            pipa.canBeCut = pipa.canCutLines = false;
            var lugar = NoNavMesh(P("pracinha_voo"), 4f);
            jogador.Teleportar(lugar);
            jogador.Virar(Tri.YawDe(w));
            empinando = false; pipa.Sumir();
            if (d == null) { ok(); yield break; }
            // o Digo 2 m à frente, de costas para o jogador, virado para onde o vento vai: corre levando a pipa
            var ini = NoNavMesh(lugar + w * 2f, 3f);
            if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(ini); else d.transform.position = ini;
            d.Parar(); d.OlharPara(ini + w);
            if (bia != null) bia.OlharPara(ini);
            hud.Objetivo("Segure a linha: o Digo vai lançar a pipa", true);
            yield return new WaitForSeconds(1.2f);
            // a pipa nas mãos do Digo
            pipaNaMaoDigo = PipaRealDoJogador(false);
            var maoE = OssoMao(d.transform, "Left"); var maoD = OssoMao(d.transform, "Right");
            var dp = d.GetComponent<Personagem>();
            string clipe = dp != null && dp.Tem("tropecar") ? "tropecar" : "correr";
            float dur = clipe == "tropecar" ? dp.Duracao(clipe) : 2.2f;   // sem a animação nova: só uma corrida curta
            d.OlharPara(ini + w);   // os olhares da 2.1 podem tê-lo virado para o jogador durante a espera
            d.travaAnim = true;
            if (d.agente != null && d.agente.isOnNavMesh) d.agente.isStopped = true;
            // 04/12/2026 (ninguém desliza): sem o tropeço, o Digo é levado a VEL_LANCE_DIGO (4,5 m/s) pelo transform com o "correr" a 1× —
            // o pé ia à velocidade natural do correr dele (meta do digo_novo: 1,895 m/s) com o corpo a 4,5: 2,6 m/s de escorregão. Ritmo =
            // 4,5 / 1,895 = 2,37 (acima do teto 2,2 usado na locomoção, mas é o que põe o pé parado no chão; o corpo não muda de velocidade).
            float ritmoLance = 1f;
            if (clipe == "correr" && dp != null) { float nc = dp.VelocidadeNatural("correr") ?? 0f; if (nc > 0.05f) ritmoLance = VEL_LANCE_DIGO / nc; }
            dp?.Tocar(clipe, 0.15f, ritmoLance);
            float t = 0f; bool soltou = false;
            var raiz0 = d.transform.position;
            // o tropeço termina pelo tempo do próprio clipe, antes do fim (folga de 2 quadros do jogo): passando do fim ele volta
            // ao quadro 0 e o quadril (3 m à frente) seria lido de novo na largada
            while (t < dur && (clipe != "tropecar" || dp.Tempo + 2f * Time.deltaTime < dur))
            {
                t += Time.deltaTime;
                if (!soltou && pipaNaMaoDigo != null)
                {
                    // entre as mãos, bico para cima, frente (cabresto) para o jogador
                    var m = maoE != null && maoD != null ? (maoE.position + maoD.position) * 0.5f : d.transform.position + Vector3.up * 1.0f + d.transform.forward * 0.3f;
                    pipaNaMaoDigo.transform.SetPositionAndRotation(m + d.transform.forward * 0.12f + Vector3.up * 0.18f, Quaternion.LookRotation(-d.transform.forward, Vector3.up));
                }
                if (clipe == "correr" && d.agente != null) d.transform.position += w * VEL_LANCE_DIGO * Time.deltaTime;   // sem a animação nova: corre no chão
                if (!soltou && t >= dur * SOLTA_NO_QUADRO)
                {
                    soltou = true;
                    var solta = pipaNaMaoDigo != null ? pipaNaMaoDigo.transform.position : d.transform.position + Vector3.up;
                    if (pipaNaMaoDigo != null) Destroy(pipaNaMaoDigo);
                    // a pipa sai das mãos dele presa na linha do jogador; o cabresto desregulado não deixa ela pegar o vento
                    pipa.Lancar(jogador.PosicaoMao());
                    pipa.position = solta + Vector3.up * 0.6f; pipa.velocity = w * 3f + Vector3.up * 3.5f;
                    pipa.lineLength = Vector3.Distance(pipa.position, jogador.PosicaoMao()) + 0.5f;
                    empinando = true;
                    pipa.stability *= 0.12f; pipa.lift = 0.55f;
                }
                yield return null;
            }
            // o Digo fica onde a animação terminou (o clipe anda de verdade)
            var quadril = Osso(d.transform, "Hips");   // o do esqueleto ativo (o Digo antigo desligado também tem "Hips")
            if (clipe == "tropecar" && quadril != null)
            {
                var fim = quadril.position; fim.y = d.transform.position.y;
                fim = NoNavMesh(fim, 2f);
                if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(fim); else d.transform.position = fim;
            }
            // sem mistura: o último quadro do tropeço tem o quadril 3 m à frente e a raiz acabou de ir para lá
            d.travaAnim = false; dp?.Tocar("idle_peso", clipe == "tropecar" ? 0f : 0.25f);
            // o cabresto desregulado: ela sobe um pouco, roda e despenca (sem sustentação) até o chão
            float limite = 8f, vivo = 0f;
            while (pipa.state != EstadoPipa.Caida && pipa.state != EstadoPipa.Guardada && limite > 0f)
            {
                limite -= Time.deltaTime; vivo += Time.deltaTime;
                if (vivo > 1.2f) { pipa.lift = 0f; pipa.stability = 0.05f; pipa.heading += 9f * Time.deltaTime; }
                if (vivo > 3.5f) pipa.velocity = Vector3.Lerp(pipa.velocity, Vector3.down * 7f + w * 1.5f, 1f - Mathf.Exp(-3f * Time.deltaTime));
                yield return null;
            }
            yield return new WaitForSeconds(1.0f);
            d.OlharPara(jogador.Posicao);
            AplicarPipaEquipada();   // volta os parâmetros normais (a falha foi só desta tentativa)
            hud.Objetivo("", false);
            ok();
        }

        // ---------------------------------------------------------------- a Bia faz o jogador entender
        IEnumerator PerguntaCabresto(System.Action ok)
        {
            while (true)
            {
                int r = -1;
                yield return Perguntar("Por que ela ficou rodando e caiu?", new[] { "O vento tava fraco", "O cabresto tá desregulado", "A rabiola tá curta demais" }, k => r = k);
                if (r == 1) break;
                yield return Falar(r == 0 ? F("Bia", "Vento tinha. Olha as pipas lá em cima. Ela rodou foi no lugar.")   // (proposta)
                                          : F("Bia", "Rabiola segura, mas não faz milagre. Olha o nó do cabresto."));
            }
            ok();
        }

        // ---------------------------------------------------------------- ajuste do nó do cabresto (de perto)
        CameraClose cameraClose;
        IEnumerator AjusteCabresto(System.Action ok)
        {
            empinando = false; pipa.Sumir();
            // a pipa deitada no chão na frente da Bia (o jogador trouxe de volta)
            var b = bia != null ? bia.transform : jogador.transform;
            var chao = NoNavMesh(b.position + b.forward * 1.1f, 2f);   // a rabeira fica uns 40 cm à frente dos pés dela
            if (Physics.Raycast(chao + Vector3.up, Vector3.down, out var h, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) chao = h.point;
            pipaAjuste = PipaRealDoJogador(true);
            if (pipaAjuste != null)
            {
                foreach (Transform p in pipaAjuste.transform) p.gameObject.SetActive(p.name == "Armacao" || p.name == "Papel" || p.name == "Cabresto");
                float alt = AlturaFormato.TryGetValue(PipaRealista.NormalizarFormato(Esc("formato")), out var a) ? a : 0.69f;
                var fr = b.forward; fr.y = 0f; fr.Normalize();
                pipaAjuste.transform.SetPositionAndRotation(chao - fr * (alt * 0.5f), Quaternion.LookRotation(Vector3.up, fr));
                // apoiada no ponto mais baixo (as pontas arqueadas), nada entra no chão
                float menor = float.MaxValue;
                foreach (var r in pipaAjuste.GetComponentsInChildren<Renderer>()) menor = Mathf.Min(menor, r.bounds.min.y);
                if (menor < float.MaxValue) pipaAjuste.transform.position += Vector3.up * (chao.y + 0.003f - menor);
                // câmera de perto: do lado do bico, olhando de volta para a Bia; a pipa no meio da tela e as pernas dela ao fundo
                // (de cima dos pés dela os tênis entravam cortados na borda e o nó mal aparecia)
                if (cameraClose == null) { cameraClose = gameObject.AddComponent<CameraClose>(); cameraClose.pausa = () => dialogo.Ativo; }
                var cab = pipaAjuste.transform.Find("Cabresto");
                var caixa = new Bounds(pipaAjuste.transform.position, Vector3.zero);
                foreach (var r in pipaAjuste.GetComponentsInChildren<Renderer>()) caixa.Encapsulate(r.bounds);
                cameraClose.alvo = pipaAjuste.transform;
                cameraClose.olharPara = caixa.center - fr * 0.05f;
                cameraClose.de = caixa.center + fr * 0.5f + Vector3.up * 0.7f + Vector3.Cross(Vector3.up, fr) * 0.12f;
                yield return new WaitForSeconds(1.0f);
                // o nó do cabresto corre 2,5 cm para o bico (a Bia regula), levantado 1,5 mm (por cima das rugas do papel)
                if (cab != null)
                {
                    var de = cab.localPosition; var para = de + new Vector3(0f, 0.025f, 0.0015f);
                    for (float t = 0f; t < 1.5f; t += Time.deltaTime) { cab.localPosition = Vector3.Lerp(de, para, Mathf.SmoothStep(0f, 1f, t / 1.5f)); yield return null; }
                    cab.localPosition = para;
                }
                yield return new WaitForSeconds(0.8f);
            }
            ok();
        }

        void FimAjuste()
        {
            if (pipaAjuste != null) Destroy(pipaAjuste);
            if (cameraClose != null) cameraClose.alvo = null;
        }

        // ---------------------------------------------------------------- 2ª tentativa: sobe, calmaria, cai
        float ventoNormal;
        IEnumerator EsperarSoltar(string objetivo)
        {
            FimAjuste();
            hud.Objetivo(objetivo, true);
            float t = 0f;
            while (!pipa.Active)
            {
                t += Time.deltaTime;
                if (LancarTeste) { LancarTeste = false; pipa.Lancar(jogador.PosicaoMao()); empinando = true; }
                yield return null;
            }
            hud.Objetivo("", false);
        }

        IEnumerator Tentativa2(System.Action ok)
        {
            yield return EsperarSoltar("Solte a pipa (F)");
            var w = DirVento();
            pipa.assistActive = true; pipa.assistTarget = pipa.Ancora + w * 9f + Vector3.up * 9f;
            float t = 0f;
            while (pipa.AlturaAcimaDaMao() < 6f && t < 8f) { t += Time.deltaTime; pipa.lineLength = Mathf.Min(pipa.lineLength + 2f * Time.deltaTime, 14f); yield return null; }
            // calmaria: o vento cai por uns segundos; ninguém recolheu linha, ela despenca
            ventoNormal = vento.velocidade;
            pipa.assistActive = false;
            vento.velocidade = 0.6f;
            hud.Toast("O vento parou...", "neutro", 2.5f);
            float limite = 7f;
            while (pipa.state != EstadoPipa.Caida && pipa.state != EstadoPipa.Guardada && limite > 0f) { limite -= Time.deltaTime; yield return null; }
            vento.velocidade = ventoNormal;
            yield return new WaitForSeconds(1.0f);
            empinando = false; pipa.Sumir();
            ok();
        }

        // ---------------------------------------------------------------- 3ª tentativa: pega o vento; a interface some
        IEnumerator Tentativa3(System.Action ok)
        {
            yield return EsperarSoltar("Solte a pipa de novo (F)");
            var w = DirVento();
            pipa.assistActive = true;
            float t = 0f, noAr = 0f;
            while (noAr < 3f && t < 25f)
            {
                t += Time.deltaTime;
                pipa.assistTarget = pipa.Ancora + w * 16f + Vector3.up * 15f;
                pipa.lineLength = Mathf.Min(pipa.lineLength + 2.5f * Time.deltaTime, 24f);
                noAr = pipa.AlturaAcimaDaMao() > 10f ? noAr + Time.deltaTime : 0f;
                yield return null;
            }
            // a pipa no céu e os três olhando; o Digo em silêncio
            var d = missao.digo;
            olharesDoRoteiro = true;   // os olhares da 2.1 virariam a Bia e o Digo para o jogador
            MostrarInterface(false);
            for (float s = 0f; s < 6f; s += Time.deltaTime)
            {
                pipa.assistTarget = pipa.Ancora + w * 16f + Vector3.up * 15f;
                if (d != null) d.OlharPara(pipa.position);
                if (bia != null) bia.OlharPara(pipa.position);
                yield return null;
            }
            olharesDoRoteiro = false;
            MostrarInterface(true);
            ok();
        }

        // ---------------------------------------------------------------- interface some/volta
        readonly Dictionary<Canvas, float> alfaAntes = new Dictionary<Canvas, float>();
        /// <summary>Esconde (ou volta) TODA a interface de tela: HUD, GPS, avisos, balões, barra de manobras (CanvasGroup com alfa 0).</summary>
        void MostrarInterface(bool mostrar)
        {
            if (!mostrar)
            {
                alfaAntes.Clear();
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                    var g = c.GetComponent<CanvasGroup>();
                    if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
                    alfaAntes[c] = g.alpha; g.alpha = 0f;
                }
            }
            else
            {
                foreach (var kv in alfaAntes) if (kv.Key != null && kv.Key.GetComponent<CanvasGroup>() is CanvasGroup g) g.alpha = kv.Value;
                alfaAntes.Clear();
            }
        }
    }
}
