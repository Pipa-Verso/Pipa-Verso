"""
Aplica as manobras no Unity (17/10/2026): botões em cima do minimapa, manobras de pipa na Reelo Pipas e o corpo
acompanhando a manobra de pipa. Faz backup de cada .cs alterado em Backups/<nome>_antes_manobras_1710.cs, confere que
cada trecho existe exatamente uma vez antes de trocar e copia os arquivos novos e os ícones.
SÓ RODAR COM O UNITY FORA DO PLAY.

Uso:  python -I tools/manobras/unity/aplicar.py
"""
import os
import shutil
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
SCRIPTS = os.path.join(ASSETS, "Scripts")
BACKUPS = os.path.join(RAIZ, "Backups")
AQUI = os.path.dirname(os.path.abspath(__file__))

TROCAS = {
    "Jogo.cs": [
        ('&& PipaVerse.Demo.Bike.Equipada(estado.bike, "wheelie"); }',
         '&& PipaVerse.Demo.Bike.Equipada(estado.bike, "wheelie") || WheelieSegurado(); }   // 17/10: ou a tecla 1–4 da vaga do Empinar (JogoManobras)'),
        ("            Atalhos();\n            DemoDepoisDaEntrada();",
         "            Atalhos();\n            AtualizarManobras();   // 17/10/2026: botões de manobra em cima do minimapa (JogoManobras.cs)\n            DemoDepoisDaEntrada();"),
        ("if (entrada.TeclaPressionada(digitos[i]) && !empinando && !pipa.Active && !(skate != null && skate.Ativo))",
         "if (entrada.TeclaPressionada(digitos[i]) && !empinando && !pipa.Active && !(skate != null && skate.Ativo) && ModoManobras() == null)   // na bike 1–4 também são manobras"),
        ("            pipa.steerSpeed = GIRO_BICO * Mathf.Lerp(1.6f, 3.2f, Mathf.Clamp01(pipa.lineLength / pipa.maxLine));\n",
         "            pipa.steerSpeed = GIRO_BICO * Mathf.Lerp(1.6f, 3.2f, Mathf.Clamp01(pipa.lineLength / pipa.maxLine));\n"
         "            manobraPipa.Aplicar(dt, pipa, controles);   // 17/10/2026: manobra comprada — o roteiro dá os comandos (JogoManobras)\n"),
        ("            float pedido = Mathf.Clamp(maoLinha + a.steer, -1f, 1f);",
         "            float pedido = manobraPipa.Ativa ? controles.steer : Mathf.Clamp(maoLinha + a.steer, -1f, 1f);   // na manobra a mão segue o roteiro"),
        ("if (clipe == CarretelNaMao.ClipeEmpinar && (entrada.acoes.pull || toque > 0.001f)) puxaT += dt;",
         "if (clipe == CarretelNaMao.ClipeEmpinar && (PuxandoLinha() || toque > 0.001f)) puxaT += dt;   // 17/10: os puxões da manobra também"),
        ("            if (entrada.acoes.pull) return PipaVerse.AcaoPipa.Puxar;",
         "            if (PuxandoLinha()) return PipaVerse.AcaoPipa.Puxar;"),
    ],
    "JogoDemo.cs": [
        ("if (tela != TelaDemo.Jogo || gps.open || inventario.Aberto || dialogo.Ativo) return false;",
         "if (tela != TelaDemo.Jogo || gps.open || inventario.Aberto || dialogo.Ativo || escolhendoManobra) return false;   // escolhendo manobra (Tab) o clique é da UI"),
    ],
    "Demo/EstadoDemo.cs": [
        ("        public EstadoSkate skate = new EstadoSkate();\n",
         "        public EstadoSkate skate = new EstadoSkate();\n"
         "        /// <summary>Manobras de pipa do jogador: coleção e 4 vagas (17/10/2026, ManobrasPipa.cs).</summary>\n"
         "        public EstadoPipaManobras pipaManobras = new EstadoPipaManobras();\n"),
    ],
    "UI/HudUI.cs": [
        ('help = Pv.CartaoEm(root, "help", new Vector2(1f, 1f), new Vector2(-16, -64), new Vector2(436, 420), null, 22f, 6f);',
         'help = Pv.CartaoEm(root, "help", new Vector2(1f, 1f), new Vector2(-16, -64), new Vector2(436, 470), null, 22f, 6f);'),
        ('"<b>Teste</b>\\nR voltar à entrada',
         '"<b>Manobras</b> (de bike, de skate ou empinando)\\n1–4 fazem a manobra da vaga (botões em cima do minimapa) · Tab solta o mouse para trocar no +\\n\\n" +\n'
         '                "<b>Teste</b>\\nR voltar à entrada'),
    ],
    "Demo/Inventario.cs": [
        ('            if (loja != modoLoja) aba = "manobras";',
         '            if (loja != modoLoja) aba = loja == "pipas" ? "loja" : "manobras";   // Reelo Pipas abre na aba da loja'),
        ('            if (modoLoja == "pipas") itens.AddRange(OfertasPipas());',
         '            if (modoLoja == "pipas") { itens.AddRange(aba == "manobras" ? OfertasManobrasPipa() : OfertasPipas()); return itens; }   // 17/10: aba Manobras'),
        ('            if (modoLoja == "skate") { DetalheSkate(it); return; }\n',
         '            if (modoLoja == "skate") { DetalheSkate(it); return; }\n'
         '            if (it.oferta == "pp_manobra") { DetalheManobraPipa(it); return; }   // Reelo Pipas, aba Manobras (InventarioManobrasPipa.cs)\n'),
        ("            var etRodas = LojaRodas ? EtiquetaRodas(it, equipado) : null;",
         '            var etRodas = it.oferta == "pp_manobra" ? EtiquetaManobraPipa(it) : LojaRodas ? EtiquetaRodas(it, equipado) : null;'),
    ],
    "Demo/InventarioRodas.cs": [
        ('        static readonly string[] Abas = { "manobras", "pecas", "visual", "servicos" };\n'
         '        static readonly string[] NomesAbas = { "Manobras", "Peças", "Visual", "Serviços" };\n'
         '        string aba = "manobras";\n'
         '        readonly List<Button> botoesAba = new List<Button>();\n',
         '        static readonly string[] Abas = { "manobras", "pecas", "visual", "servicos" };\n'
         '        static readonly string[] NomesAbas = { "Manobras", "Peças", "Visual", "Serviços" };\n'
         '        /// <summary>17/10/2026: a Reelo Pipas também vende manobras (abas "Pipas e peças" e "Manobras").</summary>\n'
         '        static readonly string[] AbasPipas = { "loja", "manobras" };\n'
         '        static readonly string[] NomesAbasPipas = { "Pipas e peças", "Manobras" };\n'
         '        string aba = "manobras";\n'
         '        readonly List<Button> botoesAba = new List<Button>();\n'
         '        readonly List<Button> botoesAbaPipas = new List<Button>();\n'),
        ("                botoesAba.Add(b);\n            }\n        }\n",
         "                botoesAba.Add(b);\n            }\n"
         "            for (int i = 0; i < AbasPipas.Length; i++)\n            {\n"
         "                string a = AbasPipas[i];\n"
         '                var b = Pv.Botao(painel, "abaPipas_" + a, NomesAbasPipas[i], Pv.Papel, () => { aba = a; selecionado = null; ultimaMsg = null; Redesenhar(); rolar.verticalNormalizedPosition = 1f; }, 150, 34, 15);\n'
         "                b.gameObject.SetActive(false);\n"
         "                botoesAbaPipas.Add(b);\n            }\n        }\n"),
        ("            return mostrar ? 42f : 0f;\n",
         "            bool pipas = modoLoja == \"pipas\";\n"
         "            for (int i = 0; i < botoesAbaPipas.Count; i++)\n            {\n"
         "                var b = botoesAbaPipas[i];\n"
         "                b.gameObject.SetActive(pipas);\n"
         "                if (!pipas) continue;\n"
         "                UIUtil.Ancorar((RectTransform)b.transform, new Vector2(0, 1), new Vector2(20 + i * 158, topo - 2), new Vector2(150, 34));\n"
         "                ((Image)b.targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;\n"
         "            }\n"
         "            return mostrar || pipas ? 42f : 0f;\n"),
        ("            for (int i = 0; i < botoesAba.Count; i++) ((Image)botoesAba[i].targetGraphic).color = Abas[i] == aba ? Pv.Amarelo : Pv.Papel;\n",
         "            for (int i = 0; i < botoesAba.Count; i++) ((Image)botoesAba[i].targetGraphic).color = Abas[i] == aba ? Pv.Amarelo : Pv.Papel;\n"
         "            for (int i = 0; i < botoesAbaPipas.Count; i++) ((Image)botoesAbaPipas[i].targetGraphic).color = AbasPipas[i] == aba ? Pv.Amarelo : Pv.Papel;\n"),
        ('                case "sk_manobra": return SkateLoja.Equipada(Sk, it.uid);\n',
         '                case "sk_manobra": return SkateLoja.Equipada(Sk, it.uid);\n'
         '                case "pp_manobra": return PipaManobras.Equipada(Pm, it.uid);\n'),
    ],
}

