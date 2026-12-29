using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Security.Principal;
using System.Threading;

static class UnityAndroidWorkerProbe
{
    const string Username = "probe user ' \" & | ; $";
    const string Password = "probe pass \" ^ % \\";
    static int Main(string[] args)
    {
        if (args.SequenceEqual(new[] { "--child" }))
        {
            Thread.Sleep(Timeout.Infinite);
            return 1;
        }
        if (Environment.GetEnvironmentVariable("UNITY_USERNAME") != null ||
            Environment.GetEnvironmentVariable("UNITY_PASSWORD") != null)
            return 80;

        if (args.SequenceEqual(new[] { "--isolated" }))
        {
            if (Environment.GetEnvironmentVariable("AUDIT_CANARY") != null ||
                Environment.GetEnvironmentVariable("SANDSPIRE_SHA") != "dummy-source" ||
                new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                return 82;
            try { File.WriteAllText("must-not-write.txt", "fixture"); }
            catch (UnauthorizedAccessException) { return 0; }
            return 85;
        }

        var mode = Environment.GetEnvironmentVariable("AUDIT_CASE");
        if (args.SequenceEqual(new[] { "--activate-ulf", "--username", Username, "--password", Password,
                                      "--include-personal" }))
            return Activate(mode);
        if (args.SequenceEqual(new[] { "--return-ulf" }))
        {
            File.Delete(Path.Combine(Environment.GetEnvironmentVariable("ProgramData"), "Unity", "Unity_lic.ulf"));
            Console.WriteLine("probe stdout sentinel");
            Console.Error.WriteLine("probe stderr sentinel");
            File.WriteAllText("return.ok", "ok");
            return 0;
        }
        if (args.SequenceEqual(new[] { "--showEntitlements" }))
        {
            Console.Error.WriteLine("probe stderr sentinel");
            Console.WriteLine(mode == "oversize" ? new string('x', 65538) :
                mode == "stale" ? "dummy-stale-seat" : "dummy-empty-seat");
            return 0;
        }
        return 81;
    }

    static int Activate(string mode)
    {
        if (!VerifyWrapper()) return 83;
        string modules = Environment.GetEnvironmentVariable("PSModulePath");
        string system = Environment.GetEnvironmentVariable("SystemRoot");
        string pwsh = Environment.GetEnvironmentVariable("ProgramFiles") + @"\PowerShell\7";
        if (modules != pwsh + "/Modules;" + system + "/System32/WindowsPowerShell/v1.0/Modules")
            return 84;
        Console.WriteLine("probe stdout sentinel");
        Console.Error.WriteLine("probe stderr sentinel");
        File.WriteAllText("argv.ok", "ok");
        if (mode == "nonzero") return 17;
        if (mode == "timeout") WaitWithChild();
        string unity = Path.Combine(Environment.GetEnvironmentVariable("ProgramData"), "Unity");
        Directory.CreateDirectory(unity);
        File.WriteAllText(Path.Combine(unity, "Unity_lic.ulf"), "dummy grant");
        return 0;
    }

    static bool VerifyWrapper()
    {
        using (var self = new ManagementObject("Win32_Process.Handle='" + Process.GetCurrentProcess().Id + "'"))
        using (var parent = new ManagementObject("Win32_Process.Handle='" + self["ParentProcessId"] + "'"))
        {
            string wrapper = (string)parent["CommandLine"];
            var token = wrapper.Split(' ').Last();
            string command = Encoding.Unicode.GetString(Convert.FromBase64String(token));
            if (wrapper.Contains(Username) || wrapper.Contains(Password) ||
                command.Contains(Username) || command.Contains(Password) ||
                !((string)parent["ExecutablePath"]).Equals(Path.Combine(
                    Environment.GetEnvironmentVariable("ProgramFiles"), "PowerShell", "7", "pwsh.exe"),
                    StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    static void WaitWithChild()
    {
        string executable = Process.GetCurrentProcess().MainModule.FileName;
        using (var child = Process.Start(new ProcessStartInfo(executable, "--child") { UseShellExecute = false }))
        {
            File.WriteAllText("descendant.pid", child.Id.ToString());
            Thread.Sleep(Timeout.Infinite);
        }
    }
}
