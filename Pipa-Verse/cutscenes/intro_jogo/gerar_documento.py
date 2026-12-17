# -*- coding: utf-8 -*-
"""Gera Cutscenes_Intro_Jogo.html (20/10/2026): só as cutscenes de introdução que cabem no que JÁ existe no jogo
(Prólogo e Cap. 2), revistas contra cap01.json/cap02.json e JogoPrologo/JogoCapitulo2*.cs. Para o Higgsfield
(ingredientes em modelo de imagem → vídeo no Kling 3.0 ou Seedance). Fotos: recortar_referencias.py."""
import base64, html, os

AQUI = os.path.dirname(os.path.abspath(__file__))

ESTILO = ("Stylized 3D animated game cinematic with exactly the same look as the reference images: "
          "cartoon characters with big round eyes and smooth simple faces, chunky houses of a Brazilian favela "
          "in orange, ochre, green, blue and brick, stone corners, tangled power lines, warm sunlight.")
REGRAS = "No text, no logos, no subtitles, no readable writing anywhere. No other main characters."
PIPA = "real Brazilian pipas (diamond-shaped tissue-paper kites with thin wooden sticks and long tails of paper strips)"
SOM = "Natural sounds only, no music, no voices, no dialogue."

# 20/10/2026: o Digo agora é ADULTO (Eduardo) — nunca descrever como criança
DIGO = ("Digo (the short chubby adult man from the Digo image, a grown-up, not a child: round face, thick eyebrows, sparse curly dark hair thinning on top, "
        "red T-shirt, maroon-and-white patterned shorts, white socks, black-and-blue sneakers)")
BIA = ("Bia (the slim girl from the Bia image: long auburn hair in a high ponytail, green eyes, green plaid button shirt, "
       "dark blue jeans, black canvas sneakers)")
BRUNINHO = ("Bruninho (the boy from the Bruninho image: dark skin, short curly hair bleached blond, red-and-white zip track "
            "jacket, black jogger pants, red boots, confident half smile)")
VILA = ("Os da Vila, the four kids of the group image around Bruninho: a heavy-set blond boy in a yellow T-shirt and denim "
        "shorts; a girl with wavy hair with burgundy highlights in a lilac open shirt and light denim shorts; a small skinny "
        "boy with a shaved head in a lime-green tank top and navy shorts; a tall boy with a bleached fade in a royal-blue "
        "T-shirt and khaki cargo pants")
KITES_VILA = "each one carrying a wooden spool and a pipa of their own color: yellow, blue, green, pink and orange"

GENIES = ("Keep exactly the same stylized 3D avatar look, face, hair, skin tone and clothes as the references; "
          "do not turn it into another art style.")
FICHA = ("Front, three-quarter and back view side by side, full body, natural relaxed standing pose with arms down. "
         "Plain light warm-grey background, soft studio light. 16:9. No text, no logos.")

