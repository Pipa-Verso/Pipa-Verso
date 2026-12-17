// 19/10/2026: teste do bug "digitar o nome no caderno joga o jogador para a rua" (tecla R/T de teste da demo). ARG:
//  prologo    — começa o Prólogo direto (sem a cutscene)
//  caderno    — abre o cartão do caderno (EscreverNome)
//  desfocar   — tira o cursor do campo (como um clique fora do cartão)
//  tecla X    — aperta e solta a tecla X de verdade (Input System), por 3 quadros
//  estado     — posição do jogador, cartão aberto, Digitando, cursor no campo, texto
using System.Reflection; using UnityEngine; using UnityEditor;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static int quadros;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var jog = (PipaVerse.Jogador)G(j, "jogador");
    if (ARG == "prologo") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    if (ARG == "rua") { typeof(PipaVerse.Jogo).GetMethod("SairParaORua", F).Invoke(j, null); return "saiu para a rua (reencontro)"; }
    if (ARG == "caderno") { typeof(PipaVerse.Jogo).GetMethod("EscreverNome", F).Invoke(j, null); return "caderno aberto"; }
    if (ARG == "confirmar") { var ct0 = Object.FindFirstObjectByType<PipaVerse.Historia.CampoTextoUI>(); var cp = (UnityEngine.UI.InputField)G(ct0, "campo"); cp.text = "Eduardo Tr"; typeof(PipaVerse.Historia.CampoTextoUI).GetMethod("Confirmar", F).Invoke(ct0, null); return "confirmado"; }
    if (ARG == "desfocar") { var es = UnityEngine.EventSystems.EventSystem.current; es?.SetSelectedGameObject(null); return "cursor fora do campo"; }
    if (ARG.StartsWith("tecla ")) {
      var k = (Key)System.Enum.Parse(typeof(Key), ARG.Substring(6));
      InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
      quadros = 0; EditorApplication.update -= Soltar; EditorApplication.update += Soltar;
      return "apertou " + k; }
    var ct = Object.FindFirstObjectByType<PipaVerse.Historia.CampoTextoUI>();
    var campo = ct != null ? (UnityEngine.UI.InputField)G(ct, "campo") : null;
    var c = Camera.main;
    return $"pos={jog.Posicao.ToString("0.00")} aberto={PipaVerse.Historia.CampoTextoUI.AlgumAberto} ativo={(ct != null && ct.Ativo)} digitando={PipaVerse.Entrada.Digitando} cursor={(campo != null && campo.isFocused)} texto='{campo?.text}' sala={(G(j, "salaPrologo") as Transform)?.name}";
  }
  static void Soltar() { if (++quadros < 3) return; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); EditorApplication.update -= Soltar; }
}
