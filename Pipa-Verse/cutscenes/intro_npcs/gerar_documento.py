# -*- coding: utf-8 -*-
"""Gera Cutscenes_Introducao_NPCs_Flow.html (16/10/2026): cutscenes de introdução das cenas da Bíblia Mestra
em que aparecem Digo e outros NPCs sem o jogador. Mesmo formato da Cena 1 (ingredientes → vídeo no Flow)."""
import html, os

AQUI = os.path.dirname(os.path.abspath(__file__))

ESTILO = ("Stylized 3D animated game cinematic, same look and same characters as the reference images: "
          "soft rounded cartoon shapes, chunky simplified props, saturated Brazilian colors.")
REGRAS = "No text, no logos, no subtitles, no readable writing."
PIPA = "real Brazilian pipas (diamond-shaped paper kites with thin wooden sticks and long tails)"

DIGO = "Digo (the chubby boy from the Digo image: round face, short curly dark hair thinning on top, red T-shirt, maroon patterned shorts, white socks, black-and-blue sneakers)"
BIA = "Bia (the girl from the Bia image: short curly hair, teal headband, small hoop earrings, yellow T-shirt, teal jeans, white sneakers, pencil behind her ear)"
MARRECO = "Marreco (the lean boy from the Marreco image: very short hair, red tank top, denim shorts, sandals)"
TICO = "Tico (the youngest kid, about 9, from the Tico image: curly hair, orange T-shirt, light denim shorts, teal sneakers, blue wristband)"
LEKINHO = "Lekinho (the boy from the Lekinho image: swept brown hair, blue zip jacket with white details, khaki shorts, orange sneakers, small compact video camera on a wrist strap)"
BRUNINHO = "Bruninho (the boy from the Bruninho image: short hair, black T-shirt, dark denim shorts, small black sling bag, sandals, cocky grin)"
DUDA = "Duda (the girl from the Duda image: long braids, yellow T-shirt, purple shorts, pink sneakers, serious focused look)"
DEIVID = "Deivid (the older teenager, about 16, from the Deivid image: short faded hair, dark navy polo uniform, dark cargo pants, black boots)"
NEUSA = "Dona Neusa (the older woman from the Dona Neusa image: white curly hair, red knit sweater, long teal skirt, sandals)"
EQUIPE = "the five kids of the team from the team image (Digo, Bia, Marreco, Tico and Lekinho)"

# Personagens: as bases são NPCs Genies do jogo (fila de moradores, production/qa/evidence/2026-09-26_npcs_genies_fila_*).
# O Digo é o único que não é Genies.
GENIES = ("Keep the exact same stylized 3D avatar look of the first reference (smooth simple face, big expressive eyes, "
          "clean rounded proportions); do not turn it into another art style.")
FICHA = "Front, three-quarter and back view side by side, natural standing pose with arms down. Plain light warm-grey background, soft studio light. 16:9. No text, no logos."

# ---------------------------------------------------------------- passo 0: ingredientes
# (código, nome, referências para subir, prompt)
PERSONAGENS = [
    ("P1", "Digo", "02_digo.jpg + 01_estilo_do_jogo.jpg",
     "Character sheet of the boy in the first reference image, exactly the same face, body, hair and clothes: red T-shirt, maroon patterned shorts, white socks, black-and-blue sneakers. Show him three times side by side: front, three-quarter and back view, in a relaxed natural standing pose with arms down, holding an old wooden kite spool (carretel) under one arm. Same stylized 3D animated look as the second reference. Plain light warm-grey background, soft studio light. 16:9. No text, no logos."),
    ("P2", "Bia", "03_bia_base.jpg",
     f"Character sheet of the girl in the reference image, same face and clothes (short curly hair, teal headband, hoop earrings, yellow T-shirt, teal jeans, white sneakers), now with a pencil behind her ear and a small measuring tape clipped to her pocket. She is a careful kite maker, about 12. {GENIES} {FICHA}"),
    ("P3", "Marreco", "04_marreco_base.jpg",
     f"Character sheet of the boy in the reference image, same face and clothes (very short hair, red tank top, denim shorts, sandals). He is the fastest runner of the neighborhood, lean and restless, about 12. {GENIES} {FICHA}"),
    ("P4", "Tico", "05_tico_base.jpg",
     f"Character sheet of the kid in the reference image, same face and clothes (curly hair, orange T-shirt, light denim shorts, teal sneakers, blue wristband), a little smaller, about 9 years old, holding a small pocket notebook. {GENIES} {FICHA}"),
    ("P5", "Lekinho", "06_lekinho_base.jpg",
     f"Character sheet of the boy in the reference image, same face and clothes (swept brown hair, blue zip jacket with white details, khaki shorts, orange sneakers), now with a small simple compact video camera on a wrist strap. About 12, observant. {GENIES} {FICHA}"),
    ("P6", "Bruninho", "07_bruninho_base.jpg",
     f"Character sheet of the boy in the reference image, same face and clothes (short hair, black T-shirt, dark denim shorts, black sling bag, sandals). A cocky but fair rival from the same neighborhood, about 12, confident grin. {GENIES} {FICHA}"),
    ("P7", "Duda", "08_duda_base.jpg",
     f"Character sheet of the girl in the reference image, same face, braids and clothes (yellow T-shirt, purple shorts, pink sneakers). The disciplined leader of a rooftop kite team, about 13, serious and precise. {GENIES} {FICHA}"),
    ("P8", "Deivid", "09_deivid_base.jpg",
     f"Character sheet of the teenager in the reference image, same face and clothes (short faded hair, dark navy polo, dark cargo pants, black boots), about 16, captain of an elite kite team, calm and serious, fingerless gloves. {GENIES} {FICHA}"),
    ("P9", "Dona Neusa", "10_dona_neusa_base.jpg",
     f"Character sheet of the woman in the reference image, same face and clothes (white curly hair, red knit sweater, long teal skirt, sandals). She runs the small corner shop of the neighborhood, warm and talkative, holding a small notebook and a pen. {GENIES} {FICHA}"),
]

GRUPOS = [
    ("G0", "A equipe (sem o jogador)", "imagem P1 + imagem P2 + imagem P3",
     "Group shot of five kids standing together in a relaxed row, full body, each with the same face, clothes and look as in their reference: Digo (red tee, patterned shorts), Bia (yellow tee, teal headband, teal jeans), Marreco (red tank top, denim shorts), plus Tico (youngest, orange tee, light denim shorts) and Lekinho (blue zip jacket, khaki shorts, small video camera). Friendly, playful poses, Digo with an arm over the shoulder of Marreco. Plain light warm-grey background. 16:9. No text, no logos, no flags."),
    ("G1", "Os da Vila (time do Bruninho)", "imagem P6 + 11_criancas_extras.jpg",
     "Group shot of a neighborhood kite team of four kids led by the boy from the first reference (black tee, sling bag), the other three taken from the kids of the second reference, all wearing a matching green bandana tied on the arm or neck. Cocky, playful poses, one holding a kite spool, one a diamond-shaped paper kite with a long tail. Same stylized 3D avatar look as the references. Plain light warm-grey background. 16:9. No text, no logos."),
    ("G2", "As do Alto (time da Duda)", "imagem P7 + 11_criancas_extras.jpg",
     "Group shot of a disciplined rooftop kite team of five kids led by the girl from the first reference (braids, yellow tee), the others taken from the kids of the second reference, all wearing matching yellow T-shirts. Serious, focused, standing in an organized line. Same stylized 3D avatar look as the references. Plain light warm-grey background. 16:9. No text, no logos."),
    ("G3", "Os Livres do Parque", "11_criancas_extras.jpg + 01_estilo_do_jogo.jpg",
     "Group shot of a creative festival kite crew of five kids based on the kids in the first reference, with colorful mismatched clothes, painted cheeks, ribbons on their wrists and big colorful handmade kites. Joyful, artistic, dancing poses. Same stylized 3D avatar look as the first reference. Plain light warm-grey background. 16:9. No text, no logos."),
    ("G4", "Linha de Frente (time do Deivid)", "imagem P8 + 11_criancas_extras.jpg",
     "Group shot of an elite kite team of five teenagers all dressed exactly like the teenager of the first reference (dark navy polo, dark cargo pants, black boots), with him in the center; the other faces taken from the second reference. Perfectly aligned formation, arms behind their backs, cold and focused expressions. Same stylized 3D avatar look. Plain light warm-grey background. 16:9. No text, no logos."),
]

