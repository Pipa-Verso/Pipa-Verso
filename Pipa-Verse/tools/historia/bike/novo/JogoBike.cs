using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Bike do jogador (16/10/2026, Bíblia Mestra P1 "Bicicleta inicial…", "Casa segura e garagem"; P2 "recuperação gratuita"):
    /// todo jogador tem uma BMX básica gratuita, que começa na garagem da casa (G131), aparece no mapa, guarda as cores
    /// escolhidas na bicicletaria e, largada pela cidade, pode ser retirada de graça na bicicletaria (sem criar outra cópia).
    /// As BMX públicas do mapa continuam onde estão; a garagem guarda só a bike do jogador.
    /// </summary>
    public partial class Jogo
    {
        public const string NOME_BIKE_JOGADOR = "BMX_do_jogador";
        Bicicleta minhaBike;
        static Texture2D pneuClaro;
        Vector3 ultimaPosSalva;

        /// <summary>Cria a bike do jogador (cópia da BMX azul do mapa) no lugar gravado no save.</summary>
        void CriarMinhaBike()
        {
            var b = estado.bike;
            var modelo = GameObject.Find("BMX_Azul_inicio") ?? GameObject.Find("BMX_Lilas_campinho");
            if (modelo == null) return;
            var go = Instantiate(modelo, modelo.transform.parent);
            go.name = NOME_BIKE_JOGADOR;
            minhaBike = go.GetComponent<Bicicleta>();
            if (!b.criada) { b.criada = true; b.onde = "garagem"; estado.Salvar(); }
            switch (b.onde)
            {
                case "garagem": GuardarBikeNaGaragem(minhaBike); break;
                case "bicicletaria": minhaBike.Estacionar(PontoRetiradaBike(), b.yaw); break;
                default: minhaBike.Estacionar(new Vector3(b.x, b.y, b.z), b.yaw); break;
            }
            ultimaPosSalva = minhaBike.transform.position;
            AplicarVisualBike(minhaBike.gameObject, b.corQuadro, b.corPneu);
        }

        /// <summary>
        /// Cores da bike (prévia grátis ou cor confirmada): o quadro é o material colorido da BMX (BMX_Blue/Red/Lilac/Black)
        /// e o pneu é o BMX_Tire; colorido, o pneu usa a textura clareada (o atlas original é quase preto e não aceita tinta).
        /// </summary>
        public static void AplicarVisualBike(GameObject bike, string corQuadro, string corPneu)
        {
            var q = Bike.Quadro(corQuadro);
            var p = Bike.Pneu(corPneu);
            var bloco = new MaterialPropertyBlock();
            foreach (var r in bike.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    bool quadro = n == "BMX_Blue" || n == "BMX_Red" || n == "BMX_Lilac" || n == "BMX_Black";
                    bool pneu = n == "BMX_Tire";
                    if (!quadro && !pneu) continue;
                    r.GetPropertyBlock(bloco, i);
                    bloco.Clear();
                    if (quadro && q != null)
                    {
                        bloco.SetColor("_BaseColor", q.cor);
                        if (q.id == "cromado") { bloco.SetFloat("_Metallic", 1f); bloco.SetFloat("_Smoothness", 0.9f); }
                    }
                    if (pneu && p != null && p.id != "preto")
                    {
                        if (pneuClaro == null) pneuClaro = Resources.Load<Texture2D>("Bike/bike_pneu_claro");
                        if (pneuClaro != null) bloco.SetTexture("_BaseMap", pneuClaro);
                        bloco.SetColor("_BaseColor", p.cor);
                    }
                    r.SetPropertyBlock(bloco, i);
                }
            }
        }

        /// <summary>Calçada em frente à bicicletaria: onde a bike retirada fica (definido junto com o prédio da bicicletaria).</summary>
        Vector3 PontoRetiradaBike() => bicicletariaFora + new Vector3(1.2f, 0f, 1.6f);
        /// <summary>Porta da bicicletaria pelo lado da rua (prédio a confirmar com o Eduardo).</summary>
        Vector3 bicicletariaFora = new Vector3(-39.69f, 0.16f, 58.5f);

        /// <summary>Retirada gratuita da bike largada pela cidade (P1/P2): a mesma bike, com as mesmas cores.</summary>
        public bool RetirarBike(out string msg)
        {
            var b = estado.bike;
            if (minhaBike == null) { msg = "Sua bike não foi encontrada."; return false; }
            if (b.onde == "garagem") { msg = "Sua bike está guardada na garagem de casa."; return false; }
            if (minhaBike.Montada) { msg = "Você está em cima dela."; return false; }
            var d = minhaBike.transform.position - PontoRetiradaBike(); d.y = 0f;
            if (d.magnitude < 15f) { msg = "Sua bike já está aqui na frente."; return false; }
            float yaw = Tri.YawDe(Vector3.forward);
            minhaBike.Estacionar(PontoRetiradaBike(), yaw);
            b.onde = "bicicletaria"; b.yaw = yaw;
            ultimaPosSalva = minhaBike.transform.position;
            estado.Salvar();
            msg = "Sua bike está na frente da bicicletaria, do jeito que estava.";
            return true;
        }

        /// <summary>A bike está na rua, longe da bicicletaria e sem ninguém em cima: dá para retirar de graça.</summary>
        bool BikeLargada()
        {
            if (minhaBike == null || minhaBike.Montada || estado.bike.onde == "garagem") return false;
            var d = minhaBike.transform.position - PontoRetiradaBike(); d.y = 0f;
            return d.magnitude >= 15f;
        }

        /// <summary>A cada quadro: guarda onde a bike do jogador ficou e mantém o marcador do mapa.</summary>
        void AtualizarMinhaBike()
        {
            if (minhaBike == null) return;
            var b = estado.bike;
            var pos = minhaBike.transform.position;
            // guardada, o marcador fica na casa (a garagem por dentro fica fora do mapa)
            gps?.Marcador("minha_bike", "Minha bike", "pessoa", b.onde == "garagem" ? PORTAO_CASA_FORA : pos, "minha_bike");
            if (minhaBike.Montada) { if (b.onde != "rua") { b.onde = "rua"; } return; }
            if ((pos - ultimaPosSalva).sqrMagnitude < 1f) return;
            ultimaPosSalva = pos;
            if (b.onde == "garagem")
            {
                var sala = SalaCasa();   // guardada: a posição é a vaga — só sai da garagem se foi parar longe dela
                if (sala == null || (pos - sala.TransformPoint(CasaVagaBike)).magnitude < 10f) return;
            }
            b.onde = "rua"; b.x = pos.x; b.y = pos.y; b.z = pos.z; b.yaw = Tri.YawDe(minhaBike.transform.forward);
            estado.Salvar();
        }
    }
}
