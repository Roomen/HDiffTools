#!/bin/sh
set -eu

usage() {
    echo "Usage: $0 --version <version> [--output-root <directory>]"
}

script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
repo_root=$(CDPATH= cd -- "$script_dir/.." && pwd)
version=""
output_root="$repo_root/bin"

while [ "$#" -gt 0 ]; do
    case "$1" in
        --version)
            version="${2:-}"
            shift 2
            ;;
        --output-root)
            output_root="${2:-}"
            shift 2
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            usage
            exit 2
            ;;
    esac
done

if [ -z "$version" ]; then
    usage
    exit 2
fi

case "$version" in
    *[!0-9.]*|.*|*..*|*.)
        echo "Version must use a numeric form such as 2.0.1"
        exit 2
        ;;
esac

version_dir="$output_root/$version"

for runtime in win-x64 win-arm64; do
    publish_dir="$version_dir/$runtime"
    archive="$version_dir/HDiffTools_v${version}_${runtime}.zip"
    if [ -e "$publish_dir" ] || [ -e "$archive" ]; then
        echo "Runtime output already exists: $runtime under $version_dir"
        exit 1
    fi
done

for runtime in win-x64 win-arm64; do
    publish_dir="$version_dir/$runtime"
    archive="$version_dir/HDiffTools_v${version}_${runtime}.zip"

    mkdir -p "$publish_dir"
    dotnet publish "$repo_root/HDiffTools.App/HDiffTools.App.csproj" \
        -c Release \
        -r "$runtime" \
        --self-contained true \
        -p:Version="$version" \
        -p:PublishSingleFile=true \
        -p:DebugType=None \
        -p:DebugSymbols=false \
        -o "$publish_dir"

    find "$publish_dir" -maxdepth 1 -type f ! -name "HDiffTools.App.exe" -delete
    if [ ! -f "$publish_dir/HDiffTools.App.exe" ]; then
        echo "Publish did not produce HDiffTools.App.exe for $runtime"
        exit 1
    fi

    (cd "$publish_dir" && zip -q "$archive" HDiffTools.App.exe)
    echo "Created $archive"
done