# ---------------------------------------------------------------- passo 0: ingredientes
# (código, nome, [fotos para subir], prompt)
ING = [
    ("P1", "Digo", ["02_digo.jpg", "03_digo_no_jogo.jpg", "01_estilo_do_jogo.jpg"],
     "Character sheet of the short chubby adult man in the first reference image (a grown-up, not a child), exactly the same face, body, hair and clothes: "
     "red T-shirt, maroon-and-white patterned shorts, white socks, black-and-blue sneakers. The second reference shows "
     "how he looks inside the game: keep that look. He holds an old wooden kite spool under one arm. "
     "Same stylized 3D animated look as the third reference. " + FICHA),
    ("P2", "Bia", ["04_bia_frente.jpg", "05_bia_na_oficina.jpg"],
     "Character sheet of the girl in the first reference image, the same face, green eyes, long auburn ponytail and "
     "clothes (green plaid button shirt, dark blue jeans, black canvas sneakers). About 12 years old, practical and "
     "careful, a kite maker: a pencil behind her ear and a roll of colored tissue paper under one arm. "
     + GENIES + " " + FICHA),
    ("P3", "Bruninho", ["07_bruninho_jaqueta.jpg", "06_bruninho_rosto.jpg"],
     "Character sheet of the boy in the first reference image: dark skin, short curly hair bleached blond, red-and-white "
     "zip track jacket, black jogger pants, red boots. The second reference is a close-up of his face; ignore the "
     "clothes in it. About 12, the cocky but fair leader of a neighborhood kite crew, confident half smile, holding a "
     "yellow pipa. " + GENIES + " " + FICHA),
    ("G1", "Os da Vila (Bruninho + 4)", ["imagem P3", "08_vila_1.jpg", "09_vila_2_3_4.jpg"],
     "Group shot of a neighborhood kite crew of five kids standing together, full body, each with exactly the same face, "
     "hair and clothes as in the references: in the center the boy of the first image (blond curly hair, red-and-white "
     "track jacket); the heavy-set blond boy in the yellow T-shirt of the second image; and the three kids of the third "
     "image (girl in a lilac open shirt, small boy in a lime-green tank top, tall boy in a royal-blue T-shirt). "
     "Cocky, playful poses, " + KITES_VILA + ". " + GENIES + " Plain light warm-grey background. 16:9. No text, no logos."),
    ("L1", "Frente da casa do jogador (G131)", ["10_frente_g131.jpg", "01_estilo_do_jogo.jpg"],
     "Empty sidewalk in front of the small brick house of the first reference, with its wooden front door under a red "
     "scalloped awning, a potted plant, a wooden utility pole and the tall colorful houses behind it. Morning sun, "
     "clear blue sky, power lines. No people. Same stylized 3D game look as the references. 16:9. " + REGRAS),
    ("L2", "Oficina no quintal do Digo", ["11_quintal_oficina.jpg", "05_bia_na_oficina.jpg"],
     "Empty backyard kite workshop of the references: a narrow strip of grass between a blue wall with a red section and "
     "a tall sandy stone wall, a corrugated metal roof on wooden posts, three paper kites hanging on the wall, a white "
     "pegboard over a wooden workbench with small paint jars and an old radio, plastic and wooden crates on the ground, "
     "a bundle of thin wooden kite sticks tied with string leaning in the corner. Morning sun coming from the open end. "
     "No people. Same stylized 3D game look. 16:9. " + REGRAS),
    ("L3", "Pracinha da Vila", ["12_pracinha.jpg", "01_estilo_do_jogo.jpg"],
     "The open dirt square of the favela from the first reference, surrounded by tall orange, ochre and brick houses "
     "with balconies, a long stone staircase climbing the hill, street lights and tangled power lines, many " + PIPA +
     " dancing in the blue sky. Morning sun. No people. Same stylized 3D game look. 16:9. " + REGRAS),
]