NOVOS = ["Historia/ManobrasPipa.cs", "ManobraPipa.cs", "JogoManobras.cs", "UI/BarraManobras.cs", "Demo/InventarioManobrasPipa.cs"]


def main():
    seco = "--conferir" in sys.argv
    textos = {}
    falhas = []
    for arq, trocas in TROCAS.items():
        caminho = os.path.join(SCRIPTS, arq)
        t = open(caminho, encoding="utf-8-sig", newline="").read()
        crlf = "\r\n" in t
        for velho, novo in trocas:
            if crlf: velho, novo = velho.replace("\n", "\r\n"), novo.replace("\n", "\r\n")
            n = t.count(velho)
            if n != 1:
                falhas.append(f"{arq}: trecho aparece {n}x: {velho[:70]!r}")
                continue
            t = t.replace(velho, novo)
        textos[arq] = t
    for n in NOVOS:
        if os.path.exists(os.path.join(SCRIPTS, n)):
            falhas.append(f"{n} já existe no projeto")
    if falhas:
        print("NADA APLICADO:\n  " + "\n  ".join(falhas))
        sys.exit(1)
    if seco:
        print("conferência OK: todos os trechos existem uma vez; nada gravado")
        return
    os.makedirs(BACKUPS, exist_ok=True)
    for arq, t in textos.items():
        caminho = os.path.join(SCRIPTS, arq)
        nome = os.path.splitext(os.path.basename(arq))[0]
        shutil.copy2(caminho, os.path.join(BACKUPS, f"{nome}_antes_manobras_1710.cs"))
        bom = open(caminho, "rb").read(3) == b"\xef\xbb\xbf"
        with open(caminho, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f:
            f.write(t)
        print("alterado", arq)
    for n in NOVOS:
        shutil.copy2(os.path.join(AQUI, "Scripts", n), os.path.join(SCRIPTS, n))
        print("novo", n)
    destino = os.path.join(ASSETS, "Resources", "Manobras")
    os.makedirs(destino, exist_ok=True)
    k = 0
    for f in os.listdir(os.path.join(AQUI, "Resources", "Manobras")):
        shutil.copy2(os.path.join(AQUI, "Resources", "Manobras", f), os.path.join(destino, f)); k += 1
    print(f"{k} arquivos de ícone copiados para Resources/Manobras")


if __name__ == "__main__":
    main()
