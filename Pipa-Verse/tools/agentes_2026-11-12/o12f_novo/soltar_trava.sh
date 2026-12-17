#!/bin/bash
T="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
if grep -qi "^o12f" "$T/dono.txt" 2>/dev/null; then rm -f "$T/dono.txt"; rmdir "$T" && echo "soltei"; else echo "a trava não é minha: $(cat "$T/dono.txt" 2>/dev/null)"; fi
