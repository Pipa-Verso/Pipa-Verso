using UnityEngine;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
  var ed = Object.FindFirstObjectByType<PipaVerse.Historia.EditorSimboloUI>(); if (!ed || !ed.Ativo) return "editor fechado";
  if (ARG == "concluir") { ed.Concluir(); return "concluído"; }
  if (ARG == "ruim") { ed.Definir(0, "estrela", new Color(0.06f, 0.25f, 0.78f), 0.18f, 0.5f, 0.78f, 0f); return "estrela azul no papel azul: " + ed.Simbolo; }
  ed.Definir(0, "estrela", new Color(0.97f, 0.78f, 0.08f), 0.18f, 0.5f, 0.79f, 0f);
  ed.Definir(1, "raio", new Color(0.12f, 0.12f, 0.13f), 0.16f, 0.5f, 0.42f, 15f);
  return ed.Simbolo; } }