LUGARES = [
    ("L1", "Rua da Vila do Alto", "12_vila_rua.jpg + 01_estilo_do_jogo.jpg",
     "Recreate this exact street of the first reference as a clean cinematic 16:9 frame: colorful two- and three-storey favela houses with stone corners, a low brick house with a red awning and a rolling garage door, utility poles with tangled wires, wide sidewalk, asphalt street. Late afternoon golden light, kites in the sky. Same stylized 3D game look as the references. No people, no user interface, no text."),
    ("L2", "A primeira laje", "12_vila_rua.jpg + 01_estilo_do_jogo.jpg",
     "Flat concrete rooftop terrace (laje) of a simple house in the same favela neighborhood as the references: low parapet, blue water tank, a plastic chair, an old crate, clothesline, a few loose bricks. View over the colorful hillside houses and the sky full of small diamond-shaped kites. Late afternoon golden light. Same stylized 3D game look. No people, no text."),
    ("L3", "Oficina da Bia", "01_estilo_do_jogo.jpg + imagem P2",
     "Small cozy workshop of a family that works with paper, wood and small repairs, in the same favela neighborhood: wooden workbench with bundles of thin wooden kite sticks, rolls of colorful tissue paper, glue pots, string spools, a ruler and scissors, half-built kites hanging on the wall, warm light coming through an open metal door. Same stylized 3D game look. No people, no text."),
    ("L4", "O barraco da equipe", "01_estilo_do_jogo.jpg + 12_vila_rua.jpg",
     "Kids' improvised clubhouse (barraco) made of wooden boards and corrugated metal on a rooftop of the favela: old sofa, crates as seats, string lights, kite spools and tails hanging on nails, a small table with snacks and a repair kit, a rolled-up flag leaning in the corner. Late afternoon light through the gaps. Same stylized 3D game look. No people, no text."),
    ("L5", "Praça do Vento + Hall da Fama", "13_praca_do_vento.jpg + 14_hall_fachada.jpg",
     "Ground-level cinematic view of the open square from the references: big central lawn, paved paths, benches, food stalls with colorful awnings, palm trees, and the Hall of Fame building with its glass front on one side. Kites flying over the square, late afternoon light. Same stylized 3D game look, cartoon shapes. No people, no text."),
    ("L6", "Hall da Fama por dentro", "15_hall_interior.jpg + 01_estilo_do_jogo.jpg",
     "Interior of the Hall of Fame from the first reference, now with full color and lighting: long hall with a red carpet, framed team photos on the walls, glass display cases with small golden kite trophies, colorful kites hanging from the ceiling, warm spotlights, and one empty reserved frame at the end of the hall. Same stylized 3D game look as the second reference. No people, no readable text."),
    ("L7", "Laje Nova", "16_laje_nova.jpg + 01_estilo_do_jogo.jpg",
     "Street-level and rooftop cinematic view of a vertical favela neighborhood based on the first reference: dense stacked houses, connected rooftops at many different heights, narrow corridors between houses where wind blows, metal stairs, water tanks, antennas and clotheslines. Kites caught on wires. Late afternoon light. Same stylized 3D game look as the second reference. No people, no text."),
    ("L8", "Parque Solto (festival)", "17_parque_solto.jpg + 18_parque_palco.jpg",
     "Ground-level cinematic view of the park from the references during a kite festival: huge green lawn, a small lake, palm and leafy trees, a stage with a white tensile roof, rows of stalls with colorful awnings, families on picnic blankets and giant colorful kites in the sky. Same stylized 3D game look. No text, no logos."),
    ("L9", "Centro Reelo", "19_centro_reelo.jpg + 01_estilo_do_jogo.jpg",
     "Cinematic street-level view of the city center from the first reference: tall glass and concrete buildings, a wide boulevard with palm trees, shops with awnings, rooftop terraces. Wind channeled between the buildings, kites flying between towers. Late afternoon light. Same stylized 3D cartoon game look as the second reference. No people, no text, no logos."),
    ("L10", "Sede da Linha de Frente", "01_estilo_do_jogo.jpg + imagem P8",
     "Clean, organized training room of an elite kite team in the city center: rows of identical navy-blue lockers, kites of the same model hung in perfect lines, a whiteboard with diagrams drawn only as arrows and shapes, a shelf of trophies, a training schedule shown only as colored blocks. Cold white light, everything symmetrical. Same stylized 3D game look. No people, no readable text, no logos."),
    ("L11", "Arena Reelo", "20_arena_reelo.jpg + 21_arena_equipes.jpg",
     "Cinematic view inside the stadium from the references: oval green field, colorful stands full of cheering crowds with banners in many colors, team areas with covered benches at the field edge, platforms at different heights, kites flying above the field. Festive championship atmosphere. Same stylized 3D game look. No readable text, no logos."),
]

# ---------------------------------------------------------------- cenas
# (código, parte, título, quem, começo da cena em pt, [(nome do take, ingredientes, cena, áudio)])
C = []
def cena(cod, parte, titulo, quem, comeco, takes):
    C.append((cod, parte, titulo, quem, comeco, takes))

cena("P.3", "Prólogo", "O reencontro", "Digo",
     "Digo criança espera no portão da casa do jogador, com o carretel debaixo do braço, antes de a porta abrir.",
     [("Rua da Vila, o vento virou", "P1 + L1",
       f"Late afternoon in the favela street of the references. Wide shot: {PIPA} dance above the colorful houses, a plastic bag swirls up the street, laundry on a clothesline flips in a sudden gust. {DIGO} runs into frame along the sidewalk with an old wooden kite spool under his arm and stops in front of the brick house with the rolling garage door. Slow camera drift.",
       "street ambience, distant children shouting, a gust of wind, flip-flop steps. No music, no dialogue."),
      ("Digo no portão", "P1 + L1",
       f"Medium shot of {DIGO} waiting at the gate of the brick house, kite spool under his arm. He looks up at the sky, back at the closed door, bounces impatiently on his toes, knocks twice on the gate and grins, ready to call his friend. The camera slowly pushes in to his excited face and stops there. Warm golden light.",
       "two knocks on a metal gate, wind, birds, faint kite string buzz. No music, no dialogue.")])

cena("1.2", "Capítulo 1", "Caiu!", "Digo, Marreco, moradores",
     "Uma pipa é cortada sobre a rua; Digo dispara correndo sem explicar e Marreco já está nos telhados.",
     [("A pipa cortada", "P1 + L1",
       f"High in the orange sky over the favela, two {PIPA} cross lines; one is cut and starts falling, spinning slowly with its long tail trailing. Kids on the rooftops point up and shout. Down on the sidewalk {DIGO} looks up, freezes for a second, then bolts running down the street. Camera follows the falling kite, then tilts down to Digo running.",
       "a sharp snap of a kite line, kids yelling, wind whoosh, running steps. No music, no dialogue."),
      ("Marreco nos telhados", "P3 + L1",
       f"{MARRECO} leaps from one low rooftop to the next, sliding down a water tank and landing on a wall, eyes locked on the falling kite above. A dog barks below. Fast tracking shot following him across the rooftops of the colorful houses, ending as he crouches on the edge of a roof, ready to jump.",
       "fast footsteps on concrete and tiles, a dog barking, wind. No music, no dialogue.")])

cena("2.1", "Capítulo 2", "Material emprestado", "Bia",
     "Bia, na oficina, percebe que sumiram as varetas que ela tinha separado.",
     [("A oficina", "P2 + L3",
       f"Inside the cozy family workshop, warm light through the open door. {BIA} carefully measures a thin wooden stick with a ruler, marks it with her pencil and places it on a neat bundle. She reaches for the next bundle on the shelf: the spot is empty. She stops.",
       "soft workshop sounds, pencil scratching, wood tapping, radio far away. No music, no dialogue."),
      ("Cadê as varetas?", "P2 + L3",
       f"Close-up of {BIA} looking at the empty shelf, then at the floor, where a trail of tissue-paper scraps and one dropped stick lead to the door. She crosses her arms, frowns and stares at the doorway. The camera slowly pushes in on her annoyed face.",
       "a single stick rolling on the floor, a frustrated sigh, distant street noise. No music, no dialogue.")])

cena("2.5", "Capítulo 2", "Primeiro desafio", "Bruninho e Os da Vila",
     "Bruninho e Os da Vila, na laje deles, avistam a dupla e começam a provocar.",
     [("Os da Vila no alto", "G1 + L2",
       f"Late afternoon on a rooftop terrace of the favela. Bruninho's crew from the group image fly {PIPA}; their kites cut through the sky with confident moves. Bruninho stands on the parapet controlling his line with one hand, showing off. Wide shot, camera slowly circling the crew.",
       "kite lines buzzing, wind, laughter, a radio playing funk far away (no lyrics). No dialogue."),
      ("A provocação", "P6 + G1",
       f"Medium shot of {BRUNINHO} spotting someone down on the street off-screen. He nudges his friends, points down with a cocky grin, tugs his kite in a showy loop, and the crew laughs and whistles toward the street. The camera ends on Bruninho raising his chin in challenge.",
       "whistles, mocking laughter, kite line hum. No dialogue.")])

