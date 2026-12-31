#!/bin/sh
# Adds PKForge to the applications menu, from where this folder is now: ./install.sh, or ./install.sh --remove
set -eu
here=$(cd "$(dirname "$0")" && pwd)
menu=${XDG_DATA_HOME:-$HOME/.local/share}/applications
if [ "${1:-}" = --remove ]; then
  rm -f "$menu/pkforge.desktop"
  echo "Removed from the menu. Your files are still in $here."
  exit
fi
mkdir -p "$menu"
while IFS= read -r line; do
  case $line in
    Exec=*) printf 'Exec="%s/PKForge"\n' "$here" ;;
    Icon=*) printf 'Icon=%s/pkforge.png\n' "$here" ;;
    *) printf '%s\n' "$line" ;;
  esac
done < "$here/pkforge.desktop" > "$menu/pkforge.desktop"
echo "PKForge is in the applications menu. If you move this folder, run this again."
