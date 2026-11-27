using RdpPortal.Core.Models;

namespace RdpPortal.Core.Tests;

public class HostAddressTests {
    [Theory]
    [InlineData("server", "server", null)]
    [InlineData("server:3390", "server", 3390)]
    [InlineData("10.0.0.5", "10.0.0.5", null)]
    [InlineData("10.0.0.5:3390", "10.0.0.5", 3390)]
    [InlineData("[fe80::1]:3390", "fe80::1", 3390)]
    [InlineData("fe80::1", "fe80::1", null)]
    [InlineData("  server:3390  ", "server", 3390)]
    public void Parse_splits_host_and_port(string input, string host, int? port) {
        var parsed = HostAddress.Parse(input);

        Assert.True(parsed.IsValid);
        Assert.Equal(host, parsed.Host);
        Assert.Equal(port, parsed.Port);
        Assert.Null(parsed.Error);
    }

    [Theory]
    [InlineData("x:abc")]
    [InlineData("x:70000")]
    [InlineData("x:0")]
    public void Parse_rejects_invalid_ports_without_throwing(string input) {
        var parsed = HostAddress.Parse(input);

        Assert.False(parsed.IsValid);
        Assert.Equal("Invalid port.", parsed.Error);
    }

    [Theory]
    [InlineData("server", null, "server")]
    [InlineData("server", 3389, "server")]
    [InlineData("server", 3390, "server:3390")]
    [InlineData("fe80::1", null, "fe80::1")]
    [InlineData("fe80::1", 3390, "[fe80::1]:3390")]
    public void Join_omits_the_default_port_and_brackets_ipv6(string host, int? port, string expected) {
        Assert.Equal(expected, HostAddress.Join(host, port));
    }

    [Theory]
    [InlineData("server")]
    [InlineData("server:3390")]
    [InlineData("10.0.0.5")]
    [InlineData("10.0.0.5:3390")]
    [InlineData("[fe80::1]:3390")]
    [InlineData("fe80::1")]
    public void Join_roundtrips_values_that_do_not_spell_the_default_port(string input) {
        var parsed = HostAddress.Parse(input);

        Assert.Equal(input, HostAddress.Join(parsed.Host, parsed.Port));
    }
}