cena("3.1", "Capítulo 3", "Marreco não solta", "Marreco",
     "Marreco corre sozinho atrás de um mandado pelos caidouros; pega a pipa, mas não tem coragem de soltar.",
     [("O corredor", "P3 + L1",
       f"{MARRECO} sprints through narrow alleys and over low walls of the favela chasing a falling kite, taking shortcuts nobody else knows: under a clothesline, over a water tank, down a staircase in three jumps. He catches the kite in the air with a big smile. Dynamic tracking shot, golden light.",
       "fast footsteps, wind, paper kite rustling, a happy breath. No music, no dialogue."),
      ("Sem soltar", "P3 + L2",
       f"On a quiet rooftop, {MARRECO} holds the caught kite and a small spool. Other kids' kites fly in the sky behind him. He lifts the kite as if to fly it, hesitates, looks around to see if anyone is watching, then lowers it and hides it behind his back. The camera slowly pushes in on his unsure face.",
       "wind, distant kids cheering their kites, a soft sigh. No music, no dialogue.")])

cena("3.2", "Capítulo 3", "O moleque atrás", "Tico",
     "Tico segue o grupo sem ser convidado, escondido atrás de muros.",
     [("Espiando", "P4 + L1",
       f"{TICO} peeks from behind a wall at the corner of the favela street, watching someone ahead off-screen. He sneaks to the next pole, then hides behind a parked bicycle, scribbling in his small notebook. Playful, comedic sneaking. Camera follows him from behind and from the side.",
       "tiptoe steps, a pencil scribbling, a dog sniffing, light comedic rhythm in the ambience. No dialogue."),
      ("Ele vê o vento", "P4 + L1",
       f"{TICO} stops, notices laundry on a clothesline suddenly flipping direction and a plastic bag rising in a spiral. His eyes widen, he looks up at the kites in the sky and quickly writes in his notebook, excited. Close-up on his face, then on the bag spinning up.",
       "a sudden gust, fabric flapping, plastic bag rustling. No music, no dialogue.")])

cena("3.3", "Capítulo 3", "Quem filma também joga", "Lekinho, outra equipe",
     "Lekinho filma o desafio de outra equipe, trocando de ângulo o tempo todo.",
     [("O cinegrafista", "P5 + L2",
       f"On a crowded rooftop, a group of kids fly {PIPA} in a friendly challenge. {LEKINHO} moves around them filming with his small camera: crouching low, climbing a crate, running to the parapet for a better angle. Camera follows him, sometimes over his shoulder.",
       "kite lines humming, kids cheering, the small beep of a camera starting to record. No dialogue."),
      ("Pelo visor", "P5 + L2",
       f"Shot through the camera viewfinder style frame (no interface text): a kite cuts another in the sky. Then cut to {LEKINHO} lowering the camera, replaying the moment on the tiny screen with a satisfied smile, nodding to himself.",
       "a cheer, the click of the camera, a short rewind sound. No music, no dialogue.")])

cena("3.4", "Capítulo 3", "O pedido de desculpa", "Digo e Bia",
     "Digo para na porta da oficina com as varetas na mão, ensaiando o pedido de desculpa; Bia trabalha sem olhar.",
     [("Na porta", "P1 + L3",
       f"Outside the open door of the workshop, {DIGO} holds a bundle of thin wooden kite sticks behind his back. He takes a deep breath, opens his mouth, gives up, walks away two steps, comes back. Comedic hesitation. Warm afternoon light.",
       "street ambience, nervous footsteps, a deep breath. No music, no dialogue."),
      ("Bia nem olha", "P2 + P1 + L3",
       f"Inside, {BIA} keeps working at the bench gluing paper on a kite frame, not looking up, clearly aware of Digo standing at the door. Digo shuffles in and places the sticks on the edge of the bench. Bia raises one eyebrow without turning her head.",
       "glue brush strokes, paper crinkling, a tense silence. No music, no dialogue.")])

cena("3.7", "Capítulo 3", "Treino que não parece treino", "Digo, Bia, Marreco, Tico, Lekinho",
     "A equipe tenta treinar junta e tudo dá errado, de forma cômica.",
     [("Tudo errado", "G0 + L2",
       f"Comedic chaos on the rooftop terrace with {EQUIPE}. Digo tries a fancy move and his line cuts Bia's kite by accident; Bia stares at him in disbelief. The camera whips between them. Bright afternoon.",
       "a snap of a kite line, a gasp, kids groaning, wind. No music, no dialogue."),
      ("Avisou tarde", "G0 + L1",
       f"Tico shouts and points too late as a gust flips another kite into the wires. Down on the street Marreco runs at full speed after the wrong kite, realizes it, stops and looks back confused. The team looks at each other and bursts out laughing.",
       "a whistle, a gust, running flip-flops, everyone laughing. No music, no dialogue.")])

cena("4.1", "Capítulo 4", "Inscrição", "Equipes, Bruninho, crianças da praça",
     "A Praça do Vento cheia de equipes na fila da inscrição do Campeonato da Vila; outras crianças riem dos novatos.",
     [("A praça cheia", "L5 + G1",
       f"Wide establishing shot of the open square with the Hall of Fame building: kids' kite teams in matching bandanas line up at a registration table under a colorful awning, carrying spools and {PIPA}. Bunting flags flutter, food stalls, families watching. Camera cranes down to the line.",
       "crowd chatter, kids laughing, wind on bunting, a vendor's bell. No dialogue."),
      ("Riso na fila", "G1 + L5",
       f"In the line, Bruninho's crew from the group image turn around, look at someone arriving off-screen, whisper and laugh, pointing at their own trophies and bandanas. Bruninho smirks and waves sarcastically toward the camera.",
       "giggles, whispers, crowd ambience. No dialogue.")])

cena("4.4", "Capítulo 4", "A pipa perdida", "Marreco, público",
     "Durante o campeonato, a primeira pipa é cortada e cai longe; Marreco fica olhando, entre correr e não correr.",
     [("Cortada", "L2 + L1",
       "During a neighborhood kite championship above the favela, a small simple kite seen only as a dark silhouette against the sun is cut and drifts away over the rooftops, its tail spinning. The crowd on the rooftops gasps. Long shot following it as it falls far away.",
       "a sharp snap, a collective gasp, wind. No music, no dialogue."),
      ("Marreco decide", "P3 + L2",
       f"Close-up of {MARRECO} on the rooftop edge watching the falling kite. His hands tremble, he looks back toward the team off-screen, then at the kite again. He pulls his red sunglasses down over his eyes and crouches, ready to sprint.",
       "heartbeat-like wind, distant crowd. No music, no dialogue.")])

cena("4.5", "Capítulo 4", "Final contra Bruninho", "Bruninho, Os da Vila, Digo, Tico, Bia",
     "Na final, Bruninho provoca Digo de laje para laje, enquanto Tico lê o vento e Bia ajusta o cabresto.",
     [("Provocação", "P6 + P1 + L2",
       f"Two rooftops face each other above the favela. On one, {BRUNINHO} makes a mocking gesture and pretends to yawn; on the other, {DIGO} answers with an exaggerated show-off pose. Their kites stand ready in the sky. Shot-reverse-shot, comedic tension.",
       "crowd 'ooohs', whistles, wind. No dialogue."),
      ("Preparação", "P4 + P2 + L2",
       f"On the team rooftop, {TICO} watches laundry and plastic bags to read the wind and points with two fingers, while {BIA} kneels adjusting the bridle knot of a kite with precise fingers, eyes narrowed. The camera moves from Tico's pointing hand to Bia's knot.",
       "wind shifting, string being tightened, crowd building up. No music, no dialogue.")])

cena("4.R", "Capítulo 4", "Festa na rua", "Dona Neusa, moradores",
     "Festa simples na rua; Dona Neusa anota refrigerante e salgadinho no fiado.",
     [("A rua em festa", "L1 + G0",
       "Early evening in the favela street decorated with colorful bunting and string lights. Neighbors bring tables to the sidewalk, kids run around with soda cups and snacks, a small speaker plays, kites rest against a wall. Wide warm shot, camera slowly gliding down the street.",
       "festive chatter, kids laughing, cups clinking, upbeat samba-like ambience far away (no lyrics). No dialogue."),
      ("O fiado", "P9 + L1",
       f"At the counter of the small corner shop, {NEUSA} hands out sodas and snacks to kids, then writes in her little notebook with a pen, shaking her head with a warm smile. She glances at the street party and laughs.",
       "pen scratching, bottles clinking, party in the background. No dialogue.")])

