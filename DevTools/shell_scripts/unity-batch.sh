# Shared by the batch validators. Resolve the project from the script, even outside the repo.
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR_PATH:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"

run_editor() {
  local method=$1 log=$2 marker=$3
  shift 3
  if [ -e Temp/UnityLockfile ]; then
    echo "Close the Unity Editor for $PWD before running $method." >&2
    return 1
  fi
  if [ ! -x "$editor" ]; then echo "Missing Unity $version at $editor. Set UNITY_EDITOR_PATH." >&2; return 1; fi
  echo "Running $method · $log"
  : > "$log"
  if ! "$editor" -batchmode -projectPath "$PWD" -executeMethod "$method" -logFile "$log" "$@" ||
      ! grep -Fq "$marker" "$log"; then
    echo "Failed $method. See $log" >&2
    grep -E 'error CS|Exception:|Error building' "$log" | cut -c1-220 | tail -12 >&2 || true
    return 1
  fi
  grep -F "$marker" "$log" | tail -1
}
