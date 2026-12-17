# 25/11/2026 (P04 SENTAR, ordem do dono 23:35: "usar nos NPCs as animações que o jogador já tem"): o Morador da cadeira passa a tocar os clipes de
# cadeira do jogador (Resources/AnimacoesJogadorGenies: cadeira_sentar, cadeira_sentado, cadeira_levantar) em vez de sentar/sentado/levantar.
# argv[1] = Morador.cs (variante com FixarNoCorpo + transição); argv[2] = Personagem.cs (só o ramo de NPC do Classificar).
import io, sys
def edit(f, pares):
    s = io.open(f, encoding="utf-8", newline="").read(); crlf = "\r\n" in s; s = s.replace("\r\n", "\n")
    for a, b in pares:
        if b in s: continue
        if 'USAR_CLIPES_CADEIRA' in b and 'USAR_CLIPES_CADEIRA' in s: continue   # já aplicado (outros patches mexem logo abaixo)
        assert s.count(a) == 1, (f, a[:70], s.count(a)); s = s.replace(a, b)
    io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
edit(sys.argv[1], [
 ("        void AtualizarCadeira(float dt)\n        {\n            var m = model;\n",
  "        /// <summary>P04 SENTAR: o morador da cadeira toca os clipes de cadeira do jogador (cadeira_sentar/_sentado/_levantar), se o corpo os tiver.</summary>\n        public static bool USAR_CLIPES_CADEIRA = true;\n\n        void AtualizarCadeira(float dt)\n        {\n            var m = model;\n            bool cc = USAR_CLIPES_CADEIRA && m.Duracao(\"cadeira_sentar\") > 0.1f && m.Duracao(\"cadeira_levantar\") > 0.1f && m.Tem(\"cadeira_sentado\");\n"),
 ("                m.Tocar(conversa ? \"sentado_conversando\" : \"sentado\", 0.5f);",
  "                m.Tocar(cc ? \"cadeira_sentado\" : conversa ? \"sentado_conversando\" : \"sentado\", 0.5f);"),
 ("                float d = m.Duracao(\"levantar\");\n                m.Tocar(\"levantar\", 0.2f);",
  "                string cl = cc ? \"cadeira_levantar\" : \"levantar\"; float d = m.Duracao(cl);\n                m.Tocar(cl, 0.2f);"),
 ("                float d = m.Duracao(\"sentar\");\n                m.Tocar(\"sentar\", 0.2f);",
  "                string cl = cc ? \"cadeira_sentar\" : \"sentar\"; float d = m.Duracao(cl);\n                m.Tocar(cl, 0.2f);"),
 ("            bool poseSentada = model.Animacao != null && model.Animacao.StartsWith(\"sentado\");",
  "            bool poseSentada = model.Animacao != null && model.Animacao.Contains(\"sentado\");"),
])
if len(sys.argv) > 2:
    edit(sys.argv[2], [
     ("            else if (n.Contains(\"sentad\")) r = \"sentado\";",
      "            else if (npcGenies && n.StartsWith(\"cadeira_\") && porNome.ContainsKey(nome)) r = nome;   // 25/11/2026 (P04 SENTAR, só NPC): \"cadeira_sentado\" caía em \"sentado\" na linha de baixo\n            else if (n.Contains(\"sentad\")) r = \"sentado\";"),
    ])
print("clipes de cadeira aplicados")
