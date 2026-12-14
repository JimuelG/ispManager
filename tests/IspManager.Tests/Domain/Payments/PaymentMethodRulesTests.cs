using IspManager.Domain.Payments;

namespace IspManager.Tests.Domain.Payments;

public class PaymentMethodRulesTests
{
    [Fact]
    public void Cash_needs_no_reference_and_is_verified_when_recorded()
    {
        Assert.False(PaymentMethod.Cash.RequiresReferenceNumber());
        Assert.True(PaymentMethod.Cash.IsVerifiedWhenRecorded());
    }

    [Theory]
    [InlineData(PaymentMethod.GCash)]
    [InlineData(PaymentMethod.BankTransfer)]
    [InlineData(PaymentMethod.GoTyme)]
    [InlineData(PaymentMethod.QrPh)]
    [InlineData(PaymentMethod.Other)]
    public void Non_cash_needs_a_reference_and_starts_pending(PaymentMethod method)
    {
        Assert.True(method.RequiresReferenceNumber());
        Assert.False(method.IsVerifiedWhenRecorded());
    }
}