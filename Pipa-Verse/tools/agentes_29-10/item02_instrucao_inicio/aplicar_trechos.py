# Item 2 (29/10/2026): aplica SÓ os trechos do item 2 por cima dos arquivos atuais (outros agentes podem ter mudado o resto).
# uso: python aplicar_trechos.py <pasta Scripts> <pasta saida>   -> grava as versões novas em <saida> (não mexe no Assets)
import sys, os, io

scripts, saida = sys.argv[1], sys.argv[2]
os.makedirs(saida, exist_ok=True)

def ler(rel):
    with io.open(os.path.join(scripts, rel), "r", encoding="utf-8-sig") as f:
        return f.read()

def gravar(rel, txt):
    p = os.path.join(saida, os.path.basename(rel))
    with io.open(p, "w", encoding="utf-8-sig", newline="") as f:
        f.write(txt)
    print("ok", rel, "->", p)

def troca(txt, velho, novo, nome):
    if novo in txt:
        print("  já aplicado:", nome); return txt
    n = txt.count(velho)
    if n != 1:
        raise SystemExit(f"ERRO {nome}: trecho encontrado {n} vezes")
    return txt.replace(velho, novo)

# ---------------- Dialogo.cs: evento de avanço + dica certa no toque
rel = os.path.join("Demo", "Dialogo.cs")
t = ler(rel)
t = troca(t,
    "        public bool Ativo => mostrando;\n",
    "        public bool Ativo => mostrando;\n"
    "        /// <summary>29/10/2026 (item 2): o jogador usou a tecla/botão de seguir a fala (E, Espaço, Enter, A, Continuar).</summary>\n"
    "        public static event System.Action AoAvancar;\n"
    "        Text cantoDica;\n"
    "        /// <summary>29/10/2026 (item 2): a dica do cartão diz a tecla da plataforma (no celular é o botão Continuar).</summary>\n"
    "        string DicaContinuar() => entrada != null && entrada.touchMode ? \"toque em Continuar\" : \"E  continuar\";\n",
    "Dialogo.AoAvancar")
t = troca(t,
    "            var dica = Pv.Texto(canto, \"dica\", \"E  continuar\", 12, Pv.Mudo, TextAnchor.MiddleRight);\n",
    "            var dica = cantoDica = Pv.Texto(canto, \"dica\", \"E  continuar\", 12, Pv.Mudo, TextAnchor.MiddleRight);\n",
    "Dialogo.cantoDica")
t = troca(t,
    "            quadroAberto = Time.frameCount;\n            // quem fala está na cena",
    "            quadroAberto = Time.frameCount;\n"
    "            dicaEl.text = DicaContinuar(); if (cantoDica != null) cantoDica.text = dicaEl.text;   // 29/10/2026 (item 2)\n"
    "            // quem fala está na cena",
    "Dialogo.Proxima dica")
t = troca(t,
    "            if (!mostrando || perguntando) return;\n            if (letras < textoCompleto.Length)",
    "            if (!mostrando || perguntando) return;\n"
    "            AoAvancar?.Invoke();   // 29/10/2026 (item 2): a instrução do começo some quando o jogador já usou a tecla\n"
    "            if (letras < textoCompleto.Length)",
    "Dialogo.Avancar")
gravar(rel, t)

# ---------------- HudUI.cs: no toque, o aviso "E  abrir a caixa" vira "Interagir  abrir a caixa"
rel = os.path.join("UI", "HudUI.cs")
t = ler(rel)
t = troca(t,
    "        public void Prompt(string texto)\n        {\n",
    "        public void Prompt(string texto)\n        {\n"
    "            // 29/10/2026 (item 2): no celular não há tecla E — o aviso aponta o botão Interagir do HUD de toque\n"
    "            if (entrada != null && entrada.touchMode && texto != null && texto.StartsWith(\"E  \")) texto = \"Interagir  \" + texto.Substring(3);\n",
    "HudUI.Prompt")
gravar(rel, t)

# ---------------- JogoPrologo.cs: Cena1 mostra a instrução junto com a 1ª fala
rel = "JogoPrologo.cs"
t = ler(rel)
t = troca(t,
    "        void Cena1()\n        {\n            dialogo.Falar(",
    "        void Cena1()\n        {\n"
    "            MostrarInstrucaoEnredo();   // 29/10/2026 (item 2): qual tecla/botão segue o enredo (JogoPrologoInstrucao.cs)\n"
    "            dialogo.Falar(",
    "JogoPrologo.Cena1")
gravar(rel, t)
