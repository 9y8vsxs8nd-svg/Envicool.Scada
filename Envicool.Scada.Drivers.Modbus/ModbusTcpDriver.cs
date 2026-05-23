using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;
using DeviceCommunicationSettings = Envicool.Scada.Core.DeviceCommunicationSettings;
using Envicool.Scada.Drivers.Modbus.Internal;
using HslCommunication.Core;
using HslCommunication.ModBus;

namespace Envicool.Scada.Drivers.Modbus;

/// <summary>
/// Modbus TCP 驱动，基于 HslCommunication <see cref="ModbusTcpNet"/>。
/// </summary>
public sealed class ModbusTcpDriver : IDriver
{
    private readonly ConnectionConfig _config;
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private ModbusTcpNet? _client;

    public ModbusTcpDriver(ConnectionConfig config)
    {
        _config = config;
        ConnectionId = config.Id;
        Protocol = ProtocolType.ModbusTcp;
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

            var host = _config.Host ?? "127.0.0.1";
            var port = _config.Port > 0 ? _config.Port : 502;
            var station = ParseStation(_config);

            _client = new ModbusTcpNet(host, port, station)
            {
                ConnectTimeOut = _config.TimeoutMs,
                ReceiveTimeOut = _config.TimeoutMs,
                AddressStartWithZero = true,
                DataFormat = ParseDataFormat(_config)
            };

            var result = await Task.Run(() => _client.ConnectServer(), cancellationToken);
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
            _client?.ConnectClose();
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
            _client?.ConnectClose();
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
                .Select(r => new ReadResult(r.TagId, null, TagQuality.NotConnected, "Modbus TCP not connected."))
                .ToList();
        }

        var settings = DeviceCommunicationSettings.From(_config);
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
            return new WriteResult(false, "Modbus TCP not connected.");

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