cena("5.1", "Capítulo 5", "Laje Nova", "Duda e As do Alto",
     "As do Alto, nas lajes altas, assistem com indiferença a chegada barulhenta da equipe.",
     [("O bairro vertical", "L7",
       f"Establishing shot of the vertical favela of Laje Nova: stacked houses, rooftops at many heights connected by stairs, {PIPA} high above. Wind visibly moves clotheslines in the narrow corridors. Camera rises up along the houses to the highest rooftops.",
       "strong wind between buildings, distant noise of a group of kids arriving and shouting. No dialogue."),
      ("Indiferença", "G2 + L7",
       f"On the highest rooftop, Duda's team from the group image stands in order, kites ready. They look down at the noise coming from the street, unimpressed. {DUDA} crosses her arms, turns her back and keeps checking her line. Low-angle shot.",
       "wind, noisy kids far below, string tightening. No dialogue.")])

cena("5.2", "Capítulo 5", "Telhado alheio", "Digo",
     "Um mandado cai num telhado de Laje Nova e Digo já começa a subir sem pedir.",
     [("Preso na antena", "L7",
       f"In Laje Nova, a falling kite spins down and gets caught on a TV antenna on the tiled roof of a house, next to two other old kites already stuck there. Close-up of the kite tail flapping in the wind.",
       "wind, paper flapping, a metal antenna creaking. No music, no dialogue."),
      ("Digo sobe", "P1 + L7",
       f"{DIGO} runs to the wall of the house, looks left and right, then starts climbing the drainpipe without asking anyone, tongue out in concentration. A window above opens slightly. The camera tilts up with him and stops on the half-open window.",
       "scraping sneakers, a creaking pipe, a window opening. No music, no dialogue.")])

cena("5.3", "Capítulo 5", "Vento de corredor", "Duda, Tico, Lekinho",
     "Duda mostra como o vento sobe entre as casas; Tico e Lekinho mapeiam as correntes.",
     [("O corredor", "P7 + L7",
       f"In a narrow corridor between stacked houses of Laje Nova, {DUDA} lets go of a light piece of tissue paper; it rises in a spiral up the corridor, pushed by the wind, while she watches with expert calm. Camera follows the paper up between the walls.",
       "wind howling softly between walls, paper fluttering. No music, no dialogue."),
      ("O mapa do vento", "P4 + P5 + L7",
       f"{TICO} quickly sketches arrows in his small notebook, and {LEKINHO} films the spiraling paper with his camera. They look at each other, excited, and run to the next corridor. Medium shot, energetic.",
       "pencil scratching, camera beep, running steps, wind. No dialogue.")])

cena("5.4", "Capítulo 5", "A equipe do chão", "Bia, Marreco, moradores",
     "Bia e Marreco ajudam os moradores num festival local de Laje Nova.",
     [("O festival do bairro", "P2 + L7",
       f"A small local festival in a little square of Laje Nova with bunting and food stalls. {BIA} sits on a step repairing a little kid's torn kite with tape and glue, then hands it back; the kid smiles and runs off. Warm afternoon.",
       "festival chatter, children laughing, paper tape. No dialogue."),
      ("Marreco ajuda", "P3 + L7",
       f"{MARRECO} climbs a ladder quickly to hang a line of colorful bunting between two houses, then jumps down to carry boxes for an elderly lady. Neighbors applaud him; he scratches his head, embarrassed.",
       "applause, ladder creaking, festival music far away (no lyrics). No dialogue.")])

cena("5.6", "Capítulo 5", "Final contra As do Alto", "Duda e As do Alto",
     "As do Alto se preparam em lajes de alturas diferentes, coordenadas por sinais de Duda.",
     [("Formação", "G2 + L7",
       f"Duda's team takes positions on rooftops of different heights in Laje Nova, each with a kite ready. Precise, disciplined movements, a crowd watches from windows and balconies. Sweeping crane shot over the rooftops.",
       "crowd murmuring, wind, kite strings tightening. No dialogue."),
      ("Os sinais da Duda", "P7 + L7",
       f"Close-up of {DUDA} on the highest rooftop giving silent hand signals to her teammates; each one answers with a nod. She looks straight ahead toward the opponent off-screen, completely focused, and raises her kite.",
       "wind, a single whistle, crowd going quiet. No music, no dialogue.")])

cena("6.1", "Capítulo 6", "Parque Solto", "Os Livres do Parque, famílias",
     "A equipe chega esperando cortes e encontra um festival de construção, estilo e apresentação.",
     [("O festival", "L8 + G3",
       f"Wide shot of the park kite festival: families on picnic blankets, stalls with colorful awnings, the stage with the white tensile roof, and giant colorful handmade kites rising over the lawn. Camera glides over the crowd toward the lawn.",
       "festival crowd, a presenter's muffled voice far away (no words), wind, laughter. No dialogue."),
      ("Os Livres", "G3 + L8",
       "The festival crew from the group image dance with ribbons and run with a huge colorful kite shaped like a bird, painting the sky with its long tails, while children cheer. Joyful tracking shot.",
       "drums, cheers, wind, fabric flapping. No dialogue.")])

cena("6.2", "Capítulo 6", "A gigante", "Bia",
     "Bia desenha e mede o projeto de uma pipa grande demais para uma pessoa soltar.",
     [("O projeto", "P2 + L8",
       f"On the grass of the park, {BIA} kneels over a big sheet of paper drawing a giant kite design with a ruler and her pencil, measuring twice. A giant festival kite flies in the background. Close shots of her hands measuring and drawing.",
       "pencil on paper, wind, festival far away. No music, no dialogue."),
      ("Grande demais", "P2 + L8",
       f"{BIA} stands up and stretches a measuring tape across the lawn, walking backward far away, showing how huge the kite will be. She stops, looks at the length, and a determined smile appears.",
       "measuring tape unrolling, birds, wind. No music, no dialogue.")])

cena("6.3", "Capítulo 6", "Todo mundo segura", "Digo, Bia, Marreco, Tico, Lekinho",
     "O primeiro teste da gigante fracassa porque Digo tenta comandar tudo.",
     [("Digo no comando", "G0 + L8",
       f"On the park lawn, {EQUIPE} hold the giant kite frame. Digo jumps around shouting silent orders and pointing in all directions; everyone pulls a different way. Comedic wide shot.",
       "confused shouting without words, wood creaking, wind. No dialogue."),
      ("Tombo", "G0 + L8",
       "The giant kite lifts a little, wobbles and crashes down on the team; everyone ends up tangled in string on the grass. Tico's head pops out from under the paper. A pause, then they start laughing.",
       "a big paper crash, groans, laughter. No music, no dialogue.")])

cena("6.4", "Capítulo 6", "A assinatura de Bia", "Bia",
     "Bia hesita antes de colocar o nome dela na pipa gigante.",
     [("O pincel", "P2 + L8",
       f"Beside the finished giant kite lying on the grass, {BIA} holds a paintbrush over a blank corner of the paper. Her hand stops in the air. She looks at the rest of the kite, then at the brush. Soft late afternoon light. Close-up on the brush and her hesitant face.",
       "wind, festival far away, a soft breath. No music, no dialogue."),
      ("Coragem", "P2 + L8",
       f"{BIA} lowers the brush toward the paper slowly; the camera stays on her face (the paper and any writing remain out of frame). She bites her lip, takes a breath and starts to smile.",
       "brush touching paper, wind. No music, no dialogue.")])

cena("6.6", "Capítulo 6", "Festival", "Público, juízes, Os Livres do Parque",
     "Apresentação das pipas gigantes no festival; o vento vai mudar.",
     [("O palco", "L8 + G3",
       "The park stage with the white tensile roof, a crowd gathered on the lawn, three judges at a small table with score cards (no readable text). Giant kites of other teams fly one after another. Camera sweeps over the crowd.",
       "applause, drums, wind. No dialogue."),
      ("O vento vira", "L8",
       "All the bunting flags around the lawn suddenly turn the other way, leaves swirl, the giant kites wobble in the sky and the crowd gasps. Low-angle shot of the kites shaking against the sky.",
       "a strong gust, flags snapping, crowd gasp. No music, no dialogue.")])

cena("6.D", "Capítulo 6", "Primeiro encontro com Deivid", "Deivid",
     "Deivid assistiu ao festival do meio do público, sem aplaudir.",
     [("No meio do público", "P8 + L8",
       f"In the cheering festival crowd, {DEIVID} stands still with his arms crossed while everyone around him claps. He watches the lawn with an analytical look. Slow push-in through the crowd until he is in focus.",
       "applause, cheers fading into a muffled background. No dialogue."),
      ("Ele vem", "P8 + L8",
       f"{DEIVID} takes a small folded card from his pocket, looks at it, and starts walking through the crowd toward the camera with calm, confident steps. The crowd opens a little around him.",
       "crowd ambience, calm footsteps on grass. No music, no dialogue.")])