# ---------------------------------------------------------------- cenas
# (código, título, onde entra no jogo, o que vem antes, o que vem depois, [(take, ingredientes, prompt, som)])
CENAS = [
    ("P.3", "Prólogo · O reencontro",
     "Quando o jogador aperta E em <b>abrir a porta</b> no quarto (fim da cena 2 do Prólogo). O vídeo toca antes de ele "
     "aparecer na calçada da G131.",
     "Narração: “O barulho some...” · o jogador escolhe corpo, roupa, nome e abre a porta.",
     "O jogo volta na calçada com o Digo ao lado: “Vai ficar aí parado? O vento já virou. Cola aí.”",
     "JogoPrologo.cs → SairParaORua (antes do Teleportar)",
     [("Take 1 · A Vila e o vento", "P1 + L1",
       f"{ESTILO} Wide shot of the sidewalk in front of the brick house with the red awning. A sudden gust of wind: "
       f"{PIPA} swing in the sky above the colorful houses, a plastic bag swirls up the street, clothes flap on a "
       f"clothesline on a rooftop. {DIGO} walks into frame along the sidewalk with the old wooden spool under his arm "
       f"and stops next to the wooden front door under the red awning. Slow camera drift toward the door. {REGRAS}",
       "street ambience, a gust of wind, paper kites rattling, flip-flop steps, distant kids shouting. " + SOM),
      ("Take 2 · O Digo esperando", "P1 + L1",
       f"{ESTILO} Medium shot of {DIGO} waiting on the sidewalk beside the closed wooden door under the red awning. "
       f"He looks up at the kites in the sky, then at the door, bounces impatiently on his toes, taps the spool and "
       f"breaks into a big excited grin, as if the door is about to open. The camera slowly pushes in and stops on his "
       f"face, looking at the door (off screen, camera side). Morning sunlight. {REGRAS}",
       "wind, birds, a faint kite string hum, a door latch clicking at the very end. " + SOM)]),

    ("2.1a", "Capítulo 2 · No dia seguinte",
     "No começo da missão <b>2.1 Material emprestado</b>, no lugar do aviso “No dia seguinte...” "
     "(evento dia_seguinte).",
     "Fim do Cap. 1 na calçada: “Amanhã nós faz outra. Só não conta pra Bia que eu mexi nas vareta dela.”",
     "O jogo volta com o Digo perto do jogador: “E aí! Bora lá pro quintal, as vareta tão na oficina.”",
     "JogoCapitulo2.cs → DiaSeguinte",
     [("Take 1 · Manhã na Vila", "P1 + L1",
       f"{ESTILO} Early morning establishing shot of the favela: the sun rises behind the tall colorful houses, a "
       f"rooster on a wall, a cat stretching on a roof, laundry moving in the breeze, a first {PIPA.split(' (')[0]} "
       f"climbing in the sky. The camera tilts down to the sidewalk of the brick house with the red awning, where "
       f"{DIGO} comes out of a neighboring door, yawns, stretches and looks around. {REGRAS}",
       "rooster crowing, birds, a distant motorbike, a door opening, a yawn without words. " + SOM),
      ("Take 2 · As varetas da Bia", "P1 + L2",
       f"{ESTILO} Inside the backyard kite workshop under the corrugated roof. {DIGO} tiptoes in, looks over his "
       f"shoulder to check nobody is watching, and finds the neat bundle of thin wooden kite sticks tied with string "
       f"in the corner. He picks it up, weighs it in his hands and gives a mischievous grin, then puts it back and "
       f"runs out toward the street. The camera stays on the bundle in the corner. {REGRAS}",
       "soft footsteps on grass, wooden sticks tapping, a creaking roof, a quick run away. " + SOM)]),

    ("2.1b", "Capítulo 2 · A Bia chegando",
     "Na missão <b>2.1</b>, logo depois de o jogador pegar as varetas, no lugar do aviso “Alguém está vindo...” "
     "(evento bia_chega).",
     "O jogador pega as varetas no canto da oficina, com o Digo do lado: “A Bia nem vai perceber.”",
     "A Bia entra andando na oficina e o jogo volta: “Digo! Quem mandou mexer nas minhas varetas?”",
     "JogoCapitulo2.cs → BiaChega (a Bia já nasce no ponto bia_vem e anda até oficina_bia)",
     [("Take 1 · A Bia na rua", "P2 + L1",
       f"{ESTILO} {BIA} walks along the sunny sidewalk of the favela with a roll of colored tissue paper under one arm "
       f"and a pencil behind her ear, humming, checking a list in her hand (no readable writing). She passes the brick "
       f"house with the red awning heading to the house next door. Tracking shot from the side, at her pace. {REGRAS}",
       "steps on the sidewalk, wind, birds, a radio far away without lyrics. " + SOM),
      ("Take 2 · Barulho no quintal", "P2 + L2",
       f"{ESTILO} {BIA} stops at the open end of the narrow backyard with the corrugated roof: from inside comes the "
       f"clatter of wooden sticks. She frowns, narrows her eyes, tucks the paper roll tighter and walks quickly into "
       f"the workshop. The camera stays behind her shoulder; the inside of the workshop is in shadow and nobody else is "
       f"visible. End on her stepping under the roof. {REGRAS}",
       "wooden sticks clattering inside, a suspicious short hum, quick footsteps on grass. " + SOM)]),

    ("2.5", "Capítulo 2 · Os da Vila chegam",
     "Na missão <b>2.5 Primeiro desafio</b>, na Pracinha, logo depois do primeiro voo da 2.4 (evento vila_chega), "
     "antes de Os da Vila aparecerem andando.",
     "Fim da 2.4: a pipa fica no ar e o Digo diz “Aí. Agora voltou.”",
     "O jogo volta com Os da Vila chegando por trás: “Olha o Digo com pipa nova! Quem fez, a Bia?”",
     "JogoCapitulo2Desafio.cs → VilaChega (antes de criar as crianças)",
     [("Take 1 · A turma descendo", "G1 + L3",
       f"{ESTILO} {BRUNINHO} leads {VILA} down the long stone staircase into the open dirt square, {KITES_VILA}. "
       f"They walk with a swagger, joking and pushing each other, with the wind at their backs. Low angle from the "
       f"bottom of the staircase, the kids coming toward the camera. {REGRAS}",
       "steps on stone, laughter, kite paper rattling, wind. " + SOM),
      ("Take 2 · A pipa nova", "P3 + G1 + L3",
       f"{ESTILO} At the edge of the square, {BRUNINHO} stops and looks up: high in the sky a new pipa holds steady, "
       f"seen only as a small dark silhouette against the bright sun, with no visible symbol. He nudges the friends "
       f"next to him, points up with his chin and a cocky grin; the crew laughs and whistles and they start walking "
       f"forward toward the camera. End on Bruninho's grin. {REGRAS}",
       "whistles, mocking laughter without words, kite string hum, wind. " + SOM)]),
]

