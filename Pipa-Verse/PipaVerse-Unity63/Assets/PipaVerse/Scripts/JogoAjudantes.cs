using System.Collections;
using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 12/12/2026 (Eduardo: "pode tirar todos os capítulos, essas missões não vão mais existir"): ajudantes que moravam nos arquivos
    /// dos capítulos e do tutorial do Digo (APAGADOS) e que o arco do Otávio (JogoRodaVila*.cs) e as diárias da Dona Cida
    /// (JogoDiarias.cs) usam. Copiados sem mudar a lógica.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>
        /// Cena de diálogo tocando (o arco do Otávio liga em <c>FalarRoda</c>): sem briga, sem loja e sem aviso por cima. Antes era o
        /// <c>MotorHistoria.EmCena</c>, apagado com o Modo História.
        /// </summary>
        public static bool EmCena;

        static Vector3 NoNavMesh(Vector3 p, float raio = 6f) => NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas) ? h.position : p;

        /// <summary>Direção do vento no chão (horizontal, normalizada).</summary>
        Vector3 DirVento() { var w = vento.DirecaoBase(); w.y = 0f; return w.sqrMagnitude > 1e-4f ? w.normalized : Vector3.forward; }

        /// <summary>Quem está falando agora no cartão de diálogo ("" sem fala).</summary>
        string FalaAtual() { var b = dialogo.GetType().GetField("quemEl", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var t = b?.GetValue(dialogo) as UnityEngine.UI.Text; return t != null ? t.text : ""; }

        // diálogo como corrotina
        static Dialogo.Fala F(string quem, string texto) => Dialogo.F(quem, texto);
        IEnumerator Falar(params Dialogo.Fala[] falas)
        {
            bool fim = false;
            dialogo.Falar(() => fim = true, falas);
            while (!fim) yield return null;
        }

        // ---------------------------------------------------------------- textos pela plataforma
        int ModoControle()
        {
            if (entrada == null) return 0;
            if (entrada.touchMode) return 2;
            return entrada.gamepadConnected && UnityEngine.InputSystem.Gamepad.current != null ? 1 : 0;
        }

        string Por(string teclado, string controle, string toque) { int m = ModoControle(); return m == 2 ? toque : m == 1 ? controle : teclado; }

        string DicaSoltar() => Por("Aperte <color=#ed7e2e>F</color> para soltar a pipa. De costas para o vento ela sobe.",
                                   "Aperte <color=#ed7e2e>X</color> para soltar a pipa. De costas para o vento ela sobe.",
                                   "Toque em <color=#ed7e2e>Pipa</color> para soltar a pipa. De costas para o vento ela sobe.");
        string DicaCaida() => Por("A pipa caiu: segure o <color=#ed7e2e>clique esquerdo</color> para puxar ela de volta para o ar.",
                                  "A pipa caiu: segure <color=#ed7e2e>RT</color> para puxar ela de volta para o ar.",
                                  "A pipa caiu: segure <color=#ed7e2e>Puxar</color> para puxar ela de volta para o ar.");
        string DicaRelancar() => Por("Aperte <color=#ed7e2e>F</color> para soltar a pipa de novo.",
                                     "Aperte <color=#ed7e2e>X</color> para soltar a pipa de novo.",
                                     "Toque em <color=#ed7e2e>Pipa</color> para soltar a pipa de novo.");
    }
}