cena("7.1", "Capítulo 7", "Centro Reelo", "Equipes uniformizadas",
     "O Centro Reelo, com prédios, lojas, oficina avançada e equipes uniformizadas.",
     [("A cidade grande", "L9",
       f"Establishing shot of the city center: tall buildings, a wide boulevard with palm trees, busy shops, and {PIPA} flying between the towers, pushed by channeled wind. Camera rises from the boulevard to the rooftops.",
       "city traffic, wind between buildings, crowd. No dialogue."),
      ("Times uniformizados", "G4 + L9",
       "On a rooftop terrace, the uniformed elite team from the group image trains in perfect synchrony, launching kites at the same time on a silent signal. Their kites rise together in a straight line. Wide shot, cold precision.",
       "a single whistle, synchronized kite lines buzzing, wind. No dialogue.")])

cena("7.2", "Capítulo 7", "O convite", "Deivid, Linha de Frente",
     "Deivid recebe a visita na sede da Linha de Frente: armários organizados, treinos medidos e títulos.",
     [("A sede", "L10 + G4",
       "Inside the clean training room: rows of identical navy lockers, kites hung in perfect lines, trophies on a shelf. Teammates in uniform check their spools in silence and in sync. Slow dolly along the lockers.",
       "air conditioner hum, lockers closing, quiet footsteps. No dialogue."),
      ("Deivid espera", "P8 + L10",
       f"{DEIVID} finishes aligning a trophy on the shelf, adjusts his gloves and turns calmly toward the door, as if he already knew someone was coming. Medium shot, he gives a small confident nod.",
       "a trophy placed on wood, glove straps, silence. No music, no dialogue.")])

cena("7.4", "Capítulo 7", "O vídeo perfeito", "Lekinho, equipe",
     "Lekinho percebe que a equipe está repetindo jogadas só para parecer boa na gravação e desliga a câmera.",
     [("Pose para a câmera", "P5 + G0",
       f"On a rooftop in the city center, {LEKINHO} films the team (the other kids from the team image). They repeat the same flashy kite move again and again, posing for the camera, smiling too much. Over-the-shoulder shot from behind Lekinho.",
       "camera beeps, forced cheering, wind. No dialogue."),
      ("Desliga", "P5 + L9",
       f"The team starts arguing in the background (out of focus). {LEKINHO} slowly lowers his camera, looks at the tiny screen, and presses the button to turn it off. Close-up on his disappointed face.",
       "argument muffled in the background, a camera click off. No music, no dialogue.")])

cena("7.5", "Capítulo 7", "Classificatória do Centro", "Linha de Frente, equipes",
     "A classificatória exige precisão entre prédios.",
     [("Entre os prédios", "L9",
       f"Several {PIPA} fly between tall glass buildings in the city center; the wind channel makes them shake. Reflections of the kites move on the glass facades. Dynamic shot flying between the towers.",
       "wind whistling between buildings, kite strings humming. No dialogue."),
      ("Em posição", "G4 + L9",
       "On a high terrace, the uniformed elite team takes position in a straight line, each member checking the wind with the same gesture. Low-angle shot against the towers.",
       "wind, a single beep, strings tightening. No dialogue.")])

cena("8.1", "Capítulo 8", "Cada um por si", "Tico, Marreco, Bia",
     "Durante o treino ninguém fala: Tico imita jogadas perigosas, Marreco foge do carretel e Bia se recusa a preparar o material.",
     [("Silêncio", "P4 + P3 + L2",
       f"On the rooftop terrace, cloudy afternoon, no one speaks. {TICO} tries a risky move standing on the parapet edge to get attention; nearby, {MARRECO} puts his spool down on the floor and walks away from it.",
       "wind, a kite line straining, no voices. No music, no dialogue."),
      ("Bia de braços cruzados", "P2 + L2",
       f"{BIA} sits beside a box of kite materials with her arms crossed, refusing to open it, looking away. The camera pulls back to show the team scattered across the terrace, each one alone.",
       "wind, a distant dog, silence. No music, no dialogue.")])

cena("8.2", "Capítulo 8", "Eliminatória contra a Linha de Frente", "Deivid, Linha de Frente",
     "A Linha de Frente entra em formação, fria e coordenada.",
     [("A entrada", "G4 + L5",
       "In the square with the Hall of Fame, the uniformed elite team walks in perfect formation through the crowd, which opens for them. Cold, confident, synchronized steps. Low tracking shot.",
       "crowd murmuring, synchronized footsteps. No dialogue."),
      ("Deivid", "P8 + L5",
       f"Close-up of {DEIVID} tightening his fingerless glove, looking ahead toward the opponents off-screen without any emotion. Behind him his team raises their kites at the same time.",
       "glove strap, kite lines tightening in unison, wind. No music, no dialogue.")])

cena("8.5", "Capítulo 8", "Bia", "Bia",
     "Bia, sozinha, conserta a pipa gigante rasgada do festival, em silêncio.",
     [("O rasgo", "P2 + L3",
       f"Evening inside the workshop. The giant kite lies on the floor with a big tear. {BIA} kneels beside it with glue and tissue paper, working alone in silence. Warm lamp light, long shadows.",
       "paper tearing softly, glue brush, a lamp buzzing. No music, no dialogue."),
      ("Sem olhar para a porta", "P2 + L3",
       f"Close-up of {BIA}'s hands patching the tear piece by piece. She hears something at the door, pauses for a second, but doesn't turn around and keeps working.",
       "a soft knock, silence, brush strokes. No music, no dialogue.")])

cena("8.6", "Capítulo 8", "Marreco", "Marreco",
     "Marreco, sozinho na beira da laje, gira o carretel sem soltar a pipa.",
     [("Na beira da laje", "P3 + L2",
       f"Sunset. {MARRECO} sits alone on the edge of a rooftop, legs hanging, a small kite beside him and a spool in his hands. Other kids' kites fly far away. Wide shot, he is small against the sky.",
       "wind, kids far away, a spool clicking. No music, no dialogue."),
      ("O carretel", "P3 + L2",
       f"Close-up of {MARRECO} slowly spinning the spool in his hands, looking at the kite, then at the sky, not daring to stand up. He sighs.",
       "spool clicking, a soft sigh, wind. No music, no dialogue.")])

cena("8.7", "Capítulo 8", "Tico", "Tico",
     "Tico, sozinho, imita os gestos do Digo e não consegue.",
     [("Imitando o Digo", "P4 + L1",
       f"In a quiet alley of the favela, {TICO} copies Digo's flashy show-off poses with an imaginary kite: the same exaggerated gestures, the same pose. He trips and almost falls.",
       "sneakers sliding, a little 'oof', wind. No dialogue."),
      ("Do jeito dele", "P4 + L1",
       f"{TICO} sits on the curb, opens his notebook full of wind arrows, looks at a clothesline moving, and starts doing a small, careful movement of his own with his hands, reading the wind. Close-up of a new focused look.",
       "pages turning, fabric flapping, wind. No music, no dialogue.")])

cena("8.8", "Capítulo 8", "Lekinho", "Lekinho",
     "Lekinho revê as primeiras gravações da equipe.",
     [("As gravações", "P5 + L4",
       f"Inside the empty clubhouse at dusk, {LEKINHO} sits on the old sofa watching old recordings on the tiny screen of his camera. The screen light colors his face. Slow push-in.",
       "faint muffled laughter from the camera speaker, string lights buzzing. No music, no dialogue."),
      ("Sem pose", "P5 + L4",
       f"{LEKINHO} smiles sadly at something on the screen, pauses the video, and takes a printed photo (seen from the back) from his pocket, looking at it. He puts it on the table.",
       "camera button click, paper sliding on wood. No music, no dialogue.")])

cena("8.9", "Capítulo 8", "Digo", "Digo",
     "Digo está sozinho na primeira laje, soltando pipa.",
     [("Sozinho na laje", "P1 + L2",
       f"Sunset over the favela. Wide shot of the first rooftop terrace: {DIGO} flies a kite all alone, small against the huge orange sky, the blue water tank beside him. No other kites nearby.",
       "wind, a kite string humming, distant city. No music, no dialogue."),
      ("O olhar dele", "P1 + L2",
       f"Medium close-up of {DIGO} holding the line, not smiling for once, eyes on the kite. He hears footsteps behind him off-screen, doesn't turn around, and lets out a little line.",
       "footsteps on stairs, string running off the spool, wind. No music, no dialogue.")])

cena("8.R", "Capítulo 8", "Resenha · a bandeira remendada", "Equipe (Bia costura)",
     "A equipe se reúne sem bandeira, uniforme ou plano; Bia costura a bandeira rasgada.",
     [("Reunidos", "G0 + L4",
       f"Night in the clubhouse, string lights on. {EQUIPE} sit quietly on crates and the sofa, no uniforms, looking at each other, one by one starting to talk with small gestures (no audible words).",
       "crickets, string lights buzzing, soft murmurs without words. No music."),
      ("A costura", "P2 + L4",
       f"Close-up of {BIA}'s hands sewing a big tear in a folded piece of fabric with thick thread, leaving the stitches visible. Only the back of the plain fabric is seen, no symbols. The others gather around in the warm light.",
       "needle through fabric, crickets. No music, no dialogue.")])

