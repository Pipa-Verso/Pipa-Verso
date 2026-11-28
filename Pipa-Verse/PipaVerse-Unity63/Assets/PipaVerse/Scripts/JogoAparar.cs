using System.Collections.Generic;
using System.Linq;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 29/10/2026 (item 9, Eduardo): o jogador cortou a pipa de um empinador no Rélo, ela ficou embolada na linha dele e ele recolheu a
    /// linha: a pipa foi APARADA e entra no equipamento (Bíblia P1 "Pipa cortada, captura e recuperação": o item capturado ocupa um
    /// espaço; o capturador recebe a pipa com aparência padrão — a pipa-modelo/skin do dono não é transferida). Vai para a bag; sem
    /// espaço na bag (só uma pipa além da equipada), vai para o baú da casa; sem espaço em nenhum, avisa.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Nível da pipa aparada de um empinador da rua (pipa comum da molecada).</summary>
        const int NIVEL_PIPA_APARADA = 1;

        /// <summary>Pipas aparadas nesta sessão (para o teste no Play conferir).</summary>
        public static int PipasAparadas { get; private set; }

        void AoApararPipa(string dono)
        {
            if (estado == null) return;
            var e = estado.equip;
            string local = Equip.CabeNaBag(e, "pipa") ? "bag" : Equip.CabeNoBau(e, 1) ? "bau" : null;
            if (local == null)
            {
                hud.Toast($"Você aparou a pipa de {dono}, mas a bag e o baú estão cheios — ela ficou com ele.", "neutro", 3.5f);
                return;
            }
            Equip.CriarPipa(e, NIVEL_PIPA_APARADA, "aparada", local, $"Pipa aparada de {dono}");
            estado.Salvar();
            PipasAparadas++;
            hud.Toast(local == "bag" ? $"Aparou a pipa de {dono}! Está na sua bag (Enter)." : $"Aparou a pipa de {dono}! A bag está cheia (Enter abre): foi para o baú da sua casa (casinha no mapa).", "bom", 3f);
        }

        // ------------------------------------------------------------ 03/11/2026 (item 16): resgatar a pipa enroscada no poste/fio
        // Eduardo: "quando a pipa enroscar no poste tem que ter opção de recuperar, ele não pode simplesmente perder a pipa; quando
        // resgatar, no inventário tem que aparecer a opção de RESTAURAR a pipa para usar de novo". A pipa fica "no poste"
        // (Equip.MandarParaPoste); no pé do poste aparece "E  resgatar a pipa"; ela volta rasgada (Equip.ResgatarDoPoste) e a bag
        // mostra "Restaurar por N RC" (Inventario, Equip.PrecoRestaurar).

        /// <summary>03/11/2026: distância (m) do pé do poste em que aparece o "E  resgatar a pipa".</summary>
        public float alcanceResgatePoste = 3f;
        readonly Dictionary<string, Interativo> resgatesPoste = new Dictionary<string, Interativo>();

        /// <summary>
        /// 03/11/2026: a pipa do jogador enroscou (chamar no lugar do Equip.MandarParaLoja em AoEnroscarMinhaPipa). Devolve falso se
        /// não deu para registrar (sem pipa equipada / sem a enroscada): aí vale o caminho antigo (loja).
        /// </summary>
        bool EnroscouNoPoste()
        {
            if (estado == null || pipa == null) return false;
            var item = Equip.PipaEquipada(estado.equip);
            var presa = pipa.UltimaEnroscada;
            if (item == null || presa == null) return false;
            var pe = presa.PeDoPoste;
            Equip.MandarParaPoste(estado.equip, item, pe.x, pe.y, pe.z);
            estado.Salvar();
            CriarResgatePoste(item, presa);
            hud.Toast("Sua pipa enroscou no fio! Vá até o pé do poste e aperte E para resgatar.", "ruim", 4f);
            return true;
        }

        /// <summary>03/11/2026: depois de carregar o save: refaz o "E  resgatar a pipa" das pipas que ficaram no poste (sem a pipa pendurada).</summary>
        public void RecriarResgatesPoste()
        {
            if (estado == null) return;
            foreach (var item in Equip.NoPoste(estado.equip).ToList())
                if (!resgatesPoste.TryGetValue(item.uid, out var it) || it == null) CriarResgatePoste(item, null);
        }

        void CriarResgatePoste(ItemEq item, Pipa presa)
        {
            RemoverResgatePoste(item.uid);
            string uid = item.uid;
            var pos = new Vector3(item.posteX, item.posteY + 0.05f, item.posteZ);
            resgatesPoste[uid] = Interativos.Criar("resgatar_pipa_" + uid, pos, "resgatar a pipa", alcanceResgatePoste, () => ResgatarDoPoste(uid, presa));
        }

        void RemoverResgatePoste(string uid)
        {
            if (resgatesPoste.TryGetValue(uid, out var it) && it != null) Destroy(it.gameObject);
            resgatesPoste.Remove(uid);
        }

        void ResgatarDoPoste(string uid, Pipa presa)
        {
            if (estado == null) return;
            var item = Equip.De(estado.equip, uid);
            if (item == null || item.local != "poste") { RemoverResgatePoste(uid); return; }
            if (!Equip.ResgatarDoPoste(estado.equip, item, out var destino, out var motivo)) { hud.Toast(motivo, "neutro", 3f); return; }
            presa?.Resgatar();
            RemoverResgatePoste(uid);
            estado.Salvar();
            AplicarPipaEquipada();
            hud.Toast(destino == "bag"
                ? $"Você tirou {item.nome} do poste, mas ela rasgou. Abra a bag (Enter) e toque em Restaurar ({Equip.PrecoRestaurar(estado.equip, item)} RC)."
                : $"Você tirou {item.nome} do poste (rasgada). A bag está cheia: ela foi para o baú da sua casa: leve para a bag e restaure.", "bom", 4.5f);
        }
    }
}
