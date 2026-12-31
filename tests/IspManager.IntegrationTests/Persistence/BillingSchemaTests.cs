using IspManager.Domain.Billing;
using IspManager.Domain.Customers;
using IspManager.Domain.Network;
using IspManager.Domain.Payments;
using IspManager.Domain.Users;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IspManager.IntegrationTests.Persistence;

public class BillingSchemaTests
{
    private static readonly DateOnly Start = new(2027, 1, 10);
    private static readonly DateOnly End = new(2027, 2, 9);
    private static readonly DateOnly Issue = new(2027, 2, 3);
    private static readonly DateOnly Due = new(2027, 2, 10);

    private sealed record Seed(Customer Customer, Plan Plan, User Cashier);

    private static Seed AddCustomer(AppDbContext db)
    {
        var plan = Plan.Create("Basic 10", 10, 10, 800m, "10M");
        var area = ServiceArea.Create("Poblacion");
        var cashier = User.Create("cashier", "Test Cashier", UserRole.Cashier, "hash");
        db.AddRange(plan, area, cashier); // HiLo: their Ids are set now.

        var customer = Customer.Register(
            "ACC-000001", "Juan Dela Cruz", "09171234567", null, null,
            Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac"),
            plan.Id, area.Id, NetworkIdentity.Pppoe("juan", "encrypted"), new DateOnly(2027, 1, 1));
        db.Add(customer);

        return new Seed(customer, plan, cashier);
    }

    private static Invoice NewInvoice(string number, Seed seed) =>
        Invoice.CreateRecurring(
            number, seed.Customer.Id, Issue, Due, Start, End,
            [new SubscriptionCharge(seed.Plan.Id, seed.Plan.Name, 800m, Start, End, 31, 800m)]);

    private static Payment NewGCash(Seed seed, string reference) =>
        Payment.RecordNonCash(seed.Customer.Id, PaymentMethod.GCash, 1000m, Issue, Issue, reference);

    private static async Task AssertDuplicate(TemporarySchema schema, string index, CancellationToken token)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => schema.SaveAsync(token));

        Assert.Equal(index, Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
        schema.Db.ChangeTracker.Clear();
    }

    [Fact]
    public async Task A_period_has_only_one_live_recurring_invoice()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var seed = AddCustomer(db);
        db.Add(NewInvoice("INV-1", seed));
        await schema.SaveAsync(token);

        db.Add(NewInvoice("INV-2", seed));
        await AssertDuplicate(schema, "ux_invoices_live_period", token);

        var first = await db.Invoices.Include(i => i.Lines).SingleAsync(token);
        Assert.Single(first.Lines);
        first.Void("Wrong", DateTime.UtcNow);
        await schema.SaveAsync(token);

        db.Add(NewInvoice("INV-2", seed));
        await schema.SaveAsync(token);
    }

    [Fact]
    public async Task A_reference_can_be_used_again_only_after_rejection()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var seed = AddCustomer(db);
        db.Add(NewGCash(seed, "abc 123"));
        await schema.SaveAsync(token);

        db.Add(NewGCash(seed, "ABC123"));
        await AssertDuplicate(schema, "ux_payments_live_reference", token);

        var first = await db.Payments.SingleAsync(token);
        first.Reject("Not received");
        await schema.SaveAsync(token);

        db.Add(NewGCash(seed, "ABC123"));
        await schema.SaveAsync(token);

        Assert.Equal(2, await db.Payments.CountAsync(token));
    }

    [Fact]
    public async Task Allocations_are_saved_loaded_and_released()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var seed = AddCustomer(db);
        var invoice = NewInvoice("INV-1", seed);
        db.Add(invoice);

        var payment = NewGCash(seed, "R1");
        payment.Verify("OR-1", seed.Cashier.Id, DateTime.UtcNow);
        payment.Allocate(new OpenInvoice(invoice.Id, seed.Customer.Id, Due, invoice.Total), 800m);
        db.Add(payment);
        await schema.SaveAsync(token); // Everything above in one save.
        db.ChangeTracker.Clear();

        var saved = await db.Payments.Include(p => p.Allocations).SingleAsync(token);
        Assert.Equal(800m, saved.AllocatedAmount);
        Assert.Equal(invoice.Id, Assert.Single(saved.Allocations).InvoiceId);

        saved.Void("Encoded twice", DateTime.UtcNow);
        await schema.SaveAsync(token);
        db.ChangeTracker.Clear();

        var voided = await db.Payments.Include(p => p.Allocations).SingleAsync(token);
        Assert.True(Assert.Single(voided.Allocations).IsReleased);
    }
}