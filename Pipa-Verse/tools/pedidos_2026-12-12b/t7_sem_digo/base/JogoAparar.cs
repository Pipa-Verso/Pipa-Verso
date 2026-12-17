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
            if (item == null || presa == null || !presa.PontoPreso.HasValue) return false;
            var pe = presa.PeDoPoste; var no = presa.PontoPreso.Value;
            Equip.MandarParaPoste(estado.equip, item, pe.x, pe.y, pe.z, no.x, no.y, no.z);   // 11/12/2026 (item 4): + o nó, para pendurar de novo ao carregar
            estado.Salvar();
            penduradas[item.uid] = presa;
            CriarResgatePoste(item, presa);
            hud.Toast("Sua pipa enroscou no fio! Vá até o poste (marcado no mapa) e aperte E para jogar o réu nela.", "ruim", 4f);   // 11/12/2026 (itens 4 e 18)
            return true;
        }

        /// <summary>11/12/2026 (item 4): a pipa pendurada no fio de cada item do jogador que está "no poste" (uid → pendurada).</summary>
        readonly Dictionary<string, Pipa> penduradas = new Dictionary<string, Pipa>();

        /// <summary>03/11/2026: depois de carregar o save: refaz o marcador e o "E jogar o réu" das pipas que ficaram no poste.
        /// 11/12/2026 (item 4): a pipa volta pendurada no fio (<see cref="GarantirPendurada"/>, quando o setor dela carrega).</summary>
        public void RecriarResgatesPoste()
        {
            if (estado == null) return;
            foreach (var item in Equip.NoPoste(estado.equip).ToList()) MarcarPipaNoPoste(item);
        }

        /// <summary>
        /// 11/12/2026 (item 4, Eduardo: "a pedrinha/réu tem que voltar a ser jogada para resgatar a pipa presa no fio"): o único resgate
        /// é jogar o réu. Se a pipa do item não está pendurada (save recarregado, voltou do quarto, cidade reaberta), ela é pendurada de
        /// novo no nó salvo (save antigo, sem o nó: o cabo/poste mais perto acima do pé do poste), com a aparência dela, assim que o
        /// jogador está a até 150 m (o setor carregado: chão para o pé do poste e o lugar de jogar o réu). Devolve a pendurada ou null.
        /// </summary>
        Pipa GarantirPendurada(ItemEq item)
        {
            if (penduradas.TryGetValue(item.uid, out var p) && p != null && p.Enroscada) return p;
            if (pipa == null || jogador == null) return null;
            if (pipa.state == EstadoPipa.Cortada || pipa.state == EstadoPipa.Perdida) return null;   // a caída da mão não pode trocar de cara
            var pe = new Vector3(item.posteX, item.posteY, item.posteZ);
            var d = jogador.Posicao - pe; d.y = 0f;
            if (d.sqrMagnitude > 150f * 150f) return null;
            Vector3 no, eixo;
            if (item.noY != 0f) { no = new Vector3(item.noX, item.noY, item.noZ); if (!ObstaculosPipa.MaisPerto(no, 1f, out _, out eixo)) eixo = Vector3.right; }
            else if (!ObstaculosPipa.MaisPerto(pe + Vector3.up * 7f, 8f, out no, out eixo)) no = pe + Vector3.up * 7f;
            if (item.noY == 0f) { item.noX = no.x; item.noY = no.y; item.noZ = no.z; item.posteX = no.x; item.posteZ = no.z; estado.Salvar(); }   // save antigo: grava o nó achado (o réu acha o item pelo pé do poste)
            // pendura com a aparência DESTE item: veste a pipa do jogador com ele um instante (guardada, ninguém vê) e devolve a equipada
            var eq = estado.equip; string antes = eq.pipa;
            eq.pipa = item.uid; AplicarPipaEquipada();
            p = pipa.PendurarCopia(no, eixo);
            eq.pipa = antes; AplicarPipaEquipada();
            penduradas[item.uid] = p;
            CriarResgatePoste(item, p);
            return p;
        }

        void CriarResgatePoste(ItemEq item, Pipa presa)
        {
            RemoverResgatePoste(item.uid, false);
            string uid = item.uid;
            var pos = new Vector3(item.posteX, item.posteY + 0.05f, item.posteZ);
            if (presa != null && presa.PontoPreso.HasValue) pos = LugarDoReu(pos, presa.PontoPreso.Value);   // 11/12/2026 (item 4)
            // 11/12/2026 (Eduardo, item 4): o E sempre joga o réu na pipa pendurada (JogoReu.JogarReu; o acerto devolve a pipa,
            // EntregarPipaDoReu). Não existe mais o "resgatar a pipa" direto.
            resgatesPoste[uid] = Interativos.Criar("resgatar_pipa_" + uid, pos, "jogar o réu na pipa", alcanceResgatePoste, () =>
            {
                var it = Equip.De(estado.equip, uid);
                if (it == null || it.local != "poste") { RemoverResgatePoste(uid); return; }
                var alvo = GarantirPendurada(it);
                if (alvo == null || !alvo.PontoPreso.HasValue) { hud.Toast("A pipa ainda não apareceu no fio: chegue mais perto do poste.", "neutro", 2.5f); return; }
                if (!ReuEmAndamento) JogarReu(alvo, alvo.PontoPreso.Value);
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
            if (estado == null || (marcasPosteT -= Time.deltaTime) > 0f) return;   // 11/12 (item 4): a pendurada não depende do GPS
            marcasPosteT = 1f;
            foreach (var item in Equip.NoPoste(estado.equip).ToList()) { MarcarPipaNoPoste(item); GarantirPendurada(item); }   // 11/12 (item 4)
        }

        void RemoverResgatePoste(string uid, bool tirarDoMapa = true)
        {
            if (resgatesPoste.TryGetValue(uid, out var it) && it != null) Destroy(it.gameObject);
            resgatesPoste.Remove(uid);
            if (!tirarDoMapa) return;
            penduradas.Remove(uid);
            gps?.RemoverMarcador(MARCA_PIPA_POSTE + uid);   // 11/12/2026 (item 18): saiu do poste, sai do mapa
        }
    }
}
