using BccCode.Template.IntegrationTests.Infrastructure;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Npgsql;

namespace BccCode.Template.IntegrationTests.Hosting;

/// <summary>
/// The shared platform database sits behind PgBouncer in transaction mode, which rejects the <c>search_path</c> startup parameter
/// and keeps no session state between transactions. db-apply and db-assert must work through it, in the default schema and in a
/// preview's. The first app made from the template failed its first sandbox deploy on exactly that
/// (<c>08P01 unsupported startup parameter: search_path</c>).
/// </summary>
[Collection(SerialCollectionDefinition.Name)]
public sealed class MigrationsBehindPgBouncerTests(AppFixture fixture) : AppTest(fixture)
{
    private const int PGBOUNCER_PORT = 5432;
    private IContainer? _pgBouncer;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        // PgBouncer reaches Postgres container to container, on the bridge network, not through the host's published port: a
        // container cannot reliably reach a host port on Linux runners (host.docker.internal hangs), though it works on Docker Desktop.
        var postgres = new NpgsqlConnectionStringBuilder(Fixture.ConnectionString);
        // 1.19 is the last release that rejects search_path outright; later ones can track it (track_extra_parameters), which would
        // hide the problem, and the platform's PgBouncer does not.
        _pgBouncer = new ContainerBuilder("edoburu/pgbouncer:1.19.1-p1")
            .WithEnvironment("DB_HOST", Fixture.PostgresBridgeIpAddress)
            .WithEnvironment("DB_PORT", "5432")
            .WithEnvironment("DB_USER", postgres.Username!)
            .WithEnvironment("DB_PASSWORD", postgres.Password!)
            .WithEnvironment("POOL_MODE", "transaction")
            .WithEnvironment("AUTH_TYPE", "scram-sha-256")
            .WithEnvironment("MAX_CLIENT_CONN", "200")
            .WithPortBinding(PGBOUNCER_PORT, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(PGBOUNCER_PORT))
            .Build();
        await _pgBouncer.StartAsync(TestContext.Current.CancellationToken);
    }

    public override async ValueTask DisposeAsync()
    {
        if (_pgBouncer is not null) await _pgBouncer.DisposeAsync();
        await base.DisposeAsync();
    }

    [Fact]
    public async Task Db_apply_for_a_preview_schema_works_through_a_transaction_pooler()
    {
        var (direct, pooled) = await NewEmptyDatabaseAsync();
        var settings = new Dictionary<string, string?> { ["Persistence__Schema"] = "pr2" };

        (await SchemaCommands.RunAsync("db-assert", pooled, settings)).Should().Be(1, "the migration is not applied yet");
        (await SchemaCommands.RunAsync("db-apply", pooled, settings)).Should().Be(0);
        (await SchemaCommands.RunAsync("db-assert", pooled, settings)).Should().Be(0);

        (await TablesAsync(direct, "pr2")).Should().Contain(["wolverine_incoming_envelopes", "wolverine_outgoing_envelopes", "wolverine_dead_letters", "__ef_migrations_history"]);
        (await TablesAsync(direct, "pr2_notes")).Should().Equal("note");
        (await TablesAsync(direct, "pr2_security")).Should().Contain(["auth_sessions", "data_protection_keys"]);
        (await TablesAsync(direct, "public")).Should().BeEmpty("nothing is created in public for a preview");
    }

    [Fact]
    public async Task Db_apply_for_the_default_schema_works_through_a_transaction_pooler()
    {
        var (direct, pooled) = await NewEmptyDatabaseAsync();

        (await SchemaCommands.RunAsync("db-apply", pooled)).Should().Be(0);
        (await SchemaCommands.RunAsync("db-assert", pooled)).Should().Be(0);

        (await TablesAsync(direct, "public")).Should().Contain(["__ef_migrations_history", "wolverine_dead_letters"]);
        (await TablesAsync(direct, "notes")).Should().Equal("note");
    }

    private static async Task<List<string>> TablesAsync(string connectionString, string schema)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("select table_name from information_schema.tables where table_schema = @schema", connection);
        command.Parameters.AddWithValue("schema", schema);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var tables = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken)) tables.Add(reader.GetString(0));
        return tables;
    }

    /// <summary>A new empty database: its direct connection string (for checks) and the one through PgBouncer (for the commands).</summary>
    private async Task<(string Direct, string Pooled)> NewEmptyDatabaseAsync()
    {
        var name = $"pgb_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(Fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var create = new NpgsqlCommand($"create database {name}", connection);
            await create.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var direct = new NpgsqlConnectionStringBuilder(Fixture.ConnectionString) { Database = name };
        var pooled = new NpgsqlConnectionStringBuilder(direct.ConnectionString)
        {
            Host = _pgBouncer!.Hostname,
            Port = _pgBouncer.GetMappedPublicPort(PGBOUNCER_PORT),
        };
        return (direct.ConnectionString, pooled.ConnectionString);
    }
}
