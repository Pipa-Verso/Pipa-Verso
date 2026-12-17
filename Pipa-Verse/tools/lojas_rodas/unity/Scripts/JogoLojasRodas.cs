using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Reelo Bikes, Reelo Skate e pistas de skate no mapa (17/10/2026, aprovado pelo Eduardo: 6 lojas — Bikes e Skate na Vila
    /// Reelo, na Laje Nova e no Centro — e uma pista de skate por bairro, todas marcadas no mapa). A cena guarda um marcador por
    /// lugar em Pontos ("loja_bikes_&lt;bairro&gt;", "loja_skate_&lt;bairro&gt;", "pista_skate_&lt;bairro&gt;"), na porta da loja (ou no
    /// centro da pista) com a frente virada para a rua; aqui cada um vira um selo no mapa/GPS e, nas lojas, o balcão do caixa
    /// ganha o "E comprar", que abre o menu da loja (Inventario: abas Manobras, Peças, Visual e Serviços).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Frente do balcão do caixa (lado do cliente; o vendedor fica atrás, junto da parede do fundo): x +3,2, −1,95 da porta.</summary>
        static readonly Vector3 BALCAO_LOCAL = new Vector3(3.2f, 0f, -1.95f);

        static string NomeBairro(string id)
        {
            if (id.EndsWith("_vila")) return "Vila Reelo";
            if (id.EndsWith("_laje")) return "Laje Nova";
            if (id.EndsWith("_centro")) return "Centro";
            return "";
        }

        void ConfigurarLojasRodas()
        {
            var pontos = GameObject.Find("Pontos");
            if (pontos == null) return;
            foreach (Transform t in pontos.transform)
            {
                string id = t.name;
                bool bikes = id.StartsWith("loja_bikes_"), sk = id.StartsWith("loja_skate_"), pista = id.StartsWith("pista_skate_");
                if (!bikes && !sk && !pista) continue;
                string bairro = NomeBairro(id);
                string nome = (bikes ? "Reelo Bikes" : sk ? "Reelo Skate" : "Pista de skate") + (bairro != "" ? " · " + bairro : "");
                gps?.Marcador(id, nome, pista ? "lazer" : "loja", t.position, bikes ? "loja_bikes" : sk ? "loja_skate" : "pista_skate");
                if (pista) continue;
                string loja = bikes ? "bicicletaria" : "skate";
                var balcao = t.TransformPoint(BALCAO_LOCAL);
                Interativos.Criar($"comprar_{id}", balcao, bikes ? "comprar na Reelo Bikes" : "comprar na Reelo Skate", 1.8f, () =>
                {
                    if (tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
                    AbrirLoja(loja);
                });
            }
        }
    }
}
