using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DNSChangerApp.Models;
using Microsoft.Win32;

namespace DNSChangerApp.Services
{
    public class NetworkAdapterInfo
    {
        public string Name { get; set; } = string.Empty;
        public string InterfaceDescription { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsPhysical { get; set; } = true;

        public bool IsUp => Status.Equals("Up", StringComparison.OrdinalIgnoreCase);
        public string StatusText => IsUp ? "متصل" : "غیرفعال";
        public string StatusBg => IsUp ? "#1E3326" : "#2A2A2A";
        public string StatusFg => IsUp ? "#34D399" : "#888888";
    }

    public class AdapterDnsStatus
    {
        public List<string> Addresses { get; set; } = new();
        public bool IsDhcp { get; set; } = true;
    }

    public class SystemProxyStatus
    {
        public bool IsEnabled { get; set; }
        public string Server { get; set; } = string.Empty;
        public string AutoConfigUrl { get; set; } = string.Empty;
    }

    public class CustomDnsRecord
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Primary { get; set; } = string.Empty;
        public string Secondary { get; set; } = string.Empty;
        public string Category { get; set; } = "تنظیم دستی کاربر";
    }

    public static class NetworkService
    {
        private const ushort DnsQueryTransactionId = 0x1234;

        private static readonly byte[] DnsQueryPayload = new byte[]
        {
            0x12, 0x34, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x06, 0x67, 0x6f, 0x6f, 0x67, 0x6c, 0x65, 0x03, 0x63, 0x6f, 0x6d, 0x00,
            0x00, 0x01, 0x00, 0x01
        };

        private static readonly string[] GeoBlockIndicators = new[]
        {
            "403. That's an error",
            "does not have permission",
            "isn't currently supported in your country",
            "not available in your country",
            "unsupported country"
        };

        private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
        private const int INTERNET_OPTION_REFRESH = 37;

        [DllImport("wininet.dll", SetLastError = true)]
        private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

        private static readonly string[] VirtualOrVpnKeywords = new[]
        {
            "virtual", "hyper-v", "vethernet", "vmware", "virtualbox", "vbox",
            "openvpn", "nord", "wireguard", "tap-", "tap windows", "wintun",
            "tailscale", "zerotier", "hamachi", "wi-fi direct", "radmin", "warp",
            "loopback", "pseudo", "km-test", "bluetooth", "tunnel", "vpn", "dco"
        };

        private static readonly string[] VpnOnlyKeywords = new[]
        {
            "openvpn", "nord", "wireguard", "tap", "wintun", "tailscale", "zerotier",
            "warp", "vpn", "dco", "tunnel", "cisco anyconnect", "fortinet", "proton",
            "mullvad", "outline", "nekobox", "sing-box", "clash", "v2ray"
        };

        private static readonly SemaphoreSlim _testThrottle = new(16, 16);
        private static readonly object _pathLock = new();
        private static string? _cachedCustomDnsPath;

        public static bool IsValidIpv4(string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return false;
            string trimmed = ip.Trim();
            if (!IPAddress.TryParse(trimmed, out var parsed)) return false;
            if (parsed.AddressFamily != AddressFamily.InterNetwork) return false;
            return string.Equals(parsed.ToString(), trimmed, StringComparison.Ordinal);
        }

        public static string EscapePowerShellSingleQuoted(string value)
        {
            return (value ?? string.Empty).Replace("'", "''");
        }

        private static bool IsValidAdapterName(string? name)
        {
            return !string.IsNullOrWhiteSpace(name) && name.IndexOfAny(new[] { '\r', '\n', '\0' }) < 0;
        }

        private static (bool Exited, int ExitCode, string StdOut, string StdErr) RunProcess(
            string fileName,
            IEnumerable<string> arguments,
            int timeoutMs,
            bool useUtf8 = false)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                if (useUtf8)
                {
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                }

                foreach (var arg in arguments)
                {
                    psi.ArgumentList.Add(arg);
                }

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    return (false, -1, string.Empty, "Failed to start process");
                }

                var stdOutTask = proc.StandardOutput.ReadToEndAsync();
                var stdErrTask = proc.StandardError.ReadToEndAsync();

                bool exited = proc.WaitForExit(timeoutMs);
                if (!exited)
                {
                    try { proc.Kill(entireProcessTree: true); } catch { }
                    try { proc.WaitForExit(1000); } catch { }
                    return (false, -1, string.Empty, "Process timed out");
                }

                Task.WaitAll(new Task[] { stdOutTask, stdErrTask }, 2000);
                string stdout = stdOutTask.IsCompletedSuccessfully ? stdOutTask.Result : string.Empty;
                string stderr = stdErrTask.IsCompletedSuccessfully ? stdErrTask.Result : string.Empty;

