#!/bin/bash
# Build script for System.Windows.Forms with SDL3 backend for .NET Core
# This script builds the WinForms assembly as a standalone DLL

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
OUTPUT_DIR="${SCRIPT_DIR}/bin/Release/net10.0"

echo "========================================"
echo "Building System.Windows.Forms with SDL3"
echo "========================================"

# Check for dotnet
if ! command -v dotnet &> /dev/null; then
    echo "Error: dotnet CLI not found. Please install .NET SDK 10.0 or later."
    exit 1
fi

# Build the project (MSBuild will automatically compile .resx files)
echo ""
echo "Building..."
cd "$SCRIPT_DIR"
dotnet build System.Windows.Forms.SDL3.csproj -c Release

echo ""
echo "========================================"
echo "Build complete!"
echo "========================================"
echo ""
echo "Output files:"
ls -la "$OUTPUT_DIR"/*.dll 2>/dev/null || echo "  (check bin/Release/net10.0/)"
echo ""
echo "Embedded resources:"
echo "  ✓ Cursor files (NWSE, NESW, SplitterNS, SplitterWE, DnD*)"
echo "  ✓ Icons and images"
echo ""
echo "To use the SDL3 backend, set the environment variable:"
echo "  export MONO_MWF_USE_SDL3=1"
echo ""
echo "Make sure SDL3 is available in your library path."
