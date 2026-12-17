#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools"; grep -q "^t35" .trava_unity/dono.txt && { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo soltei; }
