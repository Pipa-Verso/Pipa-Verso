# [19/10/2026] Roteiro de gravação do Digo do Prólogo ao Capítulo 2 (modo história).
# Fonte das falas = o que está NO JOGO: Resources/Historia/capitulos/cap01.json e cap02.json (lidos aqui, texto exato) +
# as falas escritas no código (JogoPrologo.cs: reencontro; JogoCapitulo1.cs: mandado e leitura do vento), copiadas abaixo.
# Saída: PipaVerse_Falas_Digo_Prologo_Cap2.html (raiz do repositório). Cada fala tem um código = nome do arquivo de áudio.
import json, os, html

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CAPS = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "Historia", "capitulos")
SAIDA = os.path.join(RAIZ, "PipaVerse_Falas_Digo_Prologo_Cap2.html")

# o que acontece em cada missão (para ele entrar no clima da cena)
CENA = {
    "1.1": "O Digo leva o jogador pela escadaria e pelas vielas da Vila até a Pracinha, onde a molecada está empinando.",
    "1.2": "Uma pipa é cortada e cai: é mandado! Todo mundo corre atrás. Um cachorro pega a pipa, o jogador tira o cachorro do caminho e o Marreco chega junto.",
    "1.3": "O jogador ia dar a volta toda, mas o Digo lembra do atalho do beco. O Digo acha o amigo meio esquisito. Depois, na Pracinha, ensina a ler o vento.",
    "1.4": "Os dois vão até a Praça do Vento e entram no Hall da Fama, onde ficam as pipas e as fotos dos campeões do Grande Rélo.",
    "1.5": "De volta à calçada da casa do jogador, o Digo confessa que destruiu a pipa da dupla.",
    "1.R": "Sentados na calçada, os dois lembram do nome da dupla e prometem fazer uma pipa nova.",
    "2.1": "No dia seguinte, o Digo leva o jogador à oficina do quintal para pegar as varetas da Bia escondido. A Bia pega os dois no flagra.",
    "2.2": "A Bia ensina a construir a primeira pipa, mas quem faz são os meninos.",
    "2.3": "A pipa está pronta e precisa de um símbolo e de um nome.",
    "2.4": "A estreia da pipa na Pracinha. Ela roda e cai, a Bia acerta o cabresto e ela sobe.",
    "2.5": "O Bruninho chama para um amistoso, melhor de três.",
    "2.R": "Lanche na laje da casa do Digo, com pão e guaraná, e a ideia de montar uma equipe de campeonato.",
}

# falas do código, ligadas ao evento do roteiro onde acontecem
DO_CODIGO = {
    ("cap01", "mandado"): [
        ("fala", "Caiu! Corre, corre!", "Gritando, na hora em que a pipa cortada começa a cair."),
        ("fala", "O cachorro pegou o mandado! Vai atrás dele!", "Gritando, quando o cachorro abocanha a pipa."),
    ],
    ("cap01", "ler_vento"): [
        ("nota", "O jogador vai olhando as 4 pistas, em qualquer ordem. Cada pista tem uma fala do Digo."),
        ("fala", "Olha a sacola lá em cima, no fio: ela estufa pro lado que o vento vai.", "Pista da sacola."),
        ("fala", "As folhas no chão correm junto com o vento. Repara pra onde elas vão.", "Pista das folhas."),
        ("fala", "Roupa no varal não mente: incha pro lado que o vento sopra.", "Pista do varal."),
        ("fala", "E as pipas dos outros: a linha deita pro lado do vento.", "Pista das pipas."),
        ("fala", "E aí, pra onde o vento tá soprando?", "Pergunta. As respostas aparecem como botões na tela."),
        ("fala", "Isso! Tá vendo? Tu não esqueceu tudo, não.", "Se o jogador ACERTAR."),
        ("nota", "Se ERRAR, o Digo diz a direção certa. São 4 versões, uma para cada direção."),
        ("fala", "Nada, olha a sacola de novo... É pro alto do morro. Mas tá valendo.", "Errou: o vento vai para o alto do morro."),
        ("fala", "Nada, olha a sacola de novo... É pra avenida. Mas tá valendo.", "Errou: o vento vai para a avenida."),
        ("fala", "Nada, olha a sacola de novo... É pro lado do campinho. Mas tá valendo.", "Errou: o vento vai para o lado do campinho."),
        ("fala", "Nada, olha a sacola de novo... É pro lado das lajes do fundo. Mas tá valendo.", "Errou: o vento vai para o lado das lajes do fundo."),
    ],
}

