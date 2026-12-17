using UnityEngine;

namespace PipaVerse.GTA4
{
    // LUT-02: impulsos do action_table.csv (attack, attack2, kick, block, attack3/4). "Nenhum" = ação sem botão (reação/IA).
    public enum BotaoLuta { Nenhum, Ataque, Ataque2, Chute, Bloquear, Ataque3 }

    // LUT-02: estados do impulso (pressed / heldDown / heldUp).
    public enum EstadoBotao { Apertado, Segurado, Solto }

    // LUT-01: AIPlayerfilter (player / ai / all).
    public enum FiltroLutador { Todos, Jogador, IA }

    // LUT-01: coluna Type (Melee = em guarda, FromOnFoot = andando normal, HitReaction).
    public enum TipoAcao { Luta, APe, Reacao }

    // ARM-01..03: WeaponClass da action_table + classes do WeaponInfo.xml.
    public enum ClasseArma { Punhos, Taco, Faca, ArmaDeFogo, Objeto, Qualquer }

    // O que a ação faz (o "SpecialResult" + tipo de resultado do IV, simplificado).
    public enum TipoResultado { Golpe, Bloqueio, Esquiva, Contra, ContraNocaute, Empurrao, PassoDeLado, Provocacao, Recoil, Desarme }

    // LUT-09: quadrante do atacante em relação à frente da vítima.
    public enum Quadrante { Frente, Direita, Costas, Esquerda }

    // LUT-09: altura relativa do impacto.
    public enum AlturaImpacto { Alta, Barriga, Pernas, Chao }

    // LUT-11 / LUT-12: lado da esquiva ou do bloqueio (DAM_Block_Front/Left/Right, Dodge_L/R/Back).
    public enum LadoDefesa { Frente, Esquerda, Direita, Tras, Longe }

    // LUT-25: categorias de som (SoundName: MELEE_COMBAT_JAB, HOOK, UPPERCUT, KICK, KNEE, BLOCK...).
    public enum SomGolpe { Jab, Gancho, Uppercut, Cotovelo, Cabecada, Baixo, Joelho, Chute, Bloqueio, Empurrao, GanchoFraco, Taco, Faca }

    // LUT-26: perfis de decisão de combate (.cmb: M_Coward, NO, CR/PR, boss).
    public enum PerfilBriga { Covarde, Normal, Brabo, Chefe }

    // Estado do lutador (CTaskComplexMelee 431 / CTaskSimpleMoveMeleeMovement 432 — EXE-19).
    public enum EstadoLuta { Neutro, Guarda, Atacando, Recoil, Bloqueando, Esquivando, JanelaContra, Reagindo, Atordoado, Caido }

    // Resultado de um acerto, devolvido por PonteLuta.Acerto (quem chamou decide a animação).
    public enum DesfechoAcerto { Nada, Acertou, Bloqueou, Esquivou, Atordoou, Nocaute }

    /// <summary>
    /// Gancho para a frente "ragdoll ativo/euphoria" (GTA4\Corpo\CorpoAtivo). A Luta só chama esta interface;
    /// quem implementar recebe o impacto. Sem implementação na cena, nada acontece (sem dependência de compilação).
    /// LUT-22 (Prefer Ragdoll) e LUT-23 (parâmetros NM ficam com a outra frente).
    /// </summary>
    public interface IReceptorImpacto
    {
        void ReceberImpacto(Vector3 ponto, Vector3 forca, string parteDoCorpo);
        void Derrubar();
    }

    /// <summary>
    /// EXE-19: flags de sincronia atacante/vítima (Set/UnsetMeleeActionFlag0..2 do IV), lidas da animação do oponente.
    /// (0) janela de acerto aberta, (1) a vítima pode reagir/esquivar, (2) a vítima pode contra-atacar.
    /// </summary>
    [System.Flags]
    public enum FlagsGolpe { Nenhuma = 0, JanelaAcerto = 1, VitimaPodeReagir = 2, VitimaPodeContra = 4 }
}
