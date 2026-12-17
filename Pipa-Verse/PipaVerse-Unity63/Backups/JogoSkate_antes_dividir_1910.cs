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
        static Vector3 SKATE_CASA => PORTAO_CASA_FORA + new Vector3(1.6f, -0.15f, 0.5f);   // propriedade: a ordem dos estáticos entre arquivos parciais não é garantida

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
            // as manobras são do jogador (Bíblia P1): valem em qualquer skate que ele montar; tecla 1–4 = vaga 1–4
            Skate.ManobraNaVaga = i => estado.skate != null && estado.skate.equipadas != null && i < estado.skate.equipadas.Count && !string.IsNullOrEmpty(estado.skate.equipadas[i]) ? estado.skate.equipadas[i] : null;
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
                        Acabar(r, i, Nivel(niveis, 4), bloco, lixaTex);
                    }
                }
            }
        }

        /// <summary>Calçada em frente à Reelo Skate mais perto do jogador (marcadores "loja_skate_*" em Pontos).</summary>
        Vector3 PontoRetiradaSkate() => PontoLoja("loja_skate_", jogador.transform.position, SKATE_CASA);

        /// <summary>Retirada gratuita do skate largado: o mesmo skate, com a mesma estampa, cores e peças.</summary>
        public bool RetirarSkate(out string msg)
        {
            var s = estado.skate;
            if (meuSkate == null) { msg = "Seu skate não foi encontrado."; return false; }
            if (meuSkate.Montado) { msg = "Você está em cima dele."; return false; }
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
            if (meuSkate == null || meuSkate.Montado) return false;
            var d = meuSkate.transform.position - PontoRetiradaSkate(); d.y = 0f;
            return d.magnitude >= 15f;
        }

        /// <summary>A cada quadro: guarda onde o skate do jogador ficou e mantém o marcador do mapa.</summary>
        void AtualizarMeuSkate()
        {
            if (meuSkate == null) return;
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
