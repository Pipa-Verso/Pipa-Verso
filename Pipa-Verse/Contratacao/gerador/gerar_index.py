# -*- coding: utf-8 -*-
"""Gera a página de entrada (index.html) das vagas do Pipa Verse, no mesmo visual dos formulários."""
import base64, os

AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.dirname(AQUI)
FONTE = os.path.join(os.path.dirname(SAIDA), r"PipaVerse-Unity63\Assets\PipaVerse\Resources\Fontes\LilitaOne-Regular.ttf")

def b64(p):
    with open(p, "rb") as f:
        return base64.b64encode(f.read()).decode()

LOGO = "data:image/webp;base64," + b64(os.path.join(AQUI, "logo.webp"))
FUNDO = "data:image/jpeg;base64," + b64(os.path.join(AQUI, "bg.jpg"))
LILITA = "data:font/ttf;base64," + b64(FONTE)

HTML = """<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Vagas Pipa Verse</title>
<meta name="description" content="Trabalhe com a gente: vagas de Artista 3D, Animador 3D, Social Media e Desenvolvedor no Pipa Verse.">
<link rel="icon" href="%%LOGO%%">
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@650;800;900&display=swap" rel="stylesheet">
<style>
@font-face{font-family:"Lilita One";src:url(%%LILITA%%) format("truetype");font-display:swap}
:root{--ink:#26253a;--paper:#fffaf0;--orange:#ff9d45;--yellow:#ffd95f;--purple:#9373e6;--green:#63cf79;--blue:#5a93ea;--shadow:0 9px 0 #3f38521b,0 18px 40px #3f385220}
*{box-sizing:border-box}
body{margin:0;font-family:Inter,system-ui,sans-serif;color:var(--ink);background:linear-gradient(#92d8ff 0 460px,#f2daa1 460px);font-weight:650;min-height:100vh}
h1,h2,.btn,.eyebrow{font-family:"Lilita One",Inter,sans-serif;font-weight:400}
.wrap{max-width:1040px;margin:0 auto;padding:0 16px 48px}
.hero{margin-top:16px;border-radius:28px;overflow:hidden;box-shadow:var(--shadow);border:3px solid #26253a12;min-height:400px;background:#3a6fb0 url(%%FUNDO%%) center 40%/cover;display:flex;flex-direction:column;align-items:center;justify-content:flex-end;padding:24px 18px 28px;text-align:center;position:relative}
.hero:before{content:"";position:absolute;inset:0;background:linear-gradient(#0000 25%,#26253a99 100%)}
.hero>*{position:relative}
.logo{width:min(380px,78%);filter:drop-shadow(0 10px 0 #26253a33);animation:b 5s ease-in-out infinite;transform-origin:50% 90%}
@keyframes b{0%,100%{transform:rotate(-2deg)}50%{transform:rotate(2deg) translateY(-6px)}}
@media (prefers-reduced-motion:reduce){.logo{animation:none}}
h1{color:#fff;font-size:clamp(28px,5vw,44px);margin:10px 0 4px;text-shadow:0 4px 0 #26253a66}
.hero p{color:#fff;margin:0;font-weight:800;text-shadow:0 2px 0 #26253a66}
.vagas{display:grid;grid-template-columns:repeat(2,1fr);gap:16px;margin-top:20px}
.vaga{background:#fffaf0f7;border:3px solid #26253a0d;border-radius:26px;padding:22px;box-shadow:var(--shadow);display:flex;flex-direction:column;gap:10px;text-decoration:none;color:inherit;transition:transform .12s}
.vaga:hover{transform:translateY(-3px)}
.ic{width:56px;height:56px;border-radius:17px;display:grid;place-items:center;font-size:30px;border:3px solid #fff;box-shadow:0 4px 0 #26253a26}
.eyebrow{font-size:14px;letter-spacing:.14em;text-transform:uppercase;color:#7d7688}
h2{margin:0;font-size:30px;line-height:1.05}
.vaga p{margin:0;color:#646074;line-height:1.5}
.rig{background:#fff3c7;border:2px dashed #e9b93b;border-radius:14px;padding:8px 12px;font-size:14px}
.btn{margin-top:auto;align-self:flex-start;border-radius:16px;padding:12px 20px;font-size:20px;color:#fff;box-shadow:0 5px 0 #26253a26}
footer{text-align:center;color:#7d788d;font-size:13px;margin-top:28px}
@media (max-width:700px){.vagas{grid-template-columns:1fr}.hero{min-height:330px}}
</style>
</head>
<body>
<div class="wrap">
  <header class="hero">
    <img class="logo" src="%%LOGO%%" alt="Pipa Verse">
    <h1>Trabalhe com a gente</h1>
    <p>Estamos montando o time que vai dar vida à Reelo City.</p>
  </header>
  <div class="vagas">
    <a class="vaga" href="PipaVerse_Vaga_Artista3D_Personagens.html">
      <span class="ic" style="background:var(--orange)">🧑‍🎨</span>
      <span class="eyebrow">Vaga aberta</span>
      <h2>Artista 3D · Modelagem de Personagens</h2>
      <p>Moradores, protagonista, animais e roupas modulares, prontos para tempo real no Unity 6.</p>
      <span class="rig">⚠ RIG 3D é obrigatório</span>
      <span class="btn" style="background:var(--orange)">Quero me inscrever</span>
    </a>
    <a class="vaga" href="PipaVerse_Vaga_Animador3D_Cutscenes.html">
      <span class="ic" style="background:var(--purple)">🎬</span>
      <span class="eyebrow">Vaga aberta</span>
      <h2>Animador 3D · Animações e Cutscenes</h2>
      <p>Movimentos do jogador, gestos dos NPCs, animais e as cutscenes da história do Digo, tudo animado à mão.</p>
      <span class="rig">⚠ RIG 3D é obrigatório</span>
      <span class="btn" style="background:var(--purple)">Quero me inscrever</span>
    </a>
    <a class="vaga" href="PipaVerse_Vaga_SocialMedia.html">
      <span class="ic" style="background:var(--green)">📱</span>
      <span class="eyebrow">Vaga aberta</span>
      <h2>Social Media · Redes Sociais e Comunidade</h2>
      <p>A voz do Pipa Verse no Instagram, TikTok, YouTube e Discord: devlogs, gameplay, trends e comunidade.</p>
      <span class="rig">⚠ Experiência real gerindo perfis é obrigatória</span>
      <span class="btn" style="background:var(--green)">Quero me inscrever</span>
    </a>
    <a class="vaga" href="PipaVerse_Vaga_Desenvolvedor_Unity.html">
      <span class="ic" style="background:var(--blue)">💻</span>
      <span class="eyebrow">Vaga aberta</span>
      <h2>Desenvolvedor · Unity / C# (Gameplay)</h2>
      <p>Pipa, controle do jogador, veículos, NPCs, missões e desempenho do mundo aberto da Reelo City.</p>
      <span class="rig">⚠ Unity + C# é obrigatório</span>
      <span class="btn" style="background:var(--blue)">Quero me inscrever</span>
    </a>
  </div>
  <footer>Pipa Verse · Reelo City — processo seletivo.</footer>
</div>
</body>
</html>
"""

out = HTML.replace("%%LOGO%%", LOGO).replace("%%FUNDO%%", FUNDO).replace("%%LILITA%%", LILITA)
p = os.path.join(SAIDA, "index.html")
with open(p, "w", encoding="utf-8") as f:
    f.write(out)
print(p, os.path.getsize(p))
