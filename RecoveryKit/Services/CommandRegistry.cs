using RecoveryKit.Models;

namespace RecoveryKit.Services;

/// <summary>
/// Defines all recovery commands organized by category.
/// </summary>
public static class CommandRegistry
{
    public static List<CommandCategory> GetAllCategories()
    {
        return new List<CommandCategory>
        {
            SystemFiles(),
            DiskRepair(),
            Network(),
            WindowsUpdate(),
            Services(),
            BootRepair(),
            CleanupPerformance(),
            Security()
        };
    }

    public static List<RecoveryCommand> GetDefaultChainCommands()
    {
        return new List<RecoveryCommand>
        {
            Cmd("DISM CheckHealth", "Quick check for component store corruption (no repair).",
                "DISM.exe", "/Online /Cleanup-Image /CheckHealth", RiskLevel.Safe, 30),
            Cmd("DISM ScanHealth", "Deep scan of the component store for corruption.",
                "DISM.exe", "/Online /Cleanup-Image /ScanHealth", RiskLevel.Safe, 600),
            Cmd("DISM RestoreHealth", "Repair component store corruption using Windows Update.",
                "DISM.exe", "/Online /Cleanup-Image /RestoreHealth", RiskLevel.Moderate, 900),
            Cmd("SFC /scannow", "Scan and repair protected system files.",
                "sfc.exe", "/scannow", RiskLevel.Moderate, 600),
            Cmd("CHKDSK /scan", "Online scan of the system drive for filesystem errors.",
                "chkdsk.exe", "C: /scan", RiskLevel.Safe, 300),
            Cmd("Flush DNS Cache", "Clear the DNS resolver cache.",
                "ipconfig.exe", "/flushdns", RiskLevel.Safe, 5),
            Cmd("Reset Winsock", "Reset the Winsock catalog to a clean state.",
                "netsh.exe", "winsock reset", RiskLevel.Moderate, 10, requiresRestart: true),
            Cmd("Reset TCP/IP Stack", "Reset the TCP/IP stack to default settings.",
                "netsh.exe", "int ip reset", RiskLevel.Moderate, 10, requiresRestart: true),
            Ps("Clear Windows Update Cache", "Stop WU services, clear cache, restart services.",
                "Stop-Service -Name wuauserv,cryptSvc,bits,msiserver -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:SystemRoot\\SoftwareDistribution\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:SystemRoot\\System32\\catroot2\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Start-Service -Name wuauserv,cryptSvc,bits,msiserver",
                RiskLevel.Moderate, 30),
            Ps("Clear Temp Files", "Remove temporary files from system and user temp folders.",
                "Remove-Item -Path \"$env:TEMP\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:SystemRoot\\Temp\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Write-Host 'Temp files cleared.'",
                RiskLevel.Safe, 30),
            Ps("Rebuild Icon Cache", "Delete and rebuild the Windows icon cache.",
                "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:LOCALAPPDATA\\IconCache.db\" -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:LOCALAPPDATA\\Microsoft\\Windows\\Explorer\\iconcache_*\" -Force -ErrorAction SilentlyContinue; " +
                "Start-Process explorer.exe; Write-Host 'Icon cache rebuilt.'",
                RiskLevel.Safe, 15),
        };
    }

    private static CommandCategory SystemFiles() => new()
    {
        Name = "System Files",
        Description = "Scan and repair Windows system files and the component store",
        IconChar = "🛡",
        Commands = new List<RecoveryCommand>
        {
            Cmd("SFC /scannow", "Scan all protected system files and repair any corrupted ones using cached copies.",
                "sfc.exe", "/scannow", RiskLevel.Moderate, 600),
            Cmd("SFC /verifyonly", "Scan system files for integrity violations without repairing (read-only check).",
                "sfc.exe", "/verifyonly", RiskLevel.Safe, 600),
            Cmd("DISM CheckHealth", "Quick check if the component store has been flagged as corrupted.",
                "DISM.exe", "/Online /Cleanup-Image /CheckHealth", RiskLevel.Safe, 30),
            Cmd("DISM ScanHealth", "Deep scan of the component store to detect corruption.",
                "DISM.exe", "/Online /Cleanup-Image /ScanHealth", RiskLevel.Safe, 600),
            Cmd("DISM RestoreHealth", "Repair component store corruption by downloading fixes from Windows Update.",
                "DISM.exe", "/Online /Cleanup-Image /RestoreHealth", RiskLevel.Moderate, 900),
            Cmd("DISM StartComponentCleanup", "Clean up superseded components to reduce WinSxS folder size.",
                "DISM.exe", "/Online /Cleanup-Image /StartComponentCleanup", RiskLevel.Moderate, 300),
            Cmd("DISM RevertPendingActions", "Revert pending servicing operations that may be causing boot failures.",
                "DISM.exe", "/Online /Cleanup-Image /RevertPendingActions", RiskLevel.High, 120, requiresRestart: true),
        }
    };

