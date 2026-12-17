# Pedidos do Eduardo — lote 2 (18/11/2026, tarde). Agentes T9–T13.
Valem TODAS as regras de `production/pedidos-2026-11-18/REGRAS.md` (trava do Unity, trava de código, save do Eduardo md5 5e2f9d401ff689a8586e90df1911060b, cópia datada antes de mexer, um MonoBehaviour por arquivo, nunca .cs em Assets durante o Play, Play só por setores, sem commit e sem build, relatório + fotos). Leia-o antes.

Diferenças deste lote:
- Cópias de antes e ferramentas em `tools/pedidos_2026-11-18b/<sua_tarefa>/`. Relatório em `production/pedidos-2026-11-18b/<sua_tarefa>/RELATORIO.md`. Fotos/áudios de prova em `production/qa/evidence/pedidos_2026-11-18b/`.
- A build b13 do coordenador está com `tools/.trava_unity` e o editor FECHADO até ~16:00. NÃO abra o Unity antes de a trava ser solta (o script reabre o editor e solta sozinho). Até lá: veja o vídeo/imagem, estude o código, prepare as mudanças em tools/ e, se precisar, baixe material.
- Áudio: SOMENTE material grátis e livre de direitos (CC0 ou licença que permita uso comercial sem atribuição obrigatória; se exigir atribuição, registre em `production/creditos_audio.md`). Nunca citar/usar nada pago. Guarde a origem (URL + licença) no relatório.
- A prova de som é medida: nível (dB/RMS) antes e depois gravado do AudioListener no Play, além da foto. Não basta dizer que ficou bom.
- Vídeos na Área de Trabalho do Eduardo (C:\Users\Usuário\Desktop). Quadros com cv2; fala com faster_whisper (decodificar o áudio com o ffmpeg do imageio_ffmpeg para um array numpy; passar o caminho direto dá erro do PyAV).
- Tarefas que mexem no mesmo código: T9/T11/T13 mexem em som (SonsCidade, BancoSons, mixer) → use `tools/.trava_codigo` para editar .cs compartilhado. T10/T12 mexem em UI.
