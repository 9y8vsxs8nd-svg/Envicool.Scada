using Envicool.Scada.Core;
using Envicool.Scada.Core.Drivers;
using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Drivers.Modbus;

public sealed class ModbusDriverFactory : IDriverFactory
{
    public bool CanCreate(ProtocolType protocol) =>
        protocol is ProtocolType.ModbusTcp or ProtocolType.ModbusRtu;

    public IDriver Create(ConnectionConfig config) =>
        config.Protocol switch
        {
            ProtocolType.ModbusTcp => new ModbusTcpDriver(config),
            ProtocolType.ModbusRtu => new ModbusRtuDriver(config),
            _ => throw new NotSupportedException($"Protocol {config.Protocol} is not supported by Modbus driver factory.")
        };
}