    private static CommandCategory DiskRepair() => new()
    {
        Name = "Disk Repair",
        Description = "Check and repair disk filesystem errors and optimize drives",
        IconChar = "💾",
        Commands = new List<RecoveryCommand>
        {
            Cmd("CHKDSK /scan", "Online scan of C: drive for filesystem errors (no downtime).",
                "chkdsk.exe", "C: /scan", RiskLevel.Safe, 300),
            Cmd("CHKDSK /f", "Fix filesystem errors on C: (requires restart to lock volume).",
                "chkdsk.exe", "C: /f", RiskLevel.High, 600, requiresRestart: true),
            Cmd("CHKDSK /r", "Locate bad sectors and recover readable data (requires restart, can take hours).",
                "chkdsk.exe", "C: /r", RiskLevel.High, 3600, requiresRestart: true),
            Ps("Repair-Volume (C:)", "PowerShell-based volume repair scan.",
                "Repair-Volume -DriveLetter C -Scan | Out-String | Write-Host",
                RiskLevel.Safe, 300),
            Ps("Optimize-Volume (C:)", "Defragment HDD or send TRIM to SSD.",
                "Optimize-Volume -DriveLetter C -Verbose | Out-String | Write-Host",
                RiskLevel.Safe, 600),
            Ps("Disk Space Report", "Show disk usage summary for all volumes.",
                "Get-Volume | Where-Object { $_.DriveLetter } | Format-Table DriveLetter, FileSystemLabel, @{N='Size(GB)';E={[math]::Round($_.Size/1GB,2)}}, @{N='Free(GB)';E={[math]::Round($_.SizeRemaining/1GB,2)}}, HealthStatus -AutoSize | Out-String | Write-Host",
                RiskLevel.Safe, 10),
        }
    };

