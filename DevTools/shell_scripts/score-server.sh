#!/usr/bin/env bash
# Source from zt. A play session owns only the process it started.
score_url="http://localhost:3000"
score_dir="$PWD/Backend/ZombtoyBackend"
score_dll="$score_dir/bin/Debug/net8.0/ZombtoyBackend.dll"
score_log="$PWD/Builds/ScoreServer.log"
score_pid=

score_ready() {
  local greeting
  greeting=$(curl -fs --noproxy '*' --max-time 1 "$score_url/") || return 1
  [[ "$greeting" == 'Welcome to root URL of Server' ]] &&
    curl -fs --noproxy '*' --max-time 2 "$score_url/getAllScores" >/dev/null
}

build_scores() {
  if ! command -v dotnet >/dev/null || ! command -v curl >/dev/null; then
    echo "Install the .NET 8 SDK and curl or use ./zt play --offline." >&2
    return 1
  fi
  mkdir -p "$PWD/Builds"
  echo "Preparing the local score server · $score_log"
  if ! dotnet build "$score_dir/ZombtoyBackend.csproj" --nologo -v:q >"$score_log" 2>&1; then
    tail -8 "$score_log" >&2
    return 1
  fi
}

serve_scores() {
  cd "$score_dir"
  exec dotnet "$score_dll" --urls "$score_url"
}

stop_scores() {
  if [ -n "$score_pid" ]; then
    kill "$score_pid" 2>/dev/null || true
    wait "$score_pid" 2>/dev/null || true
    score_pid=
  fi
}

start_scores() {
  if score_ready; then echo "Reusing the score server at $score_url"; return; fi
  if curl -s --noproxy '*' --max-time 1 "$score_url/" >/dev/null; then
    echo "Port 3000 is serving another app. Use ./zt play --offline or free the port." >&2
    return 1
  fi
  build_scores
  serve_scores >>"$score_log" 2>&1 &
  score_pid=$!
  trap stop_scores EXIT
  trap 'exit 130' INT TERM HUP
  local attempt
  for ((attempt=0; attempt<100; ++attempt)); do
    if ! kill -0 "$score_pid" 2>/dev/null; then break; fi
    if score_ready; then echo "Score server ready at $score_url"; return; fi
    sleep 0.2
  done
  echo "Score server did not start. See $score_log or run ./zt play --offline." >&2
  return 1
}
