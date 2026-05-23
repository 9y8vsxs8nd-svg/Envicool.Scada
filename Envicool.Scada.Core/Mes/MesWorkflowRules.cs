namespace Envicool.Scada.Core.Mes;

public static class MesWorkflowRules
{
    /// <summary>是否允许扫描新条码（上一件未完成时禁止，防混测）。</summary>
    public static bool CanAcceptNewBarcode(MesWorkflowState state) =>
        state is MesWorkflowState.Idle
            or MesWorkflowState.Completed
            or MesWorkflowState.Error;

    /// <summary>是否处于进行中的过站流程（含工站检查、测试、上传、过站）。</summary>
    public static bool IsWorkflowBusy(MesWorkflowState state) =>
        state is MesWorkflowState.CheckingStation
            or MesWorkflowState.Testing
            or MesWorkflowState.Uploading
            or MesWorkflowState.PassingStation
            or MesWorkflowState.PassFailed;
}
