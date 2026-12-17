using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Manobras na bag (20/10/2026, Eduardo: "para trocar as manobras deve abrir o inventário"). A bag ganha quatro abas no topo
    /// — Itens, Manobras bike, Manobras skate, Manobras pipa. Nas de manobras aparece a coleção do jogador daquele esporte
    /// (o que ele comprou nas lojas Reelo) e cada cartão põe a manobra numa tecla (Q, E, R, T = vagas 1–4), troca a que está
    /// na tecla escolhida ou tira da tecla. Trocar é grátis; comprar continua só nas lojas. De bike, de skate ou empinando a
    /// bag já abre na aba daquele esporte (Jogo.AbrirBag). As regras de equipar são as mesmas das lojas (Bike, SkateLoja,
    /// PipaManobras); aqui só muda o texto ("tecla J" no lugar de "vaga 1").
    /// </summary>
    public partial class Inventario
    {
        // 02/12/2026 (item 08): aba "Provocações" (a roda a pé, estado.vagasApe) — só aparece quando já há provocação com o clipe aprovado
        static readonly string[] AbasBag = { "itens", "m_bike", "m_skate", "m_pipa", "m_ape" };
        static readonly string[] NomesAbasBag = { "Itens", "Manobras bike", "Manobras skate", "Manobras pipa", "Provocações" };
        readonly List<Button> botoesAbaBag = new List<Button>();
        /// <summary>Tecla (0–3) para onde vai a manobra do cartão escolhido (o botão "Tecla ▸" troca) e de que cartão ela é.</summary>
        int teclaAlvoBag = -1;
        string alvoBagDe;

        bool AbaManobrasBag => aba == "m_bike" || aba == "m_skate" || aba == "m_pipa" || (aba == "m_ape" && RodaApe.AlgumaDisponivel());
        string ModoAbaBag => aba == "m_bike" ? "bike" : aba == "m_skate" ? "skate" : aba == "m_pipa" ? "pipa" : aba == "m_ape" ? "ape" : null;
        /// <summary>02/12/2026 (item 08): oferta do cartão de provocação na aba "Provocações" da bag.</summary>
        const string OfertaProvocacao = "ape_prov";
        static bool EhProvocacaoBag(Catalogo.Item it) => it != null && it.oferta == OfertaProvocacao;

        /// <summary>Abre a bag direto na aba de manobras do esporte ("bike", "skate" ou "pipa").</summary>
        public void AbrirManobras(string modo)
        {
            Abrir();
            if (modo != "bike" && modo != "skate" && modo != "pipa") return;   // 02/12/2026 (item 14): a pé (roda "ape") abre a bag nos Itens
            aba = "m_" + modo;
            selecionado = null; ultimaMsg = null;
            mensagem.text = MensagemBag();
            Redesenhar();
            rolar.verticalNormalizedPosition = 1f;
        }

        static string NomeVaga => Entrada.ModoToque ? "vaga" : "tecla";
        static string TituloVaga => Entrada.ModoToque ? "Vaga" : "Tecla";
        static string IdentificadorVaga(int indice) => Entrada.ModoToque ? (indice + 1).ToString() : Entrada.LetraVaga(indice);

        string MensagemBag() => Entrada.ModoToque && AbaManobrasBag
            ? (aba == "m_ape" ? "Escolha uma provocação para equipar, trocar ou tirar. São de graça."
                : "Escolha uma manobra para equipar, trocar ou tirar. Trocar é grátis. Compre nas lojas Reelo.")
            : aba == "m_ape" && AbaManobrasBag
            ? $"Provocações a pé nas teclas {Entrada.LetrasVagas()}: escolha uma para pôr numa tecla, trocar ou tirar. São de graça."
            : AbaManobrasBag
            ? $"Manobras das teclas {Entrada.LetrasVagas()}: escolha uma para pôr numa tecla, trocar ou tirar. Trocar é grátis; comprar, só nas lojas Reelo."
            : "Escolha um item para ver e equipar. Itens recolhidos pela cidade aparecem aqui.";

        void CriarAbasBag()
        {
            for (int i = 0; i < AbasBag.Length; i++)
            {
                string a = AbasBag[i];
                var b = Pv.Botao(painel, "abaBag_" + a, NomesAbasBag[i], Pv.Papel, () =>
                {
                    aba = a; selecionado = null; ultimaMsg = null; mensagem.text = MensagemBag();
                    Redesenhar(); rolar.verticalNormalizedPosition = 1f;
                }, 140, 34, 15);
                b.gameObject.SetActive(false);
                botoesAbaBag.Add(b);
            }
        }

        /// <summary>Abas da bag logo abaixo do título (só na bag; não no baú nem nas lojas). Devolve se apareceram.</summary>
        bool PosicionarAbasBag(float topo)
        {
            bool bag = modoLoja == null;
            for (int i = 0; i < botoesAbaBag.Count; i++)
            {
                var b = botoesAbaBag[i];
                bool ver = bag && (AbasBag[i] != "m_ape" || RodaApe.AlgumaDisponivel());   // 02/12/2026 (item 08): sem provocação pronta, sem aba
                b.gameObject.SetActive(ver);
                if (!ver) continue;
                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 148, topo - 2), new Vector2(140, 34));   // 08/12/2026 (pente fino de design): vão 6 → 8, como nas abas das lojas
                ((Image)b.targetGraphic).color = AbasBag[i] == aba ? Pv.Amarelo : Pv.Papel;
            }
            return bag;
        }

        void AtualizarAbasBag()
        {
            for (int i = 0; i < botoesAbaBag.Count; i++) ((Image)botoesAbaBag[i].targetGraphic).color = AbasBag[i] == aba ? Pv.Amarelo : Pv.Papel;
        }

        // ------------------------------------------------------------ regras por esporte (as mesmas das lojas)
        static string ModoDoCartao(Catalogo.Item it) => it.oferta == "pp_manobra" ? "pipa" : it.oferta == "sk_manobra" ? "skate" : it.oferta == OfertaProvocacao ? "ape" : "bike";

        List<string> EquipadasDe(string modo)
        {
            if (modo == "bike") { Bike.Normalizar(Bk); return Bk.equipadas; }
            if (modo == "skate") { SkateLoja.Normalizar(Sk); return Sk.equipadas; }
            if (modo == "ape") { var v = estado.vagasApe ??= new List<string>(); while (v.Count < BarraManobras.VAGAS) v.Add(""); return v; }   // 02/12/2026 (item 08)
            return Pm.equipadas;
        }

        static Manobra DadosDe(string modo, string id) => modo == "bike" ? Bike.De(id) : modo == "skate" ? SkateLoja.De(id) : modo == "ape" ? RodaApe.De(id) : PipaManobras.De(id);

        static bool ExecutavelBag(string modo, string id) =>
            modo == "bike" ? Bike.Executaveis.Contains(id) || ManobraBmx.De(ManobraBmx.IdClipe(id)) != null
            : modo == "skate" ? SkateLoja.Executaveis.Contains(id) : modo == "ape" ? RodaApe.De(id) != null : PipaManobras.Executavel(id);

        bool EquiparBag(string modo, string id, int vaga, out string msg) =>
            modo == "bike" ? Bike.Equipar(Bk, id, vaga, out msg) : modo == "skate" ? SkateLoja.Equipar(Sk, id, vaga, out msg)
            : modo == "ape" ? RodaApe.Equipar(EquipadasDe("ape"), id, vaga, out msg) : PipaManobras.Equipar(Pm, id, vaga, out msg);

        bool DesequiparBag(string modo, string id, out string msg) =>
            modo == "bike" ? Bike.Desequipar(Bk, id, out msg) : modo == "skate" ? SkateLoja.Desequipar(Sk, id, out msg)
            : modo == "ape" ? RodaApe.Desequipar(EquipadasDe("ape"), id, out msg) : PipaManobras.Desequipar(Pm, id, out msg);

        /// <summary>"Teclas: J Empinar · I vazia · K … · L …"</summary>
        string TeclasDe(string modo)
        {
            var eq = EquipadasDe(modo);
            var sb = new System.Text.StringBuilder(Entrada.ModoToque ? "Vagas: " : "Teclas: ");
            for (int i = 0; i < eq.Count && i < Entrada.TECLAS_MANOBRAS.Length; i++)
                sb.Append(i > 0 ? "  ·  " : "").Append(IdentificadorVaga(i)).Append(' ').Append(string.IsNullOrEmpty(eq[i]) ? "vazia" : DadosDe(modo, eq[i])?.nome ?? eq[i]);
            return sb.ToString() + "   (trocar é grátis)";
        }

        /// <summary>Cartões da aba: a coleção do esporte, primeiro as que estão nas teclas (na ordem Q E R T), depois o resto.</summary>
        List<Catalogo.Item> ManobrasDaBag()
        {
            string modo = ModoAbaBag;
            var l = new List<Catalogo.Item>();
            if (modo == null) return l;
            var eq = EquipadasDe(modo);
            if (modo == "ape")
            {
                // 02/12/2026 (item 08): provocações (grátis), só as que já têm o clipe aprovado; primeiro as que estão nas teclas
                var provs = new List<Manobra>();
                foreach (var m in RodaApe.Provocacoes) if (RodaApe.Disponivel(m.id)) provs.Add(m);
                provs.Sort((a, b) => { int va = eq.IndexOf(a.id), vb = eq.IndexOf(b.id); va = va < 0 ? 99 : va; vb = vb < 0 ? 99 : vb; return va != vb ? va - vb : RodaApe.Provocacoes.IndexOf(a) - RodaApe.Provocacoes.IndexOf(b); });
                foreach (var m in provs)
                    l.Add(new Catalogo.Item { id = "bag_prov_" + m.id, oferta = OfertaProvocacao, tipo = "provocacao", cor = Color.white, nome = m.nome, nivel = 0, uid = m.id, descricao = $"Provocação a pé · grátis. {m.descricao}" });
                return l;
            }
            List<Manobra> catalogo = modo == "bike" ? Bike.Catalogo : modo == "skate" ? SkateLoja.Catalogo : PipaManobras.Catalogo;
            var minhas = new List<Manobra>();
            foreach (var m in catalogo)
            {
                bool tem = modo == "bike" ? Bike.Tem(Bk, m.id) : modo == "skate" ? SkateLoja.Tem(Sk, m.id) : PipaManobras.Tem(Pm, m.id);
                if (tem) minhas.Add(m);
            }
            minhas.Sort((a, b) =>
            {
                int va = eq.IndexOf(a.id), vb = eq.IndexOf(b.id);
                va = va < 0 ? 99 : va; vb = vb < 0 ? 99 : vb;
                return va != vb ? va - vb : catalogo.IndexOf(a) - catalogo.IndexOf(b);
            });
            foreach (var m in minhas)
            {
                int nivel = System.Array.IndexOf(new[] { "gratuita", "basica", "avancada", "lendaria" }, m.categoria);
                string desc = $"{m.apelido} · {m.terreno} · {Bike.NomeCategoria(m.categoria)}. {m.descricao}";
                if (modo == "bike")
                    l.Add(new Catalogo.Item { id = $"bag_bk_{m.id}_{VisualBike()}", oferta = "manobra", tipo = "bike", eqTipo = VisualBike(), nome = m.nome, nivel = nivel, uid = m.id, descricao = desc });
                else if (modo == "skate")
                    l.Add(new Catalogo.Item { id = $"bag_sk_{m.id}_{VisualSkate()}", oferta = "sk_manobra", tipo = "skate", eqTipo = VisualSkate(), nome = m.nome, nivel = nivel, uid = m.id, descricao = desc });
                else
                    l.Add(new Catalogo.Item { id = "bag_pp_" + m.id, oferta = "pp_manobra", tipo = "pipa", cor = Color.white, nome = m.nome, nivel = nivel, uid = m.id, descricao = desc });
            }
            return l;
        }

        /// <summary>Etiqueta do cartão de manobra na bag: "tecla J" ou "na coleção".</summary>
        string EtiquetaManobraBag(Catalogo.Item it)
        {
            int v = EquipadasDe(ModoDoCartao(it)).IndexOf(it.uid);
            return v >= 0 ? $"{NomeVaga} {IdentificadorVaga(v)}" : "na coleção";
        }

        /// <summary>Detalhe do cartão de manobra na bag: pôr numa tecla, trocar a da tecla escolhida ou tirar.</summary>
        void DetalheManobraBag(Catalogo.Item it)
        {
            string modo = ModoDoCartao(it);
            var eq = EquipadasDe(modo);
            mensagem.text = (string.IsNullOrEmpty(ultimaMsg) ? "" : ultimaMsg + "   ·   ") + TeclasDe(modo);
            var mb = DadosDe(modo, it.uid);
            if (mb == null) { estadoSel.text = ""; Botao1("Indisponível", Pv.Papel, false, null); return; }
            string nota = ExecutavelBag(modo, mb.id) ? "" : $" Animação em produção: por enquanto só fica na {NomeVaga}.";
            if (!Entrada.ModoToque && modo == "bike" && mb.id == "wheelie") nota += " Na bike: segure a tecla (ou C / Ctrl).";
            if (modo == "bike" && Bike.DePegs.Contains(mb.id) && !Bike.TemPegs(Bk)) nota += $" Precisa de pegs (Reelo Bikes, aba Peças) para ir para uma {NomeVaga}.";
            descSel.text = it.descricao + nota;
            int vaga = eq.IndexOf(mb.id);
            if (vaga >= 0)
            {
                estadoSel.text = $"Na {NomeVaga} {IdentificadorVaga(vaga)}"; estadoSel.color = Pv.VerdeTexto;
                Botao1($"Tirar da {NomeVaga}", Pv.Papel, true, () => Fazer(() => DesequiparBag(modo, mb.id, out var m)
                    ? (true, $"{mb.nome} saiu da {NomeVaga} {IdentificadorVaga(vaga)} (continua na coleção).") : (false, m),
                    modo == "ape" ? null : "manobra_desequipar", () => new JObject { ["loja"] = modo, ["manobra"] = mb.id }, $"{mb.nome} saiu da {NomeVaga} {IdentificadorVaga(vaga)} (continua na coleção).", modo));
                return;
            }
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            if (alvoBagDe != it.id || teclaAlvoBag < 0 || teclaAlvoBag >= eq.Count)
            {
                alvoBagDe = it.id;
                int livre = eq.IndexOf("");
                teclaAlvoBag = livre >= 0 ? livre : 0;
            }
            int alvo = teclaAlvoBag;
            string letra = IdentificadorVaga(alvo);
            var sai = string.IsNullOrEmpty(eq[alvo]) ? null : DadosDe(modo, eq[alvo]);
            // 03/11/2026 (Eduardo: "comprei e não deixa equipar"): manobra de peg sem pegs não mostra um "Pôr na tecla" verde que falha
            if (modo == "bike" && Bike.DePegs.Contains(mb.id) && !Bike.TemPegs(Bk)) { Botao1("Precisa de pegs (Reelo Bikes)", Pv.Papel, false, null); return; }
            string rotulo = sai == null ? $"Pôr na {NomeVaga} {letra}" : $"Trocar {sai.nome} ({letra})";
            Botao1(rotulo, Pv.Verde, true, () => Fazer(() => EquiparBag(modo, mb.id, alvo, out var m)
                ? (true, $"{mb.nome} na {NomeVaga} {letra}" + (sai == null ? "." : $" (saiu {sai.nome}, que continua na coleção).")) : (false, m),
                modo == "ape" ? null : "manobra_equipar", () => new JObject { ["loja"] = modo, ["manobra"] = mb.id, ["vaga"] = alvo },
                $"{mb.nome} na {NomeVaga} {letra}" + (sai == null ? "." : $" (saiu {sai.nome}, que continua na coleção)."), modo));
            Botao2($"{TituloVaga} {letra} ▸", Pv.Papel, true, () => { teclaAlvoBag = (teclaAlvoBag + 1) % eq.Count; AtualizarDetalhe(); });
        }
    }
}
