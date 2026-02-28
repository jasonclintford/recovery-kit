# Windows Recovery, Repair & Troubleshooting Commands
## Comprehensive Reference

---

## 1. System File Repair (SFC)

### SFC /SCANNOW
- **Command:** `sfc /scannow`
- **What it does:** Scans all protected system files and replaces corrupted/missing files with cached copies from `%WinDir%\System32\dllcache` or the Windows component store (`WinSxS`).
- **Admin required:** Yes
- **Approx time:** 10-30 minutes
- **Prerequisites:** Windows Resource Protection must have access to the component store. If the component store itself is corrupt, run DISM repair first (see Section 2).
- **Notes:** Logs results to `%WinDir%\Logs\CBS\CBS.log`

### SFC /VERIFYONLY
- **Command:** `sfc /verifyonly`
- **What it does:** Scans system files for integrity violations but does NOT repair them. Useful for assessment before making changes.
- **Admin required:** Yes
- **Approx time:** 10-30 minutes
- **Prerequisites:** None

### SFC /SCANFILE
- **Command:** `sfc /scanfile=<filepath>`
- **Example:** `sfc /scanfile=C:\Windows\System32\kernel32.dll`
- **What it does:** Scans and repairs a single specific system file.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### SFC /VERIFYFILE
- **Command:** `sfc /verifyfile=<filepath>`
- **What it does:** Verifies integrity of a specific file without repairing.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### SFC Offline (from WinRE/WinPE)
- **Command:** `sfc /scannow /offbootdir=D:\ /offwindir=D:\Windows`
- **What it does:** Runs SFC against an offline Windows installation (e.g., from recovery environment). Drive letters may differ in WinRE.
- **Admin required:** Yes (WinRE runs as SYSTEM)
- **Approx time:** 15-45 minutes
- **Prerequisites:** Must be run from Windows Recovery Environment or a WinPE boot disk.

---

## 2. DISM (Deployment Image Servicing and Management)

### DISM CheckHealth
- **Command:** `DISM /Online /Cleanup-Image /CheckHealth`
- **What it does:** Quick check of the component store for corruption flags. Does not perform a full scan—just reads previously recorded status.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### DISM ScanHealth
- **Command:** `DISM /Online /Cleanup-Image /ScanHealth`
- **What it does:** Full scan of the component store (`WinSxS`) for corruption. More thorough than CheckHealth.
- **Admin required:** Yes
- **Approx time:** 5-20 minutes
- **Prerequisites:** None

### DISM RestoreHealth
- **Command:** `DISM /Online /Cleanup-Image /RestoreHealth`
- **What it does:** Scans and repairs the component store using Windows Update as the repair source.
- **Admin required:** Yes
- **Approx time:** 15-60 minutes (depends on internet speed and corruption extent)
- **Prerequisites:** Active internet connection (uses Windows Update). If WU is broken, use a local source (see below).

### DISM RestoreHealth with Local Source
- **Command:** `DISM /Online /Cleanup-Image /RestoreHealth /Source:WIM:E:\sources\install.wim:1 /LimitAccess`
- **What it does:** Repairs component store using a local Windows image (ISO/WIM) instead of Windows Update.
- **Admin required:** Yes
- **Approx time:** 15-45 minutes
- **Prerequisites:** A mounted Windows ISO or install.wim matching your Windows version/build. `:1` is the image index. `/LimitAccess` prevents falling back to WU.

### DISM RestoreHealth with ESD Source
- **Command:** `DISM /Online /Cleanup-Image /RestoreHealth /Source:ESD:C:\path\install.esd:1 /LimitAccess`
- **What it does:** Same as above but using a compressed ESD file (common in Windows 10/11 media).
- **Admin required:** Yes
- **Approx time:** 15-45 minutes
- **Prerequisites:** Valid install.esd file matching your OS version.

### DISM StartComponentCleanup
- **Command:** `DISM /Online /Cleanup-Image /StartComponentCleanup`
- **What it does:** Cleans up superseded component store versions. Frees disk space by removing old update files from WinSxS.
- **Admin required:** Yes
- **Approx time:** 5-30 minutes
- **Prerequisites:** None
- **Notes:** Permanent; cannot uninstall updates after cleanup.

### DISM StartComponentCleanup /ResetBase
- **Command:** `DISM /Online /Cleanup-Image /StartComponentCleanup /ResetBase`
- **What it does:** Aggressive cleanup—removes all superseded versions of every component. Maximizes disk space recovery.
- **Admin required:** Yes
- **Approx time:** 10-45 minutes
- **Prerequisites:** None
- **Notes:** Permanently removes ability to uninstall ALL previously installed updates.

### DISM AnalyzeComponentStore
- **Command:** `DISM /Online /Cleanup-Image /AnalyzeComponentStore`
- **What it does:** Reports component store size and whether cleanup is recommended.
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** None

### DISM Revert Pending Actions
- **Command:** `DISM /Image:C:\ /Cleanup-Image /RevertPendingActions`
- **What it does:** Reverts pending update operations that may be preventing boot. Must be run from WinRE.
- **Admin required:** Yes (SYSTEM in WinRE)
- **Approx time:** 5-15 minutes
- **Prerequisites:** Must run from WinRE/WinPE, not a live OS.
- **Notes:** Lifesaver when Windows is stuck in a boot loop due to failed updates.

### DISM Check Drivers
- **Command:** `DISM /Online /Get-Drivers /Format:Table`
- **What it does:** Lists all third-party drivers installed on the system.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### DISM Remove Driver (offline)
- **Command:** `DISM /Image:C:\ /Remove-Driver /Driver:oem42.inf`
- **What it does:** Removes a problematic third-party driver from an offline image. Useful when a driver causes BSOD/boot failure.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** WinRE/WinPE environment.

### DISM Enable/Disable Features
- **Command:** `DISM /Online /Enable-Feature /FeatureName:NetFx3 /All`
- **Command:** `DISM /Online /Disable-Feature /FeatureName:FeatureName`
- **What it does:** Enable or disable Windows optional features (e.g., .NET 3.5, Hyper-V, WSL).
- **Admin required:** Yes
- **Approx time:** 1-10 minutes
- **Prerequisites:** Feature source may require internet or install media.

### DISM List Features
- **Command:** `DISM /Online /Get-Features /Format:Table`
- **What it does:** Lists all Windows optional features and their state (Enabled/Disabled).
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

---

## 3. Disk Repair & File System

### CHKDSK (Read-Only Scan)
- **Command:** `chkdsk C:`
- **What it does:** Scans the file system and reports errors without fixing them.
- **Admin required:** Yes
- **Approx time:** 5-60+ minutes (depends on disk size/speed)
- **Prerequisites:** None

### CHKDSK /F (Fix Errors)
- **Command:** `chkdsk C: /f`
- **What it does:** Fixes file system errors (directory entries, allocation table, etc.).
- **Admin required:** Yes
- **Approx time:** 10-120+ minutes
- **Prerequisites:** Volume must be dismounted or scheduled for next reboot (for C: drive). Will prompt to schedule if volume is locked.

### CHKDSK /R (Locate Bad Sectors + Fix)
- **Command:** `chkdsk C: /r`
- **What it does:** Performs everything /F does plus scans for bad sectors and recovers readable data. Implies /F.
- **Admin required:** Yes
- **Approx time:** 1-8+ hours (HDDs). SSDs are much faster.
- **Prerequisites:** Same as /F. On SSDs, /R is less critical since bad sector recovery is handled by the controller.

