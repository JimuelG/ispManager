using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IspManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "entity_ids",
                incrementBy: 10);

            migrationBuilder.CreateTable(
                name: "audit_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    entity_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_id = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    action = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    old_values = table.Column<string>(type: "jsonb", nullable: true),
                    new_values = table.Column<string>(type: "jsonb", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_entries", x => x.id);
                    table.CheckConstraint("ck_audit_entries_action", "action IN ('Created', 'Updated', 'Deleted')");
                });

            migrationBuilder.CreateTable(
                name: "document_counters",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    padding = table.Column<int>(type: "integer", nullable: false),
                    next_number = table.Column<long>(type: "bigint", nullable: false),
                    issued_count = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_counters", x => x.id);
                    table.CheckConstraint("ck_document_counters_numbers", "next_number >= 1 AND issued_count >= 0");
                    table.CheckConstraint("ck_document_counters_type", "type IN ('AccountNumber', 'Invoice', 'OfficialReceipt', 'JobOrder')");
                });

            migrationBuilder.CreateTable(
                name: "inventory_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "und-x-icu"),
                    kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    unit_of_measure = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    reorder_level = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_items", x => x.id);
                    table.CheckConstraint("ck_inventory_items_kind", "kind IN ('Serialized', 'Consumable')");
                    table.CheckConstraint("ck_inventory_items_reorder", "reorder_level >= 0");
                });

            migrationBuilder.CreateTable(
                name: "plans",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "und-x-icu"),
                    download_mbps = table.Column<int>(type: "integer", nullable: false),
                    upload_mbps = table.Column<int>(type: "integer", nullable: false),
                    monthly_rate = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    router_profile = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plans", x => x.id);
                    table.CheckConstraint("ck_plans_values", "download_mbps > 0 AND upload_mbps > 0 AND monthly_rate > 0");
                });

            migrationBuilder.CreateTable(
                name: "service_areas",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "und-x-icu"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_areas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "system_settings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    invoice_lead_days = table.Column<int>(type: "integer", nullable: false),
                    due_offset_days = table.Column<int>(type: "integer", nullable: false),
                    grace_period_days = table.Column<int>(type: "integer", nullable: true),
                    auto_suspend_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    connectivity_stale_minutes = table.Column<int>(type: "integer", nullable: false),
                    max_failed_sign_in_attempts = table.Column<int>(type: "integer", nullable: false),
                    lockout_minutes = table.Column<int>(type: "integer", nullable: false),
                    inactivity_timeout_minutes = table.Column<int>(type: "integer", nullable: false),
                    minimum_password_length = table.Column<int>(type: "integer", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_system_settings", x => x.id);
                    table.CheckConstraint("ck_system_settings_auto_suspend", "NOT auto_suspend_enabled OR grace_period_days IS NOT NULL");
                    table.CheckConstraint("ck_system_settings_single_row", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    username = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "und-x-icu"),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    last_sign_in_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failed_sign_in_count = table.Column<int>(type: "integer", nullable: false),
                    locked_until_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_role", "role IN ('Admin', 'Cashier', 'Technician')");
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, collation: "und-x-icu"),
                    primary_mobile = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    secondary_mobile = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    address_line = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    address_barangay = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    address_city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    address_province = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    address_latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    address_longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    plan_id = table.Column<int>(type: "integer", nullable: false),
                    service_area_id = table.Column<int>(type: "integer", nullable: false),
                    network_connection_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    network_pppoe_username = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    network_pppoe_password_encrypted = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    network_ip_address = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    network_cpe_ip_address = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    network_mac_address = table.Column<string>(type: "character varying(17)", maxLength: 17, nullable: true),
                    network_router_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    status_changed_on = table.Column<DateOnly>(type: "date", nullable: false),
                    status_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    activated_on = table.Column<DateOnly>(type: "date", nullable: true),
                    billing_day = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                    table.CheckConstraint("ck_customers_activation", "(activated_on IS NULL) = (billing_day IS NULL)");
                    table.CheckConstraint("ck_customers_billing_day", "billing_day BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_customers_gps", "(address_latitude IS NULL) = (address_longitude IS NULL)");
                    table.CheckConstraint("ck_customers_network", "(network_connection_type = 'Pppoe' AND network_pppoe_username IS NOT NULL AND network_pppoe_password_encrypted IS NOT NULL) OR (network_connection_type = 'StaticIp' AND network_ip_address IS NOT NULL)");
                    table.CheckConstraint("ck_customers_status", "status IN ('PendingInstallation', 'Active', 'Suspended', 'Disconnected', 'Terminated')");
                    table.ForeignKey(
                        name: "fk_customers_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_customers_service_areas_service_area_id",
                        column: x => x.service_area_id,
                        principalTable: "service_areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_locations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "und-x-icu"),
                    technician_user_id = table.Column<int>(type: "integer", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_locations", x => x.id);
                    table.ForeignKey(
                        name: "fk_stock_locations_users_technician_user_id",
                        column: x => x.technician_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "connectivity_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_connectivity_events", x => x.id);
                    table.CheckConstraint("ck_connectivity_events_status", "status IN ('Unknown', 'Online', 'Offline')");
                    table.ForeignKey(
                        name: "fk_connectivity_events_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "connectivity_states",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    last_checked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_seen_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_connectivity_states", x => x.id);
                    table.CheckConstraint("ck_connectivity_states_status", "status IN ('Unknown', 'Online', 'Offline')");
                    table.ForeignKey(
                        name: "fk_connectivity_states_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_history",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    effective_on = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    plan_id = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer_history", x => x.id);
                    table.CheckConstraint("ck_customer_history_status", "status IN ('PendingInstallation', 'Active', 'Suspended', 'Disconnected', 'Terminated')");
                    table.ForeignKey(
                        name: "fk_customer_history_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_customer_history_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoices",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: true),
                    period_end = table.Column<DateOnly>(type: "date", nullable: true),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    voided_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoices", x => x.id);
                    table.CheckConstraint("ck_invoices_kind", "kind IN ('Recurring', 'OneOff', 'OpeningBalance')");
                    table.CheckConstraint("ck_invoices_period", "(kind = 'Recurring' AND period_start IS NOT NULL AND period_end IS NOT NULL AND period_end >= period_start) OR (kind <> 'Recurring' AND period_start IS NULL AND period_end IS NULL)");
                    table.CheckConstraint("ck_invoices_total", "total >= 0");
                    table.CheckConstraint("ck_invoices_void", "(voided_at_utc IS NULL) = (void_reason IS NULL)");
                    table.ForeignKey(
                        name: "fk_invoices_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    priority = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    scheduled_on = table.Column<DateOnly>(type: "date", nullable: true),
                    assigned_technician_id = table.Column<int>(type: "integer", nullable: true),
                    started_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_on = table.Column<DateOnly>(type: "date", nullable: true),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    new_plan_id = table.Column<int>(type: "integer", nullable: true),
                    new_address_line = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    new_address_barangay = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    new_address_city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    new_address_provice = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    new_address_latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    new_address_longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    new_service_area_id = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_orders", x => x.id);
                    table.CheckConstraint("ck_job_orders_assigned", "status NOT IN ('Assigned', 'InProgress') OR assigned_technician_id IS NOT NULL");
                    table.CheckConstraint("ck_job_orders_cancelled", "(status = 'Cancelled') = (cancel_reason IS NOT NULL)");
                    table.CheckConstraint("ck_job_orders_completed", "(status = 'Completed') = (completed_on IS NOT NULL)");
                    table.CheckConstraint("ck_job_orders_priority", "priority IN ('Low', 'Normal', 'High', 'Urgent')");
                    table.CheckConstraint("ck_job_orders_status", "status IN ('Open', 'Assigned', 'InProgress', 'Completed', 'Cancelled')");
                    table.CheckConstraint("ck_job_orders_type", "type IN ('NewInstallation', 'Repair', 'Relocation', 'Upgrade', 'PullOut')");
                    table.ForeignKey(
                        name: "fk_job_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_orders_plans_new_plan_id",
                        column: x => x.new_plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_orders_service_areas_new_service_area_id",
                        column: x => x.new_service_area_id,
                        principalTable: "service_areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_orders_users_assigned_technician_id",
                        column: x => x.assigned_technician_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    method = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: false),
                    reference_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    reference_key = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    receipt_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    verified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    verified_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    voided_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    proof_image_path = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    allocated_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.CheckConstraint("ck_payments_amounts", "amount > 0 AND allocated_amount >= 0 AND allocated_amount <= amount");
                    table.CheckConstraint("ck_payments_method", "method IN ('GCash', 'BankTransfer', 'GoTyme', 'Cash', 'QrPh', 'Other')");
                    table.CheckConstraint("ck_payments_receipt", "(status IN ('Verified', 'Voided')) = (receipt_number IS NOT NULL)");
                    table.CheckConstraint("ck_payments_reference", "method = 'Cash' OR reference_key IS NOT NULL");
                    table.CheckConstraint("ck_payments_status", "status IN ('Pending', 'Verified', 'Rejected', 'Voided')");
                    table.ForeignKey(
                        name: "fk_payments_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_users_verified_by_user_id",
                        column: x => x.verified_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "router_commands",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    processed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_router_commands", x => x.id);
                    table.CheckConstraint("ck_router_commands_status", "status IN ('Queued', 'Done', 'Failed', 'Cancelled')");
                    table.CheckConstraint("ck_router_commands_type", "type IN ('Disconnect', 'Reconnect', 'UpdateProfile')");
                    table.ForeignKey(
                        name: "fk_router_commands_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "serialized_units",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<int>(type: "integer", nullable: false),
                    serial_number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    mac_address = table.Column<string>(type: "character varying(17)", maxLength: 17, nullable: true),
                    state = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    stock_location_id = table.Column<int>(type: "integer", nullable: true),
                    customer_id = table.Column<int>(type: "integer", nullable: true),
                    ownership = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_serialized_units", x => x.id);
                    table.CheckConstraint("ck_serialized_units_deployed", "(state = 'Deployed') = (customer_id IS NOT NULL) AND (state = 'Deployed') = (ownership IS NOT NULL)");
                    table.CheckConstraint("ck_serialized_units_location", "(state IN ('InStock', 'Damaged')) = (stock_location_id IS NOT NULL)");
                    table.CheckConstraint("ck_serialized_units_ownership", "ownership IN ('CompanyOwned', 'CustomerOwned')");
                    table.CheckConstraint("ck_serialized_units_state", "state IN ('InStock', 'Deployed', 'Damaged', 'Retired')");
                    table.ForeignKey(
                        name: "fk_serialized_units_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_serialized_units_inventory_items_item_id",
                        column: x => x.item_id,
                        principalTable: "inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_serialized_units_stock_locations_stock_location_id",
                        column: x => x.stock_location_id,
                        principalTable: "stock_locations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    invoice_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    plan_id = table.Column<int>(type: "integer", nullable: false),
                    monthly_rate = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    from_date = table.Column<DateOnly>(type: "date", nullable: true),
                    to_date = table.Column<DateOnly>(type: "date", nullable: true),
                    days_billed = table.Column<int>(type: "integer", nullable: true),
                    days_in_cycle = table.Column<int>(type: "integer", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoice_lines", x => x.id);
                    table.CheckConstraint("ck_invoice_lines_amount", "amount > 0 OR (type = 'Adjustment' AND amount <> 0)");
                    table.CheckConstraint("ck_invoice_lines_subscription", "type <> 'Subscription' OR (plan_id IS NOT NULL AND monthly_rate IS NOT NULL AND from_date IS NOT NULL AND to_date IS NOT NULL AND days_billed IS NOT NULL AND days_in_cycle IS NOT NULL)");
                    table.CheckConstraint("ck_invoice_lines_type", "type IN ('Subscription', 'Charge', 'Adjustment', 'OpeningBalance')");
                    table.ForeignKey(
                        name: "fk_invoice_lines_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invoice_lines_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_order_attachments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    job_order_id = table.Column<int>(type: "integer", nullable: false),
                    image_path = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    caption = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_order_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_job_order_attachments_job_orders_job_order_id",
                        column: x => x.job_order_id,
                        principalTable: "job_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_allocations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    payment_id = table.Column<int>(type: "integer", nullable: false),
                    invoice_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    released_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_allocations", x => x.id);
                    table.CheckConstraint("ck_payment_allocations_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_payment_allocations_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_allocations_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_order_materials",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    job_order_id = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    serialized_unit_id = table.Column<int>(type: "integer", nullable: true),
                    source_location_id = table.Column<int>(type: "integer", nullable: true),
                    ownership = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_order_materials", x => x.id);
                    table.CheckConstraint("ck_job_order_materials_ownership", "ownership IN ('CompanyOwned', 'CustomerOwned')");
                    table.CheckConstraint("ck_job_order_materials_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_job_order_materials_inventory_items_item_id",
                        column: x => x.item_id,
                        principalTable: "inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_materials_job_orders_job_order_id",
                        column: x => x.job_order_id,
                        principalTable: "job_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_order_materials_serialized_units_serialized_unit_id",
                        column: x => x.serialized_unit_id,
                        principalTable: "serialized_units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_materials_stock_locations_source_location_id",
                        column: x => x.source_location_id,
                        principalTable: "stock_locations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    from_location_id = table.Column<int>(type: "integer", nullable: true),
                    to_location_id = table.Column<int>(type: "integer", nullable: true),
                    serialized_unit_id = table.Column<int>(type: "integer", nullable: true),
                    job_order_id = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_movements", x => x.id);
                    table.CheckConstraint("ck_stock_movements_locations", "from_location_id IS NOT NULL OR to_location_id IS NOT NULL");
                    table.CheckConstraint("ck_stock_movements_notes", "type NOT IN ('Damaged', 'Adjustment') OR notes IS NOT NULL");
                    table.CheckConstraint("ck_stock_movements_quantity", "quantity > 0");
                    table.CheckConstraint("ck_stock_movements_type", "type IN ('In', 'Out', 'Transfer', 'Return', 'Damaged', 'Adjustment')");
                    table.ForeignKey(
                        name: "fk_stock_movements_inventory_items_item_id",
                        column: x => x.item_id,
                        principalTable: "inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_job_orders_job_order_id",
                        column: x => x.job_order_id,
                        principalTable: "job_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_serialized_units_serialized_unit_id",
                        column: x => x.serialized_unit_id,
                        principalTable: "serialized_units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_stock_locations_from_location_id",
                        column: x => x.from_location_id,
                        principalTable: "stock_locations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_stock_locations_to_location_id",
                        column: x => x.to_location_id,
                        principalTable: "stock_locations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_created_at_utc",
                table: "audit_entries",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_entity_name_entity_id",
                table: "audit_entries",
                columns: new[] { "entity_name", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_connectivity_events_customer_id_occurred_at_utc",
                table: "connectivity_events",
                columns: new[] { "customer_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_connectivity_states_customer_id",
                table: "connectivity_states",
                column: "customer_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_history_customer_id_sequence",
                table: "customer_history",
                columns: new[] { "customer_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_history_plan_id",
                table: "customer_history",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_account_number",
                table: "customers",
                column: "account_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customers_full_name",
                table: "customers",
                column: "full_name");

            migrationBuilder.CreateIndex(
                name: "ix_customers_network_pppoe_username",
                table: "customers",
                column: "network_pppoe_username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customers_plan_id",
                table: "customers",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_service_area_id",
                table: "customers",
                column: "service_area_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_status",
                table: "customers",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_document_counters_type",
                table: "document_counters",
                column: "type",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inventory_items_name",
                table: "inventory_items",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_invoice_id",
                table: "invoice_lines",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_plan_id",
                table: "invoice_lines",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_customer_id",
                table: "invoices",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_due_date",
                table: "invoices",
                column: "due_date");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_number",
                table: "invoices",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_invoices_live_period",
                table: "invoices",
                columns: new[] { "customer_id", "period_start" },
                unique: true,
                filter: "kind = 'Recurring' AND voided_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_attachments_job_order_id",
                table: "job_order_attachments",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_materials_item_id",
                table: "job_order_materials",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_materials_job_order_id_serialized_unit_id",
                table: "job_order_materials",
                columns: new[] { "job_order_id", "serialized_unit_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_job_order_materials_serialized_unit_id",
                table: "job_order_materials",
                column: "serialized_unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_materials_source_location_id",
                table: "job_order_materials",
                column: "source_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_assigned_technician_id_status",
                table: "job_orders",
                columns: new[] { "assigned_technician_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_customer_id",
                table: "job_orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_new_plan_id",
                table: "job_orders",
                column: "new_plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_new_service_area_id",
                table: "job_orders",
                column: "new_service_area_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_number",
                table: "job_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_job_orders_status",
                table: "job_orders",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_invoice_id",
                table: "payment_allocations",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_payment_id",
                table: "payment_allocations",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_customer_id",
                table: "payments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_paid_on",
                table: "payments",
                column: "paid_on");

            migrationBuilder.CreateIndex(
                name: "ix_payments_receipt_number",
                table: "payments",
                column: "receipt_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_status",
                table: "payments",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_payments_verified_by_user_id",
                table: "payments",
                column: "verified_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_payments_live_reference",
                table: "payments",
                columns: new[] { "method", "reference_key" },
                unique: true,
                filter: "reference_key IS NOT NULL AND status IN ('Pending', 'Verified')");

            migrationBuilder.CreateIndex(
                name: "ix_plans_name",
                table: "plans",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_router_commands_customer_id",
                table: "router_commands",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_router_commands_status",
                table: "router_commands",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ux_router_commands_one_queued",
                table: "router_commands",
                column: "customer_id",
                unique: true,
                filter: "status = 'Queued'");

            migrationBuilder.CreateIndex(
                name: "ix_serialized_units_customer_id",
                table: "serialized_units",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_serialized_units_item_id_serial_number",
                table: "serialized_units",
                columns: new[] { "item_id", "serial_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_serialized_units_stock_location_id",
                table: "serialized_units",
                column: "stock_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_areas_name",
                table: "service_areas",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_locations_name",
                table: "stock_locations",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_stock_locations_owner",
                table: "stock_locations",
                column: "technician_user_id",
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_from_location_id",
                table: "stock_movements",
                column: "from_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_item_id",
                table: "stock_movements",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_job_order_id",
                table: "stock_movements",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_serialized_unit_id",
                table: "stock_movements",
                column: "serialized_unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_to_location_id",
                table: "stock_movements",
                column: "to_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_username",
                table: "users",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_entries");

            migrationBuilder.DropTable(
                name: "connectivity_events");

            migrationBuilder.DropTable(
                name: "connectivity_states");

            migrationBuilder.DropTable(
                name: "customer_history");

            migrationBuilder.DropTable(
                name: "document_counters");

            migrationBuilder.DropTable(
                name: "invoice_lines");

            migrationBuilder.DropTable(
                name: "job_order_attachments");

            migrationBuilder.DropTable(
                name: "job_order_materials");

            migrationBuilder.DropTable(
                name: "payment_allocations");

            migrationBuilder.DropTable(
                name: "router_commands");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "system_settings");

            migrationBuilder.DropTable(
                name: "invoices");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "job_orders");

            migrationBuilder.DropTable(
                name: "serialized_units");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "inventory_items");

            migrationBuilder.DropTable(
                name: "stock_locations");

            migrationBuilder.DropTable(
                name: "plans");

            migrationBuilder.DropTable(
                name: "service_areas");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropSequence(
                name: "entity_ids");
        }
    }
}
