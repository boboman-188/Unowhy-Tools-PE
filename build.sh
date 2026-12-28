#!/usr/bin/env bash
set -euo pipefail
base=$(realpath -e -- "${1:?Usage: ./build.sh ORIGINAL.iso}")
cd "$(dirname "$0")"
echo "8516bb090f9cef3548a80e4548b0aa847bc105bd2cccb8d7ad8218ae0297f9e1  $base" | sha256sum -c -
mkdir -p build
work=$(mktemp -d "$PWD/build/tmp.XXXXXXXX")
trap 'rm -rf -- "$work"' EXIT
exe='Unowhy Tools PE.exe'
mkdir "$work/Input"
while read -r id hash url; do
    cab="build/$id.cab"
    if [[ ! -f $cab ]]; then
        curl --fail --location --proto '=https' --retry 2 "$url" -o "$work/$id.cab"
        echo "$hash  $work/$id.cab" | sha256sum -c -
        mv "$work/$id.cab" "$cab"
    fi
    echo "$hash  $cab" | sha256sum -c -
    bsdtar -xf "$cab" -C "$work/Input" '*_GPIO2_*' '*_I2C_*' '*_gpio2_*' '*_i2c_*'
done <input-drivers.lock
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
wimlib-imagex extract boot.wim 1 /Windows/System32/startnet.cmd --to-stdout |
    sed '/^@echo off\r$/a mode con cols=80 lines=25 >nul 2>\&1\r
         /^wpeinit\r$/a pnputil /add-driver X:\\UTPE\\Input\\*.inf /install >X:\\input.log 2>\&1\r\npnputil /scan-devices >>X:\\input.log 2>\&1\r' >startnet.cmd
grep -q 'pnputil /add-driver' startnet.cmd
TZ=UTC FAKETIME='2026-10-06 00:00:00' LD_PRELOAD="$faketime" \
    wimlib-imagex update boot.wim 1 --rebuild --threads=1 >/dev/null <<COMMANDS
add "$exe" "/UTPE/$exe"
add Input /UTPE/Input
add startnet.cmd /Windows/System32/startnet.cmd
COMMANDS
if (( $(stat -c %s boot.wim) > size )); then echo 'WIM exceeds original extent' >&2; exit 1; fi
truncate -s "$size" boot.wim
wimlib-imagex verify boot.wim >/dev/null
wimlib-imagex extract boot.wim 1 "/UTPE/$exe" --to-stdout | cmp - "$exe"
wimlib-imagex extract boot.wim 1 /Windows/System32/startnet.cmd --to-stdout | cmp - startnet.cmd
wimlib-imagex extract boot.wim 1 /UTPE/Input --dest-dir=check --no-acls >/dev/null
diff -r Input check/Input
cp -- "$base" output.iso
chmod u+w output.iso
dd if=boot.wim of=output.iso bs=1M seek="${offset}B" conv=notrunc status=none
bsdtar -xOf output.iso SOURCES/BOOT.WIM | cmp - boot.wim
mv -T output.iso ../UTPE-compat.iso
mv -T "$exe" "../$exe"
cd ..
sha256sum UTPE-compat.iso "$exe"