### CHKDSK /B (NTFS only, re-evaluate bad clusters)
- **Command:** `chkdsk C: /b`
- **What it does:** Re-evaluates bad clusters on the volume. Clears the bad cluster list and rescans. Implies /R.
- **Admin required:** Yes
- **Approx time:** 1-8+ hours
- **Prerequisites:** NTFS volumes only.

### CHKDSK /SCAN (Online Scan)
- **Command:** `chkdsk C: /scan`
- **What it does:** Runs an online scan without taking the volume offline. Queues fixes for an offline repair pass.
- **Admin required:** Yes
- **Approx time:** 5-30 minutes
- **Prerequisites:** Windows 8+ / Server 2012+

### CHKDSK /SPOTFIX
- **Command:** `chkdsk C: /spotfix`
- **What it does:** Takes the volume offline briefly to fix issues found by /scan. Much faster than full /F.
- **Admin required:** Yes
- **Approx time:** Seconds to a few minutes
- **Prerequisites:** Run /scan first to queue fixes. Windows 8+.

### CHKDSK /PERF
- **Command:** `chkdsk C: /scan /perf`
- **What it does:** Runs scan at full speed using more system resources (bypasses I/O throttling).
- **Admin required:** Yes
- **Approx time:** Faster than standard /scan
- **Prerequisites:** Windows 8+

### Repair-Volume (PowerShell)
- **Command (Scan):** `Repair-Volume -DriveLetter C -Scan`
- **Command (Fix):** `Repair-Volume -DriveLetter C -OfflineScanAndFix`
- **Command (SpotFix):** `Repair-Volume -DriveLetter C -SpotFix`
- **What it does:** PowerShell equivalent of CHKDSK. Returns `NoErrorsFound` or `Errors Found`.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** PowerShell 3.0+

### FSUTIL Dirty Query
- **Command:** `fsutil dirty query C:`
- **What it does:** Checks if a volume's "dirty bit" is set (meaning CHKDSK will run at next boot).
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### FSUTIL Dirty Set
- **Command:** `fsutil dirty set C:`
- **What it does:** Forces the dirty bit, causing CHKDSK to run at next reboot.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Optimize-Volume (Defrag/TRIM)
- **Command (Defrag HDD):** `Optimize-Volume -DriveLetter C -Defrag -Verbose`
- **Command (TRIM SSD):** `Optimize-Volume -DriveLetter C -ReTrim -Verbose`
- **Command (Analyze):** `Optimize-Volume -DriveLetter C -Analyze -Verbose`
- **What it does:** Defragments HDDs or sends TRIM commands to SSDs.
- **Admin required:** Yes
- **Approx time:** Minutes to hours (HDD defrag). Seconds to minutes (SSD TRIM).
- **Prerequisites:** PowerShell

### DISKPART (Disk Partitioning)
- **Command:** `diskpart` (interactive)
- **Common sub-commands:**
  - `list disk` — List all disks
  - `list volume` — List all volumes
  - `select disk 0` — Select a disk
  - `clean` — Wipe partition table (**destructive**)
  - `create partition primary` — Create partition
  - `format fs=ntfs quick` — Quick format
  - `active` — Mark partition as active (MBR)
  - `assign letter=D` — Assign drive letter
- **What it does:** Low-level disk and partition management.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** Extreme caution; wrong disk selection = data loss.

---

## 4. Boot Repair

### BOOTREC /FIXMBR
- **Command:** `bootrec /fixmbr`
- **What it does:** Writes a new MBR (Master Boot Record) to the system partition without modifying the partition table.
- **Admin required:** Yes (WinRE/SYSTEM)
- **Approx time:** Instant
- **Prerequisites:** MBR/BIOS systems only. Run from WinRE command prompt. NOT for UEFI/GPT systems.

### BOOTREC /FIXBOOT
- **Command:** `bootrec /fixboot`
- **What it does:** Writes a new boot sector to the system partition.
- **Admin required:** Yes (WinRE)
- **Approx time:** Instant
- **Prerequisites:** Run from WinRE. On some Win10/11 builds, may return "Access is denied" — use bcdboot instead.

### BOOTREC /REBUILDBCD
- **Command:** `bootrec /rebuildbcd`
- **What it does:** Scans all disks for Windows installations and lets you add them to the BCD (Boot Configuration Data) store. Rebuilds the boot menu.
- **Admin required:** Yes (WinRE)
- **Approx time:** Under 1 minute
- **Prerequisites:** Run from WinRE.

### BOOTREC /SCANOS
- **Command:** `bootrec /scanos`
- **What it does:** Scans disks for Windows installations not currently in BCD. Reports findings without making changes.
- **Admin required:** Yes (WinRE)
- **Approx time:** Under 1 minute
- **Prerequisites:** Run from WinRE.

### BCDBOOT (Rebuild Boot Files)
- **Command:** `bcdboot C:\Windows /s S: /f UEFI`
- **What it does:** Copies boot files to the EFI System Partition and rebuilds the BCD store. Works for both UEFI and BIOS.
- **Admin required:** Yes (WinRE)
- **Approx time:** Under 1 minute
- **Prerequisites:** Run from WinRE. Use `/f UEFI` for UEFI, `/f BIOS` for legacy, `/f ALL` for both. `S:` is the EFI partition (assign letter via diskpart first).
- **Notes:** This is the preferred modern method for UEFI boot repair.

### BCDEDIT (BCD Editor)
- **Command (View config):** `bcdedit /enum all`
- **Command (Set timeout):** `bcdedit /timeout 10`
- **Command (Set default OS):** `bcdedit /default {identifier}`
- **Command (Set safeboot):** `bcdedit /set {default} safeboot minimal`
- **Command (Remove safeboot):** `bcdedit /deletevalue {default} safeboot`
- **Command (Enable legacy boot menu):** `bcdedit /set {default} bootmenupolicy legacy`
- **What it does:** Views and edits Boot Configuration Data entries.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Incorrect edits can prevent booting.

### Rebuild BCD from Scratch (Full Nuclear)
```cmd
:: Run from WinRE Command Prompt
bcdedit /export C:\BCD_Backup
bootrec /fixmbr
ren C:\Boot\BCD BCD.old
bootrec /rebuildbcd
```
- **What it does:** Exports current BCD, renames it, and rebuilds from scratch.
- **Admin required:** Yes (WinRE)
- **Notes:** Last resort for persistent boot issues.

### UEFI Full Boot Repair Sequence
```cmd
:: Run from WinRE Command Prompt
diskpart
  list vol                    (identify the EFI partition, usually FAT32 ~100-500MB)
  select vol <number>
  assign letter=S
  exit
bcdboot C:\Windows /s S: /f UEFI
```
- **What it does:** Assigns a letter to the hidden EFI partition and rebuilds UEFI boot files.
- **Admin required:** Yes (WinRE)
- **Approx time:** Under 2 minutes

---

## 5. Network Reset & Repair

### IP Configuration Release/Renew
- **Command:** `ipconfig /release && ipconfig /renew`
- **What it does:** Releases and renews DHCP-assigned IP address.
- **Admin required:** No (but elevated recommended)
- **Approx time:** 5-30 seconds
- **Prerequisites:** DHCP-configured interface.

