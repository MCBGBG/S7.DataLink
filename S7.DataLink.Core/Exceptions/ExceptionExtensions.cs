using System.IO;
using System.Net.Sockets;
using S7.Net;

namespace S7.DataLink.Core.Exceptions;

/// <summary>
/// 异常判断扩展。
/// </summary>
internal static class ExceptionExtensions
{
    /// <summary>
    /// 判断异常是否表示 PLC 通讯连接已经不可继续使用。
    /// </summary>
    /// <param name="exception">需要判断的异常。</param>
    /// <returns>需要重建 PLC 连接时返回 true。</returns>
    public static bool IsPlcCommunicationException(this Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is IOException
                or SocketException
                or PlcCommunicationException
                or TPKTInvalidException
                or TPDUInvalidException
                or WrongNumberOfBytesException)
            {
                return true;
            }

            if (current is PlcException
                {
                    ErrorCode: ErrorCode.ConnectionError or ErrorCode.IPAddressNotAvailable
                })
            {
                return true;
            }
        }

        return false;
    }
}
