using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Reelo Pipas, aba Manobras (17/10/2026, Eduardo: a loja de pipas também vende manobras). Mesma regra da bicicletaria:
    /// coleção e 4 vagas (trocar é grátis), básicas 300 Coins, avançadas 600 Coins depois das básicas, lendárias em Rubis.
    /// Regras e roteiros em PipaManobras (ManobrasPipa.cs).
    /// </summary>
    public partial class Inventario
    {
        EstadoPipaManobras Pm { get { estado.pipaManobras ??= new EstadoPipaManobras(); PipaManobras.Normalizar(estado.pipaManobras); return estado.pipaManobras; } }

        string VagasPipa()
        {
            var sb = new System.Text.StringBuilder("Vagas: ");
            for (int i = 0; i < PipaManobras.VAGAS; i++) sb.Append(i > 0 ? "  ·  " : "").Append(IdentificadorVaga(i)).Append(' ').Append(string.IsNullOrEmpty(Pm.equipadas[i]) ? "vazia" : PipaManobras.De(Pm.equipadas[i]).nome);
            return sb.ToString() + (Entrada.ModoToque ? "   (trocar é grátis)" : $"   (trocar é grátis · empinando: teclas {Entrada.LetrasVagas()})");   // 20/10/2026: eram 1–4
        }

        List<Catalogo.Item> OfertasManobrasPipa()
        {
            var l = new List<Catalogo.Item>();
            foreach (var m in PipaManobras.Catalogo)
            {
                int p = PipaManobras.Preco(Pm, m, out bool r);
                l.Add(new Catalogo.Item { id = "pp_m_" + m.id, oferta = "pp_manobra", tipo = "pipa", cor = Color.white, nome = m.nome,
                    nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria), preco = r ? 0 : p, precoRubis = r ? p : 0,
                    uid = m.id, descricao = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}" });
            }
            return l;
        }

        void DetalheManobraPipa(Catalogo.Item it)
        {
            mensagem.text = (string.IsNullOrEmpty(ultimaMsg) ? "" : ultimaMsg + "   ·   ") + VagasPipa();
            var mb = PipaManobras.De(it.uid);
            if (!PipaManobras.Tem(Pm, mb.id))
            {
                int p = PipaManobras.Preco(Pm, mb, out bool r);
                bool pode = PipaManobras.PodeComprar(Pm, mb, estado.reeloCoins, estado.reeloRubis, out var porque);
                estadoSel.text = pode ? (p == 0 ? "Grátis" : r ? $"{p} Reelo Rubi" : $"{p} Reelo Coins") : porque; estadoSel.color = pode ? (p == 0 ? Pv.VerdeTexto : Pv.Laranja) : Pv.Vermelho;
                Botao1(p == 0 ? "Pegar grátis" : r ? $"Comprar por {p} Rubis" : $"Comprar por {p} RC", p == 0 ? Pv.Verde : r ? Pv.Azul : Pv.Laranja, pode, () => Fazer(() =>
                {
                    int c = estado.reeloCoins, rb = estado.reeloRubis;
                    if (!PipaManobras.Comprar(Pm, mb, ref c, ref rb, out var m)) return (false, m);
                    estado.reeloCoins = c; estado.reeloRubis = rb; if (p > 0) PipaVerse.Audio.SonsCidade.Moedas();
                    return (true, m);
                }, "manobra_comprar", () => ComId(new JObject { ["loja"] = "pipa", ["manobra"] = mb.id }), $"{mb.nome} é sua.", "pipa"));
                return;
            }
            int vaga = Pm.equipadas.IndexOf(mb.id);
            if (vaga >= 0)
            {
                estadoSel.text = $"Equipada na {NomeVaga} {IdentificadorVaga(vaga)}"; estadoSel.color = Pv.VerdeTexto;
                Botao1("Tirar da vaga", Pv.Papel, true, () => Fazer(() => PipaManobras.Desequipar(Pm, mb.id, out var m) ? (true, m) : (false, m),
                    "manobra_desequipar", () => new JObject { ["loja"] = "pipa", ["manobra"] = mb.id }, $"{mb.nome} saiu da vaga (continua na coleção).", "pipa"));
                return;
            }
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            int livre = Pm.equipadas.IndexOf("");
            if (livre >= 0) { Botao1($"Equipar ({NomeVaga} {IdentificadorVaga(livre)})", Pv.Verde, true, () => Fazer(() => PipaManobras.Equipar(Pm, mb.id, livre, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "pipa", ["manobra"] = mb.id, ["vaga"] = livre }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(livre)}.", "pipa")); return; }
            var sai = PipaManobras.De(Pm.equipadas[vagaTroca]);
            int vt = vagaTroca;
            Botao1($"Trocar por {sai?.nome}", Pv.Verde, true, () => Fazer(() => PipaManobras.Equipar(Pm, mb.id, vagaTroca, out var m) ? (true, m) : (false, m),
                "manobra_equipar", () => new JObject { ["loja"] = "pipa", ["manobra"] = mb.id, ["vaga"] = vt }, $"{mb.nome} na {NomeVaga} {IdentificadorVaga(vt)}.", "pipa"));
            Botao2($"{TituloVaga} {IdentificadorVaga(vagaTroca)} ▸", Pv.Papel, true, () => { vagaTroca = (vagaTroca + 1) % PipaManobras.VAGAS; AtualizarDetalhe(); });
        }

        /// <summary>Etiqueta do cartão de manobra de pipa.</summary>
        string EtiquetaManobraPipa(Catalogo.Item it)
        {
            int v = Pm.equipadas.IndexOf(it.uid);
            if (v >= 0) return $"{NomeVaga} {IdentificadorVaga(v)}";
            if (PipaManobras.Tem(Pm, it.uid)) return "na coleção";
            if (it.nivel >= 2 && !PipaManobras.AvancadasLiberadas(Pm)) return "bloqueada";
            if (it.preco == 0 && it.precoRubis > 0) return $"{it.precoRubis} Rubis";
            return it.preco == 0 ? "grátis" : $"{it.preco} RC";
        }
    }
}
