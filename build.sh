#!/usr/bin/env bash
set -euo pipefail
base=$(realpath -e -- "${1:?Usage: ./build.sh ORIGINAL.iso}")
cd "$(dirname "$0")"
echo "8516bb090f9cef3548a80e4548b0aa847bc105bd2cccb8d7ad8218ae0297f9e1  $base" | sha256sum -c -
mkdir -p build
work=$(mktemp -d "$PWD/build/tmp.XXXXXXXX")
trap 'rm -rf -- "$work"' EXIT
exe='Unowhy Tools PE.exe'
cd 'Unowhy Tools PE'
resgen /useSourcePath Properties/Resources.resx "$work/Resources.resources"
args=(-sdk:4 -deterministic -optimize+ -r:System.Drawing -r:System.Windows.Forms -r:System.Data
      "-resource:$work/Resources.resources,Unowhy_Tools_PE.Properties.Resources.resources" *.cs Properties/*.cs)
mcs -target:winexe "-out:$work/$exe" "${args[@]}"
mcs -main:LayoutTest -out:"$work/test.exe" "${args[@]}" ../LayoutTest.cs
xvfb-run -a mono "$work/test.exe"
cd "$work"
# The pinned ISO has one contiguous BOOT.WIM shared by ISO9660 and UDF.
offset=$((8922 * 2048))
size=573846574
dd if="$base" of=boot.wim bs=1M skip="${offset}B" count="${size}B" status=none
faketime=${FAKETIME_LIB:-/usr/lib/faketime/libfaketime.so.1}
[[ -r "$faketime" ]] || { echo "Missing $faketime" >&2; exit 1; }
TZ=UTC FAKETIME='2026-10-06 00:00:00' LD_PRELOAD="$faketime" \
    wimlib-imagex update boot.wim 1 --rebuild --threads=1 --command="add \"$exe\" \"/UTPE/$exe\"" >/dev/null
if (( $(stat -c %s boot.wim) > size )); then echo 'WIM exceeds original extent' >&2; exit 1; fi
truncate -s "$size" boot.wim
wimlib-imagex verify boot.wim >/dev/null
wimlib-imagex extract boot.wim 1 "/UTPE/$exe" --to-stdout | cmp - "$exe"
cp -- "$base" output.iso
chmod u+w output.iso
dd if=boot.wim of=output.iso bs=1M seek="${offset}B" conv=notrunc status=none
bsdtar -xOf output.iso SOURCES/BOOT.WIM | cmp - boot.wim
mv -T output.iso ../UTPE-adaptive.iso
mv -T "$exe" "../$exe"
cd ..
sha256sum UTPE-adaptive.iso "$exe"