cena("8.N", "Capítulo 8", "Nova oportunidade", "Duda e Bruninho",
     "Duda e Bruninho chegam juntos para contar da repescagem: o Circuito das Bandeiras.",
     [("Juntos", "P7 + P6 + L1",
       f"Morning in the favela street. {DUDA} and {BRUNINHO}, former rivals, walk side by side up the street, Bruninho talking with his hands, Duda rolling her eyes but smiling. Tracking shot from the front.",
       "street morning ambience, birds, footsteps. No dialogue."),
      ("A escada", "P7 + P6 + L2",
       f"Duda and Bruninho climb the stairs to the rooftop terrace; Duda holds a rolled-up paper. At the top they stop and look at someone off-screen. Low-angle shot from the top of the stairs.",
       "footsteps on concrete stairs, wind. No music, no dialogue.")])

cena("9.1", "Capítulo 9", "Vila do Alto: ensinar", "Crianças pequenas, Digo, Bia",
     "A equipe organiza um pequeno rélo para iniciantes na própria quebrada.",
     [("Os pequenos chegando", "L1 + G0",
       "In the favela street, little kids aged 5 to 8 arrive holding tiny paper kites and small spools, some with their parents, excited and shy. Bunting hangs between poles. Warm morning light, wide shot.",
       "little kids chattering, parents laughing, wind. No dialogue."),
      ("Organizando", "P1 + P2 + L1",
       f"{DIGO} kneels to help a small child hold a spool the right way while {BIA} straightens a little kid's crooked kite. The child's kite goes up a little and everyone cheers.",
       "a small cheer, kite paper flapping, laughter. No dialogue.")])

cena("9.3", "Capítulo 9", "Parque Solto: construir", "Equipes rivais",
     "As equipes rivais recebem partes diferentes de uma grande pipa e precisam cooperar.",
     [("As partes", "L8 + G2 + G1",
       "On the park lawn, different rival kite teams stand apart, each receiving a different piece of a giant kite: a frame, a sail, a tail. They look at the pieces and then at each other with suspicion.",
       "wind, murmurs, wood and paper being handled. No dialogue."),
      ("Desconfiança", "G2 + G1 + L8",
       "Duda's team and Bruninho's team, from the group images, face each other holding their pieces. A pause, then Bruninho shrugs and holds out his piece; Duda hesitates and takes it.",
       "wind, a tense silence, then a small laugh. No music, no dialogue.")])

cena("9.4", "Capítulo 9", "Centro Reelo: escolher", "Deivid",
     "Deivid espera para oferecer a última vaga na Linha de Frente.",
     [("O terraço", "P8 + L9",
       f"On a high terrace in the city center at sunset, {DEIVID} waits alone, leaning on the railing, a spare uniform folded on the bench beside him. The city spreads below. Slow orbit around him.",
       "wind at height, distant traffic. No music, no dialogue."),
      ("O uniforme", "P8 + L9",
       f"Close-up of {DEIVID} placing his hand on the folded navy and silver uniform, then turning his head toward the door of the terrace as it opens off-screen.",
       "a metal door opening, wind. No music, no dialogue.")])

cena("9.5", "Capítulo 9", "Mandado lendário", "Público, várias equipes, criança",
     "Uma antiga pipa do Hall da Fama é cortada durante uma exibição; várias equipes correm atrás e uma criança fica em perigo.",
     [("A pipa lendária", "L5 + L6",
       "In front of the Hall of Fame in the square, an old, beautiful, faded kite is flown in a special exhibition; the crowd applauds. Suddenly its line snaps and it drifts away over the square.",
       "applause, a sharp snap, a collective gasp, wind. No music, no dialogue."),
      ("Todo mundo corre", "L5 + G1",
       "Kids from many teams run through the crowd after the drifting legendary kite. Behind them, a small child climbing a wall to see it slips and hangs from the edge, holding on. The camera stops on the child's hands gripping the wall.",
       "running crowd, shouting, a child's scared gasp. No music, no dialogue.")])

cena("9.R", "Capítulo 9", "Resenha no parque", "Todas as equipes",
     "Todas as equipes se encontram no Parque Solto e contam versões exageradas dos confrontos.",
     [("Todo mundo junto", "L8 + G3",
       "Sunset picnic on the park lawn: kids from all teams mixed together, sharing snacks, kites lying on the grass, string lights in the trees. Wide warm shot.",
       "laughter, chatter without words, crickets starting. No dialogue."),
      ("A versão exagerada", "P6 + P7 + L8",
       f"{BRUNINHO} stands up acting out a duel with huge exaggerated gestures, pretending to be hit by a giant gust; {DUDA} laughs and corrects him with a precise hand gesture. The kids around laugh.",
       "big laughter, wind. No dialogue.")])

cena("10.2", "Capítulo 10", "Quartas de final: X1", "Marreco",
     "Marreco entra tremendo para representar a equipe no X1.",
     [("A entrada", "P3 + L5",
       f"In the square full of spectators, {MARRECO} walks into the duel area holding his own kite and spool. His legs tremble a bit, the crowd noise feels huge. Low-angle tracking shot from behind him toward the open lawn.",
       "loud crowd, heartbeat-like wind. No music, no dialogue."),
      ("Respira", "P3 + L5",
       f"Close-up of {MARRECO} wiping sweaty hands on his shorts, pulling his red sunglasses down, taking a deep breath, and lifting his kite into the wind with a determined face.",
       "crowd going silent, a deep breath, kite paper catching wind. No music, no dialogue.")])

cena("10.4", "Capítulo 10", "O corte de Lekinho", "Lekinho",
     "Lekinho deixa a câmera com outra pessoa e assume o carretel.",
     [("A câmera", "P5 + L5",
       f"At the team area at the edge of the square, {LEKINHO} hesitates, then hands his compact camera to a younger kid, showing him which button to press. The kid nods seriously.",
       "crowd ambience, a camera beep. No dialogue."),
      ("O carretel", "P5 + L5",
       f"{LEKINHO} picks up a spool for the first time in a championship, looks at it in his hands, then up at the sky full of kites, and steps forward into the duel area.",
       "spool clicking, crowd building up, wind. No music, no dialogue.")])

cena("10.5", "Capítulo 10", "Digo contra Bruninho", "Digo e Bruninho",
     "Digo enfrenta Bruninho num duelo cheio de provocações.",
     [("Cara a cara", "P1 + P6 + L5",
       f"In the square, {DIGO} and {BRUNINHO} stand face to face before the duel, almost nose to nose, making faces and silent provocations. The crowd around them laughs and cheers.",
       "crowd 'ooohs', whistles, laughter. No dialogue."),
      ("Ao ar", "P1 + P6 + L5",
       "Digo and Bruninho walk backward to their positions without breaking eye contact, then launch their kites at the same time. The two kites climb side by side into the sky.",
       "kite lines buzzing, crowd cheering, wind. No music, no dialogue.")])

cena("10.R", "Capítulo 10", "A última noite", "Equipe",
     "Última noite antes do campeonato: cada integrante pendura um objeto na bandeira.",
     [("Noite na laje", "G0 + L2",
       f"Night on the first rooftop terrace, string lights and a full moon over the favela. {EQUIPE} sit around a folded flag seen only from the back, plain fabric. Quiet, emotional mood.",
       "crickets, distant city, a soft breeze. No music, no dialogue."),
      ("Os objetos", "G0 + L2",
       "One by one the kids tie small personal objects to the back edge of the flag: a ribbon, an old sticker, a bottle cap, a little kite tail. Close-ups of hands tying knots.",
       "string knots, crickets, a soft laugh. No music, no dialogue.")])

cena("11.A", "Capítulo 11", "Abertura da final", "Equipe, torcidas, Lekinho",
     "A Arena Reelo lotada; Lekinho registra a chegada e a bandeira remendada é erguida.",
     [("A arena lotada", "L11",
       f"Grand establishing shot of the stadium completely full: crowds from every neighborhood in different colors, drums, banners without text, {PIPA} flying above the field. Camera flies over the stands toward the entrance tunnel.",
       "a huge roaring crowd, drums, wind. No dialogue."),
      ("A chegada", "G0 + L11",
       "From inside the entrance tunnel, the team walks out toward the light; Lekinho films everyone walking ahead of him. A flag rises above them seen only from behind against the sun, plain fabric with visible stitches.",
       "crowd roar growing, footsteps, camera beep. No music, no dialogue.")])

cena("11.2", "Capítulo 11", "Fase 2 · Recuperação", "Marreco, equipe",
     "Um mandado é lançado sobre uma área complexa; Marreco lidera a perseguição coordenando os outros.",
     [("O mandado", "L11",
       "Inside the stadium, a kite is released high and falls toward a complex area of platforms at different heights. The crowd stands up. The camera follows the falling kite.",
       "crowd roar, wind, paper rustling. No dialogue."),
      ("Marreco comanda", "P3 + G0 + L11",
       f"{MARRECO} runs and, instead of going alone, points left and right sending the other kids of the team through different paths. They split up across the platforms. Dynamic tracking shot.",
       "running steps, whistles, crowd. No music, no dialogue.")])

