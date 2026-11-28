using OmegaLauncher.Core.ClientManagement;
using System.Text;

namespace OmegaLauncher.Core.Models
{
    public enum Downloader
    {
        Robocopy,
        BitRaiderOrSolidState,     // SolidState replaced BitRaider in 1.11.0.281
        Steam
    }

    public enum LoggingLevel
    {
        NONE,
        CRITICAL,
        FATAL,
        ERROR,
        WARNING,
        INFORMATION,
        VERBOSE,
        EXTRA_VERBOSE,
        DEBUG
    }

    public enum LoggingChannel
    {
        ALL,
        ERROR,
        CORE,
        CORE_NET,
        CORE_JOBS_TP,
        GAME,
        PEER_CONNECTOR,
        DATASTORE,
        PROFILE,
        GAME_NETWORK,
        PAKFILE_SYSTEM,
        LOOT_MANAGER,
        GROUPING_SYSTEM,
        PROTOBUF_DUMPER,
        GAME_DATABASE,
        TRANSITION,
        AI,
        INVENTORY,
        MEMORY,
        MISSIONS,
        PATCHER,
        GENERATION,
        RESPAWN,
        SAVELOAD,
        FRONTEND,
        COMMUNITY,
        ACHIEVEMENTS,
        METRICS_HTTP_UPLOAD,
        CURRENCY_CONVERSION,
        MOBILE,
        UI,
        LEADERBOARD
    }

    public enum LoggingChannelState
    {
        Default = -1,
        Off = 0,
        On = 1
    }

    public class LaunchConfig
    {
        public int ServerIndex { get; set; }

        // General
        public bool NoStartupMovies { get; set; } = false;
        public bool NoSplash { get; set; } = false;
        public bool ForceCustomResolution { get; set; } = false;
        public int CustomResolutionX { get; set; } = 1920;
        public int CustomResolutionY { get; set; } = 1080;
        public bool NoHomeDirectory { get; set; } = false;

        public bool EnableLocaleOverride { get; set; } = false;
        public string LocaleOverride { get; set; } = "eng.all";

        public bool EnableAutoLogin { get; set; } = false;
        public string AutoLoginEmailAddress { get; set; } = "test1@test.com";
        public string AutoLoginPassword { get; set; } = "123";

        public string CustomArguments { get; set; } = string.Empty;

        // Logging
        public bool EnableLogging { get; set; } = false;
        public bool OverrideLoggingLevel { get; set; } = false;
        public LoggingLevel LoggingLevel { get; set; } = LoggingLevel.NONE;
        public Dictionary<LoggingChannel, LoggingChannelState> LoggingChannelStateDict { get; set; } = new();

        // Advanced
        public Downloader Downloader { get; set; } = Downloader.Robocopy;
        public bool Force32Bit { get; set; } = false;

        public bool NoSound { get; set; } = false;
        public bool NoAccount { get; set; } = false;
        public bool NoOptions { get; set; } = false;
        public bool NoStore { get; set; } = false;
        public bool NoCatalog { get; set; } = false;
        public bool NoNews { get; set; } = false;
        public bool NoLogout { get; set; } = false;

        public LaunchConfig()
        {
            // Initialize logging channels
            foreach (LoggingChannel channel in Enum.GetValues<LoggingChannel>())
                LoggingChannelStateDict.Add(channel, LoggingChannelState.Default);
        }

        public string[] ToLaunchArguments(ServerInfo serverInfo, ClientFlags flags)
        {
            List<string> argumentList = new();

            // This server only works with Robocopy: Steam and Solid State/BitRaider stall before the client ever contacts the server.
            // The Downloader property is kept so old config files still load, but its saved value is ignored here.
            if (flags.HasFlag(ClientFlags.BitRaider))
            {
                // Older versions of the game do not have -robocopy.
                argumentList.AddRange(["-nobitraider", "-nosteam"]);
            }
            else
            {
                argumentList.AddRange(["-robocopy", "-nosolidstate", "-nosteam"]);
            }

            if (serverInfo != null) argumentList.Add($"-siteconfigurl={serverInfo.SiteConfigUrl}");

            // General
            if (NoStartupMovies) argumentList.Add("-nostartupmovies");
            if (NoSplash) argumentList.Add("-nosplash");

            if (ForceCustomResolution)
            {
                argumentList.Add($"-ResX={CustomResolutionX}");
                argumentList.Add($"-ResY={CustomResolutionY}");
            }

            if (NoHomeDirectory)
                argumentList.Add("-nohomedir");

            if (EnableLocaleOverride)
                argumentList.Add($"-locale={LocaleOverride}");

            if (EnableAutoLogin)
            {
                argumentList.Add($"-emailaddress={AutoLoginEmailAddress}");
                argumentList.Add($"-password={AutoLoginPassword}");
            }

            if (string.IsNullOrWhiteSpace(CustomArguments) == false)
                argumentList.AddRange(CustomArguments.Split(' '));

            // Logging
            if (EnableLogging)
            {
                argumentList.Add("-log");

                if (OverrideLoggingLevel)
                    argumentList.Add($"-LoggingLevel={LoggingLevel}");

                string loggingChannelFilter = BuildLoggingChannelFilter();
                if (loggingChannelFilter.Length > 0)
                    argumentList.Add($"-LoggingChannels={loggingChannelFilter}");
            }

            // Advanced
            if (NoSound) argumentList.Add("-nosound");
            if (NoAccount) argumentList.Add("-noaccount");
            if (NoOptions) argumentList.Add("-nooptions");
            if (NoStore) argumentList.Add("-nostore");
            if (NoCatalog) argumentList.Add("-nocatalog");
            if (NoNews) argumentList.Add("-nonews");
            if (NoLogout) argumentList.Add("-nologout");

            return argumentList.ToArray();
        }

        private string BuildLoggingChannelFilter()
        {
            StringBuilder sb = new();

            foreach (var kvp in LoggingChannelStateDict)
            {
                if (kvp.Value > LoggingChannelState.Default)
                {
                    sb.Append(kvp.Value > 0 ? '+' : '-');
                    sb.Append(kvp.Key.ToString());
                    sb.Append(',');
                }
            }

            if (sb.Length > 0) sb.Length--;     // Remove the last comma
            return sb.ToString();
        }
    }
}
