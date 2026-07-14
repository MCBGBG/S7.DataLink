namespace S7.DataLink.Core.Exceptions;

/// <summary>
/// DataLink 基础异常类
/// </summary>
public class DataLinkException  : Exception
{
    public DataLinkException(string message) : base(message) {}
    
    public DataLinkException(string message, Exception innerException) : base(message, innerException) {}
    
    public DataLinkException() : base() {}
}