namespace SharedExp
{
   
    public class UpdateConfigMessage
        {
            public bool SplitExp { get; set; }
            public bool CatchUpExp { get; set; }
            public bool UseLuck { get; set; }
            
            public UpdateConfigMessage() { }
            public UpdateConfigMessage(bool splitExp)
            {
                SplitExp = splitExp;
            }
               public UpdateConfigMessage(bool splitExp ,bool catchUpExp,bool useLuck)
            {
                SplitExp = splitExp;
                CatchUpExp = catchUpExp;
                UseLuck = useLuck;
            }
        }
}
