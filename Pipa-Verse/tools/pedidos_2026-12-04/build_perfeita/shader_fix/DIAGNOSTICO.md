# Chão de terra/grama bege no jogo compilado — causa real (06/12/2026)

A hipótese de 05/12 (streaming de mip, terreno_fix/DIAGNOSTICO.md) estava ERRADA: a 3ª compilação (05/12 05:38, streaming
desligado nessas texturas) continua com o chão bege — fotos Build/Windows/conferir/c5_*.png.

Provado:
- O bege é sempre (217,203,177) com desvio 0, em lugares diferentes = superfície branca lisa iluminada.
- O pacote compilado está certo (UnityPy no setorescompartilhados_assets_sset_ea0d…bundle): TerrenoMistura.mat aponta para as 9
  texturas, e elas têm dados 1024×1024.
- Chao_grama_cidade (terra/grama da cidade inteira), Chao_lago e Chao_lago_margem usam TerrenoMistura.mat.
- TerrenoMistura e ChaoTerraGrama têm `UsePass "Universal Render Pipeline/Lit/SHADOWCASTER|DEPTHONLY|DEPTHNORMALS"`; no log da
  compilação (unity_Windows.log) o pass ShadowCaster do Lit sai com 0 variantes no d3d11. ChaoNatural e PisoPraca têm passadas
  próprias e aparecem com textura no jogo compilado.
- Antes de 04/12 o TerrenoMistura dava "not supported on this GPU" na build; o commit 67f8a9225 só pôs FallBack Lit, que esconde o
  erro e desenha o Lit sem textura (o bege).

Correção: as três UsePass trocadas por DepthOnly/DepthNormals próprios (como ChaoNatural) nos dois shaders do Unity63.
Prova: build mínima de teste (PipaVerse-Web/Assets/_TesteChao, Build/TesteChao) com o shader antigo e o novo lado a lado.
