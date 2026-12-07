#!/bin/sh
# Builds one release archive: scripts/package.sh <rid> [output-dir]
#   rid: linux-x64 linux-arm64 osx-x64 osx-arm64 win-x64 win-arm64
# Output (fixed names, so ".../releases/latest/download/<name>" always works):
#   linux:   ocnm-<rid>.tar.gz  (ocnm, lib*.so, ocnm.desktop, ocnm.svg, LICENSE)
#   macOS:   ocnm-<rid>.tar.gz  (ocnm, lib*.dylib, LICENSE)
#   windows: ocnm-<rid>.zip     (ocnm.exe, *.dll, LICENSE)
# The app is a NativeAOT executable (see src/OCnM.App/OCnM.App.csproj), so it must be built on the target OS. The
# native libraries it loads (Skia, HarfBuzz, on Windows ANGLE) sit next to it and must stay in the same folder.
set -eu

RID="${1:?usage: scripts/package.sh <rid> [output-dir]}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${2:-$ROOT/dist}"
mkdir -p "$OUT"
OUT="$(cd "$OUT" && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

cd "$ROOT"
dotnet publish src/OCnM.App -c Release -r "$RID" -o "$WORK/pub" >/dev/null
mkdir -p "$WORK/pkg"
cp LICENSE "$WORK/pkg/"
# Everything published except debug symbols (ocnm.dbg, *.pdb, *.dSYM).
for f in "$WORK/pub"/*; do
  case "$f" in
    *.dbg|*.pdb|*.dSYM) ;;
    *) cp -R "$f" "$WORK/pkg/" ;;
  esac
done

case "$RID" in
  win-*)
    ARCHIVE="$OUT/ocnm-$RID.zip"
    rm -f "$ARCHIVE"
    if command -v zip >/dev/null 2>&1; then
      (cd "$WORK/pkg" && zip -q "$ARCHIVE" *)
    else
      python3 - "$WORK/pkg" "$ARCHIVE" <<'PY'
import os, sys, zipfile
src, dst = sys.argv[1], sys.argv[2]
with zipfile.ZipFile(dst, "w", zipfile.ZIP_DEFLATED) as z:
    for name in sorted(os.listdir(src)):
        z.write(os.path.join(src, name), name)
PY
    fi
    ;;
  *)
    chmod 755 "$WORK/pkg/ocnm"
    case "$RID" in
      linux-*) cp packaging/linux/ocnm.desktop packaging/ocnm.svg "$WORK/pkg/" ;;
      osx-*)
        # Apple Silicon refuses unsigned code; an ad-hoc signature is enough for a locally run binary.
        if [ "$(uname -s)" = "Darwin" ]; then
          for f in "$WORK/pkg"/*.dylib "$WORK/pkg/ocnm"; do
            if [ -e "$f" ]; then codesign --force --sign - "$f"; fi
          done
        fi
        ;;
    esac
    ARCHIVE="$OUT/ocnm-$RID.tar.gz"
    tar -C "$WORK/pkg" -czf "$ARCHIVE" $(cd "$WORK/pkg" && ls)
    ;;
esac

echo "$ARCHIVE"
