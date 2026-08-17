namespace SharedExp
{
    public class XpGainMessage
    {
        public string Which { get; set; }
        public int HowMuch { get; set; }
        public XpGainMessage() { }
        public XpGainMessage(string which, int howMuch)
        {
            Which = which;
            HowMuch = howMuch;
        }
    }
}
