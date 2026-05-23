using Envicool.Scada.Core.Models;

namespace Envicool.Scada.Core.Drivers;

public interface IDriverFactory
{
    bool CanCreate(ProtocolType protocol);
    IDriver Create(ConnectionConfig config);
}
