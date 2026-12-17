using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (TAREFA 3; Eduardo: o personagem olha para o céu cheio de pipas e nada diz como subir a dele) — ajustes lidos de
    /// Resources/Hud/dica_pipa_ceu.json (JsonUtility; campo que faltar fica com o valor daqui).
    /// </summary>
    [System.Serializable]
    public class ConfigDicaPipaCeu
    {
        /// <summary>A câmera tem que olhar pelo menos isto acima do horizonte (graus) para contar como "olhando para o céu".</summary>
        public float anguloCeuGraus = 25f;
        /// <summary>Tempo seguido (s) olhando para o céu antes de a dica ser pedida.</summary>
        public float segundosOlhandoCeu = 0.6f;
        /// <summary>Depois de soltar a pipa, mostrar em seguida dar linha, puxar, recolher e manobras (uma por vez).</summary>
        public bool passosDepoisDeSoltar = true;
        /// <summary>Tempo (s) fazendo a ação ensinada (dar linha, puxar, recolher) para ela contar como aprendida.</summary>
        public float segundosAcaoParaAprender = 0.4f;
        /// <summary>Textos, tempo na tela e repetições de cada dica (formato do <see cref="DefDicaControle"/>).</summary>
        public List<DefDicaControle> dicas = new List<DefDicaControle>();
    }

    /// <summary>
    /// 11/11/2026 (TAREFA 3): dica de controle da pipa disparada por OLHAR PARA O CÉU. Usa o sistema genérico
    /// <see cref="DicaControle"/> (o da TAREFA 2: uma dica por vez, no rodapé, sem cobrir a fala nem a missão); as dicas daqui são
    /// registradas na lista dele em tempo de execução (o arquivo da T2 não é tocado).
    ///
    /// Gatilho: câmera do jogo ≥ <see cref="ConfigDicaPipaCeu.anguloCeuGraus"/> acima do horizonte por
    /// <see cref="ConfigDicaPipaCeu.segundosOlhandoCeu"/>, fora do Prólogo/loja/bag/mapa/diálogo, a pé (sem bike, skate ou planador),
    /// com a pipa guardada (sem empinar). Então:
    ///  · pipa pronta (<see cref="Equip.PodeEmpinar"/>)  → "pipa_subir" (F solta; clique direito dá linha); some ao soltar a pipa;
    ///  · sem pipa / pipa na loja                      → "pipa_sem_pipa" (Reelo Pipas pelo mapa, ou equipar pela bag);
    ///  · pipa presa no poste                          → "pipa_no_poste" (E no pé do poste);
    ///  · outro motivo (rasgada, sem linha, nível)     → "pipa_nao_pode" (com o motivo do Equip).
    /// Soltou a pipa: "pipa_subir" vira aprendida e entram, um por vez, "pipa_dar_linha", "pipa_puxar", "pipa_recolher" e
    /// "pipa_manobras" (ou "pipa_manobras_vazia"). Cada passo vira aprendido quando o jogador faz a ação (e sai da fila se ele
    /// fizer antes de aparecer). Aprendida = flag "dica_aprendida_&lt;id&gt;" em <see cref="EstadoDemo.itens"/> (mesmo jeito do
    /// "ja_soltou_pipa"; nenhum campo novo no save) e não aparece mais. Sem aprender, o limite por sessão e a espera entre
    /// repetições vêm do JSON.
    /// Chamado a cada quadro por <see cref="DicaPipaCeuGancho"/> (LateUpdate, depois do Jogo.Update).
    /// </summary>
    public partial class Jogo
    {
        const string ARQ_DICA_PIPA_CEU = "Hud/dica_pipa_ceu";
        // a flag do save usa o PREFIXO_DICA_APRENDIDA ("dica_aprendida_") do JogoDicaCorrer.cs (T2)
        static readonly string[] PassosPipaNoAr = { "pipa_dar_linha", "pipa_puxar", "pipa_recolher", "pipa_manobras" };

        ConfigDicaPipaCeu cfgDicaPipa;
        readonly Dictionary<string, DefDicaControle> modelosDicaPipa = new Dictionary<string, DefDicaControle>();
        readonly Dictionary<string, DefDicaControle> dicasPipaRegistradas = new Dictionary<string, DefDicaControle>();
        DicaControle dicasPipa;
        float dicaPipaProcurarEm, olhandoCeuT, linhaT, puxarT, recolherT;
        bool empinandoAntDica;

        /// <summary>Ângulo (graus) da câmera do jogo acima do horizonte agora (para teste por script).</summary>
        public float AnguloCameraCeu => rig != null && rig.camera != null ? Mathf.Asin(Mathf.Clamp(rig.camera.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg : 0f;
        /// <summary>Id da dica de controle na tela agora ("" = nenhuma), para teste por script.</summary>
        public string DicaAtual => dicasPipa != null ? dicasPipa.Atual : "";

        bool DicaPipaAprendida(string id) => estado != null && estado.Tem(PREFIXO_DICA_APRENDIDA + id);

        void MarcarDicaPipa(string id)
        {
            if (dicasPipa != null) dicasPipa.Aprendeu(id);
            if (estado != null && !estado.Tem(PREFIXO_DICA_APRENDIDA + id)) estado.Adicionar(PREFIXO_DICA_APRENDIDA + id);   // grava (respeita SemGravar)
        }

        /// <summary>Pega o DicaControle do HUD (o da T2) e registra as dicas da pipa. Falso = ainda não dá.</summary>
        bool PrepararDicaPipa()
        {
            if (dicasPipa != null) return true;
            if (hud == null || hud.canvas == null || entrada == null || rig == null) return false;
            if (Time.unscaledTime < dicaPipaProcurarEm) return false;
            dicaPipaProcurarEm = Time.unscaledTime + 1f;   // tenta no máximo 1×/s
            if (cfgDicaPipa == null)
            {
                cfgDicaPipa = new ConfigDicaPipaCeu();
                var ta = Resources.Load<TextAsset>(ARQ_DICA_PIPA_CEU);
                if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, cfgDicaPipa); } catch (System.Exception e) { Debug.LogWarning($"[DicaPipaCeu] {ARQ_DICA_PIPA_CEU}.json ilegível: {e.Message}"); } }
                else Debug.LogWarning($"[DicaPipaCeu] falta Resources/{ARQ_DICA_PIPA_CEU}.json");
                cfgDicaPipa.dicas ??= new List<DefDicaControle>();
                foreach (var d in cfgDicaPipa.dicas) if (d != null && !string.IsNullOrEmpty(d.id)) modelosDicaPipa[d.id] = d;
            }
            // um DicaControle só no HUD: o do Jogo (T2, JogoDicaCorrer.DicasDeControle), já ligado ao save e aos bloqueios
            var dc = DicasDeControle();
            if (dc == null) return false;
            // cópias de trabalho (os marcadores {letra}, {motivo}... são trocados nelas antes de cada pedido)
            var lista = dc.Config.dicas;
            foreach (var kv in modelosDicaPipa)
            {
                lista.RemoveAll(x => x != null && x.id == kv.Key);
                var c = new DefDicaControle
                {
                    id = kv.Key, sobretitulo = kv.Value.sobretitulo, segundosNaTela = kv.Value.segundosNaTela,
                    vezesPorSessao = kv.Value.vezesPorSessao, segundosEntreRepeticoes = kv.Value.segundosEntreRepeticoes,
                    teclado = new TextoDicaControle(), controle = new TextoDicaControle(), toque = new TextoDicaControle(),
                };
                lista.Add(c);
                dicasPipaRegistradas[kv.Key] = c;
            }
            dicasPipa = dc;
            return true;
        }

        /// <summary>Preenche a cópia de trabalho da dica <paramref name="idModelo"/> (marcadores trocados) e devolve o id registrado.</summary>
        string PreencherDicaPipa(string idModelo, string idRegistrado, string motivo = "")
        {
            if (!modelosDicaPipa.TryGetValue(idModelo, out var m) || !dicasPipaRegistradas.TryGetValue(idRegistrado, out var c)) return null;
            string letra = "", nomeManobra = "";
            var vagas = estado?.pipaManobras?.equipadas;
            if (vagas != null)
                for (int i = 0; i < vagas.Count; i++)
                {
                    if (string.IsNullOrEmpty(vagas[i])) continue;
                    letra = Entrada.LetraVaga(i);
                    nomeManobra = PipaManobras.De(vagas[i])?.nome ?? vagas[i];
                    break;
                }
            string T(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("{letra}", letra).Replace("{manobra}", nomeManobra)
                .Replace("{vagas}", Entrada.LetrasVagas()).Replace("{bag}", Entrada.NomeTeclaInventario).Replace("{motivo}", motivo ?? "");
            void Copiar(TextoDicaControle de, TextoDicaControle para)
            {
                de ??= m.teclado ?? new TextoDicaControle();
                para.tecla = T(de.tecla); para.linha1 = T(de.linha1); para.linha2 = T(de.linha2);
            }
            c.sobretitulo = m.sobretitulo;
            c.segundosNaTela = m.segundosNaTela; c.vezesPorSessao = m.vezesPorSessao; c.segundosEntreRepeticoes = m.segundosEntreRepeticoes;
            Copiar(m.teclado, c.teclado); Copiar(m.controle, c.controle); Copiar(m.toque, c.toque);
            return idRegistrado;
        }

        /// <summary>A pé, no mundo, sem menu nem conversa: a dica da pipa pode valer.</summary>
        bool LivreParaDicaPipa()
        {
            if (NoQuarto) return false;
            if (tela != TelaDemo.Jogo || DentroDeLoja || LojaVitrineRodas.JogadorDentro) return false;
            if ((inventario != null && inventario.Aberto) || (gps != null && gps.open) || (dialogo != null && dialogo.Ativo) || Entrada.Digitando || Historia.EscolhaUI.AlgumaAtiva) return false;
            if ((pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo) || (planador != null && planador.Ativo)) return false;
            return jogador != null && pipa != null;
        }

        /// <summary>Quadro da dica (depois do Jogo.Update): gatilho do céu, troca para os passos no ar e o que já foi aprendido.</summary>
        public void PassoDicaPipaCeu()
        {
            if (estado == null || estado.equip == null || pipa == null || !PrepararDicaPipa()) return;
            float dt = Time.unscaledDeltaTime;
            var cfg = cfgDicaPipa;
            var a = entrada.acoes;

            // ---- soltou a pipa agora: a dica de subir some e vira aprendida; os passos no ar entram na fila
            if (empinando && !empinandoAntDica)
            {
                dicasPipa.Cancelar("pipa_sem_pipa"); dicasPipa.Cancelar("pipa_no_poste"); dicasPipa.Cancelar("pipa_nao_pode");
                MarcarDicaPipa("pipa_subir");
                linhaT = puxarT = recolherT = 0f;
                if (cfg.passosDepoisDeSoltar)
                    foreach (var id in PassosPipaNoAr)
                    {
                        if ((id == "pipa_manobras" || id == "pipa_manobras_vazia") && entrada.touchMode) continue;   // manobra é só no teclado (Q E R T)
                        if (DicaPipaAprendida(id)) continue;
                        string modelo = id;
                        if (id == "pipa_manobras")
                        {
                            bool alguma = false;
                            var vagas = estado?.pipaManobras?.equipadas;
                            if (vagas != null) foreach (var v in vagas) if (!string.IsNullOrEmpty(v)) { alguma = true; break; }
                            if (!alguma) modelo = "pipa_manobras_vazia";
                        }
                        if (PreencherDicaPipa(modelo, id) != null) dicasPipa.Pedir(id, () => empinando && pipa.Active);
                    }
            }
            // 12/11/2026: recolheu até a mão (pipa guardada) segurando F/Z: conta como aprendido, mesmo que tenha sido rápido
            if (empinandoAntDica && !empinando && recolherT > 0f && pipa.state == EstadoPipa.Guardada && !DicaPipaAprendida("pipa_recolher")) MarcarDicaPipa("pipa_recolher");
            empinandoAntDica = empinando;

            // ---- pipa no ar: o que ele fizer vira aprendido (e sai da fila se ainda não apareceu)
            if (empinando && pipa.Active)
            {
                if (a.release && pipa.state == EstadoPipa.Voando && (linhaT += dt) >= cfg.segundosAcaoParaAprender && !DicaPipaAprendida("pipa_dar_linha")) MarcarDicaPipa("pipa_dar_linha");
                if (a.pull && pipa.state == EstadoPipa.Voando && (puxarT += dt) >= cfg.segundosAcaoParaAprender && !DicaPipaAprendida("pipa_puxar")) MarcarDicaPipa("pipa_puxar");
                // 12/11/2026 (Play): o texto diz "O Z também recolhe" — o Z puxa a linha com a pipa voando (não entra em Recolhendo),
                // então segurar o Z também conta; e a pipa baixa que chega na mão antes do tempo também conta (quem recolheu aprendeu)
                bool recolhendo = (pipa.state == EstadoPipa.Recolhendo && (entrada.touchMode || a.kiteHeld || a.espacoSegurado)) || (!entrada.touchMode && a.reel && (pipa.state == EstadoPipa.Voando || pipa.state == EstadoPipa.Recolhendo));
                if (recolhendo) recolherT += dt;
                if (recolhendo && recolherT >= cfg.segundosAcaoParaAprender && !DicaPipaAprendida("pipa_recolher")) MarcarDicaPipa("pipa_recolher");
                if (manobraPipa.Ativa && !DicaPipaAprendida("pipa_manobras")) MarcarDicaPipa("pipa_manobras");
                olhandoCeuT = 0f;
                return;
            }

            // ---- pipa guardada: o gatilho é olhar para o céu
            bool olhando = !pipa.InWorld && LivreParaDicaPipa() && AnguloCameraCeu >= cfg.anguloCeuGraus;
            olhandoCeuT = olhando ? olhandoCeuT + dt : 0f;
            if (olhandoCeuT < cfg.segundosOlhandoCeu) return;
            olhandoCeuT = 0f;   // um pedido por olhada (o DicaControle segura as repetições)

            if (Equip.PodeEmpinar(estado.equip, out var motivo))
            {
                if (DicaPipaAprendida("pipa_subir") || PreencherDicaPipa("pipa_subir", "pipa_subir") == null) return;
                dicasPipa.Pedir("pipa_subir", () => !empinando && !pipa.InWorld && LivreParaDicaPipa());
                return;
            }
            // sem poder soltar: diz como conseguir (só enquanto continuar sem poder)
            var p = Equip.PipaEquipada(estado.equip);
            string idSem = p == null || p.local == "loja" ? "pipa_sem_pipa" : p.local == "poste" ? "pipa_no_poste" : "pipa_nao_pode";
            if (PreencherDicaPipa(idSem, idSem, motivo) == null) return;
            dicasPipa.Pedir(idSem, () => !pipa.InWorld && LivreParaDicaPipa() && !Equip.PodeEmpinar(estado.equip, out _));
        }
    }
}
