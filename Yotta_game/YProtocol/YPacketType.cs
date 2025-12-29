namespace YProtocol
{
    public enum YPacketType : ushort
    {
        Join = 1,
        Move = 2,
        State = 3,
        Players = 4,
        Win = 5,
        Error = 6
    }
}