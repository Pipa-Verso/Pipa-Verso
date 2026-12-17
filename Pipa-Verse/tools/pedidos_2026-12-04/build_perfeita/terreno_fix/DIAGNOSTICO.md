# Chão do lago bege liso no .exe de 05/12 01:42 — diagnóstico (05/12/2026)

- Sintoma no jogo compilado: beira do lago (Chao_lago / Chao_lago_margem / Chao_grama_cidade, material TerrenoMistura) bege liso,
  desvio de cor 0. Fotos: PipaVerse-Web/Build/Windows_0142_2026-12-05/conferir/lago2_chao_zoom2.png, lago2_alto.png.
- O shader está certo: no editor da cópia, com Direct3D 11 (`-force-d3d11`, igual ao player), as mesmas cenas de setor renderizam
  com textura: antes_alto.png, antes_cima.png, antes_perto.png (lago_web_foto.cs). Todos os renderers ligados, shader suportado.
- Mesmo material em todos os anéis (perto/médio = TerrenoMistura 9cbf4003…).
- Causa: os pedaços por célula (Assets/WebGerado/PisosCelula, WebSetoresCenas) NÃO têm UV0 (canais: pos, normal, tangente,
  cor, 4D — o original tinha UV 2D no offset 56) e o shader lê textura por XZ de mundo. O streaming de mip mede o mip pedido pela
  UV da malha; sem ela, a textura que só esses chãos usam (areia_cor, cascalho_cor) fica no menor mip = uma cor só (bege).
- Correção: tools/web/WebStreamingMip.cs → UsadaSemUV(): texturas dos materiais de TerrenoMistura, ChaoNatural, ChaoTerraGrama e
  PisoPraca saem do streaming. semuv.txt: 4 materiais, 25 texturas que estavam com streaming=True (inclui a grama G1 da cidade).
- TerrenoMistura.shader nesta pasta (leituras fora do `if`) NÃO foi aplicado — o teste em D3D11 mostrou que não era a causa.