cena("11.S", "Capítulo 11", "Semifinal · As do Alto", "Duda e As do Alto",
     "As do Alto entram para a semifinal, difícil e respeitosa.",
     [("A entrada", "G2 + L11",
       "Duda's team enters the stadium in disciplined formation, yellow wristbands visible, their supporters cheering from one section of the stands. Low tracking shot.",
       "crowd cheering, drums. No dialogue."),
      ("O aceno", "P7 + L11",
       f"{DUDA} stops at her position, looks across the field toward the opponents off-screen and gives a small, respectful nod. Then she raises her kite.",
       "crowd quieting, wind. No music, no dialogue.")])

cena("11.I", "Capítulo 11", "Intervalo · a proposta final", "Deivid",
     "Deivid, longe do público, num corredor da arena.",
     [("O corredor", "P8 + L11",
       f"In a quiet corridor under the stands, muffled crowd noise above, {DEIVID} sits alone on a bench with his gloves off, looking at the floor. Cold light. Slow push-in.",
       "muffled stadium noise from above, dripping pipe, silence. No music, no dialogue."),
      ("Os dele vão embora", "P8 + G4 + L11",
       "Deivid's teammates walk past him down the corridor carrying their training bags, without stopping or talking. Deivid watches them go, then looks toward the light at the end of the corridor.",
       "footsteps fading away, distant crowd. No music, no dialogue.")])

cena("11.F", "Capítulo 11", "Final · Linha de Frente", "Linha de Frente",
     "A Linha de Frente entra para a final.",
     [("A formação", "G4 + L11",
       "The uniformed elite team walks onto the field in perfect formation, kites held identically. Part of the crowd cheers, part boos playfully. Wide low-angle shot.",
       "huge crowd, synchronized steps, drums. No dialogue."),
      ("O capitão", "P8 + L11",
       f"Close-up of {DEIVID} taking his position, tightening his gloves, closing his eyes for a second and opening them, focused. Kites rise behind him.",
       "crowd fading into a muffled hum, wind. No music, no dialogue.")])

cena("11.D", "Capítulo 11", "Deivid depois da final", "Deivid, Linha de Frente",
     "A Linha de Frente deixa a arena; Deivid para e olha a resenha que se forma ao redor dos campeões.",
     [("Saindo", "G4 + L11",
       "After the final, the uniformed elite team walks off the field toward the exit tunnel in a straight line, bags on their shoulders, while confetti falls over the stadium. Wide shot.",
       "celebration in the background, confetti, footsteps. No dialogue."),
      ("Ele olha para trás", "P8 + L11",
       f"At the tunnel entrance, {DEIVID} stops and looks back at the celebration happening on the field (out of focus, warm lights). A small, almost invisible smile. He stays there.",
       "celebration muffled, wind. No music, no dialogue.")])

cena("E.1", "Epílogo", "A laje · a última resenha", "Equipe",
     "Depois da cerimônia, a equipe volta à primeira laje, sem uniforme, público ou objetivo.",
     [("De volta à laje", "G0 + L2",
       f"Golden late afternoon on the first rooftop terrace. {EQUIPE}, in everyday clothes, repair kites, eat snacks and laugh. Wide calm shot, the colorful favela and kites behind.",
       "laughter, wind, a radio far away (no lyrics). No dialogue."),
      ("Digo contando história", "P1 + G0 + L2",
       f"{DIGO} stands on a crate acting out the final with huge gestures; Bia shakes her head, Marreco laughs, Tico copies the gesture, Lekinho films. The wind starts to fade and the light turns orange.",
       "big laughter, the wind slowly dying down. No music, no dialogue.")])


# ---------------------------------------------------------------- HTML
# Organização (pedido do Eduardo, 16/10): sem a lista; tudo por capítulo → cena. Em cada capítulo, primeiro os
# ingredientes que aparecem pela primeira vez nele (fotos + prompt); em cada cena, as fotos dela e os prompts dos takes.
def e(s):
    return html.escape(s, quote=True)

NOMES_FOTO = {
    "01_estilo_do_jogo.jpg": "Estilo do jogo", "02_digo.jpg": "Digo", "03_bia_base.jpg": "Bia (Genies)",
    "04_marreco_base.jpg": "Marreco (Genies)", "05_tico_base.jpg": "Tico (Genies)", "06_lekinho_base.jpg": "Lekinho (Genies)",
    "07_bruninho_base.jpg": "Bruninho (Genies)", "08_duda_base.jpg": "Duda (Genies)", "09_deivid_base.jpg": "Deivid (Genies)",
    "10_dona_neusa_base.jpg": "Dona Neusa (Genies)", "11_criancas_extras.jpg": "Crianças extras (Genies)",
    "12_vila_rua.jpg": "Rua da Vila", "13_praca_do_vento.jpg": "Praça do Vento", "14_hall_fachada.jpg": "Hall (fachada)",
    "15_hall_interior.jpg": "Hall (dentro)", "16_laje_nova.jpg": "Laje Nova", "17_parque_solto.jpg": "Parque Solto",
    "18_parque_palco.jpg": "Parque (palco)", "19_centro_reelo.jpg": "Centro Reelo", "20_arena_reelo.jpg": "Arena Reelo",
    "21_arena_equipes.jpg": "Arena (equipes)",
}
PESSOA = {f for f in NOMES_FOTO if f[:2] in ("02", "03", "04", "05", "06", "07", "08", "09", "10")}

ING = {}
for lista in (PERSONAGENS, GRUPOS, LUGARES):
    for cod, nome, refs, prompt in lista:
        ING[cod] = (nome, refs, prompt)

def fotos_de(cod, visto=None):
    """Fotos-base de um ingrediente (segue 'imagem Px' até as fotos)."""
    visto = visto or set()
    if cod in visto:
        return []
    visto.add(cod)
    out = []
    for parte in ING[cod][1].split("+"):
        parte = parte.strip()
        if parte.endswith(".jpg"):
            out.append(parte)
        elif parte.startswith("imagem"):
            out += fotos_de(parte.split()[-1], visto)
    return out

def fig(arq):
    classe = ' class="pessoa"' if arq in PESSOA else ""
    return (f'<figure><img{classe} src="referencias/{arq}" alt="{e(NOMES_FOTO[arq])}" loading="lazy">'
            f'<figcaption><b>{e(arq)}</b><br>{e(NOMES_FOTO[arq])}</figcaption></figure>')

def bloco_ing(cod):
    nome, refs, prompt = ING[cod]
    figs = "".join(fig(a) for a in [p.strip() for p in refs.split("+")] if a.endswith(".jpg"))
    usa = " + ".join(p.strip() for p in refs.split("+"))
    return (f'<div class="ing" id="i-{cod}"><h4><span class="cod">{cod}</span> {e(nome)}</h4>'
            f'<p class="tempo">Subir no Flow: {e(usa)}</p>'
            + (f'<div class="refs">{figs}</div>' if figs else "")
            + f'<pre class="prompt">{e(prompt)}</pre></div>')

def ingr_da_cena(takes):
    vistos = []
    for t in takes:
        for x in t[1].split("+"):
            x = x.strip()
            if x not in vistos:
                vistos.append(x)
    return vistos

# ordem: P, G e L dentro de cada capítulo; um ingrediente que usa outro (G0 usa P1–P3) vem depois dele
def ordem(cod):
    return ("PGL".index(cod[0]), int(cod[1:]))

partes = []
for c in C:
    if c[1] not in partes:
        partes.append(c[1])

ja = set()
ing_por_parte = {}
for parte in partes:
    novos = []
    for c in C:
        if c[1] != parte:
            continue
        for x in ingr_da_cena(c[5]):
            # dependências do grupo (G0 precisa de P1, P2, P3) entram antes
            deps = [p.strip().split()[-1] for p in ING[x][1].split("+") if p.strip().startswith("imagem")]
            for d in deps + [x]:
                if d not in ja:
                    ja.add(d)
                    novos.append(d)
    ing_por_parte[parte] = sorted(novos, key=ordem)

