# -*- coding: utf-8 -*-
"""Gera os formularios de contratacao (Artista 3D e Animador 3D) no visual da UI do Pipa Verse."""
import base64, json, html, os, sys

AQUI = os.path.dirname(os.path.abspath(__file__))
PROJ = r"D:\Pipa Verse\Pipa-Verse"
SAIDA = os.path.join(PROJ, "Contratacao")
FONTE = os.path.join(PROJ, r"PipaVerse-Unity63\Assets\PipaVerse\Resources\Fontes\LilitaOne-Regular.ttf")

def b64(p):
    with open(p, "rb") as f:
        return base64.b64encode(f.read()).decode()

LOGO = "data:image/webp;base64," + b64(os.path.join(AQUI, "logo.webp"))
FUNDO = "data:image/jpeg;base64," + b64(os.path.join(AQUI, "bg.jpg"))
LILITA = "data:font/ttf;base64," + b64(FONTE)

e = html.escape

NIVEIS = ["Nunca usei", "Básico", "Intermediário", "Avançado", "Especialista"]

# ---------------------------------------------------------------- vagas
ARTISTA = {
    "arquivo": "PipaVerse_Vaga_Artista3D_Personagens.html",
    "slug": "artista3d",
    "titulo": "Artista 3D",
    "subtitulo": "Modelagem de Personagens",
    "cor": "orange",
    "icone": "🧑‍🎨",
    "resumo": (
        "Você vai dar vida aos moradores da Reelo City: o Digo, os NPCs da favela, os animais "
        "(cães, gatos, galinhas e fauna brasileira) e as roupas e acessórios que o jogador troca na bag. "
        "Personagens estilizados com acabamento de cinema, prontos para tempo real no Unity 6, "
        "deformando bem em qualquer pose."
    ),
    "essenciais": [
        "<b>RIG 3D (obrigatório):</b> skinning e pintura de pesos limpa, esqueleto humanoide, teste de deformação em poses extremas — a malha nunca pode amassar, esticar ou colapsar",
        "Blender em nível avançado (modelagem, retopologia, UV, pesos, exportação)",
        "Escultura orgânica (Blender Sculpt ou ZBrush): rosto, mãos, corpo e roupas com dobras",
        "Retopologia com edge flow pensado para animação (ombro, cotovelo, joelho, quadril, boca e olhos)",
        "UV sem distorção, texel density coerente e texturas PBR (Substance 3D Painter ou equivalente)",
        "Modelagem para tempo real: orçamento de polígonos, LODs, materiais enxutos, normal maps",
        "Exportação FBX/GLB para Unity (escala, eixos, Humanoid Avatar, materiais URP)",
        "Personagens estilizados com proporção e silhueta fortes (referência: animação 3D de longa-metragem)",
    ],
    "desejaveis": [
        "Blendshapes faciais (padrão ARKit 52) e shapes corretivos",
        "Roupas e acessórios modulares no MESMO esqueleto do personagem (troca sem quebrar o rig)",
        "Cabelo em hair cards ou malha estilizada",
        "Quadrúpedes: anatomia e rig de cães, gatos, aves e animais silvestres brasileiros",
        "Experiência com avatares Genies, Ready Player Me, VRoid ou sistemas parecidos",
        "Marmoset Toolbag, Maya, 3ds Max, Houdini ou Marvelous Designer",
        "Noções de shader graph / URP no Unity",
        "Vivência ou referência visual de periferia e favela brasileira (roupa, cabelo, gestual, estilo)",
    ],
    "entregas": [
        "Personagens humanos (protagonista e NPCs) com rig pronto e pesos testados",
        "Roupas, mochilas, bonés, tênis e acessórios modulares",
        "Animais (domésticos e fauna brasileira) com esqueleto próprio",
        "LODs e variações de cor/material para multidão",
    ],
    "softwares": [
        ("sw_blender", "Blender", True),
        ("sw_zbrush", "ZBrush", False),
        ("sw_substance", "Substance 3D Painter", True),
        ("sw_maya", "Maya", False),
        ("sw_marvelous", "Marvelous Designer", False),
        ("sw_marmoset", "Marmoset Toolbag", False),
        ("sw_unity", "Unity", True),
        ("sw_photoshop", "Photoshop / Krita", False),
    ],
    "rig_titulo": "RIG 3D — requisito eliminatório",
    "rig_texto": "Para modelar personagens do Pipa Verse você PRECISA entregar a malha já presa ao esqueleto e deformando bem. Marque o que você já fez em projetos reais.",
    "rig_itens": [
        "Criei esqueletos humanoides do zero (Armature / joints)",
        "Pintura de pesos (weight painting) manual e limpeza de pesos",
        "Normalização e limite de 4 influências por vértice (tempo real)",
        "Teste de deformação: ombro, cotovelo, punho, quadril, joelho, tornozelo",
        "Shapes corretivos / drivers para ombro e quadril",
        "Encaixar malha nova num esqueleto existente (transferência de pesos)",
        "Roupa/acessório preso ao esqueleto do corpo sem atravessar",
        "Configuração de Humanoid Avatar no Unity (mapeamento de ossos)",
        "Blendshapes faciais (ARKit 52 ou equivalente)",
        "Rig de quadrúpedes (cão, gato) ou aves",
        "Rigify, Auto-Rig Pro ou Advanced Skeleton",
        "Ossos de dedos, mãos e pés funcionando sem esmagar a malha",
    ],
    "rig_nivel_label": "Qual seu nível de RIG / skinning?",
    "grupos": [
        ("Modelagem e escultura", [
            "Rosto estilizado com expressão",
            "Mãos e pés anatômicos",
            "Corpo com proporções diferentes (criança, idoso, gordo, magro)",
            "Roupas com dobras realistas",
            "Hard surface (acessórios, celular, mochila, pipa)",
            "Cabelos (cards ou malha)",
            "Animais",
        ]),
        ("Tempo real / jogo", [
            "Orçamento de polígonos por personagem",
            "LODs",
            "Baking de normal / AO",
            "Atlas de texturas e materiais únicos",
            "Otimização para multidão (centenas de NPCs)",
            "Variações de cor por material/máscara",
        ]),
    ],
    "perguntas": [
        ("q_pipeline", "Descreva seu pipeline completo para entregar UM personagem pronto ao Unity, do conceito ao FBX com rig.", "Ex.: blocagem → escultura → retopo → UV → bake → textura → esqueleto → pesos → teste de poses → exportação...", True),
        ("q_ombro", "Como você evita que o ombro e o quadril amassem quando o braço sobe ou a perna dobra muito?", "Topologia, pesos, shapes corretivos, ossos auxiliares...", True),
        ("q_modular", "Como você faria roupas trocáveis (camiseta, bermuda, tênis) que funcionem no mesmo esqueleto sem atravessar o corpo?", "", True),
        ("q_poly", "Quantos triângulos você usaria para o protagonista, um NPC de rua e um NPC de multidão distante? Por quê?", "", False),
        ("q_estilo", "Que personagens 3D (jogos ou filmes) são sua referência de estilo e por quê?", "", False),
    ],
    "portfolio_extra": [
        ("pf_wire", "Link com wireframes / topologia dos seus personagens", "Imagens com wireframe por cima, turnaround...", True),
        ("pf_rigdemo", "Vídeo mostrando um personagem seu deformando em poses (teste de rig)", "YouTube, Vimeo, Drive...", True),
        ("pf_sketchfab", "Sketchfab (modelos navegáveis)", "https://sketchfab.com/...", False),
    ],
    "teste": "Teste prático (pago, se você for selecionado para a etapa final): modelar e preparar um NPC morador da Reelo City a partir de um conceito nosso, com retopologia, UV, texturas e rig funcionando em 6 poses que enviaremos.",
}

