using PipaVerse.Demo;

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
            hud.Toast(local == "bag" ? $"Aparou a pipa de {dono}! Está na sua bag (I)." : $"Aparou a pipa de {dono}! A bag está cheia: foi para o baú da casa.", "bom", 3f);
        }
    }
}