# ---------------------------------------------------------------- conferências
CODS = {c for c, *_ in ING}
for cod, _, _, _, _, _, takes in CENAS:
    for nome, ings, _, _ in takes:
        lista = [x.strip() for x in ings.split("+")]
        assert len(lista) <= 3, (cod, nome)
        assert all(x in CODS for x in lista), (cod, nome)
for cod, _, fotos, _ in ING:
    for f in fotos:
        assert f.startswith("imagem ") or os.path.exists(os.path.join(AQUI, "referencias", f)), f
        assert len(fotos) <= 3, cod

# ---------------------------------------------------------------- HTML
def e(s):
    return html.escape(s, quote=True)

NOMES_FOTO = {
    "01_estilo_do_jogo.jpg": "Estilo do jogo", "02_digo.jpg": "Digo (modelo)", "03_digo_no_jogo.jpg": "Digo no jogo",
    "04_bia_frente.jpg": "Bia (aprovada)", "05_bia_na_oficina.jpg": "Bia na oficina", "06_bruninho_rosto.jpg": "Bruninho (rosto)",
    "07_bruninho_jaqueta.jpg": "Bruninho (roupa do jogo)", "08_vila_1.jpg": "Os da Vila: 1", "09_vila_2_3_4.jpg": "Os da Vila: 2, 3 e 4",
    "10_frente_g131.jpg": "Frente da G131", "11_quintal_oficina.jpg": "Oficina do quintal", "12_pracinha.jpg": "Pracinha da Vila",
}
PESSOA = {"02_digo.jpg", "03_digo_no_jogo.jpg", "04_bia_frente.jpg", "06_bruninho_rosto.jpg", "08_vila_1.jpg"}
NOME_ING = {c: n for c, n, *_ in ING}

DADOS = {}
def src(arq):
    """Foto embutida no HTML (data URI): o arquivo roda sozinho em outro computador, sem a pasta referencias."""
    if arq not in DADOS:
        with open(os.path.join(AQUI, "referencias", arq), "rb") as f:
            DADOS[arq] = "data:image/jpeg;base64," + base64.b64encode(f.read()).decode("ascii")
    return DADOS[arq]

