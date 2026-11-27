namespace QTKD.Api.Domain;

public enum CustomerStatus
{
    Active,
    Inactive
}

/// <summary>
/// Trạng thái hợp đồng theo sơ đồ trạng thái Phase 1.
/// Tuần 05 chỉ cần Draft; các trạng thái còn lại khai báo sẵn để tuần 06 dùng (CTR-01/02/03).
/// </summary>
public enum ContractStatus
{
    Draft,
    PendingApproval,
    RevisionRequested,
    Approved,
    Rejected,
    Active
}
