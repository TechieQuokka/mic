#!/usr/bin/env bash
# Builds mic and installs it as a single file. Usage: ./install.sh [target directory]
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
target="${1:-$HOME/.local/bin}"

dotnet publish "$root/src/Mic" \
    --configuration Release \
    --use-current-runtime \
    --no-self-contained \
    --output "$root/artifacts" \
    -p:PublishSingleFile=true \
    -p:DebugType=none

mkdir -p "$target"
install -m 755 "$root/artifacts/mic" "$target/mic"
echo "Installed: $target/mic"

case ":$PATH:" in
    *":$target:"*) ;;
    *) echo "Note: $target is not in your PATH." ;;
esac