### DNS Cache Flush
- **Command:** `ipconfig /flushdns`
- **What it does:** Purges the local DNS resolver cache. Fixes stale DNS entries.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** None

### DNS Registration Refresh
- **Command:** `ipconfig /registerdns`
- **What it does:** Refreshes all DHCP leases and re-registers DNS names with the DNS server.
- **Admin required:** Yes
- **Approx time:** A few seconds
- **Prerequisites:** Domain-joined or DDNS-enabled environment.

### Winsock Reset
- **Command:** `netsh winsock reset`
- **What it does:** Resets the Winsock catalog to a clean state. Fixes socket-level corruption caused by malware, broken LSPs, or bad network software.
- **Admin required:** Yes
- **Approx time:** Instant (requires reboot to take effect)
- **Prerequisites:** Reboot required. May remove some proxy/VPN software that installed LSPs.

### TCP/IP Stack Reset
- **Command:** `netsh int ip reset`
- **What it does:** Rewrites the TCP/IP-related registry keys. Effectively resets the entire IP stack to defaults.
- **Admin required:** Yes
- **Approx time:** Instant (requires reboot)
- **Prerequisites:** Reboot required. Resets all static IP configurations — will need to reconfigure.
- **Notes:** Optionally specify a log file: `netsh int ip reset C:\resetlog.txt`

### Reset IPv4/IPv6 Separately
- **Command:** `netsh int ipv4 reset`
- **Command:** `netsh int ipv6 reset`
- **What it does:** Resets IPv4 or IPv6 stack independently.
- **Admin required:** Yes
- **Approx time:** Instant (requires reboot)
- **Prerequisites:** Reboot required.

### Firewall Reset
- **Command:** `netsh advfirewall reset`
- **What it does:** Restores Windows Firewall to default policy. Removes all custom rules.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Will delete all custom firewall rules.

### Reset Network Adapters (Windows 10/11)
- **Command (PowerShell):** `Get-NetAdapter | Restart-NetAdapter`
- **What it does:** Restarts all network adapters (equivalent to disable/enable).
- **Admin required:** Yes
- **Approx time:** 5-15 seconds
- **Prerequisites:** PowerShell 3.0+

### Full Network Reset (Windows 10/11)
- **Command:** `netsh int ip reset && netsh winsock reset && ipconfig /flushdns && ipconfig /release && ipconfig /renew`
- **What it does:** Comprehensive network stack reset sequence.
- **Admin required:** Yes
- **Approx time:** Under 1 minute (requires reboot)
- **Prerequisites:** Reboot needed to complete. Will reset static IP settings.

### NetBIOS/NetBT Reset
- **Command:** `nbtstat -R`
- **What it does:** Purges the NetBIOS name cache and reloads the LMHOSTS file.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### ARP Cache Clear
- **Command:** `arp -d *`  or  `netsh interface ip delete arpcache`
- **What it does:** Clears the ARP table. Fixes issues with stale MAC-to-IP mappings.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Route Table Reset
- **Command:** `route -f`
- **What it does:** Clears the routing table of all gateway entries. Reboot restores default routes.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Will temporarily break routing until default gateway is re-learned.

### Network Diagnostics
- **Command:** `Test-NetConnection -ComputerName google.com -Port 443` (PowerShell)
- **Command:** `Test-NetConnection -ComputerName google.com -TraceRoute` (PowerShell)
- **Command:** `pathping 8.8.8.8` (CMD — combines ping + tracert with packet loss stats)
- **What it does:** Advanced connectivity testing.
- **Admin required:** No
- **Approx time:** Seconds to minutes (pathping takes ~5 min)
- **Prerequisites:** PowerShell for Test-NetConnection.

### Wi-Fi Report
- **Command:** `netsh wlan show wlanreport`
- **What it does:** Generates a detailed HTML report of Wi-Fi connection history and issues at `%ProgramData%\Microsoft\Windows\WlanReport\wlan-report-latest.html`.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Wi-Fi adapter present.

### DNS Client Service Restart
- **Command:** `Restart-Service -Name Dnscache -Force` (PowerShell)
- **What it does:** Restarts the DNS Client service to clear cached entries and reinitialize.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Note: The Dnscache service is a network-critical shared service; restarting may briefly interrupt name resolution.

### Set DNS Servers Manually
- **Command:** `netsh interface ip set dns "Ethernet" static 8.8.8.8 primary`
- **Command:** `netsh interface ip add dns "Ethernet" 8.8.4.4 index=2`
- **What it does:** Sets primary and secondary DNS servers.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Replace "Ethernet" with your adapter name.

### Reset DNS to DHCP
- **Command:** `netsh interface ip set dns "Ethernet" dhcp`
- **What it does:** Reverts DNS settings to DHCP-assigned.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

---

## 6. Windows Update Troubleshooting

### Windows Update Troubleshooter (Built-in)
- **Command:** `msdt.exe /id WindowsUpdateDiagnostic`
- **What it does:** Launches the built-in Windows Update troubleshooter wizard.
- **Admin required:** Yes (recommended)
- **Approx time:** 2-5 minutes
- **Prerequisites:** GUI access needed.

### Windows Update Troubleshooter (Win11+ / Settings)
- **Command:** `Get-TroubleshootingPack -Path C:\Windows\diagnostics\system\WindowsUpdate | Invoke-TroubleshootingPack -Unattended`
- **What it does:** Runs the Windows Update troubleshooter in unattended mode (no GUI).
- **Admin required:** Yes
- **Approx time:** 2-5 minutes
- **Prerequisites:** PowerShell

### Stop Windows Update Services
```cmd
net stop wuauserv
net stop cryptSvc
net stop bits
net stop msiserver
net stop appidsvc
```
- **What it does:** Stops all services involved in Windows Update. Required before clearing the update cache.
- **Admin required:** Yes
- **Approx time:** Under 1 minute

### Rename/Clear Windows Update Cache
```cmd
ren %systemroot%\SoftwareDistribution SoftwareDistribution.old
ren %systemroot%\System32\catroot2 catroot2.old
```
- **What it does:** Forces Windows to rebuild the update download cache and cryptographic catalog. Fixes corrupted update state.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Stop WU services first (see above).

### Restart Windows Update Services
```cmd
net start wuauserv
net start cryptSvc
net start bits
net start msiserver
net start appidsvc
```
- **What it does:** Restarts all update-related services after cache cleanup.
- **Admin required:** Yes
- **Approx time:** Under 1 minute

