namespace SharedExp
{
    public class UpdateConfigMessage
    {
        public bool SplitExp { get; set; }
        public bool UseLuck { get; set; }

        public UpdateConfigMessage() { }
        public UpdateConfigMessage(bool splitExp, bool useLuck)
        {
            SplitExp = splitExp;
            UseLuck = useLuck;
        }
    }
}