PROLOGO = [
    ("nota", "O jogador sai de casa criança e vê o Digo pela primeira vez depois de anos. O Digo está na rua, acenando."),
    ("fala", "Vai ficar aí parado? O vento já virou. Cola aí.", "Primeira fala do Digo no jogo."),
    ("escolha", "Você reconhece o Digo na hora.", ["O Digo é firmeza, claro que conheço", "Disfarçar a emoção", "Provocar: \"Demorou, hein?\""]),
    ("nota", "Opção 1: o jogador responde \"O Digo é firmeza, claro que conheço\"."),
    ("fala", "Aí sim! Sabia que tu não ia esquecer do pai.", "Contente porque o parceiro lembrou dele."),
    ("fala", "Bora que o vento não espera!", None),
    ("nota", "Opção 2: o jogador disfarça a emoção."),
    ("fala", "Que cara é essa? Parece que viu assombração.", None),
    ("fala", "Acorda, bora logo!", None),
    ("nota", "Opção 3: o jogador provoca, \"Demorou, hein?\"."),
    ("fala", "Demorei? Eu tô aqui faz é tempo, tu que é lerdo!", None),
    ("fala", "Bora, cola aí!", "Depois disso, os dois saem correndo pela calçada."),
]

OBS_FALA = {   # observações por texto exato
    "{pipa}... Gostei.": "Na tela aparece o nome que o jogador deu para a pipa, por exemplo \"Relâmpago... Gostei.\". Grava só o \"Gostei.\", com cara de quem acabou de ler o nome. O jogo não fala o nome.",
    "Fechou!": "Aparece em dois finais da missão (devolveu as varetas ou ajudou). Um arquivo só serve para os dois.",
    "Foi o vento!": "Depois de perder o amistoso, dando desculpa.",
    "Foi o vento! O vento virou do nada!": "Dando desculpa, a pipa acabou de rodar e cair.",
}


def itens_do_cap(cap):
    d = json.load(open(os.path.join(CAPS, cap + ".json"), encoding="utf-8"))
    secoes = []
    for m in d["missoes"]:
        itens = []

        def passos(lista):
            for p in lista:
                t = p["tipo"]
                if t == "falar":
                    for quem, texto in p["falas"]:
                        if quem == "Digo": itens.append(("fala", texto, OBS_FALA.get(texto)))
                        else: itens.append(("outro", quem, texto))
                elif t == "escolha":
                    itens.append(("escolha", p["pergunta"], [o["texto"] for o in p["opcoes"]], p.get("quem", "")))
                    for o in p["opcoes"]:
                        if any(q["tipo"] == "falar" for q in o.get("passos", [])):
                            itens.append(("nota", "Se o jogador escolher → " + o["texto"]))
                        passos(o.get("passos", []))
                    if any(any(q["tipo"] == "falar" for q in o.get("passos", [])) for o in p["opcoes"]):
                        itens.append(("nota", "Depois da escolha (vale para qualquer opção):"))
                elif t == "se":
                    itens.append(("nota", "Final para quem ajudou na encomenda:")); passos(p["entao"])
                    itens.append(("nota", "Final para quem devolveu as varetas:")); passos(p["senao"])
                elif t == "evento":
                    for x in DO_CODIGO.get((cap, p["nome"]), []): itens.append(x)
        passos(m["passos"])
        while itens and itens[-1][0] == "nota": itens.pop()   # nota sem nada depois (fim da missão)
        secoes.append((m["id"], m["titulo"], itens))
    return d["titulo"], secoes


def codigo_de(prefixo, n): return f"{prefixo}_{n:02d}"


