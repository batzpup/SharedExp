namespace SharedExp
{
     public enum ConfigLogLevel
    {
        None,
        Debug,
        Warn,
        Error,
    }
    public class ModConfig
    {
        public bool SplitBetweenPlayers { get; set; }
        public bool EnableCatchupExp { get; set; } = true;
        public bool UseLuck { get; set; } = false;
        public bool ResetLuck { get; set; } = false;
        public ConfigLogLevel LogLevel { get; set; } = ConfigLogLevel.None;

        public bool ShouldLog(ConfigLogLevel level)
        {
            return LogLevel != ConfigLogLevel.None && LogLevel <= level;
        }
    }
}