ANIMADOR = {
    "arquivo": "PipaVerse_Vaga_Animador3D_Cutscenes.html",
    "slug": "animador3d",
    "titulo": "Animador 3D",
    "subtitulo": "Animações e Cutscenes",
    "cor": "purple",
    "icone": "🎬",
    "resumo": (
        "Você vai animar tudo que se mexe no Pipa Verse: empinar e cortar pipa, correr, escalar laje e escada, "
        "pedalar BMX, nadar, lutar, gestos dos moradores, animais, e as cutscenes da história do Digo. "
        "Animação feita à mão, com peso, ritmo e corpo vivo — e pronta para rodar no Unity 6."
    ),
    "essenciais": [
        "<b>RIG 3D (obrigatório):</b> montar e ajustar rigs de personagem (IK/FK, controles, constraints), consertar pesos e entender o esqueleto que vai para o jogo",
        "Animação por keyframe feita à mão — não aceitamos Mixamo ou bibliotecas prontas como entrega",
        "Mecânica corporal sólida: peso, troca de apoio, antecipação, follow-through, arcos",
        "Contato real com o chão e objetos: pé sem escorregar, mão encostando na malha (escada, guidão, parede)",
        "Ciclos de locomoção para jogo (andar, correr, parar, virar) com transições limpas e root motion",
        "Blender em nível avançado (Action Editor, NLA, Graph Editor, exportação de ações em FBX)",
        "Unity: Animator / Mecanim, Humanoid, retargeting, eventos de animação",
        "Cutscenes: decupagem, enquadramento, câmera, ritmo de edição e atuação dos personagens",
    ],
    "desejaveis": [
        "Unity Timeline + Cinemachine para montar cutscenes no motor",
        "Animação facial e lip-sync em português (blendshapes ARKit ou ossos)",
        "Animação de quadrúpedes e aves (cão, gato, galinha, fauna brasileira)",
        "Storyboard e animatic",
        "Limpeza de motion capture (como base, não como entrega final)",
        "Animação de luta (golpes, impacto, reação) e de veículos/bicicleta",
        "Animação procedural / IK em tempo real (Animation Rigging, Final IK)",
        "Maya, MotionBuilder, Cascadeur ou Auto-Rig Pro",
    ],
    "entregas": [
        "Movimentos do jogador: locomoção, escalada, BMX, natação, luta e empinar pipa",
        "Gestos e rotinas dos NPCs (conversar, apontar, sentar, trabalhar)",
        "Animações de animais",
        "Cutscenes da história com câmera, atuação e fala",
    ],
    "softwares": [
        ("sw_blender", "Blender", True),
        ("sw_unity", "Unity (Animator / Timeline)", True),
        ("sw_cinemachine", "Cinemachine", False),
        ("sw_maya", "Maya", False),
        ("sw_motionbuilder", "MotionBuilder", False),
        ("sw_cascadeur", "Cascadeur", False),
        ("sw_premiere", "Premiere / DaVinci (edição)", False),
        ("sw_storyboard", "Storyboard Pro / Krita / Photoshop", False),
    ],
    "rig_titulo": "RIG 3D — requisito eliminatório",
    "rig_texto": "O animador do Pipa Verse monta e conserta os próprios controles. Marque o que você já fez em projetos reais.",
    "rig_itens": [
        "Montei rigs de personagem do zero (controles, hierarquia, constraints)",
        "IK/FK com troca (switch) em braços e pernas",
        "Pé com controle de rolagem (heel / toe / ball) e travas de contato",
        "Mão presa a objeto (child-of / pivô dinâmico) — guidão, escada, pipa",
        "Corrigir pesos e deformação quando a pose quebra a malha",
        "Rigify, Auto-Rig Pro, Advanced Skeleton ou similar",
        "Retargeting entre esqueletos diferentes",
        "Configuração de Humanoid Avatar e root motion no Unity",
        "Rig facial (ossos e/ou blendshapes) para lip-sync",
        "Rig de quadrúpedes ou aves",
        "Rig de objetos e veículos (bicicleta, carro, pipa, linha)",
        "Bake de controles para o esqueleto de exportação (deform bones)",
    ],
    "rig_nivel_label": "Qual seu nível de RIG (montar e consertar rigs)?",
    "grupos": [
        ("Animação de jogo", [
            "Ciclos de andar / correr",
            "Inícios, paradas e viradas",
            "Pulo, queda e aterrissagem",
            "Escalada (escada, parede, laje)",
            "Luta: golpes e reações",
            "Montar/pedalar bicicleta ou veículo",
            "Natação",
            "Idle com respiração e troca de peso",
            "Gestos de conversa",
        ]),
        ("Cinemático", [
            "Atuação com emoção",
            "Lip-sync em português",
            "Câmera e enquadramento",
            "Storyboard / animatic",
            "Edição e ritmo",
            "Timeline + Cinemachine no Unity",
        ]),
    ],
    "perguntas": [
        ("q_pe", "Como você garante que o pé não escorregue nem atravesse o chão num ciclo de corrida que vai para o Unity com root motion?", "", True),
        ("q_escada", "Como você animaria o personagem subindo uma escada de mão e saindo no topo da laje, com mãos e pés encostando de verdade nos degraus?", "Controles, constraints, medidas, teste no motor...", True),
        ("q_gesto", "Um gesto de NPC (apontar, acenar) ficou robótico. O que você mudaria para ele parecer vivo?", "", True),
        ("q_cutscene", "Descreva como você planeja uma cutscene de 30 segundos: do roteiro até ela rodando dentro do jogo.", "", True),
        ("q_ref", "Quais animações de jogos ou filmes são sua referência e por quê?", "", False),
    ],
    "portfolio_extra": [
        ("pf_reelgame", "Reel só de animações de jogo (ciclos, ações)", "YouTube, Vimeo, Drive...", True),
        ("pf_reelcine", "Cutscene ou curta que você animou", "YouTube, Vimeo, Drive...", False),
        ("pf_rigdemo", "Vídeo de um rig que você montou (controles e deformação)", "YouTube, Vimeo, Drive...", True),
    ],
    "teste": "Teste prático (pago, se você for selecionado para a etapa final): com o rig que enviaremos, animar à mão um ciclo de corrida com parada e uma cena curta do Digo empinando pipa, entregando o .blend e a ação exportada.",
}