def montar():
    capitulos = [("Prólogo", "O reencontro", [("P", "Reencontro na rua", PROLOGO)])]
    for cap in ("cap01", "cap02"):
        tit, secoes = itens_do_cap(cap)
        capitulos.append(("Capítulo " + cap[-1], tit, secoes))

    vistos = {}   # texto -> código (fala repetida = mesmo arquivo)
    total = 0; corpo = []; indice = []
    for nome_cap, tit_cap, secoes in capitulos:
        ancora = "cap-" + nome_cap.split()[-1].lower().replace("ó", "o")
        indice.append(f'<a href="#{ancora}">{html.escape(nome_cap)}</a>')
        corpo.append(f'<h2 id="{ancora}">{html.escape(nome_cap)} <span class="tit">· {html.escape(tit_cap)}</span></h2>')
        for mid, mtit, itens in secoes:
            if not any(i[0] == "fala" for i in itens): continue
            prefixo = "pr" if mid == "P" else "c" + mid.replace(".", "_").lower()
            if mid != "P": corpo.append(f'<h3>Missão {mid} · {html.escape(mtit)}</h3>')
            if mid in CENA: corpo.append(f'<p class="quando">{html.escape(CENA[mid])}</p>')
            n = 0
            for it in itens:
                if it[0] == "fala":
                    texto, obs = it[1], it[2]
                    if texto in vistos:
                        corpo.append(f'<div class="fala repetida"><span class="marca">↺</span><div class="arquivo">{vistos[texto]}</div>'
                                     f'<div class="texto">{html.escape(texto)}<span class="obs">Mesma fala de antes, já gravada no arquivo {vistos[texto]}. Não precisa gravar de novo.</span></div></div>')
                        continue
                    n += 1; total += 1; cod = codigo_de(prefixo, n); vistos[texto] = cod
                    o = f'<span class="obs">{html.escape(obs)}</span>' if obs else ""
                    corpo.append(f'<label class="fala" data-id="{cod}"><input type="checkbox"><div class="arquivo">{cod}</div>'
                                 f'<div class="texto">{html.escape(texto)}{o}</div></label>')
                elif it[0] == "outro":
                    corpo.append(f'<div class="deixa"><b>{html.escape(it[1])}:</b> {html.escape(it[2])}</div>')
                elif it[0] == "escolha":
                    quem = it[3] if len(it) > 3 and it[3] else ""
                    perg = (f"<b>{html.escape(quem)} pergunta:</b> " if quem else "<b>Escolha do jogador:</b> ") + html.escape(it[1])
                    ops = " · ".join(html.escape(x) for x in it[2])
                    corpo.append(f'<div class="deixa escolha">{perg}<br><span class="ops">Opções: {ops}</span></div>')
                elif it[0] == "nota":
                    corpo.append(f'<p class="nota">{html.escape(it[1])}</p>')
    return total, "\n".join(indice), "\n".join(corpo)


