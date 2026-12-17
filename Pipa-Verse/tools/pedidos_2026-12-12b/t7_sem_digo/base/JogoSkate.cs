using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Skate do jogador (17/10/2026, Reelo Skate — aprovado pelo Eduardo): igual à bike. Todo jogador tem um skate, que começa
    /// encostado no portão de casa, guarda estampa/cores/peças compradas na loja de skate e, largado pela cidade, pode ser
    /// retirado de graça na Reelo Skate mais perto (sem criar outra cópia). Os skates públicos do mapa continuam onde estão.
    /// </summary>
    public partial class Jogo
    {
        public const string NOME_SKATE_JOGADOR = "Skate_do_jogador";
        Skateboard meuSkate;
        Vector3 ultimaPosSkate;
        static readonly Texture2D[] estampas = new Texture2D[SkateLoja.ESTAMPAS];
        static Texture2D lixaTex;

        /// <summary>Encostado ao lado do portão da garagem, na calçada.</summary>
        static Vector3 SKATE_CASA => PORTAO_CASA_FORA + new Vector3(3.6f, -0.15f, 0.5f);   // 03/11/2026: era 1,6 m — o "subir no skate" roubava o E do portão de casa   // propriedade: a ordem dos estáticos entre arquivos parciais não é garantida

        void CriarMeuSkate()
        {
            var raiz = GameObject.Find("Skates");
            var modelo = raiz != null && raiz.transform.childCount > 0 ? raiz.transform.GetChild(0).gameObject : null;
            if (modelo == null) return;
            var go = Instantiate(modelo, modelo.transform.parent);
            go.name = NOME_SKATE_JOGADOR;
            meuSkate = go.GetComponent<Skateboard>();
            var s = estado.skate;
            SkateLoja.Normalizar(s);
            if (!s.criado) { s.criado = true; s.onde = "casa"; estado.Salvar(); }
            var pos = s.onde == "casa" || (s.x == 0f && s.z == 0f) ? SKATE_CASA : new Vector3(s.x, s.y, s.z);
            meuSkate.Estacionar(pos, s.onde == "casa" ? Tri.YawDe(Vector3.right) : s.yaw);
            ultimaPosSkate = meuSkate.transform.position;
            AplicarVisualSkate(go, s);
            Skate.MultPeca = (sk, id) => sk == meuSkate ? SkateLoja.Mult(estado.skate, id) : 1f;   // peças só no skate do jogador
            // as manobras são do jogador (Bíblia P1): valem em qualquer skate que ele montar; teclas Q E R T = vaga 1–4 (20/10/2026)
            Skate.ManobraNaVaga = i => estado.skate != null && estado.skate.equipadas != null && i < estado.skate.equipadas.Count && !string.IsNullOrEmpty(estado.skate.equipadas[i]) ? estado.skate.equipadas[i] : null;
            // 02/12/2026 (item 14): pegou o skate do jogador (Z) = vai para a bag; na bag ele fica escondido até ser equipado
            SkateCarregar.GuardarNaBag = b => b != null && b == meuSkate && GuardarSkateNaBag();
            inventario.skateNaBag = () => SkateNaBag;
            inventario.equiparSkate = () => EquiparSkateDaBag(out var m) ? (true, m) : (false, m);
            if (SkateNaBag) { PorSkateNaRoda(); go.SetActive(false); }
        }

        // ------------------------------------------------------------ skate na bag (02/12/2026, item 14)
        /// <summary>
        /// 02/12/2026 (item 14, Eduardo: "depois q pega o skate quero q ele fique na bag ou ficar ali tipo na rodinha de skil quando to
        /// a pé pra eu selecionar ele pra poder equipar"): o skate do jogador está guardado na bag (save: estado.skate.onde = "bag").
        /// </summary>
        bool SkateNaBag => meuSkate != null && estado != null && estado.skate.onde == "bag";

        /// <summary>
        /// Fim do clipe de pegar (SkateCarregar): o skate do jogador some da mão e vai para a bag, e entra numa vaga da roda a pé
        /// (JogoManobras, modo "ape") para equipar de lá. Devolve false se não deu (aí ele fica na mão, como antes).
        /// </summary>
        bool GuardarSkateNaBag()
        {
            if (meuSkate == null || meuSkate.Montado && skate != null && skate.Ativo) return false;
            estado.skate.onde = "bag";
            PorSkateNaRoda();
            estado.Salvar();
            meuSkate.gameObject.SetActive(false);   // fora do Skateboard.Todos: ninguém sobe nem pega enquanto está na bag
            int vg = estado.vagasApe.IndexOf(ID_SKATE_RODA);
            hud.Toast(vg >= 0 ? $"Skate guardado na bag. Para equipar: tecla {Entrada.LetraVaga(vg)} ou a bag ({Entrada.NomeTeclaInventario})."
                : $"Skate guardado na bag. Para equipar, abra a bag ({Entrada.NomeTeclaInventario}).", "bom", 2.6f);
            return true;
        }

        /// <summary>Id do skate na roda a pé (estado.vagasApe).</summary>
        const string ID_SKATE_RODA = "skate";
        /// <summary>Ordem das vagas que o skate ocupa sozinho: R, T, Q, E (a pé o E é "interagir" e o Q "falar" com os moradores).</summary>
        static readonly int[] OrdemVagaSkate = { 2, 3, 0, 1 };

        /// <summary>Põe o skate na 1ª vaga livre da roda a pé (se ainda não está em nenhuma).</summary>
        void PorSkateNaRoda()
        {
            var v = estado.vagasApe ??= new System.Collections.Generic.List<string>();
            while (v.Count < UI.BarraManobras.VAGAS) v.Add("");
            if (v.IndexOf(ID_SKATE_RODA) >= 0) return;
            foreach (int i in OrdemVagaSkate) if (string.IsNullOrEmpty(v[i])) { v[i] = ID_SKATE_RODA; return; }
        }

        /// <summary>
        /// Equipar o skate da bag (roda a pé ou botão "Equipar" da bag): ele aparece no chão embaixo do jogador, virado para onde ele
        /// olha, e o jogador já sobe (o mesmo Skate.AlternarMontar do E). Só a pé, parado no chão, na rua.
        /// </summary>
        bool EquiparSkateDaBag(out string msg)
        {
            if (!SkateNaBag) { msg = "Seu skate não está na bag."; return false; }
            if (tela != TelaDemo.Jogo || DentroDeLoja || emTransicao || jogador == null) { msg = "Aqui dentro não dá para andar de skate."; return false; }
            if (jogador.congelado || !jogador.grounded || (pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo) || empinando || pipa.InWorld
                || (planador != null && planador.Ativo) || (carregarSkate != null && carregarSkate.Ocupado) || (empurrarBike != null && empurrarBike.Ocupado))
            { msg = "Para equipar o skate, fique a pé no chão (sem bike e sem a pipa no ar)."; return false; }
            float yaw = jogador.facing;
            var pos = jogador.Posicao;
            meuSkate.gameObject.SetActive(true);
            meuSkate.Estacionar(pos, yaw);
            var s = estado.skate; var p = meuSkate.transform.position;
            s.onde = "rua"; s.x = p.x; s.y = p.y; s.z = p.z; s.yaw = yaw;
            ultimaPosSkate = p;
            estado.Salvar();
            msg = skate != null && skate.AlternarMontar(true) ? "Skate equipado." : "Seu skate está no chão, do seu lado.";
            return true;
        }

        public static void AplicarVisualSkate(GameObject skate, EstadoSkate s) =>
            AplicarVisualSkate(skate, $"{s.estampa}|{s.corRodas}|{s.corTrucks}|{s.corLixa}|{Niveis(s.pecas)}");

        /// <summary>
        /// Visual pela string da loja: estampa|rodas|trucks|lixa|níveis das peças. A estampa troca o atlas (Resources/Skate/estampa_0..10) do shape e
        /// das rodas; as rodas recebem a cor; com o shape dividido na integração (submalha 0 = estampa, 1 = lixa, 2 = trucks),
        /// lixa e trucks ganham cor própria.
        /// </summary>
        public static void AplicarVisualSkate(GameObject skate, string visual)
        {
            var c = (visual ?? "").Split('|');
            string Campo(int i) => c.Length > i ? c[i] : "";
            int est = int.TryParse(Campo(0), out var e) ? e : -1;
            Texture2D tex = null;
            if (est >= 0 && est < SkateLoja.ESTAMPAS)
            {
                if (estampas[est] == null) estampas[est] = Resources.Load<Texture2D>($"Skate/estampa_{est}");
                tex = estampas[est];
            }
            var rodas = SkateLoja.Rodas(Campo(1));
            var trucks = SkateLoja.Trucks(Campo(2));
            var lixa = SkateLoja.Lixa(Campo(3));
            var bloco = new MaterialPropertyBlock();
            foreach (var r in skate.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("Skating_Board")) { try { DividirShape(r); } catch (System.Exception ex) { Debug.LogWarning("[Skate] DividirShape: " + ex.Message); } }
            foreach (var r in skate.GetComponentsInChildren<Renderer>(true))
            {
                bool roda = r.name.StartsWith("Wheels");
                int n = r.sharedMaterials.Length;
                for (int i = 0; i < n; i++)
                {
                    r.GetPropertyBlock(bloco, i);
                    bloco.Clear();
                    if (i == 0 && tex != null) bloco.SetTexture("_BaseMap", tex);
                    if (roda && rodas != null && rodas.id != "preto") bloco.SetColor("_BaseColor", rodas.cor);
                    if (!roda && i == 1 && lixa != null)
                    {
                        if (lixaTex == null) lixaTex = Resources.Load<Texture2D>("Skate/lixa");
                        if (lixaTex != null) bloco.SetTexture("_BaseMap", lixaTex);
                        bloco.SetColor("_BaseColor", lixa.cor);
                    }
                    if (!roda && i == 2 && trucks != null) { bloco.SetColor("_BaseColor", trucks.cor); bloco.SetFloat("_Metallic", 0.9f); bloco.SetFloat("_Smoothness", 0.6f); }
                    r.SetPropertyBlock(bloco, i);
                    // 19/10/2026: acabamento pelo nível (campo 4, ordem de SkateLoja.Pecas: shape, rolamentos, rodas, trucks, lixa); a cor escolhida vence
                    string niveis = Campo(4);
                    if (roda && (rodas == null || rodas.id == "preto"))
                    {
                        int nr = Nivel(niveis, 2) > 0 ? Nivel(niveis, 2) : Nivel(niveis, 1);   // rodas; sem rodas novas, os rolamentos aparecem nelas
                        Acabar(r, i, nr, bloco, null, Nivel(niveis, 2) > 0 ? 1f : 0.6f);
                    }
                    if (!roda && i == 0) Acabar(r, i, Nivel(niveis, 0), bloco, null, 0.45f);   // shape: só tinge a estampa
                    if (!roda && i == 2 && trucks == null) Acabar(r, i, Nivel(niveis, 3), bloco);
                    if (!roda && i == 1 && lixa == null)
                    {
                        if (lixaTex == null) lixaTex = Resources.Load<Texture2D>("Skate/lixa");
                        Acabar(r, i, Nivel(niveis, 4), bloco, lixaTex, 1f, 1.9f);   // a lixa é cinza médio: sem clarear, o dourado vira oliva
                    }
                }
            }
        }

        static readonly System.Collections.Generic.Dictionary<Mesh, Mesh> shapesDivididos = new System.Collections.Generic.Dictionary<Mesh, Mesh>();

        /// <summary>
        /// 19/10/2026: o shape do pacote é UMA malha com um material (atlas). Para lixa e trucks terem cor/acabamento próprios
        /// (o que a Reelo Skate vende), divide em 3 submalhas como na integração do Blender (tools/lojas_rodas/prep_skate2.py):
        /// a peça conectada maior é a tábua (0 = estampa: embaixo e bordas; 1 = lixa: as faces viradas para cima), o resto são os
        /// trucks (2). "Para cima" = o lado da tábua oposto aos trucks. A malha dividida é guardada e reaproveitada.
        /// </summary>
        static bool avisouLeitura;

        public static void DividirShape(Renderer r)
        {
            var smr = r as SkinnedMeshRenderer; var mf = smr == null ? r.GetComponent<MeshFilter>() : null;
            var orig = smr != null ? smr.sharedMesh : mf != null ? mf.sharedMesh : null;
            if (orig == null || orig.name.EndsWith("_lixa")) return;
            if (!orig.isReadable) { if (!avisouLeitura) { avisouLeitura = true; Debug.LogWarning($"[Skate] malha {orig.name} sem Read/Write: lixa/trucks sem divisão"); } return; }   // nunca derrubar a montagem do skate
            if (!shapesDivididos.TryGetValue(orig, out var m) && orig.subMeshCount >= 3)
            {
                // já dividido na integração (Skating_Board_3partes), mas a "lixa" (1) é só uma tira na ponta do tail: a tábua inteira,
                // em cima e embaixo, ficou na 0 (conferido com as submalhas pintadas, 19/10). Passa as faces de CIMA da tábua para a 1.
                // Cima = a menor medida da tábua (0), do lado oposto aos trucks (2).
                var vs0 = orig.vertices; var t0 = orig.GetTriangles(0); var t1 = new System.Collections.Generic.List<int>(orig.GetTriangles(1)); var t2 = orig.GetTriangles(2);
                var bt = new Bounds(vs0[t0[0]], Vector3.zero); foreach (int i in t0) bt.Encapsulate(vs0[i]);
                var ck = Vector3.zero; foreach (int i in t2) ck += vs0[i]; if (t2.Length > 0) ck /= t2.Length;
                int ax = bt.size.x <= bt.size.y && bt.size.x <= bt.size.z ? 0 : bt.size.y <= bt.size.z ? 1 : 2;
                var dir = Vector3.zero; dir[ax] = t2.Length > 0 && ck[ax] > bt.center[ax] ? -1f : 1f;
                var e0 = new System.Collections.Generic.List<int>();
                for (int i = 0; i + 2 < t0.Length; i += 3)
                {
                    var n = Vector3.Cross(vs0[t0[i + 1]] - vs0[t0[i]], vs0[t0[i + 2]] - vs0[t0[i]]).normalized;
                    var lista = Vector3.Dot(n, dir) > 0.6f ? t1 : e0;
                    lista.Add(t0[i]); lista.Add(t0[i + 1]); lista.Add(t0[i + 2]);
                }
                m = Object.Instantiate(orig); m.name = orig.name + "_lixa";
                m.SetTriangles(e0, 0); m.SetTriangles(t1, 1);
                shapesDivididos[orig] = m;
            }
            if (m == null)
            {
                var vs = orig.vertices; var tri = orig.triangles;
                // peças conectadas (vértices soldados pela posição: as costuras de UV separam vértices iguais)
                var pai = new int[vs.Length]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
                int Raiz(int a) { while (pai[a] != a) { pai[a] = pai[pai[a]]; a = pai[a]; } return a; }
                void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) pai[a] = b; }
                var porPos = new System.Collections.Generic.Dictionary<Vector3Int, int>();
                for (int i = 0; i < vs.Length; i++)
                {
                    var k = Vector3Int.RoundToInt(vs[i] * 10000f);
                    if (porPos.TryGetValue(k, out int j)) Une(i, j); else porPos[k] = i;
                }
                for (int t = 0; t + 2 < tri.Length; t += 3) { Une(tri[t], tri[t + 1]); Une(tri[t], tri[t + 2]); }
                var conta = new System.Collections.Generic.Dictionary<int, int>();
                for (int t = 0; t + 2 < tri.Length; t += 3) { int c = Raiz(tri[t]); conta[c] = (conta.TryGetValue(c, out int n) ? n : 0) + 1; }
                int tabua = -1, maior = -1; foreach (var kv in conta) if (kv.Value > maior) { maior = kv.Value; tabua = kv.Key; }
                // eixo de "cima": a menor medida da tábua, no sentido oposto aos trucks
                Bounds bt = default, bk = default; bool temT = false, temK = false;
                for (int i = 0; i < vs.Length; i++)
                {
                    if (Raiz(i) == tabua) { if (!temT) { bt = new Bounds(vs[i], Vector3.zero); temT = true; } else bt.Encapsulate(vs[i]); }
                    else { if (!temK) { bk = new Bounds(vs[i], Vector3.zero); temK = true; } else bk.Encapsulate(vs[i]); }
                }
                int eixo = bt.size.x <= bt.size.y && bt.size.x <= bt.size.z ? 0 : bt.size.y <= bt.size.z ? 1 : 2;
                var cima = Vector3.zero; cima[eixo] = temK && bk.center[eixo] > bt.center[eixo] ? -1f : 1f;
                var est = new System.Collections.Generic.List<int>(); var lix = new System.Collections.Generic.List<int>(); var tru = new System.Collections.Generic.List<int>();
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    int a = tri[t], b = tri[t + 1], c = tri[t + 2];
                    var lista = Raiz(a) != tabua ? tru : Vector3.Dot(Vector3.Cross(vs[b] - vs[a], vs[c] - vs[a]).normalized, cima) > 0.5f ? lix : est;
                    lista.Add(a); lista.Add(b); lista.Add(c);
                }
                m = Object.Instantiate(orig); m.name = orig.name + "_lixa";
                m.subMeshCount = 3; m.SetTriangles(est, 0); m.SetTriangles(lix, 1); m.SetTriangles(tru, 2);
                shapesDivididos[orig] = m;
            }
            if (smr != null) smr.sharedMesh = m; else mf.sharedMesh = m;
            var mats = r.sharedMaterials;
            if (mats.Length < 3) r.sharedMaterials = new[] { mats[0], mats[0], mats[0] };
        }

        /// <summary>Calçada em frente à Reelo Skate mais perto do jogador (marcadores "loja_skate_*" em Pontos).</summary>
        Vector3 PontoRetiradaSkate() => PontoLoja("loja_skate_", jogador.transform.position, SKATE_CASA);

        /// <summary>Retirada gratuita do skate largado: o mesmo skate, com a mesma estampa, cores e peças.</summary>
        public bool RetirarSkate(out string msg)
        {
            var s = estado.skate;
            if (meuSkate == null) { msg = "Seu skate não foi encontrado."; return false; }
            if (meuSkate.Montado) { msg = "Você está em cima dele."; return false; }
            if (SkateNaBag) { msg = "Seu skate está na sua bag."; return false; }   // 02/12/2026 (item 14)
            var aqui = PontoRetiradaSkate();
            var d = meuSkate.transform.position - aqui; d.y = 0f;
            if (d.magnitude < 15f) { msg = "Seu skate já está aqui na frente."; return false; }
            float yaw = Tri.YawDe(Vector3.forward);
            meuSkate.Estacionar(aqui, yaw);
            s.onde = "loja"; s.x = aqui.x; s.y = aqui.y; s.z = aqui.z; s.yaw = yaw;
            ultimaPosSkate = meuSkate.transform.position;
            estado.Salvar();
            msg = "Seu skate está na frente da loja, do jeito que estava.";
            return true;
        }

        /// <summary>O skate está longe da loja onde o jogador está e ninguém está em cima: dá para retirar de graça.</summary>
        bool SkateLargado()
        {
            if (meuSkate == null || meuSkate.Montado || SkateNaBag) return false;   // 02/12/2026 (item 14): na bag não está largado
            var d = meuSkate.transform.position - PontoRetiradaSkate(); d.y = 0f;
            return d.magnitude >= 15f;
        }

        /// <summary>A cada quadro: guarda onde o skate do jogador ficou e mantém o marcador do mapa.</summary>
        void AtualizarMeuSkate()
        {
            if (meuSkate == null || SkateNaBag) return;   // 02/12/2026 (item 14): na bag não tem lugar no mapa
            var s = estado.skate;
            var pos = meuSkate.transform.position;
            gps?.Marcador("meu_skate", "Meu skate", "pessoa", pos, "minha_bike");   // mesmo ícone da bike até o Eduardo pedir outro
            if (meuSkate.Montado) return;
            if ((pos - ultimaPosSkate).sqrMagnitude < 1f) return;
            ultimaPosSkate = pos;
            s.onde = (pos - SKATE_CASA).magnitude < 3f ? "casa" : "rua";
            s.x = pos.x; s.y = pos.y; s.z = pos.z; s.yaw = Tri.YawDe(meuSkate.transform.forward);
            estado.Salvar();
        }
    }
}
