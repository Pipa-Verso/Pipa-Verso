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
    /// espaço na bag (só uma pipa além da equipada), vai para o baú do quarto (02/12/2026: sem limite).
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
            // 02/12/2026 (item 4): bag cheia = baú do quarto (sem limite: nunca mais "a bag e o baú estão cheios")
            string local = Equip.LocalParaNovo(e, "pipa");
            Equip.CriarPipa(e, NIVEL_PIPA_APARADA, "aparada", local, $"Pipa aparada de {dono}");
            estado.Salvar();
            PipasAparadas++;
            hud.Toast(local == "bag" ? $"Aparou a pipa de {dono}! Está na sua bag (Enter)." : $"Aparou a pipa de {dono}! {Equip.MsgMochilaCheia}", "bom", 3f);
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
            hud.Toast("Sua pipa enroscou no fio! Vá até o poste (marcado no mapa) e aperte E para jogar o réu nela.", "ruim", 4f);   // 11/12/2026 (itens 4 e 18)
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
            if (presa != null && presa.PontoPreso.HasValue) pos = LugarDoReu(pos, presa.PontoPreso.Value);   // 11/12/2026 (item 4)
            // 11/12/2026 (Eduardo, item 4: "a pedrinha/réu tem que voltar a ser jogada para resgatar a pipa presa no fio"): com a pipa
            // pendurada no fio, o E no pé do poste joga o réu nela (JogoReu.JogarReu; o acerto devolve a pipa, ReuQuadro); sem ela
            // pendurada (save recarregado: a pendurada não volta) fica o resgate de antes
            resgatesPoste[uid] = Interativos.Criar("resgatar_pipa_" + uid, pos, presa != null ? "jogar o réu na pipa" : "resgatar a pipa", alcanceResgatePoste, () =>
            {
                if (presa != null && presa.Enroscada && presa.PontoPreso.HasValue) { if (!ReuEmAndamento) JogarReu(presa, presa.PontoPreso.Value); return; }
                ResgatarDoPoste(uid, presa);
            });
            // 11/12/2026 (Eduardo, item 18: "a pipa presa no fio tem que aparecer SEMPRE no mapa e no minimapa"): marcador preso no aro
            MarcarPipaNoPoste(item);
        }

        /// <summary>
        /// 11/12/2026 (item 4): de onde se joga o réu — embaixo do nó o réu não sai ("A pipa está bem em cima de você"): o primeiro
        /// chão andável (NavMesh) a 4–6 m do nó, na horizontal, com vista livre até ele; sem nenhum, o pé do poste.
        /// </summary>
        static Vector3 LugarDoReu(Vector3 pe, Vector3 no)
        {
            foreach (float r in new[] { 4f, 5f, 6f })
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    var c = new Vector3(no.x + Mathf.Cos(a) * r, pe.y, no.z + Mathf.Sin(a) * r);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(c, out var h, 1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    var olho = h.position + Vector3.up * 1.6f; var d = no - olho;
                    if (Physics.Raycast(olho, d.normalized, d.magnitude - 0.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                    return h.position + Vector3.up * 0.05f;
                }
            return pe;
        }

        const string MARCA_PIPA_POSTE = "minha_pipa_poste_";
        float marcasPosteT;
        /// <summary>11/12/2026 (item 18): marcador da pipa no poste (minimapa e mapa grande; longe, fica preso na borda do minimapa).</summary>
        void MarcarPipaNoPoste(ItemEq item)
        {
            if (gps == null || item == null) return;
            string id = MARCA_PIPA_POSTE + item.uid;
            gps.Marcador(id, "Minha pipa presa no fio", "ponto", new Vector3(item.posteX, item.posteY, item.posteZ), id, fixoNoAro: true, ancorado: true);
            gps.TrocarIcone(id, "conserto_pipa");
            gps.MostrarMarcador(id, true);
        }

        /// <summary>11/12/2026 (item 18): a cada 1 s garante o marcador de toda pipa que está no poste (o GPS pode nascer depois do save).</summary>
        void AtualizarMarcasPoste()
        {
            if (estado == null || gps == null || (marcasPosteT -= Time.deltaTime) > 0f) return;
            marcasPosteT = 1f;
            foreach (var item in Equip.NoPoste(estado.equip)) MarcarPipaNoPoste(item);
        }

        void RemoverResgatePoste(string uid)
        {
            if (resgatesPoste.TryGetValue(uid, out var it) && it != null) Destroy(it.gameObject);
            resgatesPoste.Remove(uid);
            gps?.RemoverMarcador(MARCA_PIPA_POSTE + uid);   // 11/12/2026 (item 18): saiu do poste, sai do mapa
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
                : $"Você tirou {item.nome} do poste (rasgada). {Equip.MsgMochilaCheia} Leve para a bag e restaure.", "bom", 4.5f);
        }
    }
}