### Re-register Windows Update DLLs
```cmd
regsvr32.exe /s atl.dll
regsvr32.exe /s urlmon.dll
regsvr32.exe /s mshtml.dll
regsvr32.exe /s shdocvw.dll
regsvr32.exe /s browseui.dll
regsvr32.exe /s jscript.dll
regsvr32.exe /s vbscript.dll
regsvr32.exe /s scrrun.dll
regsvr32.exe /s msxml.dll
regsvr32.exe /s msxml3.dll
regsvr32.exe /s msxml6.dll
regsvr32.exe /s actxprxy.dll
regsvr32.exe /s softpub.dll
regsvr32.exe /s wintrust.dll
regsvr32.exe /s dssenh.dll
regsvr32.exe /s rsaenh.dll
regsvr32.exe /s gpkcsp.dll
regsvr32.exe /s sccbase.dll
regsvr32.exe /s slbcsp.dll
regsvr32.exe /s cryptdlg.dll
regsvr32.exe /s oleaut32.dll
regsvr32.exe /s ole32.dll
regsvr32.exe /s shell32.dll
regsvr32.exe /s initpki.dll
regsvr32.exe /s wuapi.dll
regsvr32.exe /s wuaueng.dll
regsvr32.exe /s wuaueng1.dll
regsvr32.exe /s wucltui.dll
regsvr32.exe /s wups.dll
regsvr32.exe /s wups2.dll
regsvr32.exe /s wuweb.dll
regsvr32.exe /s qmgr.dll
regsvr32.exe /s qmgrprxy.dll
regsvr32.exe /s wucltux.dll
regsvr32.exe /s muweb.dll
regsvr32.exe /s wuwebv.dll
```
- **What it does:** Re-registers all DLLs associated with Windows Update and BITS. Fixes registration corruption.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Some DLLs may not exist on all Windows versions; errors can be ignored.

### BITS Reset
- **Command:** `bitsadmin /reset /allusers`
- **What it does:** Cancels all BITS (Background Intelligent Transfer Service) transfer jobs for all users. Clears stuck downloads.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Force Windows Update Check
- **Command:** `UsoClient StartScan` (Win10/11)
- **Command:** `wuauclt /detectnow` (older, less reliable on Win10+)
- **Command:** `UsoClient StartDownload` (force download)
- **Command:** `UsoClient StartInstall` (force install)
- **What it does:** Triggers Windows Update operations.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** WU services must be running.

### Windows Update Log (Win10/11)
- **Command:** `Get-WindowsUpdateLog` (PowerShell)
- **What it does:** Converts the binary ETW-based Windows Update log into a readable WindowsUpdate.log on the Desktop.
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** PowerShell, Win10+. The old `%WinDir%\WindowsUpdate.log` text file doesn't exist on Win10+.

### View Installed Updates
- **Command:** `wmic qfe list brief /format:table`
- **Command (PS):** `Get-HotFix | Sort-Object InstalledOn -Descending`
- **What it does:** Lists all installed Windows updates/hotfixes.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** None

### Uninstall Specific Update
- **Command:** `wusa /uninstall /kb:5001234 /quiet /norestart`
- **Command (DISM):** `DISM /Online /Remove-Package /PackageName:Package_for_KB5001234~31bf3856ad364e35~amd64~~10.0.1.0`
- **What it does:** Uninstalls a specific Windows Update by KB number.
- **Admin required:** Yes
- **Approx time:** 1-10 minutes
- **Prerequisites:** Update must be uninstallable. Some security updates cannot be removed.

---

## 7. Windows Component Store Repair

### Rebuild Component Store (combined SFC + DISM)
```cmd
DISM /Online /Cleanup-Image /RestoreHealth
sfc /scannow
```
- **What it does:** The gold-standard repair sequence. DISM repairs the component store first, then SFC uses the repaired store to fix system files.
- **Admin required:** Yes
- **Approx time:** 30-90 minutes total
- **Prerequisites:** Internet access for DISM (or local source).
- **Notes:** Always run DISM before SFC. If SFC still finds errors after this, run the sequence again.

### Reset Windows Store (UWP/Microsoft Store)
- **Command:** `wsreset.exe`
- **What it does:** Clears the Microsoft Store cache and restarts the Store app.
- **Admin required:** No
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### Re-register All UWP Apps
- **Command (PowerShell):** `Get-AppxPackage -AllUsers | ForEach-Object { Add-AppxPackage -Register "$($_.InstallLocation)\AppxManifest.xml" -DisableDevelopmentMode -ErrorAction SilentlyContinue }`
- **What it does:** Re-registers all UWP/Store apps for all users. Fixes broken Start menu items, missing apps, or apps that won't launch.
- **Admin required:** Yes
- **Approx time:** 2-10 minutes
- **Prerequisites:** PowerShell. Some errors are expected and harmless (provisioned packages, system apps).

### Re-register Single UWP App
- **Command (PowerShell):** `Get-AppxPackage *WindowsCalculator* | ForEach-Object { Add-AppxPackage -Register "$($_.InstallLocation)\AppxManifest.xml" -DisableDevelopmentMode }`
- **What it does:** Re-registers a single app. Replace `WindowsCalculator` with the app name.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** PowerShell

### Re-register Windows Shell Experience
- **Command:** `Get-AppxPackage Microsoft.Windows.ShellExperienceHost | ForEach-Object { Add-AppxPackage -Register "$($_.InstallLocation)\AppxManifest.xml" -DisableDevelopmentMode }`
- **What it does:** Fixes taskbar/Start menu rendering issues.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** PowerShell

### Reset Start Menu Layout
- **Command (PowerShell):**
```powershell
# Win10
Remove-Item "HKCU:\Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\Cache\DefaultAccount\*$start.tilegrid*" -Recurse -Force -ErrorAction SilentlyContinue
Get-Process Explorer | Stop-Process -Force
```
- **What it does:** Resets the Start Menu tile layout to defaults.
- **Admin required:** No (user-level)
- **Approx time:** Instant (Explorer restarts)
- **Prerequisites:** Windows 10. Win11 layout is stored differently.

---

## 8. Windows Service Repair

### Reset Critical Services to Default Start Type
```cmd
sc config wuauserv start= auto
sc config bits start= delayed-auto
sc config cryptsvc start= auto
sc config TrustedInstaller start= demand
sc config msiserver start= demand
sc config Winmgmt start= auto
sc config WinDefend start= auto
sc config Spooler start= auto
sc config Dnscache start= auto
sc config Dhcp start= auto
sc config NlaSvc start= auto
sc config LanmanWorkstation start= auto
sc config LanmanServer start= auto
sc config EventLog start= auto
sc config Schedule start= auto
```
- **What it does:** Resets commonly broken services to their correct default startup type.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Note the space after `start=` — it is required by `sc config` syntax.

### Query Service Status
- **Command:** `sc query <servicename>`
- **Command:** `sc queryex type=service state=all`
- **Command (PS):** `Get-Service | Where-Object { $_.Status -eq 'Stopped' -and $_.StartType -eq 'Automatic' }`
- **What it does:** The PowerShell version lists automatic services that aren't running — useful for identifying failed services.
- **Admin required:** No (for query)
- **Approx time:** Instant
- **Prerequisites:** None

### Repair WMI Repository
- **Command (verify):** `winmgmt /verifyrepository`
- **Command (salvage):** `winmgmt /salvagerepository`
- **Command (reset):** `winmgmt /resetrepository`
- **What it does:**
  - `/verifyrepository` — Checks WMI repository for consistency.
  - `/salvagerepository` — Attempts to recover a corrupted WMI repository by merging with backup.
  - `/resetrepository` — Rebuilds WMI repository from scratch (nuclear option; loses custom WMI providers).
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** Stop `winmgmt` service first for salvage/reset: `net stop winmgmt /y`

### Re-register Performance Counters
- **Command:** `lodctr /R`
- **Command:** `winmgmt /resyncperf`
- **What it does:** Rebuilds performance counter registry values from current extensible counter INI files, then resyncs WMI perf counters.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Run from elevated prompt. Fixes "performance counter missing" errors.