                return (true, proc.ExitCode, stdout, stderr);
            }
            catch (Exception ex)
            {
                return (false, -1, string.Empty, ex.Message);
            }
        }

        private static (bool Exited, int ExitCode, string StdOut, string StdErr) RunPowerShell(string script, int timeoutMs)
        {
            string fullScript = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; " + script;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(fullScript));

            return RunProcess(
                "powershell.exe",
                new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand", encoded },
                timeoutMs,
                useUtf8: true);
        }

        public static bool IsVirtualOrVpnAdapter(string? name, string? description)
        {
            string combined = $"{name} {description}";
            foreach (var kw in VirtualOrVpnKeywords)
            {
                if (combined.Contains(kw, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsPhysicalInterfaceType(NetworkInterfaceType type)
        {
            return type == NetworkInterfaceType.Ethernet ||
                   type == NetworkInterfaceType.FastEthernetT ||
                   type == NetworkInterfaceType.GigabitEthernet ||
                   type == NetworkInterfaceType.Wireless80211;
        }

        public static List<NetworkAdapterInfo> GetActiveVpnAdapters()
        {
            var vpns = new List<NetworkAdapterInfo>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    string combined = $"{nic.Name} {nic.Description}";
                    if (combined.Contains("vethernet", StringComparison.OrdinalIgnoreCase) ||
                        combined.Contains("hyper-v", StringComparison.OrdinalIgnoreCase) ||
                        combined.Contains("wi-fi direct", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    bool isVpnType = (int)nic.NetworkInterfaceType == 53 ||
                                     nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel;
                    bool matchesVpnName = VpnOnlyKeywords.Any(kw =>
                        combined.Contains(kw, StringComparison.OrdinalIgnoreCase));

                    if (isVpnType || matchesVpnName)
                    {
                        vpns.Add(new NetworkAdapterInfo
                        {
                            Name = nic.Name,
                            InterfaceDescription = nic.Description,
                            Status = "Up",
                            IsPhysical = false
                        });
                    }
                }
            }
            catch { }
            return vpns;
        }

        public static List<NetworkAdapterInfo> GetPhysicalAdapters()
        {
            var list = new List<NetworkAdapterInfo>();
            try
            {
                var res = RunPowerShell(
                    "Get-NetAdapter | Where-Object { $_.HardwareInterface -eq $true } | Select-Object Name, InterfaceDescription, Status | ConvertTo-Json -Compress",
                    12000);

                string output = res.StdOut.Trim();
                if (res.Exited && !string.IsNullOrWhiteSpace(output))
                {
                    if (output.StartsWith("["))
                    {
                        var items = JsonSerializer.Deserialize<List<JsonElement>>(output);
                        if (items != null)
                        {
                            foreach (var item in items)
                            {
                                string name = item.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "";
                                string desc = item.TryGetProperty("InterfaceDescription", out var d) ? d.GetString() ?? "" : "";
                                string status = item.TryGetProperty("Status", out var s) ? s.GetString() ?? "Unknown" : "Unknown";

                                if (IsVirtualOrVpnAdapter(name, desc)) continue;

                                list.Add(new NetworkAdapterInfo
                                {
                                    Name = name,
                                    InterfaceDescription = desc,
                                    Status = status,
                                    IsPhysical = true
                                });
                            }
                        }
                    }
                    else if (output.StartsWith("{"))
                    {
                        var item = JsonSerializer.Deserialize<JsonElement>(output);
                        string name = item.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "";
                        string desc = item.TryGetProperty("InterfaceDescription", out var d) ? d.GetString() ?? "" : "";
                        string status = item.TryGetProperty("Status", out var s) ? s.GetString() ?? "Unknown" : "Unknown";

                        if (!IsVirtualOrVpnAdapter(name, desc))
                        {
                            list.Add(new NetworkAdapterInfo
                            {
                                Name = name,
                                InterfaceDescription = desc,
                                Status = status,
                                IsPhysical = true
                            });
                        }
                    }
                }
            }
            catch { }

            // Fallback: Use .NET NetworkInterface if PowerShell didn't return any physical adapter
            if (list.Count == 0)
            {
                try
                {
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (!IsPhysicalInterfaceType(nic.NetworkInterfaceType)) continue;
                        if (IsVirtualOrVpnAdapter(nic.Name, nic.Description)) continue;

                        list.Add(new NetworkAdapterInfo
                        {
                            Name = nic.Name,
                            InterfaceDescription = nic.Description,
                            Status = nic.OperationalStatus == OperationalStatus.Up ? "Up" : "Down",
                            IsPhysical = true
                        });
                    }
                }
                catch { }
            }

            // Order Up adapters first
            return list.OrderByDescending(a => a.Status.Equals("Up", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public static AdapterDnsStatus GetAdapterDnsStatus(string adapterName)
        {
            var status = new AdapterDnsStatus();
            if (!IsValidAdapterName(adapterName)) return status;

            // Fast native .NET + Registry read (~2ms, works even for Disconnected adapters)
            try
            {
                var nic = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => n.Name.Equals(adapterName, StringComparison.OrdinalIgnoreCase));

                if (nic != null)
                {
                    string regPath = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{nic.Id}";
                    using var key = Registry.LocalMachine.OpenSubKey(regPath, writable: false);
                    string? nameServer = key?.GetValue("NameServer") as string;

                    if (!string.IsNullOrWhiteSpace(nameServer))
                    {
                        var staticIps = nameServer
                            .Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => s.Trim())
                            .Where(IsValidIpv4)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

                        if (staticIps.Count > 0)
                        {
                            status.IsDhcp = false;
                            status.Addresses = staticIps;
                            return status;
                        }
                    }

                    status.IsDhcp = true;
                    status.Addresses = nic.GetIPProperties().DnsAddresses
                        .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
                        .Select(ip => ip.ToString())
                        .Where(IsValidIpv4)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    return status;
                }
            }
            catch { }

            // Fallback: PowerShell query only if NIC was not found via .NET
            try
            {
                string safeAdapter = EscapePowerShellSingleQuoted(adapterName);
                var res = RunPowerShell(
                    $"(Get-DnsClientServerAddress -InterfaceAlias '{safeAdapter}' -AddressFamily IPv4).ServerAddresses",
                    10000);

                if (res.Exited && !string.IsNullOrWhiteSpace(res.StdOut))
                {
                    var lines = res.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        string trimmed = line.Trim();
                        if (IsValidIpv4(trimmed))
                        {
                            status.Addresses.Add(trimmed);
                        }
                    }
                }
            }
            catch { }

            return status;
        }

        public static List<string> GetCurrentDns(string adapterName)
        {
            return GetAdapterDnsStatus(adapterName).Addresses;
        }

        public static bool ApplyDns(string adapterName, string primary, string secondary)
        {
            if (!IsValidAdapterName(adapterName)) return false;

            string primaryTrimmed = (primary ?? string.Empty).Trim();
            string secondaryTrimmed = (secondary ?? string.Empty).Trim();

            if (!IsValidIpv4(primaryTrimmed)) return false;
            if (!string.IsNullOrWhiteSpace(secondaryTrimmed) && !IsValidIpv4(secondaryTrimmed)) return false;

            bool success = false;
            try
            {
                string safeAdapter = EscapePowerShellSingleQuoted(adapterName);
                string script = string.IsNullOrWhiteSpace(secondaryTrimmed)
                    ? $"Set-DnsClientServerAddress -InterfaceAlias '{safeAdapter}' -ServerAddresses @('{primaryTrimmed}') -ErrorAction Stop"
                    : $"Set-DnsClientServerAddress -InterfaceAlias '{safeAdapter}' -ServerAddresses @('{primaryTrimmed}', '{secondaryTrimmed}') -ErrorAction Stop";

                var res = RunPowerShell(script, 12000);
                success = res.Exited && res.ExitCode == 0;
            }
            catch { }

            // Robust fallback to netsh if PowerShell method didn't succeed
            if (!success)
            {
                try
                {
                    var res1 = RunProcess(
                        "netsh",
                        new[] { "interface", "ip", "set", "dns", $"name={adapterName}", "static", primaryTrimmed, "validate=no" },
                        5000);
                    success = res1.Exited && res1.ExitCode == 0;

                    if (success && !string.IsNullOrWhiteSpace(secondaryTrimmed))
                    {
                        RunProcess(
                            "netsh",
                            new[] { "interface", "ip", "add", "dns", $"name={adapterName}", secondaryTrimmed, "index=2", "validate=no" },
                            5000);
                    }
                }
                catch { }
            }

            FlushDns();
            return success;
        }

        public static bool ResetDnsToDhcp(string adapterName)
        {
            if (!IsValidAdapterName(adapterName)) return false;

            bool success = false;
            try
            {
                string safeAdapter = EscapePowerShellSingleQuoted(adapterName);
                var res = RunPowerShell(
                    $"Set-DnsClientServerAddress -InterfaceAlias '{safeAdapter}' -ResetServerAddresses -ErrorAction Stop",
                    12000);
                success = res.Exited && res.ExitCode == 0;
            }
            catch { }

            if (!success)
            {
                try
                {
                    var resNetsh = RunProcess(
                        "netsh",
                        new[] { "interface", "ip", "set", "dns", $"name={adapterName}", "dhcp" },
                        5000);
                    success = resNetsh.Exited && resNetsh.ExitCode == 0;

                    // Best-effort IPv6 DNS reset as well
                    RunProcess(
                        "netsh",
                        new[] { "interface", "ipv6", "set", "dns", $"name={adapterName}", "dhcp" },
                        5000);
                }
                catch { }
            }

            FlushDns();
            return success;
        }

        public static SystemProxyStatus GetSystemProxyStatus()
        {
            var status = new SystemProxyStatus();
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Internet Settings",
                    writable: false);
                if (key != null)
                {
                    object? enableObj = key.GetValue("ProxyEnable");
                    status.IsEnabled = enableObj is int i && i != 0;
                    status.Server = key.GetValue("ProxyServer") as string ?? string.Empty;
                    status.AutoConfigUrl = key.GetValue("AutoConfigURL") as string ?? string.Empty;
                }
            }
            catch { }
            return status;
        }

        private static (bool Changed, string Detail) DisableSystemProxyIfEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Internet Settings",
                    writable: true);
                if (key == null) return (false, "Internet Settings registry key not found");

                object? enableObj = key.GetValue("ProxyEnable");
                bool isEnabled = enableObj is int i && i != 0;
                string? pacUrl = key.GetValue("AutoConfigURL") as string;
                bool hasPac = !string.IsNullOrWhiteSpace(pacUrl);

                if (!isEnabled && !hasPac)
                {
                    return (false, "System proxy was already disabled");
                }

                // Disable ProxyEnable while preserving ProxyServer so user apps remember their port
                if (isEnabled)
                {
                    key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                }
                if (hasPac)
                {
                    key.DeleteValue("AutoConfigURL", throwOnMissingValue: false);
                }

                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
                InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);

                return (true, isEnabled && hasPac
                    ? "Disabled Windows system proxy and cleared AutoConfigURL"
                    : isEnabled
                        ? "Disabled Windows system proxy"
                        : "Cleared AutoConfigURL");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to update system proxy: {ex.Message}");
            }
        }

        public static bool IsNetshResetSuccess(bool exited, int exitCode, string stdOut)
        {
            if (!exited) return false;
            if (exitCode == 0) return true;
            if (string.IsNullOrWhiteSpace(stdOut)) return false;

            return stdOut.Contains("OK!", StringComparison.OrdinalIgnoreCase) ||
                   stdOut.Contains("Restart the computer", StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<(bool Success, string Log)> ExecuteEmergencyNetworkResetAsync()
        {
            var sb = new StringBuilder();
            bool overallSuccess = true;

            await Task.Run(() =>
            {
                // Stage 1: Reset DNS (IPv4 & IPv6) to Automatic (DHCP) on all physical adapters
                sb.AppendLine("[STAGE 1] Reset DNS to DHCP on physical adapters");
                List<NetworkAdapterInfo> physicalAdapters = GetPhysicalAdapters();
                if (physicalAdapters.Count == 0)
                {
                    sb.AppendLine("[WARN] No physical adapters detected.");
                }
                foreach (var ad in physicalAdapters)
                {
                    bool resetOk = ResetDnsToDhcp(ad.Name);
                    sb.AppendLine(resetOk
                        ? $"[OK] DNS reset to DHCP on '{ad.Name}' ({ad.Status})"
                        : $"[{(ad.IsUp ? "ERR" : "WARN")}] Failed to reset DNS on '{ad.Name}' ({ad.Status})");
                    if (!resetOk && ad.IsUp)
                    {
                        overallSuccess = false;
                    }
                }

                // Stage 2: Reset WinHTTP proxy & disable stuck Windows System Proxy
                sb.AppendLine("[STAGE 2] Reset WinHTTP & Windows System Proxy");
                var winhttpRes = RunProcess("netsh", new[] { "winhttp", "reset", "proxy" }, 10000);
                sb.AppendLine("[CMD] netsh winhttp reset proxy");
                AppendProcessResult(sb, winhttpRes);
                if (!winhttpRes.Exited || winhttpRes.ExitCode != 0)
                {
                    overallSuccess = false;
                }

                var (_, proxyDetail) = DisableSystemProxyIfEnabled();
                sb.AppendLine($"[PROXY] {proxyDetail}");

                // Stage 3: Flush DNS cache & clear ARP cache
                sb.AppendLine("[STAGE 3] Flush DNS & ARP cache");
                var flushRes = RunProcess("ipconfig", new[] { "/flushdns" }, 10000);
                sb.AppendLine("[CMD] ipconfig /flushdns");
                AppendProcessResult(sb, flushRes);
                if (!flushRes.Exited || flushRes.ExitCode != 0)
                {
                    overallSuccess = false;
                }

                var arpRes = RunProcess("netsh", new[] { "interface", "ip", "delete", "arpcache" }, 10000);
                sb.AppendLine("[CMD] netsh interface ip delete arpcache");
                AppendProcessResult(sb, arpRes);

                // Stage 4: Reset Winsock catalog
                sb.AppendLine("[STAGE 4] Reset Winsock catalog");
                var winsockRes = RunProcess("netsh", new[] { "winsock", "reset" }, 30000);
                sb.AppendLine("[CMD] netsh winsock reset");
                AppendProcessResult(sb, winsockRes);
                if (!winsockRes.Exited || winsockRes.ExitCode != 0)
                {
                    overallSuccess = false;
                }

                // Stage 5: Reset TCP/IP v4 & v6 stacks (tolerate single TrustedInstaller-denied NSI key)
                sb.AppendLine("[STAGE 5] Reset TCP/IP v4 & v6 stacks");
                var ipv4Res = RunProcess("netsh", new[] { "int", "ip", "reset" }, 30000);
                sb.AppendLine("[CMD] netsh int ip reset");
                AppendProcessResult(sb, ipv4Res);
                if (!IsNetshResetSuccess(ipv4Res.Exited, ipv4Res.ExitCode, ipv4Res.StdOut))
                {
                    overallSuccess = false;
                }

                var ipv6Res = RunProcess("netsh", new[] { "int", "ipv6", "reset" }, 30000);
                sb.AppendLine("[CMD] netsh int ipv6 reset");
                AppendProcessResult(sb, ipv6Res);
                // Non-fatal if IPv6 is disabled

                // Stage 6: Targeted DHCP renew ONLY on Up, DHCP-enabled physical adapters (never wildcard release/renew!)
                sb.AppendLine("[STAGE 6] Targeted DHCP renew on connected physical adapters");
                try
                {
                    var allNics = NetworkInterface.GetAllNetworkInterfaces();
                    foreach (var ad in physicalAdapters.Where(a => a.IsUp))
                    {
                        var nic = allNics.FirstOrDefault(n => n.Name.Equals(ad.Name, StringComparison.OrdinalIgnoreCase));
                        bool isDhcpEnabled = false;
                        try
                        {
                            isDhcpEnabled = nic?.GetIPProperties().GetIPv4Properties()?.IsDhcpEnabled ?? false;
                        }
                        catch { }

                        if (!isDhcpEnabled)
                        {
                            sb.AppendLine($"[SKIP] Adapter '{ad.Name}' does not use DHCP.");
                            continue;
                        }

                        var renewRes = RunProcess("ipconfig", new[] { "/renew", ad.Name }, 25000);
                        sb.AppendLine($"[CMD] ipconfig /renew \"{ad.Name}\"");
                        AppendProcessResult(sb, renewRes);
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"[WARN] Targeted DHCP renew check error: {ex.Message}");
                }

                // Give registry and network services a moment to settle before restart prompt
                Thread.Sleep(1000);
            });

            return (overallSuccess, sb.ToString());
        }

        private static void AppendProcessResult(StringBuilder sb, (bool Exited, int ExitCode, string StdOut, string StdErr) res)
        {
            if (!res.Exited)
            {
                sb.AppendLine($"[ERR] {res.StdErr}");
                return;
            }
            if (!string.IsNullOrWhiteSpace(res.StdOut))
                sb.AppendLine(res.StdOut.Trim());
            if (!string.IsNullOrWhiteSpace(res.StdErr))
                sb.AppendLine("[ERR] " + res.StdErr.Trim());
            if (res.ExitCode != 0)
                sb.AppendLine($"[EXIT] {res.ExitCode}");
        }

        public static string GetCustomDnsFilePath()
        {
            lock (_pathLock)
            {
                if (!string.IsNullOrEmpty(_cachedCustomDnsPath))
                {
                    return _cachedCustomDnsPath;
                }

                try
                {
                    string localDir = AppDomain.CurrentDomain.BaseDirectory;
                    string localPath = Path.Combine(localDir, "custom_dns.json");
                    // Test write permissions once per session
                    string testFile = Path.Combine(localDir, $".write_test_{Guid.NewGuid():N}.tmp");
                    File.WriteAllText(testFile, "test");
                    File.Delete(testFile);
                    _cachedCustomDnsPath = localPath;
                }
                catch
                {
                    string appData = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "IranDnsToolbox");
                    if (!Directory.Exists(appData))
                    {
                        Directory.CreateDirectory(appData);
                    }
                    _cachedCustomDnsPath = Path.Combine(appData, "custom_dns.json");
                }

                return _cachedCustomDnsPath;
            }
        }

        public static List<DnsItem> LoadCustomDnsItems()
        {
            var list = new List<DnsItem>();
            try
            {
                string path = GetCustomDnsFilePath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var items = JsonSerializer.Deserialize<List<CustomDnsRecord>>(json);
                    if (items != null)
                    {
                        foreach (var record in items)
                        {
                            string primary = (record.Primary ?? string.Empty).Trim();
                            string secondary = (record.Secondary ?? string.Empty).Trim();

                            if (!IsValidIpv4(primary)) continue;
                            if (!string.IsNullOrWhiteSpace(secondary) && !IsValidIpv4(secondary)) continue;

                            list.Add(new DnsItem
                            {
                                Id = record.Id,
                                Name = string.IsNullOrWhiteSpace(record.Name) ? "DNS اختصاصی" : record.Name.Trim(),
                                Primary = primary,
                                Secondary = secondary,
                                Type = "Custom",
                                Category = string.IsNullOrWhiteSpace(record.Category) ? "تنظیم دستی کاربر" : record.Category,
                                IsCustom = true
                            });
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static void SaveCustomDnsItems(List<DnsItem> items)
        {
            try
            {
                string path = GetCustomDnsFilePath();
                var records = items.Where(i => i.IsCustom).Select(i => new CustomDnsRecord
                {
                    Id = i.Id,
                    Name = i.Name,
                    Primary = (i.Primary ?? string.Empty).Trim(),
                    Secondary = (i.Secondary ?? string.Empty).Trim(),
                    Category = i.Category
                }).ToList();

                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(records, options);
                File.WriteAllText(path, json);
            }
            catch { }
        }

        public static void FlushDns()
        {
            RunProcess("ipconfig", new[] { "/flushdns" }, 4000);
        }

        public static async Task<long> PingIpAsync(string ip, int timeoutMs = 800)
        {
            if (string.IsNullOrWhiteSpace(ip)) return 9999;
            try
            {
                using var ping = new Ping();
                long totalLatency = 0;
                int successes = 0;

                for (int i = 0; i < 2; i++)
                {
                    var reply = await ping.SendPingAsync(ip, timeoutMs);
                    if (reply.Status == IPStatus.Success)
                    {
                        totalLatency += reply.RoundtripTime;
                        successes++;
                    }
                }

                if (successes > 0)
                {
                    return totalLatency / successes;
                }
            }
            catch { }

            return 9999;
        }

        private static bool SkipDnsName(byte[] buffer, ref int offset)
        {
            int steps = 0;
            while (steps++ < 128)
            {
                if (offset < 0 || offset >= buffer.Length) return false;
                byte len = buffer[offset];
                if (len == 0)
                {
                    offset++;
                    return true;
                }
                if ((len & 0xC0) == 0xC0)
                {
                    // Compression pointer occupies 2 bytes and terminates the name
                    if (offset + 1 >= buffer.Length) return false;
                    offset += 2;
                    return true;
                }
                if ((len & 0xC0) != 0)
                {
                    // Invalid label type bits
                    return false;
                }

                offset += 1 + len;
                if (offset > buffer.Length) return false;
            }
            return false;
        }

        public static bool IsSinkholeIpv4(string ipStr)
        {
            return ipStr.StartsWith("10.10.34.", StringComparison.Ordinal) ||
                   ipStr == "0.0.0.0" ||
                   ipStr.StartsWith("127.", StringComparison.Ordinal);
        }

        public static bool IsValidDnsResponse(byte[]? buffer, ushort expectedTransactionId = DnsQueryTransactionId)
        {
            if (buffer == null || buffer.Length < 12) return false;

            ushort txId = (ushort)((buffer[0] << 8) | buffer[1]);
            if (txId != expectedTransactionId) return false;

            bool isResponse = (buffer[2] & 0x80) != 0;
            if (!isResponse) return false;

            int rcode = buffer[3] & 0x0F;
            if (rcode != 0) return false; // Must be NOERROR

            int qdCount = (buffer[4] << 8) | buffer[5];
            int anCount = (buffer[6] << 8) | buffer[7];
            if (anCount <= 0) return false;

            int offset = 12;

            // Skip Question section
            for (int q = 0; q < qdCount; q++)
            {
                if (!SkipDnsName(buffer, ref offset)) return false;
                if (offset + 4 > buffer.Length) return false;
                offset += 4; // QTYPE + QCLASS
            }

            // Inspect Answer section for sinkhole A records
            for (int a = 0; a < anCount; a++)
            {
                if (!SkipDnsName(buffer, ref offset)) return false;
                if (offset + 10 > buffer.Length) return false;

                ushort rrType = (ushort)((buffer[offset] << 8) | buffer[offset + 1]);
                ushort rdLength = (ushort)((buffer[offset + 8] << 8) | buffer[offset + 9]);
                offset += 10;

                if (offset + rdLength > buffer.Length) return false;

                if (rrType == 1 && rdLength == 4)
                {
                    string ipStr = $"{buffer[offset]}.{buffer[offset + 1]}.{buffer[offset + 2]}.{buffer[offset + 3]}";
                    if (IsSinkholeIpv4(ipStr))
                    {
                        return false;
                    }
                }

                offset += rdLength;
            }

            return true;
        }

        public static async Task<bool> TestUdp53Async(string ip, int timeoutMs = 1200)
        {
            if (string.IsNullOrWhiteSpace(ip)) return false;
            try
            {
                if (!IPAddress.TryParse(ip.Trim(), out var ipAddr)) return false;

                using var udp = new UdpClient();
                udp.Client.SendTimeout = timeoutMs;
                udp.Client.ReceiveTimeout = timeoutMs;
                udp.Connect(ipAddr, 53);

                await udp.SendAsync(DnsQueryPayload, DnsQueryPayload.Length);

                using var cts = new CancellationTokenSource(timeoutMs);
                var result = await udp.ReceiveAsync(cts.Token);
                return IsValidDnsResponse(result.Buffer, DnsQueryTransactionId);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (SocketException)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }

        public static async Task TestDnsItemAsync(DnsItem item)
        {
            item.IsTesting = true;
            await _testThrottle.WaitAsync();
            try
            {
                var p1Task = PingIpAsync(item.Primary);
                var p2Task = PingIpAsync(item.Secondary);
                var u1Task = TestUdp53Async(item.Primary);
                var u2Task = TestUdp53Async(item.Secondary);

                await Task.WhenAll(p1Task, p2Task, u1Task, u2Task);

                item.Ping1 = await p1Task;
                item.Ping2 = await p2Task;
                item.Udp1 = await u1Task;
                item.Udp2 = await u2Task;
            }
            finally
            {
                _testThrottle.Release();
                item.IsTesting = false;
            }
        }

        public static DnsItem? MatchActiveDns(IReadOnlyList<string> activeIps, IEnumerable<DnsItem> knownServers)
        {
            if (activeIps == null || activeIps.Count == 0 || knownServers == null) return null;

            var servers = knownServers.ToList();

            // 1. Exact (Primary, Secondary) pair match when 2+ DNS servers are configured
            if (activeIps.Count >= 2)
            {
                string first = activeIps[0].Trim();
                string second = activeIps[1].Trim();
                var exactPair = servers.FirstOrDefault(s =>
                    string.Equals(s.Primary, first, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(s.Secondary, second, StringComparison.OrdinalIgnoreCase));
                if (exactPair != null) return exactPair;
            }

            // 2. Exact single-IP match (server with no secondary)
            if (activeIps.Count == 1)
            {
                string single = activeIps[0].Trim();
                var exactSingle = servers.FirstOrDefault(s =>
                    string.Equals(s.Primary, single, StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(s.Secondary));
                if (exactSingle != null) return exactSingle;
            }

            // 3. Any Primary IP match
            var primaryMatch = servers.FirstOrDefault(s =>
                !string.IsNullOrWhiteSpace(s.Primary) &&
                activeIps.Any(ip => string.Equals(ip.Trim(), s.Primary, StringComparison.OrdinalIgnoreCase)));
            if (primaryMatch != null) return primaryMatch;

            // 4. Fallback: any non-empty Secondary IP match
            return servers.FirstOrDefault(s =>
                !string.IsNullOrWhiteSpace(s.Secondary) &&
                activeIps.Any(ip => string.Equals(ip.Trim(), s.Secondary, StringComparison.OrdinalIgnoreCase)));
        }

        public static HttpClient CreateVerificationHttpClient()
        {
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.Zero,
                ConnectTimeout = TimeSpan.FromSeconds(4)
            };

            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(6)
            };
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36");

            return client;
        }

        public static List<ServiceCheckItem> GetDefaultServiceChecks()
        {
            return new List<ServiceCheckItem>
            {
                new() { Group = "AI", Name = "Antigravity (Google)", HostName = "antigravity.google", Url = "https://antigravity.google/" },
                new() { Group = "AI", Name = "ChatGPT (OpenAI)", HostName = "chatgpt.com", Url = "https://chatgpt.com/" },
                new() { Group = "AI", Name = "Claude (Anthropic)", HostName = "claude.ai", Url = "https://claude.ai/" },
                new() { Group = "AI", Name = "Gemini (Google)", HostName = "gemini.google.com", Url = "https://gemini.google.com/" },
                new() { Group = "AI", Name = "Perplexity", HostName = "www.perplexity.ai", Url = "https://www.perplexity.ai/" },

                new() { Group = "Dev", Name = "Google", HostName = "www.google.com", Url = "https://www.google.com/" },
                new() { Group = "Dev", Name = "Google Android Dev", HostName = "developer.android.com", Url = "https://developer.android.com/" },
                new() { Group = "Dev", Name = "GitHub", HostName = "github.com", Url = "https://github.com/" },

                new() { Group = "Creative", Name = "Adobe", HostName = "www.adobe.com", Url = "https://www.adobe.com/" },
                new() { Group = "Creative", Name = "Nvidia", HostName = "www.nvidia.com", Url = "https://www.nvidia.com/" },

                new() { Group = "Media", Name = "Spotify", HostName = "open.spotify.com", Url = "https://open.spotify.com/" },
                new() { Group = "Media", Name = "Spotify for Creators", HostName = "creators.spotify.com", Url = "https://creators.spotify.com/" },

                new() { Group = "Gaming", Name = "Epic Games Store", HostName = "store.epicgames.com", Url = "https://store.epicgames.com/" },
                new() { Group = "Gaming", Name = "Steam", HostName = "store.steampowered.com", Url = "https://store.steampowered.com/" },

                new() { Group = "Learning", Name = "Mimo", HostName = "mimo.org", Url = "https://mimo.org/" },
                new() { Group = "Learning", Name = "Duolingo", HostName = "www.duolingo.com", Url = "https://www.duolingo.com/" },
                new() { Group = "Learning", Name = "Coursera", HostName = "www.coursera.org", Url = "https://www.coursera.org/" },

                new() { Group = "Freelance", Name = "Upwork", HostName = "www.upwork.com", Url = "https://www.upwork.com/" },
                new() { Group = "Freelance", Name = "Fiverr", HostName = "www.fiverr.com", Url = "https://www.fiverr.com/" },
                new() { Group = "Freelance", Name = "Freelancer", HostName = "www.freelancer.com", Url = "https://www.freelancer.com/" }
            };
        }

        private static bool ContainsGeoBlockIndicator(string? text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var indicator in GeoBlockIndicators)
            {
                if (text.Contains(indicator, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static async Task TestServiceCheckAsync(ServiceCheckItem item, HttpClient? httpClient = null)
        {
            item.IsChecking = true;
            var sw = Stopwatch.StartNew();
            bool ownsClient = httpClient == null;
            HttpClient client = httpClient ?? CreateVerificationHttpClient();

            try
            {
                var addrs = await Dns.GetHostAddressesAsync(item.HostName);
                if (addrs == null || addrs.Length == 0)
                {
                    sw.Stop();
                    item.LatencyMs = sw.ElapsedMilliseconds;
                    item.StatusCode = 0;
                    item.HttpOk = false;
                    item.Resolved = false;
                    item.Note = "عدم دریافت رکورد A از DNS";
                    return;
                }

                var ipv4 = addrs.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? addrs[0];
                string ipStr = ipv4.ToString();
                item.Ip = ipStr;

                // Sinkhole detection (Iran ISP filtering or local sinkholes)
                if (IsSinkholeIpv4(ipStr))
                {
                    sw.Stop();
                    item.LatencyMs = sw.ElapsedMilliseconds;
                    item.StatusCode = 0;
                    item.HttpOk = false;
                    item.Resolved = false;
                    item.Note = "Sinkhole / مسدود در شبکه";
                    return;
                }

                item.Resolved = true;

                // Probe HTTP GET
                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, item.Url);
                    req.Headers.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                    req.Headers.Add("Sec-Fetch-Dest", "document");
                    req.Headers.Add("Sec-Fetch-Mode", "navigate");

                    using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
                    sw.Stop();
                    item.LatencyMs = sw.ElapsedMilliseconds;
                    item.StatusCode = (int)resp.StatusCode;

                    if ((int)resp.StatusCode == 403 || (int)resp.StatusCode == 451)
                    {
                        item.HttpOk = false;
                        item.Note = "حل شد ولی IP تحریم است (403)";
                    }
                    else if ((int)resp.StatusCode < 400)
                    {
                        string? finalUri = resp.RequestMessage?.RequestUri?.AbsoluteUri;
                        bool isGeoBlocked = ContainsGeoBlockIndicator(finalUri);

                        if (!isGeoBlocked)
                        {
                            try
                            {
                                using var cts = new CancellationTokenSource(2500);
                                using var stream = await resp.Content.ReadAsStreamAsync(cts.Token);
                                byte[] buffer = new byte[16384];
                                int totalRead = 0;
                                while (totalRead < buffer.Length)
                                {
                                    int read = await stream.ReadAsync(buffer.AsMemory(totalRead, buffer.Length - totalRead), cts.Token);
                                    if (read <= 0) break;
                                    totalRead += read;
                                }

                                if (totalRead > 0)
                                {
                                    string text = Encoding.UTF8.GetString(buffer, 0, totalRead);
                                    if (ContainsGeoBlockIndicator(text))
                                    {
                                        isGeoBlocked = true;
                                    }
                                }
                            }
                            catch { }
                        }

                        if (isGeoBlocked)
                        {
                            item.StatusCode = 403;
                            item.HttpOk = false;
                            item.Note = "سرویس تحریم است (خطای 403 / محدودیت منطقه)";
                        }
                        else
                        {
                            item.HttpOk = true;
                            item.Note = "در دسترس";
                        }
                    }
                    else
                    {
                        item.HttpOk = false;
                        item.Note = $"کد HTTP {(int)resp.StatusCode}";
                    }
                }
                catch
                {
                    sw.Stop();
                    item.LatencyMs = sw.ElapsedMilliseconds;
                    item.HttpOk = false;
                    item.Note = "دامنه حل شد؛ اتصال وب ناموفق";
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                item.LatencyMs = sw.ElapsedMilliseconds;
                item.StatusCode = 0;
                item.HttpOk = false;
                item.Resolved = false;
                item.Note = ex.Message;
            }
            finally
            {
                if (ownsClient)
                {
                    client.Dispose();
                }
                item.IsChecking = false;
            }
        }
    }
}
