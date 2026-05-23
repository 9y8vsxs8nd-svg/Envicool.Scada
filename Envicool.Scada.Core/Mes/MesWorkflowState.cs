namespace Envicool.Scada.Core.Mes;

public enum MesWorkflowState
{
    Idle,
    CheckingStation,
    Testing,
    Uploading,
    PassingStation,
    PassFailed,
    Completed,
    Error
}
