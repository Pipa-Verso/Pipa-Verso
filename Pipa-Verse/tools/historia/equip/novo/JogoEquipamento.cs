using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Equipamento de pipa no jogo (16/10/2026, Bíblia Mestra P1/P2): a pipa voa com o conjunto equipado
    /// (alcance = metros da linha), não sai sem linha acima de 30 m ou com conjunto incompatível, a linha perde 10%
    /// ao perder a disputa, a pipa cortada não recolhida em 5 minutos vai para a loja, e o baú da casa (G129)
    /// guarda o estoque.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>A pipa do jogador foi cortada e está caída esperando recuperação.</summary>
        bool pipaCaida;
        /// <summary>Quando a pipa foi cortada (Time.time).</summary>
        float pipaCaidaDesde;
        /// <summary>P1: após cinco minutos desde a queda, a pipa não recolhida segue para a loja.</summary>
        const float PIPA_PARA_LOJA_S = 300f;

        void ConfigurarEquipamento()
        {
            inventario.emBatalha = () => rival != null;
            var porta = GameObject.Find("Casa_G129_Porta_01");
            if (porta == null) { Debug.LogWarning("[Equip] porta da casa G129 não encontrada: baú da casa sem ponto"); return; }
            Interativos.Criar("bau_casa", porta.transform.position, "abrir o baú da casa", 1.8f, () =>
            {
                if (tela != TelaDemo.Jogo || inventario.Aberto || MotorHistoria.EmCena) return;
                entrada.SoltarMouse();
                inventario.Abrir("bau");
            });
        }

        /// <summary>Cor, alcance, resistência e rabiola da pipa equipada.</summary>
        void AplicarPipaEquipada()
        {
            var eq = estado.equip;
            var p = Equip.PipaEquipada(eq);
            var skin = p != null && !string.IsNullOrEmpty(p.skin) ? Catalogo.De(p.skin) : null;
            pipa.SetCor(skin != null ? skin.cor : Color.white);
            Equip.Atributos(eq, out var alcance, out var resistencia, out var estabilidade, out var nivelRabiola);
            pipa.maxLine = Mathf.Max(1f, alcance);
            pipa.lineStrength = resistencia;
            pipa.stability = estabilidade;
            pipa.tail = true;
            if (nivelRabiola >= 2) pipa.CoresRabiola(new Color(1f, 0.82f, 0.25f), new Color(0.2f, 0.55f, 0.95f));
            else pipa.CoresRabiola(new Color(0.96f, 0.95f, 0.92f), new Color(0.9f, 0.22f, 0.27f));
        }

        /// <summary>Cor da pipa equipada (skin ou branca), para a pipa na mão dentro da loja.</summary>
        Color CorPipaEquipada()
        {
            var p = Equip.PipaEquipada(estado.equip);
            var skin = p != null && !string.IsNullOrEmpty(p.skin) ? Catalogo.De(p.skin) : null;
            return skin != null ? skin.cor : Color.white;
        }

        /// <summary>Confere o conjunto antes de soltar; o motivo aparece na tela.</summary>
        bool PodeSoltarPipa()
        {
            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return true;
            hud.Toast(motivo, "neutro", 3f);
            return false;
        }

        /// <summary>Cortaram a pipa do jogador: fim da disputa (desgaste único de 10%) e começa a contar a queda.</summary>
        void AoCortaremMinhaPipa()
        {
            Equip.DesgastarLinhaFimBatalha(estado.equip);
            estado.Salvar();
            pipaCaida = true;
            pipaCaidaDesde = Time.time;
            AplicarPipaEquipada();
        }

        void AtualizarPipaCaida()
        {
            if (!pipaCaida) return;
            if (pipa.state == EstadoPipa.Guardada || pipa.Active) { pipaCaida = false; return; }   // recolheu a tempo
            if (Time.time - pipaCaidaDesde < PIPA_PARA_LOJA_S) return;
            pipaCaida = false;
            Equip.MandarParaLoja(estado.equip, Equip.PipaEquipada(estado.equip));
            pipa.Sumir();
            estado.Salvar();
            AplicarPipaEquipada();
            hud.Toast("Sua pipa já está disponível na loja. Vá recuperá-la!", "neutro", 4f);
        }

        /// <summary>Colecionável que vira equipamento (níveis 1–4 por atividades, Bíblia P1).</summary>
        void ColetarEquip(string flag, string nome, System.Action<EstadoEquipamento> criar)
        {
            estado.itens.Add(flag);
            criar(estado.equip);
            estado.Salvar();
            hud.Toast($"{nome} guardado na bag! (I)", "bom", 2.4f);
        }
    }
}