# ---------------------------------------------------------------- blocos de HTML
def secao(num, sid, titulo, sub, corpo, cor="orange"):
    return f'''
<section class="card secao" id="{sid}" data-sec>
  <div class="sec-head"><span class="num {cor}">{num}</span><div><h2>{titulo}</h2><p class="muted">{sub}</p></div></div>
  {corpo}
</section>'''

def campo(nome, label, tipo="text", obrig=False, ph="", extra="", largo=False, ajuda=""):
    req = " required" if obrig else ""
    estrela = '<i class="req">*</i>' if obrig else ""
    cls = "campo largo" if largo else "campo"
    aj = f'<small>{ajuda}</small>' if ajuda else ""
    if tipo == "textarea":
        ctrl = f'<textarea name="{nome}" id="{nome}" rows="4" placeholder="{e(ph)}"{req}{extra}></textarea>'
    else:
        ctrl = f'<input type="{tipo}" name="{nome}" id="{nome}" placeholder="{e(ph)}"{req}{extra}>'
    return f'<label class="{cls}" for="{nome}"><span>{label}{estrela}</span>{ctrl}{aj}</label>'

def selecao(nome, label, opcoes, obrig=False, largo=False):
    req = " required" if obrig else ""
    estrela = '<i class="req">*</i>' if obrig else ""
    ops = '<option value="">Escolha…</option>' + "".join(f'<option>{e(o)}</option>' for o in opcoes)
    cls = "campo largo" if largo else "campo"
    return f'<label class="{cls}" for="{nome}"><span>{label}{estrela}</span><select name="{nome}" id="{nome}"{req}>{ops}</select></label>'

