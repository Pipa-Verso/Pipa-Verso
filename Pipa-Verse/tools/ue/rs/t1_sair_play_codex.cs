using UnityEditor;
public static class Script { public static string Run(){ if(!EditorApplication.isPlaying)return "Já estava fora de Play"; EditorApplication.isPlaying=false; return "Play encerrado para permitir compilação segura dos scripts; nenhum dado de save foi gravado (SemGravar ativo)"; } }
