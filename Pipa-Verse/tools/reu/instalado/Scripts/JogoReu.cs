using System.Linq;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo: "quando a pipa fica presa nos fios dos postes não tem como pegar elas então preciso que faça uma coisa:
    /// colocar a opção quando a pipa estiver enroscada ao olhar pra ela 'jogar réu' e surge uma linha do bolso do jogador com uma
    /// pedra na ponta e rodando no ar em direção à pipa e consegue resgatá-la de volta do fio").
    /// Olhando (centro da câmera) para uma pipa enroscada num poste/fio (<see cref="PipasEnroscadas"/>), a até
    /// <see cref="ConfigReu.alcance"/> m e sem nada no caminho, aparece "E  jogar réu" (o mesmo E dos outros interativos; só quando
    /// não há interativo perto, então não briga com o "E resgatar a pipa" do pé do poste nem com bike/skate). O réu (ReuPipa/ReuFisica)
    /// sai do bolso, gira e é arremessado; a linha deitou por cima do fio perto da pipa = enroscou, o jogador puxa e a pipa vem.
    /// Errou: a linha volta e pode jogar de novo. Pipa do jogador volta para ele (não vai para a loja); pipa de NPC presa no fio
    /// vira pipa achada no equipamento (na pipa, quem pega fica).
    /// </summary>
    public partial class Jogo
    {
        ConfigReu cfgReu;
        ReuPipa reu;
        Pipa reuAlvo;
        string reuItemUid;
        bool reuDoJogador;
        FaseReu reuFaseVista;

        /// <summary>Contagens desta sessão (o teste no Play lê).</summary>
        public static int ReuArremessos, ReuAcertos, ReuErros, ReuResgatadas;
        /// <summary>Último resultado (o teste no Play lê): "acertou", "caiu perto" ou o motivo do erro.</summary>
        public static string ReuUltimo = "";
        /// <summary>O réu atual (o teste no Play lê as fases/medições).</summary>
        public ReuPipa ReuAtual => reu;
        /// <summary>O jogador está com o réu na mão (girando, no ar, puxando ou recolhendo).</summary>
        public bool ReuEmAndamento => reu != null && reu.Fisica != null && reu.Fisica.Ativo;

        ConfigReu CfgReu => cfgReu ?? (cfgReu = ConfigReu.Carregar());

        /// <summary>
        /// No fim do DemoDepoisDaEntrada, sem interativo perto: olhando para uma pipa enroscada, mostra "E  jogar réu" e joga no E.
        /// Verdadeiro = cuidou do aviso.
        /// </summary>
        bool OferecerReu()
        {
            if (jogador == null || pipa == null || pipa.InWorld || estado == null || (planador != null && planador.Ativo) || jogador.congelado) return false;
            var alvo = PipaParaReu(out var mira);
            if (alvo == null) return false;
            if (FioNoCaminhoDoReu(alvo, mira)) { hud.Prompt("Tem fio no caminho do réu: chegue mais perto da pipa"); return true; }
            hud.Prompt("E  jogar réu");
            if (entrada.acoes.interact) JogarReu(alvo, mira);
            return true;
        }

        /// <summary>A pipa enroscada mais perto do centro da tela (dentro do ângulo e do alcance, sem nada no caminho), e o ponto do fio mirado.</summary>
        public Pipa PipaParaReu(out Vector3 mira)
        {
            mira = default;
            var c = CfgReu;
            var cam = rig != null ? rig.camera : Camera.main;
            if (cam == null || jogador == null) return null;
            var co = cam.transform.position; var fw = cam.transform.forward;
            var pe = jogador.Posicao;
            Pipa melhor = null; float melhorAng = c.anguloMira; Vector3 melhorNo = default;
            foreach (var p in PipasEnroscadas.Todas)
            {
                if (p == null || !p.Enroscada) continue;
                var no = p.PontoPreso; if (!no.HasValue) continue;
                var P = no.Value;
                var dh = P - pe; dh.y = 0f; float d = dh.magnitude;
                if (d > c.alcance || d < c.alcanceMin) continue;
                float ang = Mathf.Min(Vector3.Angle(fw, P - co), Vector3.Angle(fw, p.position - co));
                if (ang > melhorAng) continue;
                if (!VisivelReu(co, P) && !VisivelReu(co, p.position)) continue;
                melhor = p; melhorAng = ang; melhorNo = P;
            }
            if (melhor == null) return null;
            // onde ele mira: o fio que passa no centro da tela perto do nó (senão, o próprio nó)
            mira = melhorNo;
            if (ObstaculosPipa.Toca(co, co + fw * (c.alcance + 15f), c.raioMiraFio, out var pf, out var eixo) && Mathf.Abs(eixo.y) < 0.7f
                && (pf - melhorNo).sqrMagnitude <= c.toleranciaNo * c.toleranciaNo * 4f)
                mira = pf;
            return melhor;
        }

        // previsão do arco (sem erro de mira) para o aviso; refeita a cada 0,25 s ou quando muda o alvo
        ConfigReu cfgPrevisao; Pipa previsaoAlvo; float previsaoEm = -9f; bool previsaoFio;
        bool FioNoCaminhoDoReu(Pipa alvo, Vector3 mira)
        {
            if (alvo == previsaoAlvo && Time.time - previsaoEm < 0.25f) return previsaoFio;
            if (cfgPrevisao == null) { cfgPrevisao = JsonUtility.FromJson<ConfigReu>(JsonUtility.ToJson(CfgReu)); cfgPrevisao.dispersaoBase = cfgPrevisao.dispersaoPorMetro = 0f; }
            var f = new ReuFisica(cfgPrevisao, 0);
            var mao = MaoDoReu();
            previsaoFio = f.Planejar(mao, jogador.Posicao, alvo.PontoPreso.Value, mira, alvo.position, out _) && f.FioNoCaminho(mao);
            previsaoAlvo = alvo; previsaoEm = Time.time;
            return previsaoFio;
        }

        static bool VisivelReu(Vector3 de, Vector3 para)
        {
            var d = para - de; float L = d.magnitude;
            if (L < 0.5f) return true;
            return !Physics.Raycast(de, d / L, L - 0.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Joga o réu em <paramref name="alvo"/> (também usado pelo teste no Play). Falso = não deu para jogar (motivo no aviso).</summary>
        public bool JogarReu(Pipa alvo, Vector3 mira)
        {
            if (alvo == null || !alvo.Enroscada || ReuEmAndamento || estado == null) return false;
            var c = CfgReu;
            // de quem é: a do jogador está "no poste" no equipamento (JogoAparar.EnroscouNoPoste); a de NPC vira pipa achada
            reuDoJogador = pipa != null && alvo.owner == pipa.owner;
            reuItemUid = null;
            var e = estado.equip;
            if (reuDoJogador)
            {
                var pe = alvo.PeDoPoste;
                var item = Equip.NoPoste(e).OrderBy(i => (new Vector2(i.posteX - pe.x, i.posteZ - pe.z)).sqrMagnitude).FirstOrDefault();
                if (item != null && (new Vector2(item.posteX - pe.x, item.posteZ - pe.z)).sqrMagnitude < 1f) reuItemUid = item.uid;
                bool semPipa = Equip.PipaEquipada(e) == null;
                if (reuItemUid != null && !semPipa && !Equip.CabeNaBag(e, "pipa") && !Equip.CabeNoBau(e, 1)) { hud.Toast("A bag e o baú estão cheios: abra espaço para trazer a pipa.", "neutro", 3f); return false; }
            }
            else if (!Equip.CabeNaBag(e, "pipa") && !Equip.CabeNoBau(e, 1)) { hud.Toast("A bag e o baú estão cheios: não cabe a pipa achada.", "neutro", 3f); return false; }

            if (reu == null)
            {
                reu = ReuPipa.Criar(c);
                reu.mao = MaoDoReu;
                reu.pes = () => jogador.Posicao;
                reu.maoEsq = MaoEsqDoReu;
                reu.giroMaoEsq = GiroMaoEsq;
                reu.eixoMeada = () => CfgReu.eixoCanalEsquerda;
                reu.aoPasso = ReuQuadro;
            }
            var f = reu.Novo(System.Environment.TickCount);
            var mao = MaoDoReu();
            if (!f.Planejar(mao, jogador.Posicao, alvo.PontoPreso.Value, mira, alvo.position, out var motivo)) { hud.Toast(motivo, "neutro", 2.5f); return false; }
            f.AoMudarFase += AoMudarFaseReu;
            // vira de frente para a pipa e fica no lugar (sem andar) enquanto joga
            var d = mira - jogador.Posicao; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) { jogador.facing = Tri.YawDe(d); jogador.transform.rotation = Tri.Rot(jogador.facing); }
            jogador.congelado = true;
            reuOrigem = jogador.transform.position; reuRot = Tri.Rot(jogador.facing);
            reuAlvo = alvo; reuFaseVista = FaseReu.Nenhuma;
            ReuArremessos++;
            f.MaoEsquerda = MaoEsqDoReu();
            f.Comecar(MaoDoReu(), jogador.Posicao);
            return true;
        }

        /// <summary>
        /// De onde a linha sai na mão direita (animação aprovada do 2B): girando/arremessando = a PINÇA polegar–indicador (meio entre as
        /// pontas do polegar e do indicador); puxando/recolhendo = o CANAL da mão fechada (entre a mão e a base do dedo médio).
        /// Sem os ossos dos dedos: o ponto do 2B no espaço do osso (<see cref="ConfigReu.pincaDireitaLocal"/>…); sem nada, a mão.
        /// </summary>
        Vector3 MaoDoReu()
        {
            var f = reu != null ? reu.Fisica : null;
            bool canal = f != null && (f.Fase == FaseReu.Puxar || f.Fase == FaseReu.Recolher);
            return PontoMao(false, canal);
        }

        /// <summary>A meada na mão esquerda (canal da mão esquerda fechada).</summary>
        Vector3 MaoEsqDoReu() => PontoMao(true, true);

        Vector3 PontoMao(bool esquerda, bool canal)
        {
            var c = CfgReu;
            var v = esquerda ? (canal ? c.meadaEsquerda : c.canalEsquerda) : (canal ? c.canalDireita : c.pincaDireita);
            if (OssoMaoReu(esquerda, out var mao, out var rep)) return mao.position + (mao.rotation * Quaternion.Inverse(rep)) * v;
            var p = jogador.PosicaoMao();
            return esquerda ? p - Tri.Direita(jogador.facing) * 0.5f : p;
        }

        /// <summary>A rotação do osso da mão agora relativa ao repouso (para pôr a meada no canal da mão esquerda).</summary>
        public Quaternion GiroMaoEsq()
        {
            return OssoMaoReu(true, out var mao, out var rep) ? mao.rotation * Quaternion.Inverse(rep) : Tri.Rot(jogador.facing);
        }

        // osso da mão e a rotação de repouso dele no espaço da raiz do Genies (a mesma conta do PoseCalculadaGenies.MedirRepouso)
        Transform ossoReuD, ossoReuE; Quaternion repReuD = Quaternion.identity, repReuE = Quaternion.identity;
        bool OssoMaoReu(bool esquerda, out Transform mao, out Quaternion rep)
        {
            mao = esquerda ? ossoReuE : ossoReuD; rep = esquerda ? repReuE : repReuD;
            var per = jogador != null ? jogador.personagem : null;
            if (mao != null && per != null && mao.IsChildOf(jogador.transform)) return true;
            mao = null;
            if (per == null) return false;
            string nome = esquerda ? "LeftHand" : CfgReu.ossoMao;
            var pc = jogador.GetComponentInChildren<PoseCalculadaGenies>(true);
            Transform raiz = null;
            if (pc != null)
            {
                raiz = typeof(PoseCalculadaGenies).GetField("raiz", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(pc) as Transform;
                if (raiz != null) mao = pc.Osso(nome);
            }
            if (raiz == null) raiz = per.Animator != null ? per.Animator.transform : per.transform;
            if (mao == null) mao = Tri.Achar(raiz, nome);
            if (mao == null) return false;
            rep = Quaternion.Inverse(raiz.rotation) * mao.rotation;   // sem pele com este osso: a pose atual faz de repouso
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                int k = System.Array.IndexOf(smr.bones, mao);
                if (k < 0 || k >= smr.sharedMesh.bindposes.Length) continue;
                rep = Quaternion.Inverse(raiz.rotation) * smr.transform.rotation * smr.sharedMesh.bindposes[k].inverse.rotation;
                break;
            }
            if (esquerda) { ossoReuE = mao; repReuE = rep; } else { ossoReuD = mao; repReuD = rep; }
            return true;
        }

        /// <summary>
        /// A animação aprovada do 2B no corpo: pose calculada (PoseCalculadaGenies, como os golpes) quadro a quadro, no lugar e na
        /// direção de onde o jogador jogou. Pegar uma vez; Girar e Puxar/Recolher em laço; Arremessar uma vez, e continua no voo e
        /// no enrosco (a pedra sai no q7, a física manda depois).
        /// </summary>
        void PoseDoReu(ReuFisica f)
        {
            if (jogador == null) return;
            string clipe = CfgReu.Clipe(f.Fase); float t = f.TempoNaFase;
            if (f.Fase == FaseReu.Voo || f.Fase == FaseReu.Enroscou) { clipe = CfgReu.clipeArremessar; t = f.TempoNoArremesso; }
            int n = string.IsNullOrEmpty(clipe) ? 0 : PoseCalculadaGenies.Quadros(clipe);
            if (n == 0) return;
            bool laco = f.Fase == FaseReu.Girar || f.Fase == FaseReu.Puxar || f.Fase == FaseReu.Recolher;
            // 11/11/2026 Eduardo "faz mais rápido": o laço do puxar toca na velocidade da linha (clipe aprovado = velocidadePuxarClipe m/s)
            float clipeVel = Mathf.Max(0.01f, CfgReu.velocidadePuxarClipe);
            if (f.Fase == FaseReu.Puxar) t *= CfgReu.velocidadePuxar / clipeVel;
            if (f.Fase == FaseReu.Recolher) t *= Mathf.Min(CfgReu.velocidadeRecolher / clipeVel, CfgReu.velocidadePoseMax);   // recolher = o laço do puxar mais rápido
            float q = t * CfgReu.fpsPose;
            q = laco ? Mathf.Repeat(q, n) : Mathf.Min(q, n - 1);
            jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
            jogador.PoseCena(clipe, q, reuOrigem, reuRot);
            reuPoseAtiva = true;
        }
        Vector3 reuOrigem; Quaternion reuRot = Quaternion.identity; bool reuPoseAtiva;

        void FimPoseDoReu()
        {
            if (!reuPoseAtiva || jogador == null) return;
            reuPoseAtiva = false;
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.PesoPernas = 1f;
        }

        /// <summary>Encaixe da animação do 2B: cada fase toca o clipe aprovado (vazio = fica na pose atual).</summary>
        void AoMudarFaseReu(FaseReu f)
        {
            reuFaseVista = f;
            // a animação aprovada é pose calculada (PoseDoReu, todo quadro): o Jogador.Animar não passa por cima dela (PoseCenaAtiva)
            if (f == FaseReu.Nenhuma) FimPoseDoReu();
            else if (reu != null && reu.Fisica != null) PoseDoReu(reu.Fisica);
            if (f == FaseReu.Recolher && reu != null)
            {
                var m = reu.Fisica.MotivoErro;
                hud.Toast(m == "enroscou no fio errado" ? "O réu enroscou no fio errado! Recolhendo a linha — tente de novo."
                                                       : "Errou o réu! Recolhendo a linha — tente de novo.", "ruim", 2.5f);
            }
            if (f == FaseReu.Nenhuma) FimReu();
        }

        /// <summary>Todo quadro do réu: a pipa vem com a linha, e cancela se o jogador sair do lugar / soltar a pipa / a pipa sumir.</summary>
        void ReuQuadro(ReuPipa r)
        {
            var f = r.Fisica;
            if (!f.Ativo) return;
            if (reuAlvo == null || (!reuAlvo.Enroscada && f.Fase != FaseReu.Recolher)) { f.Cancelar("a pipa sumiu"); return; }   // Nenhuma/Recolher: o AoMudarFase cuida do fim
            if ((jogador.Posicao - f.PesInicio).sqrMagnitude > CfgReu.distanciaCancelar * CfgReu.distanciaCancelar || pipa.InWorld) { f.Abortar(); return; }
            if (reuAlvo.Enroscada) f.PontaPipa = reuAlvo.position;
            PoseDoReu(f);
            if (f.Fase == FaseReu.Puxar && f.PuxandoPipa) reuAlvo.PuxarNoPreso(f.NoPipa, CfgReu.cordaPuxando);
        }

        void FimReu()
        {
            if (jogador != null) jogador.congelado = false;
            var f = reu != null ? reu.Fisica : null;
            if (f == null) return;
            f.AoMudarFase -= AoMudarFaseReu;
            if (f.Acertou && reuAlvo != null && reuAlvo.Enroscada) EntregarPipaDoReu(f.Caiu);
            else { ReuErros++; ReuUltimo = string.IsNullOrEmpty(f.MotivoErro) ? "errou" : f.MotivoErro; }
            reuAlvo = null;
        }

        /// <summary>A pipa saiu do fio: a do jogador volta para ele; a de NPC fica com ele (pipa achada).</summary>
        void EntregarPipaDoReu(bool caiu)
        {
            var c = CfgReu;
            var e = estado.equip;
            string dono = reuAlvo.owner;
            string msg;
            if (reuDoJogador && reuItemUid != null)
            {
                var item = Equip.De(e, reuItemUid);
                if (item == null || item.local != "poste" || !Equip.ResgatarDoPoste(e, item, out var destino, out var motivo))
                {
                    hud.Toast("A pipa soltou do fio, mas não coube no equipamento.", "neutro", 3f);
                    reuAlvo.Resgatar(); ReuErros++; ReuUltimo = "sem espaço"; return;
                }
                item.rasgada = c.resgatadaRasga;   // 11/11/2026 Eduardo: a resgatada pelo réu também volta rasgada e precisa de conserto (Equip.Restaurar)
                RemoverResgatePoste(item.uid);
                msg = destino == "bag" ? $"Você tirou {item.nome} do fio com o réu! Está com você de novo." : $"Você tirou {item.nome} do fio com o réu! A bag está cheia: ela foi para o baú da sua casa.";
                if (item.rasgada) msg += " Ela rasgou no fio: restaure na bag (Enter) antes de soltar.";
            }
            else if (reuDoJogador)
            {
                // a do jogador sem registro "no poste" (foi para a loja): solta do fio e some; a loja continua com ela
                msg = "Você tirou a pipa do fio com o réu! (ela já estava na loja)";
            }
            else
            {
                string local = Equip.CabeNaBag(e, "pipa") ? "bag" : Equip.CabeNoBau(e, 1) ? "bau" : null;
                if (local == null) { hud.Toast($"A pipa de {dono} soltou do fio, mas a bag e o baú estão cheios.", "neutro", 3f); reuAlvo.Resgatar(); ReuErros++; ReuUltimo = "sem espaço"; return; }
                var achada = Equip.CriarPipa(e, c.nivelPipaAchada, "achada", local, $"Pipa achada de {dono}");
                if (achada != null) achada.rasgada = c.resgatadaRasga;   // 11/11/2026 Eduardo: volta rasgada, precisa de conserto
                msg = local == "bag" ? $"Você pegou a pipa de {dono} do fio com o réu! Quem pega fica: está na sua bag (Enter)."
                                     : $"Você pegou a pipa de {dono} do fio com o réu! A bag está cheia: foi para o baú da sua casa.";
                if (achada != null && achada.rasgada) msg += " Ela rasgou no fio: restaure antes de soltar.";
            }
            reuAlvo.Resgatar();
            estado.Salvar();
            AplicarPipaEquipada();
            ReuAcertos++; ReuResgatadas++; ReuUltimo = caiu ? "caiu perto" : "acertou";
            hud.Toast(caiu ? msg.Replace("do fio com o réu!", "do fio com o réu (ela caiu aqui perto e você pegou)!") : msg, "bom", 3.5f);
        }
    }
}
