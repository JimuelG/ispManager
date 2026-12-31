using IspManager.Domain.Auditing;
using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;
using IspManager.Domain.JobOrders;
using IspManager.Domain.Network;
using IspManager.Domain.Users;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace IspManager.IntegrationTests.Persistence;

public class OperationsSchemaTests
{
    private static (Customer Customer, User Technician) AddPeople(AppDbContext db)
    {
        var plan = Plan.Create("Basic 10", 10, 10, 800m, "10M");
        var area = ServiceArea.Create("Poblacion");
        var technician = User.Create("tech", "Test Technician", UserRole.Technician, "hash");
        db.AddRange(plan, area, technician);

        var customer = Customer.Register(
            "ACC-000001", "Juan Dela Cruz", "09171234567", null, null,
            Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac"),
            plan.Id, area.Id, NetworkIdentity.Pppoe("juan", "encrypted"), new DateOnly(2027, 1, 1));
        db.Add(customer);

        return (customer, technician);
    }

    private static async Task AssertDuplicate(TemporarySchema schema, string index, CancellationToken token)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => schema.SaveAsync(token));

        Assert.Equal(index, Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
        schema.Db.ChangeTracker.Clear();
    }

    private static bool IsEntity(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BaseEntity<>))
            {
                return true;
            }
        }

        return false;
    }

    [Fact]
    public void Every_domain_entity_is_mapped()
    {
        using var provider = TestServices.Create();
        using var scope = provider.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;
        var mapped = model.GetEntityTypes().Select(entity => entity.ClrType).ToHashSet();

        var entities = typeof(Customer).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && IsEntity(type))
            .ToList();

        Assert.NotEmpty(entities);
        Assert.All(entities, type => Assert.Contains(type, mapped));
    }

    [Fact]
    public async Task A_material_can_be_removed_from_a_saved_job()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var (customer, technician) = AddPeople(db);
        var cable = InventoryItem.Create("Drop cable", InventoryItemKind.Consumable, "m", 100m);
        db.Add(cable);

        var job = JobOrder.Create("JO-1", JobOrderType.Relocation, customer.Id);
        var newAddress = Address.Create("Purok 5", "San Roque", "Tarlac City", "Tarlac");
        job.Assign(technician.Id);
        job.SetNewAddress(newAddress, customer.ServiceAreaId);
        job.AddMaterial(cable.Id, cable.Kind, 10m);
        job.AddPhoto("jobs/a.jpg");
        db.Add(job);
        await schema.SaveAsync(token);
        db.ChangeTracker.Clear();

        var saved = await db.JobOrders.Include(j => j.Materials).SingleAsync(token);
        Assert.Equal(newAddress, saved.NewAddress);
        saved.RemoveMaterial(Assert.Single(saved.Materials));
        await schema.SaveAsync(token);
        db.ChangeTracker.Clear();

        var reloaded = await db.JobOrders
            .Include(j => j.Materials)
            .Include(j => j.Attachments)
            .SingleAsync(token);
        Assert.Empty(reloaded.Materials);
        Assert.Single(reloaded.Attachments);
    }

    [Fact]
    public async Task A_unit_and_its_movements_are_saved()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var (customer, _) = AddPeople(db);
        var router = InventoryItem.Create("Router", InventoryItemKind.Serialized, "pcs", 2m);
        var warehouse = StockLocation.MainWarehouse("Main warehouse");
        db.AddRange(router, warehouse);

        var unit = SerializedUnit.Receive(router.Id, "SN1", null, warehouse.Id);
        db.Add(unit);
        db.Add(StockMovement.Create(
            StockMovementType.In, router.Id, router.Kind, 1m, null, warehouse.Id, unit.Id));
        await schema.SaveAsync(token);

        unit.Deploy(customer.Id, EquipmentOwnership.CompanyOwned);
        db.Add(StockMovement.Create(
            StockMovementType.Out, router.Id, router.Kind, 1m, warehouse.Id, null, unit.Id));
        await schema.SaveAsync(token);

        Assert.Equal(2, await db.StockMovements.CountAsync(token));
    }

    [Fact]
    public async Task There_is_only_one_warehouse()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var (_, technician) = AddPeople(db);
        db.Add(StockLocation.MainWarehouse("Main warehouse"));
        db.Add(StockLocation.ForTechnician("Technician stock", technician.Id));
        await schema.SaveAsync(token);

        db.Add(StockLocation.MainWarehouse("Second warehouse"));

        await AssertDuplicate(schema, "ux_stock_locations_owner", token);
    }

    [Fact]
    public async Task A_customer_has_only_one_queued_router_command()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var (customer, _) = AddPeople(db);
        db.Add(RouterCommand.Queue(customer.Id, RouterCommandType.Disconnect));
        await schema.SaveAsync(token);

        db.Add(RouterCommand.Queue(customer.Id, RouterCommandType.Reconnect));
        await AssertDuplicate(schema, "ux_router_commands_one_queued", token);

        var queued = await db.RouterCommands.SingleAsync(token);
        queued.Cancel(DateTime.UtcNow);
        await schema.SaveAsync(token);

        db.Add(RouterCommand.Queue(customer.Id, RouterCommandType.Reconnect));
        await schema.SaveAsync(token);
    }

    [Fact]
    public async Task Connectivity_and_audit_rows_are_saved()
    {
        var token = TestContext.Current.CancellationToken;
        await using var schema = await TemporarySchema.CreateAsync(token);
        var db = schema.Db;
        var (customer, _) = AddPeople(db);

        var state = ConnectivityState.For(customer.Id);
        db.Add(state);
        db.Add(state.Record(isOnline: true, DateTime.UtcNow)!);
        db.Add(AuditEntry.Create(
            "Customer", $"{customer.Id}", AuditAction.Created, null,
            new Dictionary<string, object?> { ["FullName"] = "Juan" }));
        await schema.SaveAsync(token);
        db.ChangeTracker.Clear();

        var audit = await db.AuditEntries.SingleAsync(token);
        Assert.Contains("Juan", audit.NewValues);
        Assert.Equal(1, await db.ConnectivityEvents.CountAsync(token));
    }
}