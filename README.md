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

### Compatibility build

After WinPE initialization, the launcher queries the single active display
for its preferred mode. It falls back to the first preferred EDID timing
when the display API is unavailable and monitor records agree. It ranks
driver-listed modes by native resolution, aspect ratio, pixel count and
refresh rate. Without a preferred mode, it favors the largest available
resolution that keeps both dimensions at least as large as the current ones.

The launcher tests each candidate before switching. It checks the resulting
resolution and requests the previous mode if that check fails. The change
lasts for this WinPE session. There is no confirmation dialog or timed reset.
Hold Shift as the launcher starts to skip switching. Multiple screens retain
their current configuration. Firmware may expose only one mode, and the
first startup console appears before display detection runs.

The startup console uses 80 columns and 25 lines. Low-resolution sessions
request smaller fonts for new consoles in the temporary WinPE profile.

F6 shrinks the launcher and power menu, F7 enlarges them and F8 restores
automatic sizing. Both windows use the original design coordinates for each
zoom level. Changes last for this session. Tab and Shift+Tab move between
buttons. Space activates the selected button.

After wpeinit, PnPUtil stages Intel GPIO and I²C packages in WinPE and installs
matching drivers according to Windows ranking. It then rescans devices.
The packages cover Tiger Lake, Alder Lake, Alder Lake N, Meteor Lake,
Lunar Lake and Panther Lake. Existing AMD and legacy drivers remain.
If input fails, use the keyboard to open Command Prompt and inspect
`type X:\input.log` and `pnputil /enum-devices /problem` before restarting.
No driver is installed into the laptop's offline Windows partition.

### Build on x86-64 Linux

Tested with Arch packages mono 6.12.0.206-3, libgdiplus 6.2-1,
wimlib 1.14.5-5, libfaketime 0.9.14-1, xorg-server-xvfb 26.1.0-4,
xorg-xauth, libarchive, curl, GNU sed, Bash and GNU coreutils. Use the same tool versions
for binary comparisons. The build includes the original artwork and targets
.NET Framework 4. No compiler, test program or new runtime goes into WinPE.

```sh
./build.sh "/path/to/Unowhy Tools PE 6.0.iso"
sha256sum build/UTPE-auto.iso > build/auto.sha256
./build.sh "/path/to/Unowhy Tools PE 6.0.iso"
sha256sum -c build/auto.sha256
```

On first use the script downloads six CABs from Microsoft Update Catalog.
It verifies the SHA-256 values in input-drivers.lock and extracts only GPIO
and I²C packages including their catalogs. Keep CABs and generated images
local. Later builds can run offline with the verified files in build/.

The script pins the input by SHA-256, compiles with deterministic Mono,
checks 270 layouts under Xvfb and updates image 1 with a fixed timestamp.
It verifies WIM resources and compares the embedded launcher to the build.
This WIM has no optional integrity table. The corresponding warning is expected.

Only the original contiguous BOOT.WIM extent is overwritten in the output
copy. Zero padding keeps its length unchanged in both ISO9660 and UDF.
The script stops if a future WIM is too large. Do not change the checksum
for another release without auditing the file extent and boot structure again.
The launcher and startup script receive fresh timestamps and normal attributes. The original
short names and explicit Windows security descriptors are not carried over.
The startup script uses the full filename.

### Validation

The audited image is amd64 WinPE build 28000 with 22,652 files. The build adds 36 driver files and changes only the launcher and startnet.cmd among existing files. The 637,079,552-byte output preserves all bytes
outside the WIM, including both El Torito entries and EFI files. This is a
structural check. Before release, boot a separate test device through Ventoy
in BIOS and UEFI modes, including Secure Boot on supported hardware.
Check the banner, captions, icons, keyboard navigation and Power → Cancel
at low resolution and high DPI. Exercise tool launches only in an isolated
test environment. Do not assume firmware acceptance from matching EFI files.
