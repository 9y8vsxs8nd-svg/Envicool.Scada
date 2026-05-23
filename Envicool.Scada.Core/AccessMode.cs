namespace Envicool.Scada.Core;

[Flags]
public enum AccessMode
{
    None = 0,
    Read = 1,
    Write = 2,
    ReadWrite = Read | Write
}