def fig(arq):
    classe = ' class="pessoa"' if arq in PESSOA else ""
    return (f'<figure><img{classe} src="{src(arq)}" alt="{e(NOMES_FOTO[arq])}" loading="lazy">'
            f'<figcaption><b>{e(arq)}</b><br>{e(NOMES_FOTO[arq])}</figcaption></figure>')

def chip(cod):
    return f'<a class="chip" href="#i-{cod}">{cod} · {e(NOME_ING[cod])}</a>'

out = []
out.append("""<title>Cutscenes do Jogo Atual</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Lilita+One&family=Nunito:wght@400;600;800&family=JetBrains+Mono:wght@400&display=swap">
<style>
/* Layout: o mesmo papel das cutscenes anteriores; ingredientes primeiro, depois as 4 cenas na ordem do jogo */
:root{
  --papel:#fffaf0; --fundo:#f3ead8; --tinta:#26253a; --tinta2:#5b5870; --laranja:#ff9d45; --verde:#3fae6b; --roxo:#8f6ee8; --borda:#e4d8bf; --codigo:#fdf3df;
  --f-titulo:"Lilita One","Arial Rounded MT Bold",system-ui,sans-serif;
  --f-texto:"Nunito",system-ui,sans-serif;
  --f-mono:"JetBrains Mono",Consolas,monospace;
}
@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){--papel:#2b2a3d;--fundo:#1e1d2c;--tinta:#f6efe0;--tinta2:#bdb6cc;--borda:#43405a;--codigo:#24233a;color-scheme:dark}}
:root[data-theme="dark"]{--papel:#2b2a3d;--fundo:#1e1d2c;--tinta:#f6efe0;--tinta2:#bdb6cc;--borda:#43405a;--codigo:#24233a;color-scheme:dark}
html{scroll-behavior:smooth}
body{background:var(--fundo);color:var(--tinta);font-family:var(--f-texto);font-size:16px;line-height:1.55;margin:0}
.wrap{max-width:900px;margin:0 auto;padding-block:32px 64px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px));display:flex;flex-direction:column;gap:28px}
h1,h2,h3,h4{font-family:var(--f-titulo);font-weight:400;text-wrap:balance;margin:0;letter-spacing:.01em}
h1{font-size:2.6rem;line-height:1.05}
h2{font-size:1.9rem}
h3{font-size:1.3rem}
h4{font-size:1.05rem}
p{margin:0}
code{font-family:var(--f-mono);font-size:.85em;word-break:break-word}
.sobre{font-size:.78rem;letter-spacing:.12em;text-transform:uppercase;font-weight:800;color:var(--laranja)}
.cartao{background:var(--papel);border:2px solid var(--borda);border-radius:24px;box-shadow:0 5px 0 var(--borda);padding:22px;display:flex;flex-direction:column;gap:12px;min-width:0;scroll-margin-top:12px}
.linha{display:flex;flex-wrap:wrap;gap:8px}
.pilula{font-size:.8rem;font-weight:800;padding:4px 12px;border-radius:999px;background:var(--tinta);color:var(--papel);text-decoration:none}
.pilula.l{background:var(--laranja);color:#26253a}
.refs{display:grid;grid-template-columns:repeat(auto-fill,minmax(140px,1fr));gap:10px}
.refs figure{margin:0;display:flex;flex-direction:column;gap:4px;min-width:0}
.refs img{border-radius:12px;border:2px solid var(--borda);width:100%;aspect-ratio:16/10;object-fit:cover;background:#6e6c70}
.refs img.pessoa{object-fit:contain}
.refs figcaption{font-size:.75rem;color:var(--tinta2);line-height:1.35;word-break:break-word}
.refs b{color:var(--tinta)}
.prompt{position:relative;background:var(--codigo);border:2px dashed var(--borda);border-radius:16px;padding:14px 14px 52px;font-family:var(--f-mono);font-size:.8rem;line-height:1.6;white-space:pre-wrap;word-break:break-word;margin:0}
.copiar{position:absolute;right:10px;bottom:10px;font-family:var(--f-titulo);font-size:.95rem;border:0;border-radius:14px;padding:7px 16px;background:var(--laranja);color:#26253a;box-shadow:0 3px 0 #c9732b;cursor:pointer}
.copiar:active{transform:translateY(2px);box-shadow:0 1px 0 #c9732b}
.copiar:focus-visible,a:focus-visible{outline:3px solid var(--roxo);outline-offset:2px}
.tempo{font-family:var(--f-mono);font-size:.78rem;color:var(--tinta2);word-break:break-word}
.cod{font-family:var(--f-mono);font-size:.8rem;background:var(--tinta);color:var(--papel);border-radius:8px;padding:2px 8px;vertical-align:middle}
ol,ul{margin:0;padding-left:1.2em;display:flex;flex-direction:column;gap:6px}
.ing,.take{display:flex;flex-direction:column;gap:8px;padding-top:14px;border-top:2px dotted var(--borda)}
.ing:first-of-type{border-top:0;padding-top:0}
.chip{display:inline-block;font-size:.72rem;font-weight:800;background:var(--roxo);color:#fff;border-radius:999px;padding:2px 9px;text-decoration:none}
.momento{display:grid;grid-template-columns:auto 1fr;gap:6px 12px;font-size:.92rem;background:var(--codigo);border-radius:16px;padding:12px 14px}
.momento dt{font-weight:800;color:var(--tinta2);font-size:.78rem;text-transform:uppercase;letter-spacing:.08em;padding-top:3px}
.momento dd{margin:0;min-width:0}
.indice a{color:var(--tinta);font-weight:800;text-decoration:none}
.topo{font-size:.8rem;font-weight:800;color:var(--tinta2);text-decoration:none;align-self:flex-end}
@media (max-width:560px){h1{font-size:2rem}h2{font-size:1.5rem}.momento{grid-template-columns:1fr}}
</style>

<div class="wrap" id="topo">
  <header style="display:flex;flex-direction:column;gap:10px">
    <span class="sobre">Pipa Verso · Modo História · Cutscenes de introdução</span>
    <h1>As 4 cutscenes do jogo atual</h1>
    <p>Só as aberturas que cabem no que já está no jogo: o reencontro do Prólogo e três momentos do Capítulo 2. Cada uma tem só o Digo e os NPCs, toca quando o jogador não está controlando e corta de volta para o jogo na fala certa.</p>
    <div class="linha"><span class="pilula">4 cutscenes</span><span class="pilula">8 takes</span><span class="pilula">7 ingredientes</span><span class="pilula l">Higgsfield · Kling 3.0 ou Seedance</span><span class="pilula">16:9 · sem falas</span></div>
  </header>

  <section class="cartao">
    <h2>Como fazer no Higgsfield</h2>
    <ol>
      <li><b>Ingredientes primeiro.</b> Para cada um, abra um modelo de imagem que aceite foto de referência, suba as fotos indicadas e cole o prompt. Gere, escolha a melhor e salve com o código no nome (ex.: <code>P2_Bia.png</code>). O <b>G1</b> usa a imagem do <b>P3</b> já pronta.</li>
      <li><b>Depois os vídeos.</b> No <b>Kling 3.0</b>, coloque cada ingrediente do take como referência (Elements) e cole o prompt. No <b>Seedance</b>, suba os mesmos ingredientes como imagens de referência. Teste o primeiro take nos dois e fique com o que acertar o rosto.</li>
      <li>Cada take tem uns <b>8 s</b> (no Kling, escolha 10 s e corte). Os 2 takes de cada cena viram um vídeo só.</li>
      <li>Não use o <b>Soul ID</b>: ele é feito para rosto de gente real, não para os personagens do jogo.</li>
    </ol>
  </section>

  <section class="cartao" style="border-color:var(--laranja)">
    <h2>Regras de todas as cenas</h2>
    <ul>
      <li><b>O jogador nunca aparece.</b> Nem de costas, nem de longe.</li>
      <li>A pipa do jogador tem o símbolo e o nome que ele escolheu: no vídeo ela só aparece como <b>silhueta pequena contra o sol</b>.</li>
      <li>Nada de texto legível (placas, papéis, camisetas).</li>
      <li>Pipas brasileiras de verdade: losango de papel de seda, varetas e rabiola.</li>
      <li>Áudio só com sons do lugar. As falas são do jogo, logo depois do vídeo.</li>
      <li>Se o vídeo mudar o rosto ou a roupa de alguém, refaça. As fotos daqui são dos personagens aprovados no jogo.</li>
    </ul>
  </section>
""")

