namespace S7.DataLink.Test.Models;

public static class PlcTestConstants
{
    public const string NormalRead = "normal-read";
    public const string SharedTrigger = "shared-trigger";
    public const string LongRunningTimeout = "long-running-timeout";
    public const string SocketReconnect = "socket-reconnect";
    public const string DelayedWrite = "delayed-write";

    public const string Host = "127.0.0.1";
    public const int Port = 102;
    public const short Rack = 0;
    public const short Slot = 0;

    public const int NormalReadStartByte = 0;
    public const int DelayedWriteStartByte = 4;
    public const float DelayedWriteValue = 123.456F;
    public const float FloatTolerance = 0.001F;
}
