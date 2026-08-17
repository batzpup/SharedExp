namespace SharedExp;

public class MasteryLevelMessage
{
    public uint HowMuch { get; set; }
    public MasteryLevelMessage() { }
    public MasteryLevelMessage( uint howMuch)
    {
        HowMuch = howMuch;
    }
}