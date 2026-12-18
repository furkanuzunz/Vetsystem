#!/bin/zsh
set -eu
cd "${0:A:h}"

if [[ -x "${DOTNET_ROOT:-$HOME/.dotnet}/dotnet" ]]; then
  MCP_DEMO_DOTNET="${DOTNET_ROOT:-$HOME/.dotnet}/dotnet"
elif command -v dotnet >/dev/null 2>&1; then
  MCP_DEMO_DOTNET="$(command -v dotnet)"
else
  print -r -- ".NET 10 SDK bulunamadı. Önce mevcut .NET kurulumunu kontrol edin."
  exit 1
fi

# Derleme çıktıları MVC projesinin kaynak taramasına ve Git'e karışmaz.
MCP_DEMO_WORK="$(mktemp -d "${TMPDIR:-/tmp/}vetsystem-mcpdemo.XXXXXX")"
trap 'rm -rf -- "$MCP_DEMO_WORK"' EXIT
if ! "$MCP_DEMO_DOTNET" build McpDemo.csproj --property:McpDemoBuildRoot="$MCP_DEMO_WORK" \
    --nologo --verbosity quiet >"$MCP_DEMO_WORK/build.log" 2>&1; then
  print -r -- "Sunum istemcisi derlenemedi. .NET 10 SDK ve NuGet bağlantısını kontrol edin."
  print -r -- "Ayrıntılı kontrol komutları bu klasördeki README.md dosyasındadır."
  exit 1
fi

"$MCP_DEMO_DOTNET" "$MCP_DEMO_WORK/bin/Debug/net10.0/McpDemo.dll"