out = []
out.append("""<title>Cutscenes de Introdução</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Lilita+One&family=Nunito:wght@400;600;800&family=JetBrains+Mono:wght@400&display=swap">
<style>
/* Layout: mesmo roteiro da Cena 1 (papel creme, tinta, botões gordinhos), organizado por capítulo → cena */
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
code{font-family:var(--f-mono);font-size:.85em}
.sobre{font-size:.78rem;letter-spacing:.12em;text-transform:uppercase;font-weight:800;color:var(--laranja)}
.cartao{background:var(--papel);border:2px solid var(--borda);border-radius:24px;box-shadow:0 5px 0 var(--borda);padding:22px;display:flex;flex-direction:column;gap:12px;min-width:0}
.linha{display:flex;flex-wrap:wrap;gap:8px}
.pilula{font-size:.8rem;font-weight:800;padding:4px 12px;border-radius:999px;background:var(--tinta);color:var(--papel);text-decoration:none}
.pilula.l{background:var(--laranja);color:#26253a}
.pilula.r{background:var(--roxo);color:#fff}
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
.tempo{font-family:var(--f-mono);font-size:.78rem;color:var(--tinta2)}
.cod{font-family:var(--f-mono);font-size:.8rem;background:var(--tinta);color:var(--papel);border-radius:8px;padding:2px 8px;vertical-align:middle}
ol,ul{margin:0;padding-left:1.2em;display:flex;flex-direction:column;gap:6px}
.aviso{border-color:var(--laranja)}
.ing{display:flex;flex-direction:column;gap:8px;padding-top:12px;border-top:2px dotted var(--borda)}
.ing:first-of-type{border-top:0;padding-top:0}
.capitulo{display:flex;flex-direction:column;gap:16px;scroll-margin-top:12px}
.cap-titulo{display:flex;align-items:baseline;gap:12px;flex-wrap:wrap;padding:0 4px}
.cena{scroll-margin-top:12px}
.take{display:flex;flex-direction:column;gap:6px;padding-top:12px;border-top:2px dotted var(--borda)}
.chip{display:inline-block;font-size:.72rem;font-weight:800;background:var(--roxo);color:#fff;border-radius:999px;padding:2px 9px;margin-right:4px;text-decoration:none}
.sub{font-family:var(--f-titulo);font-size:1rem;color:var(--tinta2)}
.indice a{color:var(--tinta);font-weight:800;text-decoration:none}
.indice li{line-height:1.4}
.indice ul{padding-left:1em;gap:2px;font-size:.88rem;font-weight:600}
.topo{font-size:.8rem;font-weight:800;color:var(--tinta2);text-decoration:none;align-self:flex-end}
@media (max-width:560px){h1{font-size:2rem}h2{font-size:1.5rem}}
</style>

<div class="wrap" id="topo">
  <header style="display:flex;flex-direction:column;gap:10px">
    <span class="sobre">Pipa Verso · Modo História · Cutscenes de introdução</span>
    <h1>Cenas com o Digo e os NPCs</h1>
    <p>As cenas da Bíblia Mestra em que o começo mostra o Digo ou outros NPCs <b>sem o jogador</b>. Cada cutscene é só a abertura da cena, igual à Cena 1, e corta para o jogo quando o jogador entraria.</p>
    <div class="linha"><span class="pilula">""" + str(len(C)) + """ cenas</span><span class="pilula">2 takes de 8 s por cena</span><span class="pilula l">Veo no Flow</span><span class="pilula">16:9</span><span class="pilula">sem falas</span></div>
  </header>

  <section class="cartao">
    <h2>Como usar</h2>
    <ol>
      <li>Cada capítulo começa com os <b>ingredientes novos</b> dele: as fotos para subir e o prompt da imagem (Flow → criar imagem). Gere, escolha a melhor e salve com o código no nome (ex.: <code>P1_Digo</code>). Um ingrediente feito num capítulo serve para todos os seguintes.</li>
      <li>Em cada cena estão as fotos dela e os 2 takes. Modo <b>Ingredientes para vídeo</b>, com os ingredientes indicados (no máximo 3 por take).</li>
      <li>Junte os 2 takes no <b>Scenebuilder</b>. Se faltar tempo, use <b>Estender</b>.</li>
    </ol>
    <p class="tempo">Fotos em Pipa-Verse/cutscenes/intro_npcs/referencias/. Personagens: NPCs Genies do jogo (só o Digo não é Genies).</p>
  </section>
""")

# índice
out.append('<nav class="cartao indice" aria-label="Capítulos"><h2>Capítulos</h2><ul>')
for parte in partes:
    pid = "p-" + parte.replace(" ", "_").replace("í", "i").replace("ó", "o")
    cenas = [c for c in C if c[1] == parte]
    itens = "".join(f'<li><a href="#c-{c[0].replace(".", "_")}">{e(c[0])} · {e(c[2])}</a></li>' for c in cenas)
    out.append(f'<li><a href="#{pid}">{e(parte)}</a> <span class="tempo">({len(cenas)} cenas)</span><ul>{itens}</ul></li>')
out.append('</ul></nav>')

for parte in partes:
    pid = "p-" + parte.replace(" ", "_").replace("í", "i").replace("ó", "o")
    cenas = [c for c in C if c[1] == parte]
    out.append(f'<section class="capitulo" id="{pid}"><div class="cap-titulo"><h2>{e(parte)}</h2><span class="tempo">{len(cenas)} cenas</span></div>')
    novos = ing_por_parte[parte]
    if novos:
        out.append(f'<div class="cartao"><span class="sobre">{e(parte)} · ingredientes novos</span><h3>Gere antes dos vídeos deste capítulo</h3>')
        for cod in novos:
            out.append(bloco_ing(cod))
        out.append('</div>')
    for cod, p, titulo, quem, comeco, takes in cenas:
        ancora = "c-" + cod.replace(".", "_")
        ings = ingr_da_cena(takes)
        fotos = []
        for i in ings:
            for f in fotos_de(i):
                if f not in fotos:
                    fotos.append(f)
        chips_ing = "".join(f'<a class="chip" href="#i-{x}">{x} · {e(ING[x][0])}</a>' for x in ings)
        out.append(f'<article class="cartao cena" id="{ancora}"><span class="sobre">{e(parte)} · Cena {e(cod)}</span><h3>{e(titulo)}</h3>'
                   f'<p>{e(comeco)}</p><p class="tempo">Quem aparece: {e(quem)}</p>'
                   f'<p class="sub">Ingredientes desta cena</p><div class="linha">{chips_ing}</div>'
                   f'<p class="sub">Fotos desta cena</p><div class="refs">{"".join(fig(f) for f in fotos)}</div>')
        for i, (nome, ingr, corpo, audio) in enumerate(takes, 1):
            chips = "".join(f'<span class="chip">{e(x.strip())}</span>' for x in ingr.split("+"))
            prompt = f"{ESTILO} {corpo} {REGRAS}\nAudio: {audio}"
            out.append(f'<div class="take"><h4>Take {i} · {e(nome)} · 8 s</h4><p class="tempo">Ingredientes: {chips}</p><pre class="prompt">{e(prompt)}</pre></div>')
        out.append('<a class="topo" href="#topo">↑ capítulos</a></article>')
    out.append('</section>')

out.append("""<section class="cartao aviso"><h2>O que conferir em cada versão</h2><ul>
<li>O jogador nunca aparece. Se o Veo inventar uma criança extra no lugar do jogador, gere de novo.</li>
<li>Os personagens Genies continuam com o visual Genies em todos os takes (rosto liso, olhos grandes). Só o Digo tem o visual dele.</li>
<li>Nome, símbolo e cores da equipe são escolhidos pelo jogador: a bandeira só de costas, dobrada ou fora de foco; a primeira pipa só em silhueta.</li>
<li>Nada de texto legível (placas, cartazes, telas).</li>
<li>Pipa de verdade: losango de papel com varetas e rabiola.</li>
<li>Sem vozes no áudio. As falas do Digo vão ser as gravações dele.</li>
</ul></section>
</div>

<script>
document.querySelectorAll('.prompt').forEach(function(pre){
  var b=document.createElement('button'); b.className='copiar'; b.type='button'; b.textContent='Copiar';
  b.addEventListener('click',function(){
    var t=pre.childNodes[0].textContent;
    var ok=function(){b.textContent='Copiado';setTimeout(function(){b.textContent='Copiar'},1500)};
    var sel=function(){var r=document.createRange();r.selectNodeContents(pre.childNodes[0]);var s=getSelection();s.removeAllRanges();s.addRange(r);b.textContent='Selecionado: Ctrl+C'};
    try{navigator.clipboard.writeText(t).then(ok,sel)}catch(e){sel()}
  });
  pre.appendChild(b);
});
</script>
""")

with open(os.path.join(AQUI, "Cutscenes_Introducao_NPCs_Flow.html"), "w", encoding="utf-8") as f:
    f.write("\n".join(out))
print("cenas", len(C), "takes", sum(len(c[5]) for c in C))
for parte in partes:
    print(parte, ing_por_parte[parte])
# confere: no máximo 3 ingredientes por take e todo ingrediente existe
for c in C:
    for t in c[5]:
        cods = [x.strip() for x in t[1].split("+")]
        assert len(cods) <= 3, (c[0], t[0])
        for x in cods:
            assert x in ING, (c[0], x)
