
using RabbitMQ.Client;

namespace DichVuTheoDoi.Services;

public sealed class RabbitMqConnectionService : IAsyncDisposable
{
    private readonly ConnectionFactory _factory; // ConnectionFactory: Tạo cấu hình kết nối RabbitMQ
    private readonly SemaphoreSlim _semaphore = new(1, 1); // SemaphoreSlim: Đồng bộ hóa truy cập đến kết nối RabbitMQ

    private IConnection? _connection; // IConnection: Đại diện kết nối đến RabbitMQ

    public RabbitMqConnectionService(IConfiguration configuration)
    {
        var section = configuration.GetSection("RabbitMQ");

        _factory = new ConnectionFactory
        {
            HostName = section["HostName"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:HostName"),

            Port = section.GetValue<int>("Port"),

            UserName = section["UserName"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:UserName"),

            Password = section["Password"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:Password"),

            VirtualHost = section["VirtualHost"]
                ?? throw new InvalidOperationException("Missing RabbitMQ:VirtualHost"),

            AutomaticRecoveryEnabled = true // AutomaticRecoveryEnabled: Tự động khôi phục kết nối khi bị mất
        };
    }

    public async Task<IConnection> GetConnectionAsync(  // GetConnectionAsync: Tạo hoặc lấy lại kết nối đang hoạt động
        CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync(); // DisposeAsync: Giải phóng tài nguyên kết nối RabbitMQ
                _connection = null;
            }

            _connection = await _factory.CreateConnectionAsync(
                cancellationToken);

            return _connection;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        _semaphore.Dispose();
    }
}
