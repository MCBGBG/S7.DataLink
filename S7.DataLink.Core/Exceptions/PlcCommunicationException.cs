namespace S7.DataLink.Core.Exceptions;

/// <summary>
/// 表示当前 PLC 连接已经无法继续用于通讯。
/// </summary>
internal class PlcCommunicationException : DataLinkException
{
    public PlcCommunicationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
