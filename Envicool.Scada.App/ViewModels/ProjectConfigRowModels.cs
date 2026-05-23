using System.Globalization;
using Envicool.Scada.App;
using Envicool.Scada.Core;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Infrastructure.Persistence;
using Prism.Mvvm;

namespace Envicool.Scada.App.ViewModels;

/// <summary>工程配置页 — 单台设备连接（绑定设备参数表单）。</summary>
public sealed class ProjectConfigDeviceRow : BindableBase
{
    private string _name = string.Empty;
    private ProtocolType _protocol = ProtocolType.ModbusTcp;
    private string? _host;
    private int _port = 502;
    private string? _serialPort;
    private int _timeoutMs = 3000;
    private int _unitId = 1;
    private string? _dataFormat;
    private int _baudRate = 9600;
    private string _parity = "None";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public ProtocolType Protocol
    {
        get => _protocol;
        set
        {
            if (!SetProperty(ref _protocol, value))
                return;
            DeviceProtocolCatalog.ApplyDefaults(value, port => Port = port);
        }
    }

    public string? Host
    {
        get => _host;
        set => SetProperty(ref _host, value);
    }

    public int Port
    {
        get => _port;
        set => SetProperty(ref _port, value);
    }

    public string? SerialPort
    {
        get => _serialPort;
        set => SetProperty(ref _serialPort, value);
    }

    public int TimeoutMs
    {
        get => _timeoutMs;
        set => SetProperty(ref _timeoutMs, value);
    }

    public int BaudRate
    {
        get => _baudRate;
        set => SetProperty(ref _baudRate, value);
    }

    public string Parity
    {
        get => _parity;
        set => SetProperty(ref _parity, value);
    }

    /// <summary>Modbus 从站号（单元标识），默认 1。</summary>
    public int UnitId
    {
        get => _unitId;
        set => SetProperty(ref _unitId, value);
    }

    /// <summary>Modbus 浮点字节序（表单未展示，读写配置时保留）。</summary>
    public string? DataFormat
    {
        get => _dataFormat;
        set => SetProperty(ref _dataFormat, value);
    }

    public static ProjectConfigDeviceRow CreateDefault(int index) =>
        new()
        {
            Name = "新设备",
            Protocol = ProtocolType.ModbusTcp,
            Host = "127.0.0.1",
            Port = 502,
            TimeoutMs = 3000,
            UnitId = 1
        };

    public static ProjectConfigDeviceRow From(ConnectionConfig config) =>
        new()
        {
            Name = config.Name,
            Protocol = config.Protocol,
            Host = config.Host,
            Port = config.Port > 0 ? config.Port : 502,
            SerialPort = config.SerialPort ?? "COM1",
            TimeoutMs = config.TimeoutMs > 0 ? config.TimeoutMs : 3000,
            UnitId = config.UnitId > 0 ? config.UnitId : 1,
            DataFormat = config.DataFormat,
            BaudRate = config.BaudRate > 0 ? config.BaudRate : 9600,
            Parity = string.IsNullOrWhiteSpace(config.Parity) ? "None" : config.Parity
        };

    public ConnectionConfig ToConnectionConfig(string connectionId) =>
        new()
        {
            Id = connectionId,
            Name = Name,
            Protocol = Protocol,
            Host = Host,
            Port = Port,
            SerialPort = SerialPort,
            TimeoutMs = TimeoutMs,
            UnitId = UnitId > 0 ? UnitId : 1,
            DataFormat = DataFormat,
            BaudRate = BaudRate,
            Parity = Parity
        };
}

/// <summary>工程配置页 — 采集点位行（绑定点位列表与编辑表单）。</summary>
public sealed class ProjectConfigTagRow : BindableBase
{
    private string _id = string.Empty;
    private string _name = string.Empty;
    private string _deviceId = string.Empty;
    private string _address = string.Empty;
    private string _dataType = TagDataType.Int16.ToString();
    private int _scanRateMs = 500;
    private double _scale = 1.0;
    private string _scaleText = "1.0";
    private string _unit = string.Empty;
    private AccessMode _access = AccessMode.Read;
    private bool _uploadEnabled = true;

    public string Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    public string DataType
    {
        get => _dataType;
        set => SetProperty(ref _dataType, value);
    }

    public int ScanRateMs
    {
        get => _scanRateMs;
        set => SetProperty(ref _scanRateMs, value);
    }

    public double Scale
    {
        get => _scale;
        set
        {
            var normalized = NormalizeScale(value);
            if (!SetProperty(ref _scale, normalized))
                return;
            SetProperty(ref _scaleText, FormatScale(normalized), nameof(ScaleText));
        }
    }

    public string ScaleText
    {
        get => _scaleText;
        set
        {
            if (!SetProperty(ref _scaleText, value))
                return;
            var parsed = TryParseScale(value, out var scale) ? scale : 1.0;
            SetProperty(ref _scale, parsed, nameof(Scale));
        }
    }

    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    public static ProjectConfigTagRow From(TagDefinition definition) =>
        new()
        {
            Id = definition.Id,
            Name = definition.Name,
            _deviceId = definition.DeviceId,
            Address = definition.Address,
            DataType = definition.DataType.ToString(),
            ScanRateMs = definition.ScanRateMs,
            Scale = definition.Scale > 0 ? definition.Scale : 1.0,
            Unit = definition.Unit ?? string.Empty,
            _access = definition.Access,
            _uploadEnabled = definition.UploadEnabled
        };

    public TagDefinition ToDefinition(string deviceId) =>
        new()
        {
            Id = Id,
            Name = Name,
            DeviceId = deviceId,
            Address = Address,
            DataType = Enum.TryParse<TagDataType>(DataType, true, out var dataType) ? dataType : default,
            ScanRateMs = ScanRateMs,
            Scale = Scale > 0 ? Scale : 1.0,
            Unit = Unit ?? string.Empty,
            Access = _access,
            UploadEnabled = _uploadEnabled
        };

    private static double NormalizeScale(double value) => value > 0 ? value : 1.0;

    private static bool TryParseScale(string? text, out double scale)
    {
        scale = 1.0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out scale)
            || double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out scale))
        {
            if (scale > 0)
                return true;
        }

        scale = 1.0;
        return false;
    }

    private static string FormatScale(double value)
    {
        var scale = NormalizeScale(value);
        return scale switch
        {
            0.01 => "0.01",
            0.1 => "0.1",
            1.0 => "1.0",
            10 => "10",
            100 => "100",
            _ => scale.ToString(CultureInfo.InvariantCulture)
        };
    }
}
