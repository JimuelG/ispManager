using IspManager.Domain.Common;
using IspManager.Domain.Numbering;

namespace IspManager.Tests.Domain.Numbering;

public class DocumentCounterTests
{
    private static DocumentCounter NewInvoiceCounter() =>
        DocumentCounter.Create(DocumentType.Invoice, "INV-", 7);

    [Fact]
    public void The_default_counters_match_the_formats_in_the_brief()
    {
        var previews = DocumentCounter.CreateDefaults().ToDictionary(c => c.Type, c => c.Preview());

        Assert.Equal(4, previews.Count);
        Assert.Equal("ACC-000001", previews[DocumentType.AccountNumber]);
        Assert.Equal("INV-0000001", previews[DocumentType.Invoice]);
        Assert.Equal("OR-0000001", previews[DocumentType.OfficialReceipt]);
        Assert.Equal("JO-000001", previews[DocumentType.JobOrder]);
    }

    [Fact]
    public void Issue_returns_consecutive_numbers_and_counts_them()
    {
        var counter = NewInvoiceCounter();

        Assert.Equal("INV-0000001", counter.Issue());
        Assert.Equal("INV-0000002", counter.Issue());

        Assert.Equal(3L, counter.NextNumber);
        Assert.Equal(2L, counter.IssuedCount);
    }

    [Fact]
    public void A_starting_number_can_be_chosen()
    {
        var counter = DocumentCounter.Create(DocumentType.AccountNumber, "ACC-", 6, firstNumber: 501);

        Assert.Equal("ACC-000501", counter.Issue());
    }

    [Fact]
    public void Numbers_longer_than_the_padding_simply_grow()
    {
        var counter = DocumentCounter.Create(DocumentType.JobOrder, "JO-", 3, firstNumber: 999);

        Assert.Equal("JO-999", counter.Issue());
        Assert.Equal("JO-1000", counter.Issue());
    }

    [Fact]
    public void The_prefix_and_next_number_can_be_changed_before_any_number_is_issued()
    {
        var counter = NewInvoiceCounter();

        counter.Configure("BILL-", 1001);

        Assert.Equal("BILL-0001001", counter.Issue());
    }

    [Fact]
    public void The_prefix_and_next_number_are_locked_once_a_number_has_been_issued()
    {
        var counter = NewInvoiceCounter();
        counter.Issue();

        var error = Assert.Throws<DomainException>(() => counter.Configure("BILL-", 1001));

        Assert.Equal(
            "The invoice numbering can no longer be changed because numbers have already been issued.",
            error.Message);
        Assert.Equal("INV-", counter.Prefix);
        Assert.Equal(2L, counter.NextNumber);
    }

    [Theory]
    [InlineData("", 5L)]
    [InlineData("NEW-", 0L)]
    [InlineData("WAY-TOO-LONG-PREFIX-", 5L)]
    public void Bad_settings_are_refused_and_change_nothing(string prefix, long nextNumber)
    {
        var counter = NewInvoiceCounter();

        Assert.Throws<DomainException>(() => counter.Configure(prefix, nextNumber));

        Assert.Equal("INV-", counter.Prefix);
        Assert.Equal(1L, counter.NextNumber);
    }

    [Theory]
    [InlineData("", 6, 1L)]
    [InlineData("ACC-", 0, 1L)]
    [InlineData("ACC-", 13, 1L)]
    [InlineData("ACC-", 6, 0L)]
    public void Create_rejects_bad_values(string prefix, int padding, long firstNumber)
    {
        Assert.Throws<DomainException>(
            () => DocumentCounter.Create(DocumentType.AccountNumber, prefix, padding, firstNumber));
    }
}