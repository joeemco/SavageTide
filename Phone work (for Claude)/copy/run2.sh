. "C:/Users/esthe/AppData/Local/Temp/claude/s/015301276720/scratchpad/race/copy/run.sh"
P1="C:/Users/esthe/aw"; P2="C:/Users/esthe/aw2"
G1(){ P="$P1"; R "$@" | sed 's/^/[1] /'; }
G2(){ P="$P2"; R "$@" | sed 's/^/[2] /'; }
