#!/bin/bash
# cen_foto.sh nome "x;y;z;yaw;pitch;dist" [espera_s] — põe a câmera e tira a foto em evidence/pedido-2026-12-11/nome.png
D="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor"; cd "$D"
bash rs.sh c_cam.cs 30 "$2" >/dev/null; sleep "${3:-8}"
bash rs.sh c_cam.cs 30 "$2" >/dev/null; sleep 2
bash rs.sh c_foto.cs 30 "$1" >/dev/null; sleep 3; echo "ok $1"
