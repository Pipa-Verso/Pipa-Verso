using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// CAPÍTULO 2 · A NOSSA PRIMEIRA (Bíblia Mestra P1, 17/10/2026). Roteiro em Resources/Historia/capitulos/cap02.json; aqui ficam as
    /// jogadas próprias que o motor chama como "evento":
    ///  2.1 Material emprestado — o dia seguinte, a Bia (ficha Resources/GeniesNpcs/hist_bia) chega na oficina do quintal do Digo
    ///  e o conserto da pipa rasgada da encomenda (pipa realista rasgada em cima do engradado de madeira): passar cola, pegar o
    ///  papel de seda, colar o remendo e amarrar a linha solta, cada passo segurando E. O remendo fica um pouco torto (a Bíblia:
    ///  "pequenas imperfeições permanecem").
    /// </summary>
    public partial class Jogo
    {
        PersonagemMovel bia;
        /// <summary>Teste por gancho (tools/ue/rs/hist_c2_teste.cs): conta como E segurado no conserto.</summary>
        public static bool SegurarTeste;
        GameObject pipaConserto, remendo;
        readonly List<Interativo> interativosCap2 = new List<Interativo>();

        /// <summary>Chamado no fim de RegistrarEventosCapitulo1.</summary>
        void RegistrarEventosCapitulo2()
        {
            var ev = historia.eventos;
            ev["dia_seguinte"] = (p, ok) => StartCoroutine(DiaSeguinte(ok));
            ev["bia_chega"] = (p, ok) => StartCoroutine(BiaChega(ok));
            ev["bia_perto"] = (p, ok) => { BiaPerto(); ok(); };
            ev["conserto"] = (p, ok) => StartCoroutine(Conserto(ok));
            historia.AoConcluirCapitulo += cap =>
            {
                if (cap == "cap02") { hud.Toast("Capítulo 2 concluído · A nossa primeira", "bom", 4f); hud.Objetivo(""); }
            };
            historia.AoReiniciarMissao += LimparCap2;
            // fim de cada missão do capítulo: aviso na tela (a próxima missão ainda não existe ou começa em outro lugar)
            historia.AoConcluirMissao += mid =>
            {
                if (mid == "2.1") hud.Toast("Missão concluída · Material emprestado", "bom", 4f);
            };
            RegistrarEventosConstrucao();   // missão 2.2 (JogoCapitulo2Construcao.cs)
            RegistrarEventosAssinatura();   // missão 2.3 (JogoCapitulo2Assinatura.cs)
            RegistrarEventosCorre();        // missão 2.4 (JogoCapitulo2Corre.cs)
            RegistrarEventosDesafio();      // missão 2.5 (JogoCapitulo2Desafio.cs)
            RegistrarEventosResenha();      // resenha 2.R + gancho do cartaz (JogoCapitulo2Resenha.cs)
            LigarMarcadoresMissao();        // marcadores de missão no mapa, estilo GTA (JogoMarcadores.cs): Cap. 1 e Cap. 2 pelo começo, Cap. 3 por missão
        }

        void LimparCap2()
        {
            foreach (var i in interativosCap2) if (i != null) Destroy(i.gameObject);
            interativosCap2.Clear();
            if (trabalhoAtual != null) TrabalhoTerminar(trabalhoAtual);   // T15: missão reiniciada no meio de uma animação de trabalho
            LimparLargados();
            if (pipaConserto != null) Destroy(pipaConserto);
            if (bia != null) Destroy(bia.gameObject);
            bia = null; pipaConserto = null; remendo = null;
        }

        /// <summary>"No dia seguinte": cartão na tela (o relógio do jogo não pula — a hora é a do jogador).</summary>
        IEnumerator DiaSeguinte(System.Action ok)
        {
            // 20/10/2026: na 2.1 o aviso vira a cutscene 21a (manhã na Vila + o Digo de olho nas varetas); a 2.2 continua com o aviso
            if (estado.campanha.Escolha("cap2_conserto") != "feito" && !CutsceneIntroVista("21a"))
            {
                yield return EsperarCutsceneIntro("21a");
                if (CutsceneIntroVista("21a")) { ok(); yield break; }
            }
            hud.Toast("No dia seguinte...", "neutro", 3f);
            yield return new WaitForSeconds(1.5f);
            ok();
        }

        // ---------------------------------------------------------------- Bia
        /// <summary>Monta a Bia pela ficha aprovada (rosto cartoon, roupa, cabelo) com as animações do jogador.</summary>
        PersonagemMovel CriarBia(Vector3 pos)
        {
            var velho = GameObject.Find("Bia"); if (velho != null) Destroy(velho);
            var ficha = Resources.Load<TextAsset>("GeniesNpcs/hist_bia");
            if (ficha == null) { Debug.LogError("[Cap2] falta Resources/GeniesNpcs/hist_bia"); return null; }
            var g = AvatarProprio.MontadorAvatar.Montar(ficha.text, "Bia", null, false);
            if (g == null) return null;
            g.layer = Tri.CamadaMoradores;
            g.transform.position = pos;
            var vis = Resources.Load<TextAsset>("GeniesNpcs/hist_bia_visual");
            if (vis != null) Avatares.NpcsGenies.AplicarVisual(g.transform, g.GetComponentInChildren<Animator>(), JsonUtility.FromJson<Avatares.NpcsGenies.Visual>(vis.text));
            var pj = jogador.GetComponent<Personagem>();
            var pers = g.AddComponent<Personagem>();
            if (pj != null) pers.Reconfigurar(pj.clipes, pj.metaJson, "idle_peso");
            var m = g.AddComponent<PersonagemMovel>();
            m.Configurar();
            return m;
        }

        IEnumerator BiaChega(System.Action ok)
        {
            // 20/10/2026: cutscene 21b (a Bia vindo pela rua e ouvindo o barulho no quintal) no lugar do aviso
            bool viuVideo = false;
            if (!CutsceneIntroVista("21b")) { yield return EsperarCutsceneIntro("21b"); viuVideo = CutsceneIntroVista("21b"); }
            var destino = NoNavMesh(P("oficina_bia"), 3f);
            bia = CriarBia(NoNavMesh(P("bia_vem"), 6f));
            if (bia == null) { ok(); yield break; }
            bool chegou = false;
            bia.Ir(destino, 2.6f, () => chegou = true);
            if (!viuVideo) hud.Toast("Alguém está vindo...", "neutro", 2f);
            float limite = 25f;
            while (!chegou && limite > 0f) { limite -= Time.deltaTime; yield return null; }
            if (!chegou && bia.agente != null && bia.agente.isOnNavMesh) bia.agente.Warp(destino);
            bia.Parar();
            BiaPerto();
            StartCoroutine(Olhares());
            var d = missao.digo; if (d != null) d.OlharPara(bia.transform.position);
            yield return new WaitForSeconds(0.3f);
            ok();
        }

        /// <summary>Bia na oficina olhando o jogador (retomar a missão no meio recria a Bia).</summary>
        void BiaPerto()
        {
            if (bia == null) { bia = CriarBia(NoNavMesh(P("oficina_bia"), 3f)); if (bia != null) StartCoroutine(Olhares()); }
            if (bia == null) return;
            if (Vector3.Distance(bia.transform.position, P("oficina_bia")) > 4f)
            {
                var alvo = NoNavMesh(P("oficina_bia"), 3f);
                if (bia.agente != null && bia.agente.isOnNavMesh) bia.agente.Warp(alvo); else bia.transform.position = alvo;
            }
            bia.OlharPara(jogador.Posicao);
        }

        // ---------------------------------------------------------------- conserto da pipa rasgada (2.1)
        /// <summary>Segurar E por <paramref name="segundos"/> perto do ponto (soltar pausa; o progresso fica).</summary>
        IEnumerator Segurar(Vector3 ponto, string rotulo, float segundos, GameObject esconder = null, Transform pai = null)
        {
            bool comecou = false;
            Interativo i = null;
            i = Interativos.Criar("cap2_" + rotulo, ponto, rotulo + " (segure E)", 2.2f, () => comecou = true);
            interativosCap2.Add(i);
            while (!comecou) yield return null;
            // o progresso aparece no próprio aviso "E ..." embaixo da tela (o jogador está olhando para lá)
            i.aoInteragir = null;
            var anim = TrabalhoComecar(rotulo, esconder, pai);                 // 21/10 (T15): animação feita à mão no Blender
            if (anim != null) segundos = Mathf.Max(segundos, anim.duracao);     // a barra enche junto com o trabalho de verdade
            float t = 0f;
            while (t < segundos)
            {
                bool perto = Vector3.Distance(jogador.Posicao, ponto) < 2.6f;
                if ((perto && entrada.Tecla(UnityEngine.InputSystem.Key.E)) || SegurarTeste) t += Time.deltaTime;
                int pc = Mathf.RoundToInt(100f * t / segundos);
                i.rotulo = $"{rotulo}  {Barra(pc)}  {pc}%  (segure E)";
                TrabalhoQuadro(anim, t / segundos, Time.deltaTime);             // soltou o E: a animação para no quadro
                yield return null;
            }
            TrabalhoTerminar(anim);
            if (i != null) { interativosCap2.Remove(i); Destroy(i.gameObject); }
            hud.Objetivo("", false);
        }

        static string Barra(int pc)
        {
            int n = Mathf.Clamp(pc / 10, 0, 10);
            return new string('■', n) + new string('□', 10 - n);
        }

        /// <summary>true enquanto o roteiro escolhe para onde a Bia e o Digo olham (2.4: os três olhando a pipa no céu).</summary>
        bool olharesDoRoteiro;

        /// <summary>Durante a 2.1: a Bia olha para o jogador e o Digo olha para quem está falando (Bia ou jogador).</summary>
        IEnumerator Olhares()
        {
            while (bia != null)
            {
                if (olharesDoRoteiro) { yield return new WaitForSeconds(0.3f); continue; }
                var d = missao.digo;
                if (!bia.Andando) bia.OlharPara(jogador.Posicao);
                // travaAnim = o roteiro está animando o Digo (o tropeço da 2.4): girar o corpo aqui desviaria a corrida
                if (d != null && !d.Andando && !d.travaAnim && d.gameObject.activeInHierarchy)
                    d.OlharPara(dialogo.Ativo && FalaAtual() == "Bia" ? bia.transform.position : jogador.Posicao);
                yield return new WaitForSeconds(0.3f);
            }
        }
        string FalaAtual() { var b = dialogo.GetType().GetField("quemEl", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var t = b?.GetValue(dialogo) as UnityEngine.UI.Text; return t != null ? t.text : ""; }

        /// <summary>Apertar E uma vez no ponto.</summary>
        IEnumerator Apertar(Vector3 ponto, string rotulo)
        {
            bool feito = false;
            var i = Interativos.Criar("cap2_" + rotulo, ponto, rotulo, 2.2f, () => feito = true);
            interativosCap2.Add(i);
            while (!feito) yield return null;
            interativosCap2.Remove(i); Destroy(i.gameObject);
        }

        IEnumerator Conserto(System.Action ok)
        {
            // a pipa rasgada da encomenda deitada em cima do engradado de madeira (o tampo da bancada está tomado de ferramentas)
            if (pipaConserto != null) Destroy(pipaConserto);
            pipaConserto = PipaRealista.Rasgada();
            if (pipaConserto != null)
            {
                // sem a rabiola (deitada ela ficaria 2 m no ar); bico para o fundo da oficina (+Z), frente para cima
                foreach (var r in pipaConserto.GetComponentsInChildren<MeshFilter>(true))
                    if (r.sharedMesh != null && r.sharedMesh.bounds.min.y < -0.5f) r.gameObject.SetActive(false);
                var apoio = P("oficina_conserto");
                pipaConserto.transform.SetPositionAndRotation(apoio + new Vector3(0f, 0.004f, -0.31f),
                    Quaternion.LookRotation(Vector3.up, Vector3.forward));   // pontas de cima e de baixo apoiadas nas bordas do caixote
            }
            var meio = P("oficina_conserto") + Vector3.up * 0.05f;
            hud.Objetivo("Conserte a pipa da encomenda", true);
            yield return Segurar(meio, "passar a cola na lateral da parte rasgada", 1.6f);
            yield return Falar(F("Bia", "Pouca cola. Se encharcar, o papel enruga todo."));   // (proposta)
            yield return Apertar(P("oficina_seda"), "pegar um pedaço de papel de seda");
            yield return Falar(F("Bia", "Esse branco serve. Corta um pouco maior que o rasgo."));   // (proposta)
            yield return Segurar(meio, "colar o remendo", 2.0f, null, pipaConserto != null ? pipaConserto.transform : null);
            if (!trabalhoDeixouRemendo) ColocarRemendo();          // sem a animação, o remendo do jogo como antes
            yield return Falar(F("Bia", "Alisa do meio pra fora... Isso."));   // (proposta)
            yield return Segurar(meio, "amarrar a linha solta na ponta da vareta", 1.6f, null, pipaConserto != null ? pipaConserto.transform : null);
            hud.Objetivo("", false);
            ok();
        }

        /// <summary>Remendo de papel de seda branco por cima do rasgo, um pouco torto (imperfeição que fica).</summary>
        void ColocarRemendo()
        {
            if (pipaConserto == null) return;
            if (remendo != null) Destroy(remendo);
            // no modelo da pipa: frente = +Z (lado do cabresto); o remendo 1,5 mm na frente do papel, girado 7° (ficou torto)
            // ao longo do rasgo principal (29° no Blender, espelhado no Unity), 6° fora do alinhamento: ficou torto; dentro da borda da pipa
            remendo = RemendoSeda(pipaConserto.transform, new Vector3(-0.075f, 0.24f, 0.004f), -23f);   // normal +Z = frente do papel
        }

        /// <summary>Remendo de papel de seda branco (13 × 6,5 cm, bordas cortadas à mão) preso em <paramref name="pai"/>.</summary>
        GameObject RemendoSeda(Transform pai, Vector3 local, float giroZ)
        {
            // o rasgo fica no quadrante de baixo da pipa: centro (0,10; 0,25) no Blender; o Unity espelha o X do glTF → x = −0,10
            var m = new Mesh { name = "remendo_seda" };
            const int N = 6; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int a = 0; a <= N; a++)
                for (int b = 0; b <= N; b++)
                {
                    float u = a / (float)N, v = b / (float)N;
                    // papel cortado à mão: bordas levemente irregulares
                    float bx = (u - 0.5f) * 0.13f + (b == 0 || b == N ? 0.003f * Mathf.Sin(a * 2.1f) : 0f);
                    float by = (v - 0.5f) * 0.065f + (a == 0 || a == N ? 0.003f * Mathf.Sin(b * 1.7f) : 0f);
                    vs.Add(new Vector3(bx, by, 0f)); uv.Add(new Vector2(0.55f + u * 0.25f, 0.30f + v * 0.18f));
                }
            for (int a = 0; a < N; a++)
                for (int b = 0; b < N; b++)
                {
                    int i0 = a * (N + 1) + b, i1 = i0 + N + 1;
                    tr.AddRange(new[] { i0, i1, i0 + 1, i0 + 1, i1, i1 + 1 });
                }
            m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            var g = new GameObject("Remendo", typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(pai, false);
            g.transform.localPosition = local;
            g.transform.localRotation = Quaternion.Euler(0f, 0f, giroZ);
            // tamanho real mesmo dentro de uma pipa em escala (a do jogador tem 0,608)
            var e = pai.lossyScale; g.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, e.x), 1f / Mathf.Max(1e-4f, e.y), 1f / Mathf.Max(1e-4f, e.z));
            g.GetComponent<MeshFilter>().sharedMesh = m;
            g.GetComponent<MeshRenderer>().sharedMaterial = PipaRealista.Seda(new Color(0.96f, 0.96f, 0.94f));
            return g;
        }

        // diálogo como corrotina
        static Dialogo.Fala F(string quem, string texto) => Dialogo.F(quem, texto);
        IEnumerator Falar(params Dialogo.Fala[] falas)
        {
            bool fim = false;
            dialogo.Falar(() => fim = true, falas);
            while (!fim) yield return null;
        }
    }
}
