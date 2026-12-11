using System.Net.Sockets;
using Xunit;

namespace IspManager.IntegrationTests;

public class DatabaseServerTests
{
    [Fact]
    public async Task PostgreSql_is_listening_on_localhost_port_5432()
    {
        using var client = new TcpClient();
        await client.ConnectAsync("localhost", 5432, TestContext.Current.CancellationToken);
        Assert.True(client.Connected);
    }
}