### Windows Installer Repair
- **Command:** `msiexec /unregister && msiexec /regserver`
- **What it does:** Re-registers the Windows Installer service.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Task Scheduler Repair
- **Command:** `schtasks /query /fo LIST /v > C:\schtasks_output.txt`
- **What it does:** Exports all scheduled tasks. Useful for identifying corrupted tasks.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None
- **Notes:** Corrupted tasks in `C:\Windows\System32\Tasks` can be manually deleted if identified.

---

## 9. Registry Repair

### Registry Backup (Manual)
- **Command:** `reg export HKLM\SOFTWARE C:\backup\software.reg`
- **Command:** `reg export HKLM\SYSTEM C:\backup\system.reg`
- **Command:** `reg export HKCU C:\backup\hkcu.reg`
- **What it does:** Exports registry hives to .reg files for backup.
- **Admin required:** Yes (for HKLM)
- **Approx time:** 1-5 minutes per hive
- **Prerequisites:** Target directory must exist.

### Registry Restore
- **Command:** `reg import C:\backup\software.reg`
- **What it does:** Imports/restores registry keys from a .reg file.
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** Valid .reg file.

### System Hive Backup (Binary, full fidelity)
- **Command:** `reg save HKLM\SYSTEM C:\backup\system.hiv`
- **Command:** `reg save HKLM\SOFTWARE C:\backup\software.hiv`
- **What it does:** Saves full binary copy of a registry hive. More reliable than .reg export for disaster recovery.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Target path must exist.

### Restore Registry Hive from RegBack (WinRE)
```cmd
:: Run from WinRE. Drive letters may differ.
:: Check if backups exist first
dir C:\Windows\System32\config\RegBack

:: Backup current hives
copy C:\Windows\System32\config\SYSTEM C:\Windows\System32\config\SYSTEM.bak
copy C:\Windows\System32\config\SOFTWARE C:\Windows\System32\config\SOFTWARE.bak
copy C:\Windows\System32\config\DEFAULT C:\Windows\System32\config\DEFAULT.bak
copy C:\Windows\System32\config\SAM C:\Windows\System32\config\SAM.bak
copy C:\Windows\System32\config\SECURITY C:\Windows\System32\config\SECURITY.bak

:: Restore from RegBack
copy C:\Windows\System32\config\RegBack\SYSTEM C:\Windows\System32\config\SYSTEM
copy C:\Windows\System32\config\RegBack\SOFTWARE C:\Windows\System32\config\SOFTWARE
copy C:\Windows\System32\config\RegBack\DEFAULT C:\Windows\System32\config\DEFAULT
copy C:\Windows\System32\config\RegBack\SAM C:\Windows\System32\config\SAM
copy C:\Windows\System32\config\RegBack\SECURITY C:\Windows\System32\config\SECURITY
```
- **What it does:** Restores registry hives from the automatic backup folder.
- **Admin required:** Yes (WinRE/SYSTEM)
- **Approx time:** Under 2 minutes
- **Prerequisites:** RegBack must contain valid backups. **IMPORTANT:** Starting with Windows 10 1803+, RegBack folder is empty by default. You must enable backups first via the registry key below.
- **Enable RegBack backups:**
  ```
  reg add "HKLM\System\CurrentControlSet\Control\Session Manager\Configuration Manager" /v EnablePeriodicBackup /t REG_DWORD /d 1 /f
  ```

### Repair Broken File Associations
- **Command:** `assoc .exe=exefile`
- **Command:** `ftype exefile="%1" %*`
- **What it does:** Fixes the .exe file association. When .exe files won't launch (common malware symptom), this restores the default association.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** If cmd.exe itself won't open, boot to Safe Mode.

### Reset All File Associations (PowerShell)
- **Command:** `DISM /Online /Remove-DefaultAppAssociations`
- **What it does:** Removes all custom default app associations, reverting to Windows defaults.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

---

## 10. Driver Verification & Repair

### Driver Verifier (Identify Buggy Drivers)
- **Command (enable standard):** `verifier /standard /all`
- **Command (enable for specific driver):** `verifier /standard /driver driver1.sys driver2.sys`
- **Command (query):** `verifier /query`
- **Command (reset/disable):** `verifier /reset`
- **What it does:** Enables kernel-mode driver verification. Stress-tests drivers and catches bad behavior. If a driver is buggy, it will trigger a BSOD with details identifying the offending driver.
- **Admin required:** Yes
- **Approx time:** Ongoing (runs until disabled). Reboot required to start.
- **Prerequisites:** CAUTION: Can cause boot loops if a driver fails verification. Always know how to boot to Safe Mode first. Use targeted `/driver` mode rather than `/all` in production.

### List All Drivers
- **Command:** `driverquery /v /fo table`
- **Command:** `driverquery /si` (signed driver info)
- **Command (PS):** `Get-WindowsDriver -Online -All | Format-Table`
- **What it does:** Lists all installed drivers with details like status, type, and link date.
- **Admin required:** Yes (for /si and PS)
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### PnPUtil (Driver Package Manager)
- **Command (list):** `pnputil /enum-drivers`
- **Command (delete driver):** `pnputil /delete-driver oem42.inf /force`
- **Command (add driver):** `pnputil /add-driver C:\path\driver.inf /install`
- **Command (export all drivers):** `pnputil /export-driver * C:\DriversBackup`
- **What it does:** Manages the driver store. Can add, remove, and export driver packages.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None
- **Notes:** `/export-driver *` is excellent for backing up all third-party drivers before a clean install.

### Scan for Hardware Changes
- **Command:** `pnputil /scan-devices`
- **Command (legacy):** `devcon rescan` (requires Windows SDK devcon.exe)
- **What it does:** Forces Windows to re-detect all Plug and Play hardware and reinstall drivers.
- **Admin required:** Yes
- **Approx time:** 5-30 seconds
- **Prerequisites:** None

### Disable/Enable Device
- **Command:** `pnputil /disable-device "DEVICE_INSTANCE_ID"`
- **Command:** `pnputil /enable-device "DEVICE_INSTANCE_ID"`
- **What it does:** Disables or enables a specific device.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Get instance IDs from `pnputil /enum-devices`

### Signature Verification
- **Command:** `sigverif` (GUI tool)
- **Command (PS):** `Get-AuthenticodeSignature C:\Windows\System32\drivers\*.sys | Where-Object { $_.Status -ne 'Valid' } | Format-Table Path, Status`
- **What it does:** Identifies unsigned or tampered driver files.
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** None

---

## 11. System Restore

### List Restore Points (PowerShell)
- **Command:** `Get-ComputerRestorePoint`
- **What it does:** Lists all available System Restore points with sequence numbers and descriptions.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** System Restore must be enabled.

### Create Restore Point (PowerShell)
- **Command:** `Checkpoint-Computer -Description "Before Recovery Kit" -RestorePointType MODIFY_SETTINGS`
- **What it does:** Creates a new System Restore point.
- **Admin required:** Yes
- **Approx time:** 1-5 minutes
- **Prerequisites:** System Restore must be enabled. Win10/11 limits to one restore point per 24 hours by default (configurable via registry).

### Invoke System Restore (GUI from CMD)
- **Command:** `rstrui.exe`
- **What it does:** Opens the System Restore wizard GUI.
- **Admin required:** Yes
- **Approx time:** 10-30 minutes (for the restore itself)
- **Prerequisites:** System Restore must be enabled with available restore points.

