using Newtonsoft.Json;
using System.Net.Sockets;
using System.Text;
using BitcoinMiner.Configuration;

namespace BitcoinMiner.Pool;

public class StratumClient
{
    private readonly NetworkConfig _config;
    private readonly string _poolUrl;
    private readonly int _poolPort;
    private readonly string _walletAddress;
    private readonly string _workerName;
    
    private TcpClient? _tcpClient;
    private NetworkStream? _stream;
    private bool _isConnected;
    private int _jobId = 1;

    public bool IsConnected => _isConnected;
    public event EventHandler<MiningJobEventArgs>? JobReceived;
    public event EventHandler<string>? ConnectionStatusChanged;

    public StratumClient(NetworkConfig config, string poolUrl, string walletAddress, string workerName)
    {
        _config = config;
        _walletAddress = walletAddress;
        _workerName = workerName;
        
        // Parse pool URL
        var parts = poolUrl.Split(':');
        _poolUrl = parts[0];
        _poolPort = parts.Length > 1 ? int.Parse(parts[1]) : 3333;
    }

    public async Task<bool> ConnectAsync()
    {
        try
        {
            Console.WriteLine($"🔌 Connecting to pool: {_poolUrl}:{_poolPort}");
            
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(_poolUrl, _poolPort);
            _stream = _tcpClient.GetStream();
            _isConnected = true;
            
            Console.WriteLine("✅ Connected to mining pool");
            ConnectionStatusChanged?.Invoke(this, "Connected");
            
            // Start listening for messages
            _ = Task.Run(ListenForMessages);
            
            // Send authentication
            await AuthenticateAsync();
            
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to connect to pool: {ex.Message}");
            ConnectionStatusChanged?.Invoke(this, $"Failed: {ex.Message}");
            return false;
        }
    }

    public async Task DisconnectAsync()
    {
        _isConnected = false;
        
        _stream?.Close();
        _tcpClient?.Close();
        
        Console.WriteLine("🔌 Disconnected from pool");
        ConnectionStatusChanged?.Invoke(this, "Disconnected");
        
        await Task.CompletedTask;
    }

    public async Task<bool> SubmitShareAsync(string jobId, string nonce, string hash)
    {
        if (!_isConnected || _stream == null)
        {
            Console.WriteLine("❌ Cannot submit share - not connected to pool");
            return false;
        }

        try
        {
            var submitMessage = new
            {
                id = _jobId++,
                method = "mining.submit",
                @params = new[] { _workerName, jobId, nonce, hash }
            };

            var json = JsonConvert.SerializeObject(submitMessage);
            var bytes = Encoding.UTF8.GetBytes(json + "\n");
            
            await _stream.WriteAsync(bytes);
            Console.WriteLine($"📤 Submitted share: {hash[..16]}...");
            
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to submit share: {ex.Message}");
            return false;
        }
    }

    private async Task AuthenticateAsync()
    {
        if (_stream == null) return;

        // Send mining.subscribe
        var subscribeMessage = new
        {
            id = _jobId++,
            method = "mining.subscribe",
            @params = new[] { "CSharpMiner/1.0" }
        };

        await SendMessageAsync(subscribeMessage);

        // Send mining.authorize
        var authorizeMessage = new
        {
            id = _jobId++,
            method = "mining.authorize",
            @params = new[] { _walletAddress, _workerName }
        };

        await SendMessageAsync(authorizeMessage);
        Console.WriteLine($"🔐 Authenticated with wallet: {_walletAddress[..8]}...{_walletAddress[^8..]}");
    }

    private async Task SendMessageAsync(object message)
    {
        if (_stream == null) return;

        var json = JsonConvert.SerializeObject(message);
        var bytes = Encoding.UTF8.GetBytes(json + "\n");
        await _stream.WriteAsync(bytes);
    }

    private async Task ListenForMessages()
    {
        if (_stream == null) return;

        var buffer = new byte[4096];
        var messageBuffer = new StringBuilder();

        try
        {
            while (_isConnected)
            {
                var bytesRead = await _stream.ReadAsync(buffer);
                if (bytesRead == 0)
                {
                    Console.WriteLine("🔌 Pool connection closed");
                    break;
                }

                var data = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                messageBuffer.Append(data);

                // Process complete messages (delimited by newlines)
                var messages = messageBuffer.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
                
                if (data.EndsWith('\n'))
                {
                    messageBuffer.Clear();
                }
                else
                {
                    // Keep the last incomplete message
                    messageBuffer.Clear();
                    if (messages.Length > 0)
                    {
                        messageBuffer.Append(messages[^1]);
                        messages = messages[..^1];
                    }
                }

                foreach (var message in messages)
                {
                    ProcessPoolMessage(message);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Pool connection error: {ex.Message}");
        }
        finally
        {
            _isConnected = false;
            ConnectionStatusChanged?.Invoke(this, "Disconnected");
        }
    }

    private void ProcessPoolMessage(string message)
    {
        try
        {
            var json = JsonConvert.DeserializeObject<dynamic>(message);
            
            if (json?.method != null)
            {
                string method = json.method;
                
                switch (method)
                {
                    case "mining.notify":
                        var jobData = json.@params;
                        var miningJob = new PoolMiningJob
                        {
                            JobId = jobData[0],
                            BlockData = $"mining_job_{DateTime.UtcNow:yyyyMMdd_HHmmss}",
                            Target = "0000ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff",
                            Timestamp = DateTime.UtcNow
                        };
                        
                        Console.WriteLine($"📋 Received new job: {miningJob.JobId}");
                        JobReceived?.Invoke(this, new MiningJobEventArgs { Job = miningJob });
                        break;
                        
                    case "mining.set_difficulty":
                        var difficulty = json.@params[0];
                        Console.WriteLine($"🎯 Pool set difficulty: {difficulty}");
                        break;
                }
            }
            else if (json?.result != null)
            {
                // Response to our request
                var id = json.id;
                var result = json.result;
                Console.WriteLine($"📨 Pool response {id}: {result}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to process pool message: {ex.Message}");
            Console.WriteLine($"   Message: {message}");
        }
    }
}

public class PoolMiningJob
{
    public string JobId { get; set; } = string.Empty;
    public string BlockData { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class MiningJobEventArgs : EventArgs
{
    public PoolMiningJob Job { get; set; } = new();
}