out.append('<nav class="cartao indice" aria-label="Cenas"><h2>Na ordem do jogo</h2><ol>')
out.append('<li><a href="#ingredientes">Ingredientes (fazer primeiro)</a></li>')
for cod, titulo, *_ in CENAS:
    out.append(f'<li><a href="#c-{cod.replace(".", "_")}">{e(cod)} · {e(titulo)}</a></li>')
out.append('</ol></nav>')

out.append('<section class="cartao" id="ingredientes"><span class="sobre">Passo 1</span><h2>Ingredientes</h2>'
           '<p>Personagens (P), o grupo (G) e os lugares (L). Faça todos antes dos vídeos.</p>')
for cod, nome, fotos, prompt in ING:
    figs = "".join(fig(f) for f in fotos if f.endswith(".jpg"))
    usa = " + ".join(fotos)
    out.append(f'<div class="ing" id="i-{cod}"><h3><span class="cod">{cod}</span> {e(nome)}</h3>'
               f'<p class="tempo">Subir: {e(usa)}</p><div class="refs">{figs}</div>'
               f'<pre class="prompt">{e(prompt)}</pre></div>')
out.append('</section>')

for cod, titulo, onde, antes, depois, codigo, takes in CENAS:
    ancora = "c-" + cod.replace(".", "_")
    out.append(f'<article class="cartao" id="{ancora}"><span class="sobre">Passo 2 · cutscene {e(cod)}</span><h2>{e(titulo)}</h2>'
               f'<dl class="momento"><dt>Onde entra</dt><dd>{onde}</dd><dt>Antes</dt><dd>{e(antes)}</dd>'
               f'<dt>Depois</dt><dd>{e(depois)}</dd><dt>No código</dt><dd><code>{e(codigo)}</code></dd></dl>')
    for nome, ings, prompt, som in takes:
        lista = [x.strip() for x in ings.split("+")]
        texto = prompt + "\n\nAudio: " + som
        out.append(f'<div class="take"><h3>{e(nome)}</h3>'
                   f'<div class="linha">{"".join(chip(x) for x in lista)}</div>'
                   f'<pre class="prompt">{e(texto)}</pre></div>')
    out.append('<a class="topo" href="#topo">↑ voltar ao topo</a></article>')