def chips(nome, label, opcoes, multi=True, obrig=False):
    tipo = "checkbox" if multi else "radio"
    estrela = '<i class="req">*</i>' if obrig else ""
    req = " required" if (obrig and not multi) else ""
    itens = "".join(
        f'<label class="chip"><input type="{tipo}" name="{nome}" value="{e(o)}"{req if i == 0 else ""}><span>{e(o)}</span></label>'
        for i, o in enumerate(opcoes))
    dm = ' data-min="1"' if (obrig and multi) else ""
    return f'<fieldset class="grupo-chips"{dm} data-nome="{nome}"><legend>{label}{estrela}</legend><div class="chips">{itens}</div></fieldset>'

def nivel(nome, label, obrig=False, destaque=False):
    estrela = '<i class="req">*</i>' if obrig else ""
    req = " required" if obrig else ""
    ops = "".join(
        f'<label class="nv"><input type="radio" name="{nome}" value="{i}"{req if i == 0 else ""}><span>{n}</span></label>'
        for i, n in enumerate(NIVEIS))
    cls = "nivel destaque" if destaque else "nivel"
    return f'<div class="{cls}"><div class="nv-nome">{label}{estrela}</div><div class="nv-ops" role="radiogroup" aria-label="{e(label)}">{ops}</div></div>'

