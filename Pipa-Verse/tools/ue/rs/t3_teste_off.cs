// T3: desliga o teste local (apaga servidor/bilhete do SessionState).
public static class Script { public static string Run() {
  UnityEditor.SessionState.EraseString("PV_ServidorTeste"); UnityEditor.SessionState.EraseString("PV_Bilhete"); return "teste local desligado"; } }