total, indice, corpo = montar()
pagina = f"""<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Falas do Digo · História</title>
<style>
  :root {{
    --papel: #faf6ee; --cartao: #ffffff; --tinta: #26253a; --mudo: #77748a;
    --laranja: #e07a12; --laranja-claro: #fde9d4; --verde: #2e9d5b; --verde-claro: #dff3e6; --linha: #e6e0d4; --deixa: #f1ede4;
  }}
  @media (prefers-color-scheme: dark) {{
    :root:not([data-theme="light"]) {{
      --papel: #1d1c27; --cartao: #282736; --tinta: #f1eee6; --mudo: #a6a3b5;
      --laranja: #f39a3d; --laranja-claro: #4a3420; --verde-claro: #1f3a2a; --linha: #3a3948; --deixa: #23222f;
    }}
  }}
  * {{ box-sizing: border-box; }}
  body {{ margin: 0; background: var(--papel); color: var(--tinta); font: 16px/1.5 "Segoe UI", system-ui, sans-serif; }}
  main {{ max-width: 900px; margin: 0 auto; padding: 24px 16px 64px; }}
  h1 {{ font-size: 28px; margin: 0 0 4px; }}
  h2 {{ font-size: 23px; margin: 40px 0 6px; padding-top: 8px; border-top: 2px solid var(--linha); }}
  h2 .tit {{ color: var(--mudo); font-weight: 500; }}
  h3 {{ font-size: 18px; margin: 26px 0 2px; }}
  .sub {{ color: var(--mudo); margin: 0 0 16px; }}
  .indice {{ display: flex; gap: 8px; flex-wrap: wrap; margin: 0 0 16px; }}
  .indice a {{ background: var(--cartao); border: 1px solid var(--linha); border-radius: 99px; padding: 4px 14px; color: var(--tinta); text-decoration: none; font-weight: 600; }}
  .quando {{ color: var(--mudo); font-size: 14px; margin: 0 0 8px; }}
  .caixa {{ background: var(--laranja-claro); border-radius: 14px; padding: 16px 18px; margin: 12px 0; }}
  .caixa ul {{ margin: 6px 0 0; padding-left: 20px; }}
  .progresso {{ position: sticky; top: 0; z-index: 2; background: var(--papel); padding: 8px 0; font-weight: 600; border-bottom: 1px solid var(--linha); }}
  .barra {{ height: 6px; background: var(--linha); border-radius: 99px; overflow: hidden; margin-top: 4px; }}
  .barra i {{ display: block; height: 100%; width: 0; background: var(--verde); transition: width .2s; }}
  .fala {{ display: grid; grid-template-columns: 28px 86px 1fr; gap: 10px; align-items: start; cursor: pointer;
          background: var(--cartao); border: 1px solid var(--linha); border-radius: 12px; padding: 12px 14px; margin: 8px 0; }}
  .fala input {{ width: 20px; height: 20px; margin-top: 3px; accent-color: var(--verde); }}
  .fala.repetida {{ cursor: default; opacity: .75; }}
  .marca {{ text-align: center; color: var(--mudo); font-size: 18px; }}
  .arquivo {{ font: 600 14px/1.4 Consolas, monospace; color: var(--laranja); padding-top: 3px; }}
  .texto {{ font-size: 19px; }}
  .obs {{ display: block; color: var(--mudo); font-size: 13px; margin-top: 4px; }}
  .fala.gravada {{ background: var(--verde-claro); border-color: transparent; }}
  .deixa {{ background: var(--deixa); border-radius: 10px; padding: 8px 14px; margin: 6px 0 6px 38px; color: var(--mudo); font-size: 15px; }}
  .deixa b {{ color: var(--tinta); }}
  .ops {{ font-size: 14px; }}
  .nota {{ margin: 12px 0 4px; font-size: 14px; font-weight: 600; color: var(--mudo); }}
  @media (max-width: 560px) {{
    .fala {{ grid-template-columns: 26px 1fr; }}
    .arquivo, .texto {{ grid-column: 2; }}
    .deixa {{ margin-left: 0; }}
  }}
  @media print {{
    body {{ background: #fff; color: #000; }}
    .progresso {{ position: static; }}
    .fala, .deixa, .caixa {{ break-inside: avoid; }}
  }}
</style>
</head>
<body>
<main>
  <h1>Falas do Digo para gravar</h1>
  <p class="sub">Pipa Verse · modo história · Prólogo, Capítulo 1 e Capítulo 2 · <b>{total} falas</b></p>
  <nav class="indice">{indice}</nav>

  <div class="caixa">
    <strong>Como gravar</strong>
    <ul>
      <li>Um arquivo por fala, com o código laranja no nome (ex.: <code>c1_1_01</code>). Pode ser áudio de WhatsApp ou o gravador do celular.</li>
      <li>Fala do teu jeito, com a energia de moleque brincando na rua. Pode trocar uma palavra ou outra pra ficar mais natural, só avisa qual mudou, que a gente acerta o texto no jogo.</li>
      <li>Lugar quieto, celular a um palmo da boca, 1 segundo de silêncio antes e depois de cada fala.</li>
      <li>Errou? Grava a fala inteira de novo, no mesmo arquivo.</li>
      <li>As caixas cinzas são as falas dos outros personagens e as escolhas do jogador. Elas estão aí só pra tu saber o que veio antes. Não precisa gravar.</li>
      <li>Marca a caixinha de cada fala que já gravou. Ela fica salva neste navegador.</li>
    </ul>
  </div>

  <div class="progresso"><span id="conta">0 de {total} gravadas</span><div class="barra"><i id="barra"></i></div></div>

{corpo}
</main>
<script>
  (function () {{
    var CHAVE = "pipaverse.falas_digo_historia";
    var feitas = {{}};
    try {{ feitas = JSON.parse(localStorage.getItem(CHAVE) || "{{}}") || {{}}; }} catch (e) {{ feitas = {{}}; }}
    var falas = document.querySelectorAll(".fala[data-id]");
    function atualizar() {{
      var n = 0;
      falas.forEach(function (f) {{ var c = f.querySelector("input").checked; f.classList.toggle("gravada", c); if (c) n++; }});
      document.getElementById("conta").textContent = n + " de " + falas.length + " gravadas";
      document.getElementById("barra").style.width = (100 * n / falas.length) + "%";
    }}
    falas.forEach(function (f) {{
      var cx = f.querySelector("input");
      cx.checked = !!feitas[f.dataset.id];
      cx.addEventListener("change", function () {{
        if (cx.checked) feitas[f.dataset.id] = 1; else delete feitas[f.dataset.id];
        try {{ localStorage.setItem(CHAVE, JSON.stringify(feitas)); }} catch (e) {{}}
        atualizar();
      }});
    }});
    atualizar();
  }})();
</script>
</body>
</html>
"""
open(SAIDA, "w", encoding="utf-8").write(pagina)
print(SAIDA, total, "falas")
