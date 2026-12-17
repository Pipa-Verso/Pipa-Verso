# 13/12/2026 (T3): troca o bilhete do launcher logo na partida do jogo (antes da primeira cena), não quando a tela pede.
# Uso: python troca_cedo.py <EntradaOnline.cs>   (idempotente: não aplica duas vezes)
import sys
p = sys.argv[1]
crlf = b"\r\n" in open(p, "rb").read()
s = open(p, encoding="utf-8-sig").read()
if "TrocarCedo" in s:
    print("já aplicado"); sys.exit(0)
def troca(o, n):
    global s
    assert s.count(o) == 1, o
    s = s.replace(o, n)
troca('''        static string bilhete;
        static bool lido, usado, sessaoAberta;
''', '''        static string bilhete;
        static bool lido, usado, sessaoAberta;
        /// <summary>13/12/2026 (T3): troca do bilhete começada na partida do jogo (null = não começou ou já foi lida).</summary>
        static System.Threading.Tasks.Task trocaCedo;
        static bool contaAnteriorLida;

        /// <summary>
        /// 13/12/2026 (CQ T3): id da última conta que entrou neste PC (a sessão guardada ANTES desta entrada trocar o bilhete);
        /// "" = nenhuma. Prova de dono para o save do online antigo, que não tem <see cref="Demo.EstadoDemo.contaOnline"/>.
        /// </summary>
        public static string ContaAnterior { get; private set; } = "";

        static void LerContaAnterior()
        {
            if (contaAnteriorLida) return;
            contaAnteriorLida = true;
            try
            {
                string chave = SessaoOnline.ChavePadrao;
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetString("PV_ServidorTeste", "").IndexOf('|') > 0) chave += ".teste";   // como o OnlineJogo
#endif
                ContaAnterior = SessaoOnline.Carregar(new ArmazenamentoPlayerPrefs(), chave)?.userId ?? "";
            }
            catch (Exception) { ContaAnterior = ""; }
        }
''')
troca('''        static void Zerar() { bilhete = null; lido = usado = sessaoAberta = false; UltimoEstado = null; }
''', '''        static void Zerar() { bilhete = null; lido = usado = sessaoAberta = false; UltimoEstado = null; trocaCedo = null; contaAnteriorLida = false; ContaAnterior = ""; }

        /// <summary>
        /// 13/12/2026 (T3): o bilhete vale 60 s (uso único) contados de quando o launcher abre o jogo. Esperar a tela do lobby para
        /// trocar gastava esse tempo com a partida do jogo; agora a troca começa antes da primeira cena e o lobby só aguarda o
        /// resultado. A segurança do bilhete não muda (60 s, uso único, conferido pelo servidor).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void TrocarCedo()
        {
            if (sessaoAberta || usado || ReinicioMenu.DepoisDoReinicio || string.IsNullOrEmpty(Bilhete)) return;
            LerContaAnterior();   // antes da troca, que grava a sessão nova por cima
            usado = true;   // uso único: nunca manda o mesmo bilhete duas vezes
            trocaCedo = TrocarAgora();
        }

        static async System.Threading.Tasks.Task TrocarAgora()
        {
            float t0 = Time.realtimeSinceStartup;
            await OnlineJogo.Conta.Cliente.TrocarBilhete(Bilhete);
            sessaoAberta = true;
            Debug.Log($"[EntradaOnline] bilhete trocado na partida do jogo ({Time.realtimeSinceStartup:0.0} s desde o início; troca {Time.realtimeSinceStartup - t0:0.0} s)");
        }
''')
troca('''                var cliente = OnlineJogo.Conta.Cliente;
                // 12/12/2026 (T3): de volta''', '''                LerContaAnterior();   // 13/12/2026 (CQ T3): antes de qualquer troca/retomada de sessão
                var cliente = OnlineJogo.Conta.Cliente;
                // 12/12/2026 (T3): de volta''')
troca('''                if (!sessaoAberta)
                {
                    if (usado || string.IsNullOrEmpty(Bilhete)) { falha?.Invoke(MsgLauncher); return; }
''', '''                if (!sessaoAberta && trocaCedo != null)
                {
                    var t = trocaCedo; trocaCedo = null;   // começada na partida do jogo: aguarda (erro dela cai no catch abaixo)
                    await t;
                }
                if (!sessaoAberta)
                {
                    if (usado || string.IsNullOrEmpty(Bilhete)) { falha?.Invoke(MsgLauncher); return; }
''')
troca('''                if (string.IsNullOrEmpty(bilhete)) bilhete = UnityEditor.SessionState.GetString("PV_Bilhete", "");
''', '''                if (string.IsNullOrEmpty(bilhete)) bilhete = UnityEditor.SessionState.GetString("PV_Bilhete", "");
                // 13/12/2026 (T3): a troca na partida lê antes do teste pôr o bilhete; vazio não fica guardado no editor
                if (string.IsNullOrEmpty(bilhete)) lido = false;
''')
troca('''        public static bool PodeEntrar => sessaoAberta || (!usado && !string.IsNullOrEmpty(Bilhete)) || ReinicioMenu.DepoisDoReinicio;
''', '''        public static bool PodeEntrar => sessaoAberta || trocaCedo != null || (!usado && !string.IsNullOrEmpty(Bilhete)) || ReinicioMenu.DepoisDoReinicio;
''')
crlf_fim = None
open(p, "w", encoding="utf-8", newline="\r\n" if crlf else "\n").write(s)
print("aplicado")
