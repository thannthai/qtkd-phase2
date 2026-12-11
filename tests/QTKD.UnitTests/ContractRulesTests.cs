using QTKD.Api.Domain;

namespace QTKD.UnitTests;

/// <summary>
/// Unit test các quy tắc CTR-01, CTR-02, CTR-03 (không dùng database).
/// Mỗi quy tắc có ít nhất một trường hợp đúng và một trường hợp sai.
/// </summary>
[Trait("Category", "Unit")]
public class ContractRulesTests
{
    // ---------- helper ----------
    private static Contract ValidContract() => new()
    {
        Id = Guid.NewGuid(),
        ContractNo = "HD-TEST",
        StartDate = new DateOnly(2026, 10, 1),
        EndDate = new DateOnly(2027, 9, 30),
        Status = ContractStatus.Draft,
        Content = "Nội dung hợp đồng",
        Customer = new Customer { Id = Guid.NewGuid(), Name = "KH", Status = CustomerStatus.Active },
        Attachments = { new ContractAttachment { Id = Guid.NewGuid(), FileName = "a.pdf" } }
    };

    private static string[] Codes(Contract c) =>
        ContractRules.CheckSubmissionRequirements(c).Select(v => v.Code).ToArray();

    // ---------- CTR-01: chỉ sửa ở Draft hoặc RevisionRequested ----------
    [Theory]
    [InlineData(ContractStatus.Draft)]
    [InlineData(ContractStatus.RevisionRequested)]
    public void CTR01_CanEdit_True_khi_Draft_hoac_RevisionRequested(ContractStatus status)
        => Assert.True(ContractRules.CanEdit(status));

    [Theory]
    [InlineData(ContractStatus.PendingApproval)]
    [InlineData(ContractStatus.Approved)]
    [InlineData(ContractStatus.Rejected)]
    [InlineData(ContractStatus.Active)]
    public void CTR01_CanEdit_False_o_cac_trang_thai_con_lai(ContractStatus status)
        => Assert.False(ContractRules.CanEdit(status));

    [Fact]
    public void CTR01_Chi_dung_hai_trang_thai_duoc_sua()
    {
        var editable = Enum.GetValues<ContractStatus>().Where(ContractRules.CanEdit).ToArray();
        Assert.Equal(new[] { ContractStatus.Draft, ContractStatus.RevisionRequested }, editable);
    }

    // ---------- CTR-03: không chuyển Draft thẳng sang Approved ----------
    [Fact]
    public void CTR03_Draft_sang_PendingApproval_duoc_phep()
        => Assert.True(ContractRules.CanTransition(ContractStatus.Draft, ContractStatus.PendingApproval));

    [Fact]
    public void CTR03_Draft_sang_Approved_bi_tu_choi()
        => Assert.False(ContractRules.CanTransition(ContractStatus.Draft, ContractStatus.Approved));

    [Fact]
    public void CTR03_Chi_co_dung_mot_chuyen_trang_thai_duoc_phep_la_Draft_sang_PendingApproval()
    {
        var all = Enum.GetValues<ContractStatus>();
        var allowed = (from f in all from t in all where ContractRules.CanTransition(f, t) select (f, t)).ToArray();
        Assert.Equal(new[] { (ContractStatus.Draft, ContractStatus.PendingApproval) }, allowed);
    }

    // ---------- CTR-02: điều kiện để được gửi ----------
    [Fact]
    public void CTR02_Hop_dong_day_du_khong_co_vi_pham()
        => Assert.Empty(ContractRules.CheckSubmissionRequirements(ValidContract()));

    [Fact]
    public void CTR02_Thieu_noi_dung_tra_ve_CONTENT_REQUIRED()
    {
        var c = ValidContract(); c.Content = null;
        Assert.Equal(new[] { "CONTENT_REQUIRED" }, Codes(c));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CTR02_Noi_dung_rong_hoac_chi_khoang_trang_bi_coi_la_thieu(string content)
    {
        var c = ValidContract(); c.Content = content;
        Assert.Equal(new[] { "CONTENT_REQUIRED" }, Codes(c));
    }

    [Fact]
    public void CTR02_Thieu_tep_dinh_kem_tra_ve_ATTACHMENT_REQUIRED()
    {
        var c = ValidContract(); c.Attachments.Clear();
        Assert.Equal(new[] { "ATTACHMENT_REQUIRED" }, Codes(c));
    }

    [Fact]
    public void CTR02_Customer_Inactive_tra_ve_CUSTOMER_INVALID()
    {
        var c = ValidContract(); c.Customer.Status = CustomerStatus.Inactive;
        Assert.Equal(new[] { "CUSTOMER_INVALID" }, Codes(c));
    }

    [Fact]
    public void CTR02_Khong_co_Customer_tra_ve_CUSTOMER_INVALID()
    {
        var c = ValidContract(); c.Customer = null!;
        Assert.Equal(new[] { "CUSTOMER_INVALID" }, Codes(c));
    }

    [Fact]
    public void CTR02_Ngay_bat_dau_sau_ngay_ket_thuc_tra_ve_DATES_INVALID()
    {
        var c = ValidContract(); c.StartDate = new DateOnly(2027, 10, 1);
        Assert.Equal(new[] { "DATES_INVALID" }, Codes(c));
    }

    [Fact]
    public void CTR02_Ngay_bat_dau_bang_ngay_ket_thuc_khong_hop_le()
    {
        var c = ValidContract(); c.EndDate = c.StartDate;
        Assert.Equal(new[] { "DATES_INVALID" }, Codes(c));
    }

    [Fact]
    public void CTR02_Thieu_nhieu_dieu_kien_tra_ve_TAT_CA_khong_dung_o_loi_dau_tien()
    {
        var c = ValidContract();
        c.Customer.Status = CustomerStatus.Inactive;
        c.StartDate = new DateOnly(2028, 1, 1);
        c.Content = null;
        c.Attachments.Clear();

        Assert.Equal(
            new[] { "CUSTOMER_INVALID", "DATES_INVALID", "CONTENT_REQUIRED", "ATTACHMENT_REQUIRED" },
            Codes(c));
    }

    [Fact]
    public void CTR02_Vi_pham_co_thong_bao_de_hien_thi_cho_nguoi_dung()
        => Assert.All(
            ContractRules.CheckSubmissionRequirements(new Contract { Customer = null!, Content = null }),
            v => Assert.False(string.IsNullOrWhiteSpace(v.Message)));

    // ---------- Quy tắc phụ trợ ----------
    [Fact]
    public void Customer_Active_la_hop_le_va_null_hoac_Inactive_la_khong_hop_le()
    {
        Assert.True(ContractRules.IsCustomerValid(new Customer { Status = CustomerStatus.Active }));
        Assert.False(ContractRules.IsCustomerValid(new Customer { Status = CustomerStatus.Inactive }));
        Assert.False(ContractRules.IsCustomerValid(null));
    }
}
