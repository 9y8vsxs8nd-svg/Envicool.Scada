using System.IO.Ports;
using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;
using Envicool.Scada.Drivers.Modbus.Internal;
using HslCommunication.Core;
using HslCommunication.ModBus;

namespace Envicool.Scada.Drivers.Modbus;

/// <summary>
/// Modbus RTU 驱动，基于 HslCommunication <see cref="ModbusRtu"/>。
/// </summary>
public sealed class ModbusRtuDriver : IDriver
{
    private readonly ConnectionConfig _config;
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private ModbusRtu? _client;

    public ModbusRtuDriver(ConnectionConfig config)
    {
        _config = config;
        ConnectionId = config.Id;
        Protocol = ProtocolType.ModbusRtu;
    }

    public string ConnectionId { get; }
    public ProtocolType Protocol { get; }
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            if (State == ConnectionState.Connected)
                return;

            State = ConnectionState.Connecting;

            var station = ParseStation(_config);
            var portName = _config.SerialPort ?? "COM1";
            var baudRate = _config.BaudRate > 0 ? _config.BaudRate : 9600;
            var dataBits = _config.DataBits is > 0 and <= 8 ? _config.DataBits : 8;
            var stopBits = Enum.TryParse<StopBits>(_config.StopBits, true, out var sb) ? sb : StopBits.One;
            var parity = Enum.TryParse<Parity>(_config.Parity, true, out var py) ? py : Parity.None;

            _client = new ModbusRtu(station)
            {
                ReceiveTimeOut = _config.TimeoutMs,
                AddressStartWithZero = true,
                DataFormat = ParseDataFormat(_config)
            };

            _client.SerialPortInni(portName, baudRate, dataBits, stopBits, parity);

            var result = await Task.Run(() => _client.Open(), cancellationToken);
            if (!result.IsSuccess)
            {
                State = ConnectionState.Faulted;
                throw new InvalidOperationException(result.Message);
            }

            State = ConnectionState.Connected;
        }
        catch
        {
            State = ConnectionState.Faulted;
            _client?.Close();
            _client = null;
            throw;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            _client?.Close();
            _client = null;
            State = ConnectionState.Disconnected;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async Task<IReadOnlyList<ReadResult>> ReadAsync(
        IReadOnlyList<ReadRequest> requests,
        CancellationToken cancellationToken = default)
    {
        if (_client is null || State != ConnectionState.Connected)
        {
            return requests
                .Select(r => new ReadResult(r.TagId, null, TagQuality.NotConnected, "Modbus RTU not connected."))
                .ToList();
        }

        var settings = Core.DeviceCommunicationSettings.From(_config);
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            return ModbusBatchReader.Read(_client, requests, settings.MaxBatchRegisterCount);
        }
        catch (Exception ex)
        {
            State = ConnectionState.Faulted;
            return requests
                .Select(r => new ReadResult(r.TagId, null, TagQuality.Bad, ex.Message))
                .ToList();
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async Task<WriteResult> WriteAsync(
        WriteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_client is null || State != ConnectionState.Connected)
            return new WriteResult(false, "Modbus RTU not connected.");

        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            return HslModbusOperations.Write(_client, request);
        }
        catch (Exception ex)
        {
            State = ConnectionState.Faulted;
            return new WriteResult(false, ex.Message);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _ioLock.Dispose();
    }

    private static byte ParseStation(ConnectionConfig config) =>
        (byte)Math.Clamp(config.UnitId, 1, 247);

    private static DataFormat ParseDataFormat(ConnectionConfig config) =>
        !string.IsNullOrWhiteSpace(config.DataFormat)
        && Enum.TryParse<DataFormat>(config.DataFormat, true, out var format)
            ? format
            : DataFormat.ABCD;
}
