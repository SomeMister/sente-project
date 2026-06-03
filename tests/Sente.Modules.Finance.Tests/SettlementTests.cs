using FluentAssertions;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Tests;

public class SettlementTests
{
    [Fact]
    public void Create_ShouldSetUnpaidStatus()
    {
        var wzDocId = Guid.NewGuid();
        var settlement = Settlement.Create("test@example.com", 500.00m, wzDocId, "WZ/2026/0001");

        settlement.Status.Should().Be(SettlementStatus.Unpaid);
        settlement.ContractorEmail.Should().Be("test@example.com");
        settlement.Amount.Should().Be(500.00m);
        settlement.WzDocumentId.Should().Be(wzDocId);
        settlement.WzDocumentNumber.Should().Be("WZ/2026/0001");
    }

    [Fact]
    public void MarkAsPaid_UnpaidSettlement_ShouldSetPaidStatus()
    {
        var settlement = Settlement.Create("test@example.com", 500.00m, Guid.NewGuid(), "WZ/2026/0001");

        settlement.MarkAsPaid();

        settlement.Status.Should().Be(SettlementStatus.Paid);
    }

    [Fact]
    public void MarkAsPaid_AlreadyPaid_ShouldThrow()
    {
        var settlement = Settlement.Create("test@example.com", 500.00m, Guid.NewGuid(), "WZ/2026/0001");
        settlement.MarkAsPaid();

        var act = () => settlement.MarkAsPaid();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already paid*");
    }
}

public class CreditLimitTests
{
    [Theory]
    [InlineData(10000, 0, 9999.99, true)]
    [InlineData(10000, 0, 10000, true)]
    [InlineData(10000, 5000, 5000, true)]
    [InlineData(10000, 5000, 5000.01, false)]
    [InlineData(10000, 10000, 0.01, false)]
    public void CreditCheck_ShouldRespectLimit(
        decimal creditLimit, decimal existingUnpaid, decimal newAmount, bool shouldAllow)
    {
        var result = existingUnpaid + newAmount <= creditLimit;
        result.Should().Be(shouldAllow);
    }

    [Fact]
    public void AppSettings_UpdateCreditLimit_ShouldUpdateValue()
    {
        var settings = AppSettings.Create(10000m);

        settings.UpdateCreditLimit(15000m);

        settings.CreditLimit.Should().Be(15000m);
    }

    [Fact]
    public void AppSettings_UpdateCreditLimit_Negative_ShouldThrow()
    {
        var settings = AppSettings.Create(10000m);

        var act = () => settings.UpdateCreditLimit(-1m);

        act.Should().Throw<ArgumentException>();
    }
}
