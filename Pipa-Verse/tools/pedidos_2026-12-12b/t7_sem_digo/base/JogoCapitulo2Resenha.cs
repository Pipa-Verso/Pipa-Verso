using System.Collections;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Resenha do Capítulo 2 e gancho (Bíblia Mestra P1; roteiro APROVADO pelo Eduardo em 18/10/2026): na laje da casa do Digo
    /// (G125, sobe pela escada de mão da frente) os três comem (lanche aprovado no Blender: engradado, guaraná, copos, saco de pão
    /// — Cenario/Cap2/Resenha_Lanche.glb) e consertam o papel rasgado da primeira pipa (segurar E, remendo de seda como na 2.1).
    /// O Digo propõe montar uma equipe e a Bia recusa. Ao descer, o cartaz do Campeonato da Vila do Alto (Cartaz_Campeonato.glb,
    /// aprovado) no muro da frente da G125: a câmera mostra o cartaz e o capítulo termina. O cartaz fica no muro dali em diante.
    /// Os dois objetos estão na cena (Bairro_Vila/Cap2_Resenha_Lanche e Cap2_Cartaz_Campeonato) desligados; o roteiro liga.
    /// </summary>
    public partial class Jogo
    {
        GameObject pipaResenha;

        void RegistrarEventosResenha()
        {
            var ev = historia.eventos;
            ev["subir_laje"] = (p, ok) => StartCoroutine(SubirLaje(ok));
            ev["lanche"] = (p, ok) => StartCoroutine(Lanche(ok));
            ev["conserto_laje"] = (p, ok) => StartCoroutine(ConsertoLaje(ok));
            ev["cartaz"] = (p, ok) => StartCoroutine(VerCartaz(ok));
            historia.AoReiniciarMissao += LimparResenha;
            historia.AoConcluirCapitulo += cap =>
            {
                if (cap != "cap02") return;
                LimparResenha();
                ObjetoVila("Cap2_Cartaz_Campeonato", true);   // o cartaz continua no muro
            };
            StartCoroutine(CartazNoLugar());
        }

        void LimparResenha()
        {
            if (pipaResenha != null) Destroy(pipaResenha);
            pipaResenha = null;
            if (caixoteLaje != null) Destroy(caixoteLaje);          // 30/10: o caixote do conserto sai junto com a pipa da laje
            ObjetoVila("Cap2_Resenha_Lanche", false);
            if (cameraClose != null) cameraClose.alvo = null;
        }

        /// <summary>Liga/desliga um objeto do Bairro_Vila (os da história ficam desligados na cena: GameObject.Find não os acha).</summary>
        /// <para>06/11/2026 (agente WW, cidade por partes): o objeto pode estar numa célula (cena de setor) que ainda não chegou ou já
        /// saiu. O estado pedido fica guardado e é aplicado quando o objeto chega (<see cref="Mundo.ObjetosSetor"/>, prefixo "Cap2_");
        /// devolve null enquanto ele não está carregado (quem usa o objeto — a câmera do cartaz — só pede com o jogador ao lado dele).</para>
        static GameObject ObjetoVila(string nome, bool ligar)
        {
            estadoVila[nome] = ligar;
            ObservarCap2();
            var raiz = GameObject.Find("ReeloCityBairros");
            var t = raiz != null ? raiz.transform.Find("Bairro_Vila/" + nome) : null;
            if (t == null) t = Mundo.ObjetosSetor.Achar(nome);
            if (t == null)
            {
                if (!Mundo.ObjetosSetor.ComSetores) Debug.LogWarning("[Cap2] falta Bairro_Vila/" + nome + " na cena");
                else Debug.Log($"[Cap2] {nome} ainda não chegou com a célula: fica {(ligar ? "ligado" : "desligado")} quando chegar");
                return null;
            }
            if (t.gameObject.activeSelf != ligar) t.gameObject.SetActive(ligar);
            return t.gameObject;
        }

        /// <summary>06/11/2026 (agente WW): estado pedido pelo roteiro para cada objeto Cap2_ (aplicado quando a célula traz o objeto).</summary>
        static readonly System.Collections.Generic.Dictionary<string, bool> estadoVila = new System.Collections.Generic.Dictionary<string, bool>();
        static bool observandoCap2;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarCap2() { estadoVila.Clear(); observandoCap2 = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SoltarCap2AoSair() => CargaCidade.AoSair("Cap2.ObjetoVila", () => estadoVila.Clear());
        static void ObservarCap2()
        {
            if (observandoCap2) return;
            observandoCap2 = true;
            Mundo.ObjetosSetor.Observar(null, "Cap2_", t =>
            {
                if (t != null && estadoVila.TryGetValue(t.name, out var l) && t.gameObject.activeSelf != l) t.gameObject.SetActive(l);
            });
        }

        /// <summary>Jogo carregado depois do gancho: o cartaz já está colado no muro.</summary>
        IEnumerator CartazNoLugar()
        {
            yield return new WaitForSeconds(3f);
            var c = estado?.campanha;
            if (c != null && (c.capitulosConcluidos.Contains("cap02") || c.missao == "2.R")) ObjetoVila("Cap2_Cartaz_Campeonato", true);
        }

        void PorNoPonto(PersonagemMovel m, Vector3 p)
        {
            if (m == null) return;
            m.Parar();
            if (m.agente != null && m.agente.isOnNavMesh) m.agente.Warp(p); else m.transform.position = p;
        }

        // ---------------------------------------------------------------- até a frente da G125 e a escada
        IEnumerator SubirLaje(System.Action ok)
        {
            ObjetoVila("Cap2_Resenha_Lanche", true);
            ObjetoVila("Cap2_Cartaz_Campeonato", true);   // do alto não se vê o muro da frente; quem desce encontra o cartaz
            if (bia == null) BiaPerto();   // jogo retomado já na resenha: a Bia ainda não existe
            bool fim = false;
            StartCoroutine(SeguirDigo(P("laje_digo_escada"), "Vá com o Digo até a casa dele", () => fim = true));
            while (!fim) yield return null;
            hud.Objetivo("Suba na laje do Digo pela escada da frente", true);
            // o Digo e a Bia sobem enquanto o jogador está de frente para a parede, na escada (não há como vê-los "teleportar")
            bool subiram = false;
            float lim = 240f;
            while (lim > 0f)
            {
                lim -= Time.deltaTime;
                if (!subiram && jogador.Posicao.y > 2.0f)
                {
                    subiram = true;
                    PorNoPonto(missao.digo, P("laje_digo_digo"));
                    PorNoPonto(bia, P("laje_digo_bia"));
                }
                if (jogador.Posicao.y > 5.3f && Vector3.Distance(jogador.Posicao, P("laje_digo_lanche")) < 5f) break;
                yield return null;
            }
            if (!subiram) { PorNoPonto(missao.digo, P("laje_digo_digo")); PorNoPonto(bia, P("laje_digo_bia")); }
            if (jogador.Posicao.y < 5.3f) jogador.Teleportar(P("laje_digo_jogador"));   // não achou a escada em 4 min
            missao.digo?.OlharPara(jogador.Posicao); bia?.OlharPara(jogador.Posicao);
            hud.Objetivo("", false);
            ok();
        }

        // ---------------------------------------------------------------- o lanche
        IEnumerator Lanche(System.Action ok)
        {
            hud.Objetivo("Pegue um pão e um copo de guaraná", true);
            yield return Apertar(P("laje_digo_lanche") + Vector3.up * 0.35f, "pegar um pão e um copo de guaraná");
            hud.Toast("Pão francês e guaraná na laje.", "bom", 2.5f);
            hud.Objetivo("", false);
            yield return new WaitForSeconds(1.0f);
            ok();
        }

        // ---------------------------------------------------------------- o conserto do papel rasgado (no chão da laje)
        IEnumerator ConsertoLaje(System.Action ok)
        {
            if (pipaResenha != null) Destroy(pipaResenha);
            pipaResenha = PipaRealDoJogador(false);
            var ponto = P("laje_digo_pipa");
            if (pipaResenha != null)
            {
                // sem a rabiola (deitada ela ficaria fora do chão); deitada de frente para cima, bico para o fundo da laje (−Z)
                foreach (var r in pipaResenha.GetComponentsInChildren<MeshFilter>(true))
                    if (r.sharedMesh != null && r.transform != pipaResenha.transform && r.GetComponent<Renderer>().bounds.min.y < pipaResenha.transform.position.y - 0.4f)
                        r.gameObject.SetActive(false);
                pipaResenha.transform.SetPositionAndRotation(ponto, Quaternion.LookRotation(Vector3.up, Vector3.back));
                // apoiada no ponto mais baixo: nada entra no piso da laje
                float menor = float.MaxValue;
                foreach (var r in pipaResenha.GetComponentsInChildren<Renderer>()) menor = Mathf.Min(menor, r.bounds.min.y);
                if (menor < float.MaxValue) pipaResenha.transform.position += Vector3.up * (ponto.y + 0.003f - menor);
            }
            // o rasgo (da queda no amistoso, ou da linha que relou): dentro do papel, num dos gomos de baixo, longe das varetas
            var local = PontoNoPapel(pipaResenha);
            if (pipaResenha != null) RasgoNoPapel(pipaResenha.transform, local + new Vector3(0f, 0f, 0.002f), 14f);
            // 28/10 (T15, decisão do Eduardo 22/10): de cócoras o piso não fica no alcance — a pipa vai para um caixote igual ao
            // engradado da oficina, embaixo do rasgo, e o conserto é feito nela (as animações da laje começam com a pipa no caixote)
            float topoCaixote = CaixoteNaLaje(pipaResenha, local, ponto.y);
            var meio = ponto + Vector3.up * (topoCaixote - ponto.y + 0.05f);
            hud.Objetivo("Conserte o papel rasgado da sua pipa", true);
            yield return Segurar(meio, "passar cola em volta do rasgo", 1.4f);
            // 30/10 (T15 ponto 4): o remendo é colado com a pipa no MESMO caixote da cola (a pipa e o caixote ficam onde estão)
            yield return Segurar(meio, "colar o remendo de papel de seda", 1.8f, null, pipaResenha != null ? pipaResenha.transform : null);
            if (pipaResenha != null && !trabalhoDeixouRemendo) RemendoSeda(pipaResenha.transform, local + new Vector3(0f, 0f, 0.004f), 20f);   // 6° fora do rasgo: fica torto
            hud.Objetivo("", false);
            yield return new WaitForSeconds(0.6f);
            ok();
        }

        /// <summary>Um ponto do papel (local da pipa, frente = +Z): metade do caminho entre o centro e a ponta esquerda, um pouco abaixo
        /// do centro — gomo de baixo, longe do cruzamento das varetas e da borda.</summary>
        static Vector3 PontoNoPapel(GameObject pipa)
        {
            if (pipa == null) return Vector3.zero;
            var t = pipa.transform; bool tem = false; var b = new Bounds();
            foreach (var r in pipa.GetComponentsInChildren<Renderer>())
            {
                var c = r.bounds.center; var e = r.bounds.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = t.InverseTransformPoint(c + Vector3.Scale(e, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1)));
                    if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p);
                }
            }
            return new Vector3(b.center.x - 0.22f * b.extents.x, b.center.y - 0.18f * b.extents.y, 0f);
        }

        /// <summary>Rasgo no papel de seda: fenda escura irregular de 10 cm (o chão aparece por ela), presa à pipa.</summary>
        static void RasgoNoPapel(Transform pai, Vector3 local, float giroZ)
        {
            var m = new Mesh { name = "rasgo" };
            const int N = 14; var vs = new Vector3[2 * (N + 1)]; var tr = new int[6 * N];
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N, x = (u - 0.5f) * 0.10f;
                float abre = 0.0045f * Mathf.Sin(u * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(i * 2.7f));   // fecha nas pontas, borda rasgada
                float dz = 0.002f * Mathf.Sin(i * 1.9f);
                vs[2 * i] = new Vector3(x, dz + abre, 0f); vs[2 * i + 1] = new Vector3(x, dz - abre, 0f);
            }
            for (int i = 0; i < N; i++) { int a = 2 * i; tr[6 * i] = a; tr[6 * i + 1] = a + 2; tr[6 * i + 2] = a + 1; tr[6 * i + 3] = a + 1; tr[6 * i + 4] = a + 2; tr[6 * i + 5] = a + 3; }
            m.vertices = vs; m.triangles = tr; m.RecalculateNormals(); m.RecalculateBounds();
            var g = new GameObject("Rasgo", typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(pai, false); g.transform.localPosition = local; g.transform.localRotation = Quaternion.Euler(0f, 0f, giroZ);
            var e = pai.lossyScale; g.transform.localScale = new Vector3(1f / Mathf.Max(1e-4f, e.x), 1f / Mathf.Max(1e-4f, e.y), 1f / Mathf.Max(1e-4f, e.z));
            g.GetComponent<MeshFilter>().sharedMesh = m;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetColor("_BaseColor", new Color(0.10f, 0.08f, 0.06f));
            mat.SetFloat("_Cull", 0f); g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ---------------------------------------------------------------- gancho: o cartaz no muro da frente
        IEnumerator VerCartaz(System.Action ok)
        {
            ObjetoVila("Cap2_Cartaz_Campeonato", true);
            hud.Objetivo("Desça da laje", true);
            var cartaz = P("cartaz_campeonato");
            while (!(jogador.Posicao.y < 1.5f && Vector3.Distance(jogador.Posicao, cartaz) < 9f)) yield return null;
            // o Digo e a Bia descem também (fora da vista: o jogador está de costas para a laje, na rua)
            PorNoPonto(missao.digo, NoNavMesh(P("cartaz_ver") + new Vector3(1.2f, 0f, 0.3f), 2f));
            PorNoPonto(bia, NoNavMesh(P("cartaz_ver") + new Vector3(-1.4f, 0f, 0.5f), 2f));
            hud.Objetivo("", false);
            // a câmera mostra o cartaz inteiro (A2: 42 × 59 cm) de frente, um pouco de cima, a 1,2 m
            if (cameraClose == null) { cameraClose = gameObject.AddComponent<CameraClose>(); cameraClose.pausa = () => dialogo.Ativo; }
            var meio = cartaz + new Vector3(0f, 0.297f, 0f);
            var cobj = ObjetoVila("Cap2_Cartaz_Campeonato", true);
            cameraClose.alvo = cobj != null ? cobj.transform : null;
            cameraClose.olharPara = meio;
            cameraClose.de = meio + new Vector3(0.15f, 0.08f, 1.25f);
            hud.Toast("Um cartaz novo no muro...", "neutro", 3f);
            yield return new WaitForSeconds(4.5f);
            cameraClose.alvo = null;
            missao.digo?.OlharPara(cartaz); bia?.OlharPara(cartaz);
            ok();
        }
    }
}