### Enable/Configure System Restore (PowerShell)
- **Command (enable):** `Enable-ComputerRestore -Drive "C:\"`
- **Command (disable):** `Disable-ComputerRestore -Drive "C:\"`
- **Command (set max size):** `vssadmin resize shadowstorage /for=C: /on=C: /maxsize=10%`
- **What it does:** Enables/disables System Restore and configures shadow storage size.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Delete All Restore Points
- **Command:** `vssadmin delete shadows /for=C: /all /quiet`
- **What it does:** Deletes all shadow copies (restore points) to free disk space.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Irreversible.

### List Shadow Copies
- **Command:** `vssadmin list shadows`
- **What it does:** Lists all Volume Shadow Copy snapshots on all volumes.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### System Restore from WinRE
- Enter WinRE > Troubleshoot > Advanced Options > System Restore
- Or from WinRE command prompt: `rstrui.exe`
- **What it does:** Restores Windows to a previous restore point when the OS won't boot.
- **Prerequisites:** Requires available restore points.

---

## 12. Performance, Cleanup & Maintenance

### Disk Cleanup (Command Line)
- **Command:** `cleanmgr /d C:`
- **Command (preset):** `cleanmgr /sageset:1` (configure preset), then `cleanmgr /sagerun:1` (run preset)
- **Command (automated):** `cleanmgr /d C: /verylowdisk`
- **What it does:** Cleans temporary files, Windows Update cache, thumbnails, etc.
- **Admin required:** Yes (for system files)
- **Approx time:** 1-15 minutes
- **Prerequisites:** None

### Storage Sense (Windows 10/11)
- **Command (PS):** Launch Settings > System > Storage > Storage Sense
- **What it does:** Automated cleanup system. Can be configured via registry/Group Policy.
- **Admin required:** No (user setting)
- **Approx time:** Varies
- **Prerequisites:** Windows 10 1703+

### Clear Temp Files (Manual)
```cmd
del /q/f/s %TEMP%\*
del /q/f/s C:\Windows\Temp\*
del /q/f/s C:\Windows\Prefetch\*
```
- **What it does:** Manually clears user temp, system temp, and prefetch directories.
- **Admin required:** Yes (for system dirs)
- **Approx time:** Under 1 minute
- **Prerequisites:** Some files may be locked; errors are normal and harmless.

### Clear Windows Update Cache
```cmd
net stop wuauserv
del /q/f/s %systemroot%\SoftwareDistribution\Download\*
net start wuauserv
```
- **What it does:** Clears downloaded update files. Forces re-download.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Requires internet to re-download needed updates.

### Clear Thumbnail Cache
- **Command:** `del /f /s /q %LocalAppData%\Microsoft\Windows\Explorer\thumbcache_*.db`
- **What it does:** Clears thumbnail cache. Fixes corrupt or blank thumbnails in Explorer.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** Close Explorer first for best results.

### Clear Icon Cache
```cmd
ie4uinit.exe -show
taskkill /IM explorer.exe /F
del /A /Q "%LocalAppData%\IconCache.db"
del /A /F /Q "%LocalAppData%\Microsoft\Windows\Explorer\iconcache*"
start explorer.exe
```
- **What it does:** Rebuilds the Windows icon cache. Fixes blank/wrong icons.
- **Admin required:** No
- **Approx time:** Under 1 minute
- **Prerequisites:** Explorer will restart.

### Clear Font Cache
```cmd
net stop FontCache
del /f /s /q %WinDir%\ServiceProfiles\LocalService\AppData\Local\FontCache\*
del /f /s /q %WinDir%\System32\FNTCACHE.DAT
net start FontCache
```
- **What it does:** Rebuilds the font cache. Fixes garbled or missing font rendering.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### Power Efficiency Report
- **Command:** `powercfg /energy /output C:\energy-report.html`
- **What it does:** Runs a 60-second trace and generates an HTML energy efficiency report. Identifies power policy issues, USB devices preventing sleep, etc.
- **Admin required:** Yes
- **Approx time:** ~60 seconds
- **Prerequisites:** None

### Battery Report (Laptops)
- **Command:** `powercfg /batteryreport /output C:\battery-report.html`
- **What it does:** Generates detailed battery health report including capacity history, usage, and cycle count.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Device with battery.

