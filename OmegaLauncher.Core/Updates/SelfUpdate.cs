using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;

namespace OmegaLauncher.Core.Updates
{
    /// <summary>
    /// Replaces the running launcher program with a downloaded one. A running program cannot be overwritten on Windows, but it can be renamed:
    /// the old file moves aside to ".old", the new file takes its name, and the new launcher is started. The ".old" file is deleted on the next start.
    /// </summary>
    public static class SelfUpdate
    {
        public const string ProgramName = "OmegaLauncher";

        public static string CurrentExecutablePath => Environment.ProcessPath;

        /// <summary>
        /// True once this running launcher has put a new program in its own place. The launcher is one file that holds .NET too, and .NET
        /// reads each part from that file the first time it is needed. After the swap that file is the new launcher, so this process can't
        /// load anything it hasn't used yet (on Linux the first game launch needs System.IO.Pipes: "Could not load file or assembly"). It
        /// must be restarted; nothing else is safe.
        /// </summary>
        public static bool ReplacedThisSession { get; private set; }

        /// <summary>
        /// Call before <see cref="Install"/>: loads what <see cref="Restart"/> needs while the launcher's own file is still the running one.
        /// On Linux it starts a harmless process (/bin/true) through the same code the restart and the game launch use; starting a process
        /// is what needs parts that nothing else in the launcher has used by then.
        /// </summary>
        public static void PrepareForSwap()
        {
            _ = typeof(System.IO.Pipes.AnonymousPipeClientStream).Assembly;
            _ = typeof(Win32Exception).Assembly;

            if (OperatingSystem.IsWindows())
                return;

            try
            {
                ProcessStartInfo startInfo = new("/bin/true") { UseShellExecute = false, WorkingDirectory = Environment.CurrentDirectory };
                startInfo.ArgumentList.Add("warm-up");
                startInfo.Environment["OMEGA_LAUNCHER_WARMUP"] = "1";
                using Process process = Process.Start(startInfo);
                process?.WaitForExit(5000);
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
            {
                // No /bin/true: the parts loaded above are the ones a process start was missing (12-18 player report).
            }
        }

        /// <summary>False when running from source through the dotnet host or under another name, where swapping the "program" would break the SDK.</summary>
        public static bool IsSupported
        {
            get
            {
                string path = CurrentExecutablePath;
                return string.IsNullOrEmpty(path) == false &&
                       string.Equals(Path.GetFileNameWithoutExtension(path), ProgramName, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static Version CurrentVersion
        {
            get
            {
                Version version = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0);
                return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
            }
        }

        /// <summary>Where the downloaded launcher is stored until it is installed.</summary>
        public static string DownloadPath => CurrentExecutablePath + ".new";

        /// <summary>Deletes leftovers of an earlier update. Failures are ignored: a file still in use is removed on a later start.</summary>
        public static void CleanUpLeftovers()
        {
            string path = CurrentExecutablePath;
            if (IsSupported == false)
                return;

            foreach (string suffix in new[] { ".old", ".new", ".new.part" })
            {
                try
                {
                    string leftover = path + suffix;
                    if (File.Exists(leftover))
                        File.Delete(leftover);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }

        /// <summary>Puts <paramref name="newFile"/> in place of <paramref name="currentExecutable"/>, keeping the old program as ".old". Rolls back if anything fails.</summary>
        public static void Install(string currentExecutable, string newFile)
        {
            if (File.Exists(newFile) == false)
                throw new IOException("The downloaded launcher is missing.");

            string oldPath = currentExecutable + ".old";

            if (File.Exists(oldPath))
                File.Delete(oldPath);

            File.Move(currentExecutable, oldPath);

            try
            {
                File.Move(newFile, currentExecutable);
                ReplacedThisSession = true;

                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(currentExecutable,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                        UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                }
            }
            catch
            {
                // Put the working launcher back before reporting the failure.
                if (File.Exists(currentExecutable))
                    File.Delete(currentExecutable);

                File.Move(oldPath, currentExecutable);
                ReplacedThisSession = false;
                throw;
            }
        }

        /// <summary>Starts the (new) launcher with the same command line arguments.</summary>
        public static void Restart()
        {
            // runs after the swap: only code PrepareForSwap has already run (no LINQ or anything else that may not be loaded yet)
            ProcessStartInfo startInfo = new(CurrentExecutablePath) { UseShellExecute = false, WorkingDirectory = Environment.CurrentDirectory };
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 1; i < arguments.Length; i++)
                startInfo.ArgumentList.Add(arguments[i]);

            Process.Start(startInfo);
        }
    }
}
