> This is the app that used by Unowhy Tools PE ISO

[Unowhy Tools PE website (French)](https://blog.sty1001.com/unowhy-tools-pe/)

[Download ISO](https://dl.sty1001.com/UT/UTPE/)

## Adaptive display fork

Based on upstream 6.0 at b68ea0e. The repository builds the WinForms launcher.
The separate 6.0 ISO supplies WinPE and the bundled utilities. Keep that image
private and use a local copy. The build never needs a USB device.

### Audit

The original 400×431 and 268×191 windows use font autoscaling, fixed control
coordinates and no working-area check. The shipped .NET 4 app has no explicit
DPI awareness. Windows can virtualize its dimensions, and the same pixel size
occupies very different fractions of two screens. The startup script runs
wpeinit, sets a French keyboard and launches the program from X:\UTPE.
It does not explicitly set a display mode.

Both windows now use system DPI awareness and scale once at opening. The
reference is 1366×768 at 96 DPI. The larger of the DPI and resolution factors
is capped by available width and height after allowing for window borders.
A single factor preserves proportions on wide and portrait displays.
This only affects the launcher and power menu. Reopen after changing display
settings. There is no live per-monitor DPI handling.

### Build on x86-64 Linux

Tested with Arch packages mono 6.12.0.206-3, libgdiplus 6.2-1,
wimlib 1.14.5-5, libfaketime 0.9.14-1, xorg-server-xvfb 26.1.0-4,
xorg-xauth, libarchive, Bash and GNU coreutils. Use the same tool versions
for binary comparisons. The build includes the original artwork and targets
.NET Framework 4. No compiler, test program or new runtime goes into WinPE.

```sh
./build.sh "/path/to/Unowhy Tools PE 6.0.iso"
sha256sum build/UTPE-adaptive.iso > build/first.sha256
./build.sh "/path/to/Unowhy Tools PE 6.0.iso"
sha256sum -c build/first.sha256
```

The script pins the input by SHA-256, compiles with deterministic Mono,
checks 80 layouts under Xvfb and updates image 1 with a fixed timestamp.
It verifies WIM resources and compares the embedded launcher to the build.
This WIM has no optional integrity table. The corresponding warning is expected.

Only the original contiguous BOOT.WIM extent is overwritten in the output
copy. Zero padding keeps its length unchanged in both ISO9660 and UDF.
The script stops if a future WIM is too large. Do not change the checksum
for another release without auditing the file extent and boot structure again.
The launcher receives fresh timestamps and normal attributes. The original
short filename and explicit Windows security descriptor are not carried over.
The startup script uses the full filename.

### Validation

The audited image is amd64 WinPE build 28000 with 22,652 files. Only the
launcher stream hash changed. The 637,079,552-byte output preserves all bytes
outside the WIM, including both El Torito entries and EFI files. This is a
structural check. Before release, boot a separate test device through Ventoy
in BIOS and UEFI modes, including Secure Boot on supported hardware.
Check the banner, captions, icons, keyboard navigation and Power → Cancel
at low resolution and high DPI. Exercise tool launches only in an isolated
test environment. Do not assume firmware acceptance from matching EFI files.