    private static CommandCategory Network() => new()
    {
        Name = "Network",
        Description = "Reset and repair network configuration, DNS, and TCP/IP stack",
        IconChar = "🌐",
        Commands = new List<RecoveryCommand>
        {
            Cmd("Release & Renew IP", "Release and renew DHCP IP address on all adapters.",
                "cmd.exe", "/c \"ipconfig /release && ipconfig /renew\"", RiskLevel.Safe, 15),
            Cmd("Flush DNS Cache", "Clear the DNS resolver cache to fix stale DNS entries.",
                "ipconfig.exe", "/flushdns", RiskLevel.Safe, 5),
            Cmd("Reset Winsock Catalog", "Reset the Winsock catalog to clean state. Fixes corrupted network sockets.",
                "netsh.exe", "winsock reset", RiskLevel.Moderate, 10, requiresRestart: true),
            Cmd("Reset TCP/IP Stack", "Reset the entire TCP/IP stack to its default configuration.",
                "netsh.exe", "int ip reset", RiskLevel.Moderate, 10, requiresRestart: true),
            Cmd("Reset Firewall", "Reset Windows Firewall to its default policy.",
                "netsh.exe", "advfirewall reset", RiskLevel.Moderate, 10),
            Cmd("Flush ARP Cache", "Clear the ARP (Address Resolution Protocol) table.",
                "netsh.exe", "interface ip delete arpcache", RiskLevel.Safe, 5),
            Cmd("Flush Route Table", "Remove all user-added routes from the routing table.",
                "cmd.exe", "/c \"route /f\"", RiskLevel.Moderate, 5),
            Ps("Network Adapter Reset", "Disable and re-enable all network adapters.",
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | ForEach-Object { " +
                "Write-Host \"Resetting $($_.Name)...\"; Disable-NetAdapter -Name $_.Name -Confirm:$false; " +
                "Start-Sleep -Seconds 2; Enable-NetAdapter -Name $_.Name -Confirm:$false }; " +
                "Write-Host 'All adapters reset.'",
                RiskLevel.Moderate, 30),
            Ps("Network Diagnostics", "Show IP configuration, DNS servers, and connection test results.",
                "Write-Host '=== IP Configuration ==='; ipconfig /all | Write-Host; " +
                "Write-Host ''; Write-Host '=== DNS Test ==='; " +
                "Resolve-DnsName google.com -ErrorAction SilentlyContinue | Format-Table | Out-String | Write-Host; " +
                "Write-Host '=== Connectivity Test ==='; " +
                "Test-NetConnection -ComputerName google.com -Port 443 | Format-List | Out-String | Write-Host",
                RiskLevel.Safe, 20),
        }
    };

    private static CommandCategory WindowsUpdate() => new()
    {
        Name = "Windows Update",
        Description = "Fix Windows Update issues by resetting services and caches",
        IconChar = "🔄",
        Commands = new List<RecoveryCommand>
        {
            Ps("Stop WU Services", "Stop Windows Update, BITS, Cryptographic, and MSI services.",
                "Stop-Service -Name wuauserv,cryptSvc,bits,msiserver -Force -ErrorAction SilentlyContinue; " +
                "'wuauserv','cryptSvc','bits','msiserver' | ForEach-Object { " +
                "Write-Host \"$_ : $((Get-Service $_).Status)\" }",
                RiskLevel.Safe, 15),
            Ps("Clear Update Cache", "Delete SoftwareDistribution and catroot2 folders.",
                "Remove-Item -Path \"$env:SystemRoot\\SoftwareDistribution\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:SystemRoot\\System32\\catroot2\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Write-Host 'Update cache cleared.'",
                RiskLevel.Moderate, 20),
            Ps("Start WU Services", "Restart Windows Update, BITS, Cryptographic, and MSI services.",
                "Start-Service -Name wuauserv,cryptSvc,bits,msiserver; " +
                "'wuauserv','cryptSvc','bits','msiserver' | ForEach-Object { " +
                "Write-Host \"$_ : $((Get-Service $_).Status)\" }",
                RiskLevel.Safe, 15),
            Ps("Full WU Reset", "Complete Windows Update reset: stop services, clear caches, re-register DLLs, restart services.",
                "Write-Host 'Stopping services...'; " +
                "Stop-Service -Name wuauserv,cryptSvc,bits,msiserver -Force -ErrorAction SilentlyContinue; " +
                "Write-Host 'Clearing caches...'; " +
                "Remove-Item \"$env:SystemRoot\\SoftwareDistribution\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item \"$env:SystemRoot\\System32\\catroot2\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Write-Host 'Re-registering DLLs...'; " +
                "@('atl.dll','urlmon.dll','mshtml.dll','shdocvw.dll','browseui.dll','jscript.dll','vbscript.dll'," +
                "'scrrun.dll','msxml.dll','msxml3.dll','msxml6.dll','actxprxy.dll','softpub.dll','wintrust.dll'," +
                "'dssenh.dll','rsaenh.dll','gpkcsp.dll','sccbase.dll','slbcsp.dll','cryptdlg.dll','oleaut32.dll'," +
                "'ole32.dll','shell32.dll','initpki.dll','wuapi.dll','wuaueng.dll','wuaueng1.dll','wucltui.dll'," +
                "'wups.dll','wups2.dll','wuweb.dll','qmgr.dll','qmgrprxy.dll','wucltux.dll','muweb.dll'," +
                "'wuwebv.dll') | ForEach-Object { regsvr32.exe /s $_ }; " +
                "Write-Host 'Resetting Winsock...'; netsh winsock reset | Out-Null; " +
                "Write-Host 'Starting services...'; " +
                "Start-Service -Name wuauserv,cryptSvc,bits,msiserver; " +
                "Write-Host 'Windows Update reset complete.'",
                RiskLevel.Moderate, 60),
            Ps("Generate WU Log", "Generate a readable Windows Update log file on the desktop.",
                "Get-WindowsUpdateLog -LogPath \"$env:USERPROFILE\\Desktop\\WindowsUpdate.log\" -ErrorAction SilentlyContinue; " +
                "Write-Host \"Log saved to $env:USERPROFILE\\Desktop\\WindowsUpdate.log\"",
                RiskLevel.Safe, 60),
            Cmd("Reset BITS", "Reset the Background Intelligent Transfer Service.",
                "cmd.exe", "/c \"bitsadmin /reset /allusers\"", RiskLevel.Moderate, 10),
        }
    };

    private static CommandCategory Services() => new()
    {
        Name = "Services",
        Description = "Repair Windows services, WMI, and system components",
        IconChar = "⚙",
        Commands = new List<RecoveryCommand>
        {
            Ps("Repair WMI Repository", "Verify and repair the WMI repository if corrupted.",
                "Write-Host 'Verifying WMI repository...'; " +
                "$result = winmgmt /verifyrepository; Write-Host $result; " +
                "if ($result -notmatch 'consistent') { " +
                "Write-Host 'Repository inconsistent, attempting repair...'; " +
                "winmgmt /salvagerepository; Write-Host 'Salvage complete.' } " +
                "else { Write-Host 'WMI repository is healthy.' }",
                RiskLevel.Moderate, 60),
            Ps("Rebuild Performance Counters", "Rebuild all performance counter libraries from scratch.",
                "Write-Host 'Rebuilding performance counters...'; " +
                "& lodctr /r 2>&1 | Write-Host; " +
                "Write-Host 'Resyncing...'; " +
                "& winmgmt /resyncperf 2>&1 | Write-Host; " +
                "Write-Host 'Performance counters rebuilt.'",
                RiskLevel.Moderate, 30),
            Ps("Reset Windows Installer", "Re-register the Windows Installer service.",
                "Write-Host 'Re-registering MSI...'; " +
                "msiexec /unregister 2>&1 | Write-Host; Start-Sleep -Seconds 2; " +
                "msiexec /regserver 2>&1 | Write-Host; " +
                "Write-Host 'Windows Installer re-registered.'",
                RiskLevel.Moderate, 15),
            Ps("Reset Print Spooler", "Clear the print queue and restart the Print Spooler service.",
                "Stop-Service -Name spooler -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item -Path \"$env:SystemRoot\\System32\\spool\\PRINTERS\\*\" -Force -ErrorAction SilentlyContinue; " +
                "Start-Service -Name spooler; Write-Host 'Print Spooler reset.'",
                RiskLevel.Moderate, 10),
            Ps("Re-register UWP Apps", "Re-register all built-in UWP/Store apps (fixes missing Start Menu items).",
                "Get-AppxPackage -AllUsers | ForEach-Object { " +
                "Write-Host \"Re-registering $($_.Name)...\"; " +
                "Add-AppxPackage -DisableDevelopmentMode -Register \"$($_.InstallLocation)\\AppXManifest.xml\" -ErrorAction SilentlyContinue " +
                "}; Write-Host 'UWP app re-registration complete.'",
                RiskLevel.Moderate, 120),
            Ps("Reset Windows Store Cache", "Clear the Windows Store cache.",
                "& wsreset.exe; Write-Host 'Windows Store cache reset.'",
                RiskLevel.Safe, 15),
            Ps("List Failed Services", "Show all services that are set to auto-start but are not running.",
                "Get-Service | Where-Object { $_.StartType -eq 'Automatic' -and $_.Status -ne 'Running' } | " +
                "Format-Table Name, DisplayName, Status -AutoSize | Out-String | Write-Host",
                RiskLevel.Safe, 10),
        }
    };

    private static CommandCategory BootRepair() => new()
    {
        Name = "Boot Repair",
        Description = "Repair boot configuration, MBR, and boot files",
        IconChar = "🔧",
        Commands = new List<RecoveryCommand>
        {
            Cmd("bootrec /fixmbr", "Write a new Master Boot Record to the system partition.",
                "bootrec.exe", "/fixmbr", RiskLevel.High, 10),
            Cmd("bootrec /fixboot", "Write a new boot sector to the system partition.",
                "bootrec.exe", "/fixboot", RiskLevel.High, 10),
            Cmd("bootrec /rebuildbcd", "Scan all disks for Windows installations and rebuild the BCD store.",
                "bootrec.exe", "/rebuildbcd", RiskLevel.High, 30),
            Cmd("bcdboot Repair", "Copy boot files to the EFI system partition from the Windows directory.",
                "bcdboot.exe", "C:\\Windows /s C: /f ALL", RiskLevel.High, 15),
            Ps("Enable Safe Mode (Next Boot)", "Set Windows to boot into Safe Mode on next restart.",
                "bcdedit /set {current} safeboot minimal; " +
                "Write-Host 'Safe Mode enabled for next boot. Restart to enter Safe Mode.'; " +
                "Write-Host 'Run the Disable Safe Mode command after troubleshooting.'",
                RiskLevel.High, 5, requiresRestart: true),
            Ps("Disable Safe Mode", "Remove the Safe Mode boot flag so Windows boots normally.",
                "bcdedit /deletevalue {current} safeboot; " +
                "Write-Host 'Safe Mode flag removed. Next boot will be normal.'",
                RiskLevel.Moderate, 5),
            Ps("Enable Boot Log", "Enable boot logging to ntbtlog.txt for next restart.",
                "bcdedit /set {current} bootlog Yes; " +
                "Write-Host 'Boot logging enabled. Log will be at C:\\Windows\\ntbtlog.txt after restart.'",
                RiskLevel.Safe, 5),
            Ps("Enable Legacy F8 Boot Menu", "Re-enable the legacy F8 boot options menu.",
                "bcdedit /set {default} bootmenupolicy legacy; " +
                "Write-Host 'Legacy F8 boot menu enabled.'",
                RiskLevel.Safe, 5),
        }
    };

    private static CommandCategory CleanupPerformance() => new()
    {
        Name = "Cleanup",
        Description = "Clean up temporary files, rebuild caches, and optimize performance",
        IconChar = "🧹",
        Commands = new List<RecoveryCommand>
        {
            Ps("Clear Temp Files", "Remove temporary files from user and system temp directories.",
                "Write-Host 'Clearing user temp...'; " +
                "$u = (Get-ChildItem \"$env:TEMP\" -Recurse -ErrorAction SilentlyContinue | Measure-Object).Count; " +
                "Remove-Item \"$env:TEMP\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Write-Host 'Clearing system temp...'; " +
                "$s = (Get-ChildItem \"$env:SystemRoot\\Temp\" -Recurse -ErrorAction SilentlyContinue | Measure-Object).Count; " +
                "Remove-Item \"$env:SystemRoot\\Temp\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Write-Host \"Removed ~$($u + $s) temp items.\"",
                RiskLevel.Safe, 30),
            Ps("Rebuild Icon Cache", "Delete and rebuild the Windows icon cache database.",
                "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; Start-Sleep -Seconds 2; " +
                "Remove-Item \"$env:LOCALAPPDATA\\IconCache.db\" -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item \"$env:LOCALAPPDATA\\Microsoft\\Windows\\Explorer\\iconcache_*\" -Force -ErrorAction SilentlyContinue; " +
                "Start-Process explorer.exe; Write-Host 'Icon cache rebuilt. Explorer restarted.'",
                RiskLevel.Safe, 15),
            Ps("Rebuild Font Cache", "Delete and rebuild the Windows font cache.",
                "Stop-Service -Name FontCache -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item \"$env:SystemRoot\\ServiceProfiles\\LocalService\\AppData\\Local\\FontCache\\*\" -Force -Recurse -ErrorAction SilentlyContinue; " +
                "Remove-Item \"$env:SystemRoot\\System32\\FNTCACHE.DAT\" -Force -ErrorAction SilentlyContinue; " +
                "Start-Service -Name FontCache; Write-Host 'Font cache rebuilt.'",
                RiskLevel.Safe, 15),
            Ps("Rebuild Thumbnail Cache", "Clear the thumbnail cache for file previews.",
                "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; Start-Sleep -Seconds 2; " +
                "Remove-Item \"$env:LOCALAPPDATA\\Microsoft\\Windows\\Explorer\\thumbcache_*\" -Force -ErrorAction SilentlyContinue; " +
                "Start-Process explorer.exe; Write-Host 'Thumbnail cache rebuilt.'",
                RiskLevel.Safe, 15),
            Ps("Rebuild Search Index", "Reset and rebuild the Windows Search index from scratch.",
                "Stop-Service -Name WSearch -Force -ErrorAction SilentlyContinue; " +
                "Remove-Item \"$env:ProgramData\\Microsoft\\Search\\Data\\Applications\\Windows\\*\" -Recurse -Force -ErrorAction SilentlyContinue; " +
                "Start-Service -Name WSearch; Write-Host 'Search index rebuilding. This may take a while in the background.'",
                RiskLevel.Moderate, 30),
            Cmd("Disk Cleanup (Automated)", "Run Disk Cleanup with all options pre-selected.",
                "cmd.exe", "/c \"cleanmgr /d C: /sagerun:1\"", RiskLevel.Safe, 120),
            Ps("Power Efficiency Report", "Generate a power efficiency diagnostics report.",
                "powercfg /energy /output \"$env:USERPROFILE\\Desktop\\power-report.html\" /duration 10; " +
                "Write-Host \"Report saved to $env:USERPROFILE\\Desktop\\power-report.html\"",
                RiskLevel.Safe, 20),
            Ps("Battery Report", "Generate a detailed battery health report (laptops only).",
                "powercfg /batteryreport /output \"$env:USERPROFILE\\Desktop\\battery-report.html\"; " +
                "Write-Host \"Report saved to $env:USERPROFILE\\Desktop\\battery-report.html\"",
                RiskLevel.Safe, 10),
        }
    };

    private static CommandCategory Security() => new()
    {
        Name = "Security",
        Description = "Run Windows Defender scans and manage security settings",
        IconChar = "🔒",
        Commands = new List<RecoveryCommand>
        {
            Ps("Defender Quick Scan", "Run a quick Windows Defender antivirus scan.",
                "Start-MpScan -ScanType QuickScan; Write-Host 'Quick scan complete.'",
                RiskLevel.Safe, 300),
            Ps("Defender Full Scan", "Run a full system Windows Defender scan (can take hours).",
                "Start-MpScan -ScanType FullScan; Write-Host 'Full scan complete.'",
                RiskLevel.Safe, 7200),
            Ps("Update Defender Definitions", "Download the latest virus and spyware definitions.",
                "Update-MpSignature; Write-Host 'Definitions updated.'",
                RiskLevel.Safe, 60),
            Cmd("Defender Offline Scan", "Schedule a Windows Defender offline scan at next reboot.",
                "cmd.exe", "/c \"\"%ProgramFiles%\\Windows Defender\\MpCmdRun.exe\" -SignatureUpdate && \"%ProgramFiles%\\Windows Defender\\MpCmdRun.exe\" -Scan -ScanType 3\"",
                RiskLevel.High, 30, requiresRestart: true),
            Cmd("Reset Windows Firewall", "Reset Windows Firewall to default rules.",
                "netsh.exe", "advfirewall reset", RiskLevel.Moderate, 10),
            Ps("Firewall Status", "Show the current status of all firewall profiles.",
                "Get-NetFirewallProfile | Format-Table Name, Enabled, DefaultInboundAction, DefaultOutboundAction -AutoSize | Out-String | Write-Host",
                RiskLevel.Safe, 5),
            Ps("List Recent Security Events", "Show the last 20 security-related events from the event log.",
                "Get-WinEvent -LogName 'Microsoft-Windows-Windows Defender/Operational' -MaxEvents 20 -ErrorAction SilentlyContinue | " +
                "Format-Table TimeCreated, Id, Message -Wrap -AutoSize | Out-String -Width 200 | Write-Host",
                RiskLevel.Safe, 10),
        }
    };

    // Helper methods for creating commands
    private static RecoveryCommand Cmd(string name, string description, string command, string args,
        RiskLevel risk = RiskLevel.Safe, int estimatedSeconds = 60, bool requiresRestart = false)
    {
        return new RecoveryCommand
        {
            Name = name,
            Description = description,
            Command = command,
            Arguments = args,
            Type = CommandType.Cmd,
            Risk = risk,
            EstimatedSeconds = estimatedSeconds,
            RequiresRestart = requiresRestart
        };
    }

    private static RecoveryCommand Ps(string name, string description, string script,
        RiskLevel risk = RiskLevel.Safe, int estimatedSeconds = 60, bool requiresRestart = false)
    {
        return new RecoveryCommand
        {
            Name = name,
            Description = description,
            Command = script,
            Type = CommandType.PowerShell,
            Risk = risk,
            EstimatedSeconds = estimatedSeconds,
            RequiresRestart = requiresRestart
        };
    }
}
