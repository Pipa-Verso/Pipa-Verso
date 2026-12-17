using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using PipaVerse.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Pipas da coleção na bag (08/12/2026, Eduardo, vídeo 09.50.59: "aqui na minha bag tem que aparecer as três pipas que eu tenho ...
    /// pra eu poder escolher qual eu vou empinar"). Toda pipa comprada na Reelo Pipas é uma skin da coleção (<see cref="EstadoEquipamento.skins"/>)
    /// que veste a pipa equipada; antes a bag mostrava só a pipa equipada e trocar exigia ir à loja. Agora os Itens da bag trazem um
    /// cartão para cada pipa da coleção que não está na mão (e a "Pipa branca" de sempre quando a equipada está com outra), com o
    /// modelo dela na vitrine; "Empinar esta" veste a pipa equipada com ela (as mesmas peças, linha e carretel), como o "Aplicar na
    /// pipa" da loja (no online, a mesma rota do servidor: pipa_skin_aplicar).
    /// </summary>
    public partial class Inventario
    {
        /// <summary>Oferta do cartão de pipa da coleção na bag.</summary>
        const string OfertaPipaBag = "pp_bag";

        /// <summary>Cartões das pipas da coleção que não estão na mão agora (Itens da bag).</summary>
        void CartoesPipasDaColecao(List<Catalogo.Item> l)
        {
            var pipaEq = Equip.PipaEquipada(Eq);
            if (pipaEq == null || Eq.skins == null) return;
            string atual = pipaEq.skin ?? "";
            if (atual != "")
                l.Add(new Catalogo.Item { id = OfertaPipaBag + "_", oferta = OfertaPipaBag, uid = "", tipo = "pipa", eqTipo = "pipa", cor = UnityEngine.Color.white,
                    nome = Equip.NomePipaGratis, descricao = "A pipa de sempre, sem skin. Empinar esta: a sua pipa volta à aparência padrão (as peças, a linha e o carretel continuam os mesmos)." });
            foreach (var id in Eq.skins)
            {
                if (string.IsNullOrEmpty(id) || id == atual) continue;
                var sk = Catalogo.De(id);
                if (sk == null || sk.tipo != "skin") continue;
                l.Add(new Catalogo.Item { id = OfertaPipaBag + "_" + id, oferta = OfertaPipaBag, uid = "", tipo = "pipa", eqTipo = "pipa", cor = sk.cor, nome = sk.nome,
                    material = sk.material, corBaixo = sk.corBaixo, modeloRef = sk.modeloRef ?? "",
                    descricao = "Pipa da sua coleção. Empinar esta: a sua pipa fica com ela (as peças, a linha e o carretel continuam os mesmos)." });
            }
        }

        /// <summary>Detalhe: "Empinar esta" troca a aparência da pipa equipada.</summary>
        void DetalhePipaBag(Catalogo.Item it)
        {
            string id = it.id.Substring(OfertaPipaBag.Length + 1);
            var pipaEq = Equip.PipaEquipada(Eq);
            var sk = id == "" ? null : Catalogo.De(id);
            estadoSel.text = "Na sua coleção"; estadoSel.color = Pv.Tinta;
            string msg = $"{it.nome}: é esta que você vai empinar.";
            Botao1("Empinar esta", Pv.Verde, pipaEq != null && (id == "" || sk != null), () => Fazer(() =>
            {
                if (pipaEq == null) return (false, "Você não tem pipa equipada.");
                pipaEq.skin = id;
                pipaEq.material = sk != null ? sk.material : MaterialPipa.Papel;
                UnityEngine.Debug.Log($"[PipaBag] empinar '{(id == "" ? "padrão" : id)}' ({it.nome})");
                return (true, msg);
            }, "pipa_skin_aplicar", () => new JObject { ["skin"] = id }, msg));
        }
    }
}