out.append("""<p class="tempo">Fotos embutidas neste arquivo (originais em Pipa-Verse/cutscenes/intro_jogo/referencias/, recortadas de prints do jogo por recortar_referencias.py). Gerado por gerar_documento.py.</p>
</div>
<script>
document.querySelectorAll('.prompt').forEach(function(pre){
  var b=document.createElement('button'); b.className='copiar'; b.type='button'; b.textContent='Copiar';
  b.addEventListener('click',function(){
    var t=pre.childNodes[0].textContent;
    var ok=function(){b.textContent='Copiado!';setTimeout(function(){b.textContent='Copiar'},1500)};
    var sel=function(){var r=document.createRange();r.selectNodeContents(pre.childNodes[0]);var s=getSelection();s.removeAllRanges();s.addRange(r);b.textContent='Selecionado: Ctrl+C'};
    if(navigator.clipboard){navigator.clipboard.writeText(t).then(ok,sel)}else{sel()}
  });
  pre.appendChild(b);
});
</script>
""")

with open(os.path.join(AQUI, "Cutscenes_Intro_Jogo.html"), "w", encoding="utf-8") as f:
    f.write("\n".join(out))
print("ok", len(CENAS), "cenas", sum(len(c[6]) for c in CENAS), "takes", len(ING), "ingredientes")
