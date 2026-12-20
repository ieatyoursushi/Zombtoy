#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
printf '%-20s %8s %9s\n' 'C# source' Files Lines
find Assets/Scripts Assets/Editor Backend \( -name bin -o -name obj -o -name .vs \) -prune -o \
  -type f -name '*.cs' -exec wc -l {} + |
  awk '$2 ~ /^(Backend|Assets)\// {
    split($2,p,"/")
    key = p[1]=="Backend" ? p[1] : p[1] "/" p[2]
    files[key]++; lines[key]+=$1; n++; total+=$1
  }
  END {
    for (k in files) printf "%-20s %8d %9d\n", k, files[k], lines[k]
    printf "%-20s %8d %9d\n", "Total", n, total
  }'
