using S7.DataLink.Core.Exceptions;
using S7.Net;

namespace S7.DataLink.Core.Models;

/// <summary>
/// 数据点模型
/// </summary>
public class DataPointModel
{
    /// <summary>
    /// 区域
    /// </summary>
    public DataType Area { get; }

    /// <summary>
    /// 区块号
    /// </summary>
    public int AreaNumber { get; }

    /// <summary>
    /// 起始偏移量
    /// </summary>
    public int StartByte { get; }

    /// <summary>
    /// 位偏移量
    /// </summary>
    public int BitOffset { get; }

    /// <summary>
    /// 数据值
    /// </summary>
    public object Value { get; }


    /// <summary>
    /// 数据点模型
    /// </summary>
    /// <param name="area">区域</param>
    /// <param name="areaNumber">区域编号</param>
    /// <param name="startByte">起始字节</param>
    /// <param name="value">值</param>
    /// <param name="bitOffset">位偏移量</param>
    public DataPointModel(DataType area, int areaNumber, int startByte, object value, int bitOffset = -1)
    {
        Area = area;
        AreaNumber = areaNumber;
        StartByte = startByte;
        BitOffset = bitOffset;
        Value = value;
    }

    /// <summary>
    /// 数据点模型 <br/>
    /// 地址形如：DB1.0.0 或 DB1.0
    /// </summary>
    /// <param name="address">地址</param>
    /// <param name="value">值</param>
    public DataPointModel(string address, object value)
    {
        // 解析模型
        if (string.IsNullOrEmpty(address)) throw new DataLinkException("地址不能为空");
        if (address.Length < 5 || !address.Contains('.')) throw new DataLinkException("地址格式错误");

        // 分割
        var split = address.Split('.');

        // 第一块包含 区域 和 区域编号
        if (split[0].Length < 3) throw new DataLinkException("区域格式错误");
        var dbStr = split[0][..2];
        Area = dbStr switch
        {
            "DB" => DataType.DataBlock,
            "CT" => DataType.Counter,
            "IN" => DataType.Input,
            "OT" => DataType.Output,
            "ME" => DataType.Memory,
            "TM" => DataType.Timer,
            _ => throw new DataLinkException("区域格式错误"),
        };

        if (!int.TryParse(split[0][2..], out var areaNumber)) throw new DataLinkException("区域编号格式错误");
        AreaNumber = areaNumber;

        // 第二块包含 起始字节
        if (!int.TryParse(split[1], out var startByte)) throw new DataLinkException("起始字节格式错误");
        StartByte = startByte;

        // 假如有第三块，则为位偏移量
        if (split.Length > 2)
        {
            if (!int.TryParse(split[2], out var bitOffset)) throw new DataLinkException("位偏移量格式错误");
            BitOffset = bitOffset;
        }
        else
        {
            BitOffset = -1;
        }

        Value = value;
    }

    /// <summary>
    /// 数据点模型
    /// </summary>
    /// <param name="point">数据点</param>
    /// <param name="value">值</param>
    public DataPointModel(DataPointModel point, object value)
    {
        Area = point.Area;
        AreaNumber = point.AreaNumber;
        StartByte = point.StartByte;
        BitOffset = point.BitOffset;
        Value = value;
    }

    private string GetAreaName(DataType area)
    {
        return area switch
        {
            DataType.DataBlock => "DB",
            DataType.Counter => "CT",
            DataType.Input => "IN",
            DataType.Output => "OT",
            DataType.Memory => "ME",
            DataType.Timer => "TM",
            _ => throw new DataLinkException("区域格式错误"),
        };
    }

    public override string ToString()
    {
        var bitOffsetDisplay = BitOffset < 0 ? 0 : BitOffset;

        return string.Concat(
            GetAreaName(Area),
            AreaNumber, ".",
            StartByte, ".",
            bitOffsetDisplay, ":[",
            Value.ToString(),
            "]"
        );
    }
}