### Sleep/Hibernate Diagnostics
- **Command:** `powercfg /sleepstudy /output C:\sleep-report.html`
- **Command:** `powercfg /devicequery wake_armed` (list devices that can wake PC)
- **Command:** `powercfg /lastwake` (what woke the PC last)
- **Command:** `powercfg /waketimers` (active wake timers)
- **Command:** `powercfg /requests` (what's blocking sleep)
- **What it does:** Diagnoses sleep, wake, and power issues.
- **Admin required:** Yes
- **Approx time:** Instant (except sleepstudy which generates a report)
- **Prerequisites:** Connected Standby support for sleepstudy.

### Rebuild Search Index
- **Command (PS):**
```powershell
Stop-Service WSearch -Force
Remove-Item "$env:ProgramData\Microsoft\Search\Data\Applications\Windows\Windows.edb" -Force
Start-Service WSearch
```
- **What it does:** Deletes the Windows Search index database and forces a full rebuild. Fixes search issues.
- **Admin required:** Yes
- **Approx time:** Index rebuild takes hours in the background
- **Prerequisites:** None. Search results will be incomplete until rebuild finishes.

### Reset Windows Search (Official Script)
- **Command (PowerShell):** `Get-AppxPackage -Name Microsoft.Windows.Search | ForEach-Object { Add-AppxPackage -Register "$($_.InstallLocation)\AppxManifest.xml" -DisableDevelopmentMode }`
- **What it does:** Re-registers the Windows Search app component.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Windows 10/11

### Reliability Monitor (GUI)
- **Command:** `perfmon /rel`
- **What it does:** Opens Reliability Monitor showing a timeline of system crashes, errors, and changes.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** GUI access.

### Resource Monitor
- **Command:** `resmon`
- **What it does:** Opens Resource Monitor for real-time CPU, memory, disk, and network monitoring per process.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** GUI

### System Information
- **Command:** `systeminfo`
- **Command (filtered):** `systeminfo | findstr /B /C:"OS" /C:"System" /C:"Hotfix" /C:"Network"`
- **What it does:** Displays detailed system configuration including OS version, hardware, hotfixes, network config, and boot time.
- **Admin required:** No
- **Approx time:** 5-30 seconds
- **Prerequisites:** None

---

## 13. Memory Diagnostics

### Windows Memory Diagnostic
- **Command:** `mdsched.exe`
- **What it does:** Schedules a memory diagnostic test that runs at next reboot. Tests RAM for errors.
- **Admin required:** Yes
- **Approx time:** 10-60+ minutes (runs at reboot)
- **Prerequisites:** Requires reboot. Results appear in Event Viewer under System log (source: MemoryDiagnostics-Results).

### Check Memory Diagnostic Results
- **Command (PS):** `Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='MemoryDiagnostics-Results'} | Select-Object -First 1 | Format-List`
- **What it does:** Retrieves the most recent memory diagnostic results.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Must have run mdsched previously.

---

## 14. Event Log & Diagnostics

### Export System Event Log
- **Command:** `wevtutil epl System C:\Logs\System.evtx`
- **Command:** `wevtutil epl Application C:\Logs\Application.evtx`
- **What it does:** Exports event logs to .evtx files.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Target directory must exist.

### Query Recent Errors
- **Command (PS):** `Get-WinEvent -FilterHashtable @{LogName='System'; Level=2; StartTime=(Get-Date).AddDays(-7)} | Format-Table TimeCreated, Id, Message -Wrap`
- **What it does:** Lists all Error-level events from the System log in the past 7 days.
- **Admin required:** Yes
- **Approx time:** 1-5 seconds
- **Prerequisites:** PowerShell

### Query BSOD Events
- **Command (PS):** `Get-WinEvent -FilterHashtable @{LogName='System'; ProviderName='Microsoft-Windows-WER-SystemErrorReporting'} | Format-List`
- **What it does:** Lists Blue Screen of Death (bugcheck) events.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** PowerShell

### Clear Event Logs
- **Command:** `wevtutil cl System`
- **Command:** `wevtutil cl Application`
- **Command (all logs):** `for /F "tokens=*" %1 in ('wevtutil.exe el') DO wevtutil.exe cl "%1"` (CMD)
- **What it does:** Clears event logs. The loop version clears ALL event logs.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Export logs first if needed.

### Generate System Diagnostic Report
- **Command:** `perfmon /report`
- **What it does:** Runs a 60-second data collection and generates a comprehensive system diagnostic report including CPU, disk, network, and memory analysis.
- **Admin required:** Yes
- **Approx time:** ~60 seconds collection + report generation
- **Prerequisites:** GUI for viewing the report.

---

## 15. Group Policy Repair

### Force Group Policy Update
- **Command:** `gpupdate /force`
- **What it does:** Reapplies all Group Policy settings (computer + user) immediately.
- **Admin required:** Yes (for computer policies)
- **Approx time:** 5-30 seconds
- **Prerequisites:** None

### Generate GP Results Report
- **Command:** `gpresult /h C:\gp-report.html`
- **What it does:** Generates an HTML report of all applied Group Policies. Essential for diagnosing policy conflicts.
- **Admin required:** Yes (for computer section)
- **Approx time:** 5-15 seconds
- **Prerequisites:** None

### Reset Local Group Policy
```cmd
rd /s /q "%WinDir%\System32\GroupPolicyUsers"
rd /s /q "%WinDir%\System32\GroupPolicy"
gpupdate /force
```
- **What it does:** Deletes all local Group Policy settings and forces reapplication. Resets to defaults.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** Domain GPOs will still apply on domain-joined machines.

---

## 16. Safe Mode & Recovery Access

### Boot to Safe Mode (from running Windows)
- **Command:** `bcdedit /set {default} safeboot minimal`
- **Command (with networking):** `bcdedit /set {default} safeboot network`
- **Revert:** `bcdedit /deletevalue {default} safeboot`
- **What it does:** Configures next boot to enter Safe Mode. REMEMBER to revert after troubleshooting.
- **Admin required:** Yes
- **Approx time:** Instant (takes effect on next reboot)
- **Prerequisites:** Must revert manually or Windows will boot to Safe Mode forever.

### Boot to Advanced Startup (WinRE)
- **Command:** `shutdown /r /o /t 0`
- **Command (PS):** `Start-Process shutdown -ArgumentList '/r', '/o', '/t', '0'`
- **What it does:** Reboots directly into the Advanced Startup Options (WinRE) menu.
- **Admin required:** Yes
- **Approx time:** Instant (reboots immediately)
- **Prerequisites:** None

### Enable Legacy Boot Menu (F8)
- **Command:** `bcdedit /set {default} bootmenupolicy legacy`
- **Revert:** `bcdedit /set {default} bootmenupolicy standard`
- **What it does:** Re-enables the classic F8 boot menu (Safe Mode, Last Known Good, etc.) that was removed in Windows 10.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Enable Boot Log
- **Command:** `bcdedit /set {default} bootlog yes`
- **What it does:** Enables boot logging to `%WinDir%\ntbtlog.txt`. Lists all drivers loaded/not loaded during boot.
- **Admin required:** Yes
- **Approx time:** Takes effect on next boot
- **Prerequisites:** Revert with `bcdedit /set {default} bootlog no`

---

## 17. Windows Activation & Licensing

### Check Activation Status
- **Command:** `slmgr /xpr`
- **Command (detailed):** `slmgr /dlv`
- **What it does:** Shows Windows activation status, license type, remaining rearm count, etc.
- **Admin required:** No (/xpr), Yes (/dlv)
- **Approx time:** Instant
- **Prerequisites:** None (GUI popup)

### Re-arm Activation Timer
- **Command:** `slmgr /rearm`
- **What it does:** Resets the activation grace period. Useful for evaluation/testing.
- **Admin required:** Yes
- **Approx time:** Instant (requires reboot)
- **Prerequisites:** Limited to 3 rearms.

### Force Re-Activation
- **Command:** `slmgr /ato`
- **What it does:** Forces Windows to attempt online activation immediately.
- **Admin required:** Yes
- **Approx time:** 5-30 seconds
- **Prerequisites:** Internet connection for online activation.

---

## 18. Malware/Security Related

### Windows Defender Quick Scan (CMD)
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -Scan -ScanType 1`
- **What it does:** Runs a quick malware scan.
- **Admin required:** Yes
- **Approx time:** 5-15 minutes
- **Prerequisites:** Windows Defender must be enabled.

### Windows Defender Full Scan
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -Scan -ScanType 2`
- **What it does:** Runs a full system malware scan.
- **Admin required:** Yes
- **Approx time:** 1-4+ hours
- **Prerequisites:** Windows Defender must be enabled.

### Windows Defender Offline Scan
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3`
- **What it does:** Schedules a Windows Defender Offline scan (reboots into WinPE to scan for rootkits).
- **Admin required:** Yes
- **Approx time:** 15-30 minutes
- **Prerequisites:** Will reboot the system.

### Update Defender Definitions
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -SignatureUpdate`
- **What it does:** Forces an immediate signature/definition update.
- **Admin required:** Yes
- **Approx time:** 30 seconds - 2 minutes
- **Prerequisites:** Internet access.

### Remove Defender Definitions (Rollback)
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -RemoveDefinitions -All`
- **What it does:** Rolls back to default/built-in definitions. Useful when a bad definition causes false positives.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None. Run a SignatureUpdate after to get latest.

### Scan Specific Path
- **Command:** `"%ProgramFiles%\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File "C:\Suspect\Path"`
- **What it does:** Scans a specific file or directory.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** None

### PowerShell Defender Commands
- **Command:** `Get-MpComputerStatus` (status overview)
- **Command:** `Get-MpThreatDetection` (recent detections)
- **Command:** `Start-MpScan -ScanType QuickScan`
- **Command:** `Update-MpSignature`
- **What it does:** PowerShell cmdlets for managing Windows Defender.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** Defender PowerShell module (included in Win10/11).

### Cipher (Wipe Free Space)
- **Command:** `cipher /w:C:\`
- **What it does:** Overwrites free disk space with random data. Prevents recovery of deleted files. Does NOT touch active files.
- **Admin required:** Yes
- **Approx time:** Long (depends on free space)
- **Prerequisites:** None. Safe for normal use but takes time.

---

## 19. In-Place Upgrade Repair (Nuclear Option)

### In-Place Upgrade (Repair Install)
```
1. Download the Windows Media Creation Tool from Microsoft
2. Run: setup.exe /Auto Upgrade /Quiet /ShowOOBE None /Compat IgnoreWarning /MigrateDrivers all /DynamicUpdate Disable /Telemetry Disable
```
- **What it does:** Reinstalls Windows over itself, keeping all files, apps, and settings. Fixes deep system corruption that SFC/DISM cannot repair.
- **Admin required:** Yes
- **Approx time:** 45-90 minutes
- **Prerequisites:** Matching or newer Windows ISO. Must be run from within running Windows (not WinRE). Ensure adequate disk space (~20GB free).
- **Notes:** This is the most powerful repair method short of a clean install. It rebuilds ALL system files and the component store while preserving user data and installed programs.

### Fresh Start / Reset This PC
- **Command:** `systemreset -cleanpc` (Remove everything, keep Windows)
- **Command:** `systemreset -factoryreset` (Factory reset)
- **What it does:** Resets Windows to factory state. `-cleanpc` keeps personal files; `-factoryreset` removes everything.
- **Admin required:** Yes
- **Approx time:** 30-90 minutes
- **Prerequisites:** Cannot be run from WinRE command prompt for `-cleanpc`. Use the GUI: Settings > System > Recovery.

---

## 20. Miscellaneous Useful Commands

### Restart Explorer
- **Command:** `taskkill /IM explorer.exe /F && start explorer.exe`
- **What it does:** Restarts Windows Explorer. Fixes taskbar freezes, Start menu issues, and UI glitches.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** None

### Re-register All COM/DLL Objects
- **Command (PS):** `Get-ChildItem C:\Windows\System32\*.dll | ForEach-Object { regsvr32.exe /s $_.FullName }`
- **What it does:** Re-registers all DLLs in System32. Shotgun approach — many will fail (non-COM DLLs), which is fine.
- **Admin required:** Yes
- **Approx time:** 5-15 minutes
- **Prerequisites:** Not recommended unless you know what you're doing. Can cause issues if applied indiscriminately.

### Reset Permissions on System Directories
- **Command:** `icacls C:\Windows /reset /t /c /q`
- **What it does:** Resets all file permissions under C:\Windows to their inherited defaults.
- **Admin required:** Yes
- **Approx time:** 10-30+ minutes
- **Prerequisites:** **EXTREME CAUTION** — can break the system if applied incorrectly. Only use when permissions are confirmed corrupt. Consider targeting specific subdirectories instead.

### Take Ownership (Recovery)
- **Command:** `takeown /f "C:\path\to\file" /r /d y`
- **Command:** `icacls "C:\path\to\file" /grant administrators:F /t`
- **What it does:** Takes ownership and grants full control. Useful when files are locked by TrustedInstaller or corrupted ACLs.
- **Admin required:** Yes
- **Approx time:** Varies
- **Prerequisites:** Use sparingly; altering system file ownership can weaken security.

### Clear Print Spooler Queue
```cmd
net stop spooler
del /q/f/s %systemroot%\System32\spool\PRINTERS\*
net start spooler
```
- **What it does:** Clears stuck print jobs and restarts the spooler service.
- **Admin required:** Yes
- **Approx time:** Under 1 minute
- **Prerequisites:** None

### Reset TCP/IP Auto-Tuning
- **Command:** `netsh int tcp set global autotuninglevel=normal`
- **Command (disable):** `netsh int tcp set global autotuninglevel=disabled`
- **What it does:** Resets or disables TCP Window Auto-Tuning. Can fix slow network transfer issues, especially behind old routers/firewalls.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** None

### Rebuild MBR on External/Data Disks
- **Command (from DiskPart):**
```
diskpart
select disk <number>
clean
create partition primary
format fs=ntfs quick
assign
active
exit
```
- **What it does:** Recreates partition table and filesystem. **DESTROYS ALL DATA** on the disk.
- **Admin required:** Yes
- **Approx time:** Under 5 minutes
- **Prerequisites:** Triple-check disk number. Data loss is permanent.

### WMIC System Health Queries
- **Command:** `wmic diskdrive get status` (disk SMART status)
- **Command:** `wmic cpu get loadpercentage` (CPU load)
- **Command:** `wmic os get lastbootuptime` (last boot time)
- **Command:** `wmic memorychip get capacity,speed,manufacturer` (RAM info)
- **What it does:** Quick system health checks via WMI.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** WMIC is deprecated in Win11 but still functional. Use PowerShell `Get-CimInstance` equivalents going forward.

### PowerShell CIM Equivalents (Modern)
- **Command:** `Get-CimInstance Win32_DiskDrive | Select-Object Model, Status, Size`
- **Command:** `Get-CimInstance Win32_OperatingSystem | Select-Object LastBootUpTime`
- **Command:** `Get-CimInstance Win32_PhysicalMemory | Select-Object Manufacturer, Capacity, Speed`
- **What it does:** Modern equivalents of WMIC queries.
- **Admin required:** No
- **Approx time:** Instant
- **Prerequisites:** PowerShell 3.0+

### Credential Manager Reset
- **Command:** `rundll32.exe keymgr.dll, KRShowKeyMgr`
- **Command (PS):** `cmdkey /list` (list stored credentials)
- **Command:** `cmdkey /delete:targetname` (delete specific credential)
- **What it does:** Manages stored Windows credentials. Fixes authentication issues with network shares, RDP, etc.
- **Admin required:** No (user-level credentials)
- **Approx time:** Instant
- **Prerequisites:** None

### Flush DNS + Reset Hosts File
```cmd
ipconfig /flushdns
:: Reset hosts file to default
echo # Copyright (c) 1993-2009 Microsoft Corp. > %WinDir%\System32\drivers\etc\hosts
echo # > >> %WinDir%\System32\drivers\etc\hosts
echo # This is a sample HOSTS file. >> %WinDir%\System32\drivers\etc\hosts
echo 127.0.0.1       localhost >> %WinDir%\System32\drivers\etc\hosts
echo ::1             localhost >> %WinDir%\System32\drivers\etc\hosts
```
- **What it does:** Flushes DNS and resets the hosts file to defaults. Fixes issues caused by malware-modified hosts files.
- **Admin required:** Yes
- **Approx time:** Instant
- **Prerequisites:** Backup existing hosts file if it has intentional customizations.

---

## Quick Reference: Recommended Repair Sequence

When faced with general Windows corruption, run these in order:

```
Step 1: DISM /Online /Cleanup-Image /RestoreHealth
Step 2: sfc /scannow
Step 3: chkdsk C: /scan
Step 4: Reboot
Step 5: If issues persist, run the in-place upgrade repair
```

For network issues:
```
Step 1: ipconfig /flushdns
Step 2: ipconfig /release && ipconfig /renew
Step 3: netsh winsock reset
Step 4: netsh int ip reset
Step 5: Reboot
```

For boot issues (from WinRE):
```
Step 1: bootrec /rebuildbcd
Step 2: bcdboot C:\Windows /s S: /f UEFI
Step 3: sfc /scannow /offbootdir=C:\ /offwindir=C:\Windows
Step 4: DISM /Image:C:\ /Cleanup-Image /RestoreHealth
```