def montar(v):
    cor = v["cor"]
    # 0. vaga
    ess = "".join(f"<li>{x}</li>" for x in v["essenciais"])
    des = "".join(f"<li>{x}</li>" for x in v["desejaveis"])
    ent = "".join(f"<li>{e(x)}</li>" for x in v["entregas"])
    sobre = f'''
<section class="card vaga" id="vaga">
  <div class="eyebrow">Sobre a vaga</div>
  <p class="resumo">{e(v["resumo"])}</p>
  <div class="cols3">
    <div class="bloco essencial"><h3>✔ Obrigatório</h3><ul>{ess}</ul></div>
    <div class="bloco desejavel"><h3>★ Diferenciais</h3><ul>{des}</ul></div>
    <div class="bloco entregas"><h3>🪁 O que você vai entregar</h3><ul>{ent}</ul>
      <div class="engine">{v.get("engine", '<b>Motor:</b> Unity 6 (URP)<br><b>3D:</b> Blender<br><b>Esqueleto:</b> humanoide Genies / Unity Humanoid')}</div></div>
  </div>
  <p class="aviso-rig">{v.get("aviso", '⚠ <b>Saber trabalhar com RIG 3D é eliminatório</b> para esta vaga. Seja específico na seção 4 — vamos conferir no portfólio.')}</p>
</section>'''

    # 1. contato
    contato = "".join([
        campo("nome", "Nome completo", obrig=True, ph="Como está no documento"),
        campo("nome_artistico", "Nome artístico / apelido", ph="Como você assina seus trabalhos"),
        campo("email", "E-mail", "email", obrig=True, ph="voce@email.com"),
        campo("whatsapp", "WhatsApp / telefone", "tel", obrig=True, ph="(11) 90000-0000"),
        campo("cidade", "Cidade / Estado", obrig=True, ph="São Paulo / SP"),
        campo("pais", "País", ph="Brasil"),
        campo("linkedin", "LinkedIn", "url", ph="https://linkedin.com/in/..."),
        campo("discord", "Discord (opcional)", ph="usuario"),
    ])
    s1 = secao(1, "s-contato", "Contato", "Como a gente fala com você.", f'<div class="grade">{contato}</div>', cor)

    # 2. portfolio
    pf = [campo(n, l, "url", obrig=ob, ph=ph, largo=lg, ajuda=aj) for n, l, ph, ob, lg, aj in v.get("portfolio_base", [
        ("pf_reel", "Demo reel principal", "https://youtube.com/... ou vimeo.com/...", True, True,
         "Até 3 minutos, com seus melhores trabalhos primeiro. Indique o que foi feito por você."),
        ("pf_artstation", "ArtStation", "https://artstation.com/...", False, False, ""),
        ("pf_behance", "Behance / site pessoal", "https://...", False, False, ""),
    ])]
    for nome, label, ph, ob in v["portfolio_extra"]:
        pf.append(campo(nome, label, "url", obrig=ob, ph=ph))
    pf.append(campo("pf_cv", "Currículo (link para PDF)", "url", obrig=True, ph="Google Drive, Dropbox, OneDrive...",
                    ajuda="Deixe o link com acesso para qualquer pessoa ver."))
    pf.append(campo("pf_pasta", v.get("pasta_label", "Pasta com arquivos-fonte de exemplo (.blend, .fbx) — opcional"), "url", ph="https://drive.google.com/..."))
    proj_tpl = f'''
<template id="tpl-proj"><div class="rep-row card-in">
  <button type="button" class="x" data-del title="Remover">✕</button>
  <div class="grade">
    <label class="campo"><span>Nome do projeto</span><input data-f="projeto" placeholder="{e(v.get('proj_ph', 'Ex.: Personagem do jogo X'))}"></label>
    <label class="campo"><span>Link</span><input data-f="link" type="url" placeholder="https://..."></label>
    <label class="campo largo"><span>O que VOCÊ fez nele</span><textarea data-f="papel" rows="2" placeholder="{e(v.get('papel_ph', 'Modelagem, retopo, rig, pesos, animação, câmera...'))}"></textarea></label>
  </div></div></template>'''
    s2 = secao(2, "s-portfolio", "Portfólio", "Os links que vamos abrir primeiro. Use links públicos.",
               f'''<div class="grade">{"".join(pf)}</div>
<h3 class="mini">Projetos em destaque <span class="muted">(até 5)</span></h3>
<div class="rep" data-rep="projetos" data-max="5" data-tpl="tpl-proj"></div>
<button type="button" class="btn soft" data-add="projetos">+ Adicionar projeto</button>{proj_tpl}''', cor)

    # 3. experiencia
    exp_campos = "".join([
        selecao("senioridade", "Como você se vê hoje", ["Júnior", "Pleno", "Sênior", "Lead / Diretor(a)"], obrig=True),
        selecao("anos_area", v.get("anos_label", "Anos trabalhando com 3D"), ["Menos de 1", "1 a 2", "3 a 5", "6 a 10", "Mais de 10"], obrig=True),
        selecao("anos_games", "Anos em jogos", ["Nenhum", "Menos de 1", "1 a 2", "3 a 5", "Mais de 5"], obrig=True),
        campo("jogos_lancados", v.get("jogos_label", "Jogos lançados em que trabalhou"), ph=v.get("jogos_ph", "Nome — plataforma — ano (um por linha)"), tipo="textarea", largo=True),
    ])
    exp_tpl = f'''
<template id="tpl-exp"><div class="rep-row card-in">
  <button type="button" class="x" data-del title="Remover">✕</button>
  <div class="grade">
    <label class="campo"><span>Empresa / estúdio / cliente</span><input data-f="empresa" placeholder="Nome"></label>
    <label class="campo"><span>Cargo</span><input data-f="cargo" placeholder="{e(v.get('cargo_ph', 'Ex.: Character Artist'))}"></label>
    <label class="campo"><span>Início</span><input data-f="inicio" type="month"></label>
    <label class="campo"><span>Fim <small>(vazio = atual)</small></span><input data-f="fim" type="month"></label>
    <label class="campo"><span>Tipo</span><select data-f="tipo"><option value="">Escolha…</option><option>CLT</option><option>PJ</option><option>Freelancer</option><option>Estágio</option><option>Projeto pessoal / indie</option></select></label>
    <label class="campo"><span>Link do projeto (se houver)</span><input data-f="link" type="url" placeholder="https://..."></label>
    <label class="campo largo"><span>Responsabilidades e resultados</span><textarea data-f="descricao" rows="3" placeholder="O que você fazia, ferramentas, o que entregou"></textarea></label>
  </div></div></template>'''
    s3 = secao(3, "s-experiencia", "Experiência profissional", "Comece pela mais recente. Freelas e projetos indie contam.",
               f'''<div class="grade">{exp_campos}</div>
<h3 class="mini">Histórico</h3>
<div class="rep" data-rep="experiencias" data-max="8" data-tpl="tpl-exp" data-inicial="1"></div>
<button type="button" class="btn soft" data-add="experiencias">+ Adicionar experiência</button>{exp_tpl}''', cor)

    # 4. rig
    P = v.get("p4", "rig")
    rig_chk = "".join(f'<label class="chk"><input type="checkbox" name="{P}_feito" value="{e(x)}"><span>{e(x)}</span></label>' for x in v["rig_itens"])
    s4 = secao(4, "s-rig", v["rig_titulo"], e(v["rig_texto"]),
               f'''{nivel(P + "_nivel", v["rig_nivel_label"], obrig=True, destaque=True)}
<fieldset class="grupo-chk" data-min="3" data-nome="{P}_feito"><legend>Já fiz em trabalho real <i class="req">*</i> <small class="muted">(marque pelo menos 3)</small></legend><div class="lista-chk">{rig_chk}</div></fieldset>
<div class="grade">
{campo(P + "_ferramentas", v.get("s4_ferr", "Ferramentas de rig que você usa"), ph=v.get("s4_ferr_ph", "Rigify, Auto-Rig Pro, Advanced Skeleton, scripts próprios..."))}
{campo(P + "_link", v.get("s4_link", "Link que mostra um rig seu (vídeo ou turntable de poses)"), "url", obrig=True, ph="https://...")}
{campo(P + "_caso", v.get("s4_caso", "Conte um problema de deformação/rig que você resolveu e como."), "textarea", obrig=True, largo=True, ph=v.get("s4_caso_ph", "Qual era o problema, o que você tentou, como ficou"))}
</div>''', cor)

    # 5. habilidades
    sws = "".join(nivel(sid, nome + (' <em class="tag-ess">essencial</em>' if ess else ""), obrig=ess) for sid, nome, ess in v["softwares"])
    grupos = "".join(
        f'<fieldset class="grupo-chk"><legend>{e(t)}</legend><div class="lista-chk">' +
        "".join(f'<label class="chk"><input type="checkbox" name="hab_{i}" value="{e(x)}"><span>{e(x)}</span></label>' for x in itens) +
        '</div></fieldset>' for i, (t, itens) in enumerate(v["grupos"]))
    s5 = secao(5, "s-habilidades", "Habilidades", "Seja honesto no nível — o teste prático vai mostrar.",
               f'''<h3 class="mini">Softwares</h3><div class="niveis">{sws}</div>
<div class="grade">{campo("sw_outros", "Outros softwares", ph="Separe por vírgula", largo=True)}</div>
{grupos}
<div class="grade">
{"".join(chips(n, l, ops, obrig=ob) for n, l, ops, ob in v.get("chips_hab", [
    ("estilos", "Estilos que você domina", ["Estilizado / cartoon", "Semi-realista", "Realista", "Low poly", "Anime"], True),
    ("plataformas", "Plataformas que já entregou", ["PC", "Console", "Mobile", "Web / WebGL", "VR / AR", "Cinema / publicidade"], False)]))}
</div>''', cor)

    # 6. perguntas
    pq = "".join(campo(q, t, "textarea", obrig=ob, ph=ph, largo=True) for q, t, ph, ob in v["perguntas"])
    s6 = secao(6, "s-perguntas", "Perguntas técnicas", "Respostas curtas e diretas. Queremos entender como você pensa.",
               f'<div class="grade">{pq}</div>', cor)

    # 7. disponibilidade
    disp = "".join([
        chips("regime", "Regime de contratação aceito", ["CLT", "PJ", "Freelancer por entrega"], obrig=True),
        chips("modalidade", "Modalidade", ["Remoto", "Híbrido", "Presencial"], obrig=True),
        selecao("carga", "Disponibilidade de horas", ["Integral (40 h/semana)", "Meio período (20 h/semana)", "Por projeto"], obrig=True),
        campo("inicio", "Pode começar em", "date", obrig=True),
        campo("pretensao", "Pretensão (mensal ou por entrega)", ph="R$ ...", obrig=True),
        selecao("teste_ok", "Topa fazer o teste prático?", ["Sim", "Sim, se for pago", "Não"], obrig=True),
        selecao("ingles", "Inglês", ["Não leio", "Leio documentação", "Converso", "Fluente"]),
        campo("como_soube", "Como soube da vaga?", ph="Instagram, LinkedIn, indicação..."),
    ])
    s7 = secao(7, "s-disponibilidade", "Disponibilidade e proposta", e(v["teste"]),
               f'<div class="grade">{disp}</div>', cor)

    # 8. final
    s8 = secao(8, "s-envio", "Enviar inscrição", "Confira tudo antes de enviar.", f'''
{campo("mensagem", "Por que você quer fazer parte do Pipa Verse?", "textarea", largo=True, ph="Fale de você, do que te anima neste jogo...")}
<label class="chk lgpd"><input type="checkbox" name="lgpd" value="sim" required><span>Autorizo o uso dos meus dados apenas para este processo seletivo do Pipa Verse, conforme a LGPD (Lei 13.709/2018). Posso pedir a exclusão a qualquer momento. <i class="req">*</i></span></label>
<label class="chk"><input type="checkbox" name="autoria" value="sim" required><span>Declaro que os trabalhos do meu portfólio são meus ou que indiquei claramente minha participação em cada um. <i class="req">*</i></span></label>
<div class="acoes"><button type="submit" class="btn primary grande">Enviar inscrição 🪁</button><button type="button" class="btn soft" id="limpar">Limpar formulário</button></div>
<p class="muted pequeno" id="rascunho-info">Seu progresso fica salvo neste navegador enquanto você preenche.</p>''', cor)

    nav = [("vaga", "Vaga"), ("s-contato", "Contato"), ("s-portfolio", "Portfólio"), ("s-experiencia", "Experiência"),
           ("s-rig", v.get("nav4", "RIG 3D")), ("s-habilidades", "Habilidades"), ("s-perguntas", "Perguntas"),
           ("s-disponibilidade", "Proposta"), ("s-envio", "Enviar")]
    nav_html = "".join(f'<a href="#{a}" data-nav="{a}">{t}</a>' for a, t in nav)

    cfg = {"slug": v["slug"], "vaga": f'{v["titulo"]} — {v["subtitulo"]}',
           "essenciais_sw": [s[0] for s in v["softwares"] if s[2]],
           "p4": v.get("p4", "rig"), "tri_nivel": v.get("tri_nivel", "nivel_rig"),
           "tri_itens": v.get("tri_itens", "itens_rig_marcados"), "rot_nivel": v.get("rot_nivel", "Nível de RIG"),
           "rot_link": v.get("rot_link", "Demo reel")}

    corpo = sobre + s1 + s2 + s3 + s4 + s5 + s6 + s7 + s8
    return (TEMPLATE
            .replace("%%TITULO%%", f'Vaga {v["titulo"]}')
            .replace("%%LILITA%%", LILITA)
            .replace("%%FUNDO%%", FUNDO)
            .replace("%%LOGO%%", LOGO)
            .replace("%%COR%%", cor)
            .replace("%%ICONE%%", v["icone"])
            .replace("%%VTIT%%", e(v["titulo"]))
            .replace("%%VSUB%%", e(v["subtitulo"]))
            .replace("%%NAV%%", nav_html)
            .replace("%%CORPO%%", corpo)
            .replace("%%CFG%%", json.dumps(cfg, ensure_ascii=False)))

TEMPLATE = open(os.path.join(AQUI, "template.html"), encoding="utf-8").read()
# Banco das inscrições (Supabase): URL + chave pública. Sem o arquivo, o envio volta a ser só "baixar ficha".
_sb = os.path.join(AQUI, "supabase_config.json")
SB = json.load(open(_sb, encoding="utf-8")) if os.path.exists(_sb) else {"url": "", "chave_publica": ""}
TEMPLATE = TEMPLATE.replace("%%SB_URL%%", SB["url"]).replace("%%SB_KEY%%", SB["chave_publica"])

os.makedirs(SAIDA, exist_ok=True)
from vagas_extra import SOCIAL, DEV
for v in (ARTISTA, ANIMADOR, SOCIAL, DEV):
    p = os.path.join(SAIDA, v["arquivo"])
    with open(p, "w", encoding="utf-8") as f:
        f.write(montar(v))
    print(p, os.path.getsize(p))
