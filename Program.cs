using BitcoinMiner.Configuration;
using BitcoinMiner.Mining;
using BitcoinMiner.Wallet;
using BitcoinMiner.Pool;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BitcoinMiner;

class Program
{
    private static MiningConfig _miningConfig = new();
    private static NetworkConfig _networkConfig = new();
    private static PerformanceConfig _performanceConfig = new();
    private static WalletManager _walletManager = new();
    private static MiningEngine? _miningEngine;
    private static StratumClient? _stratumClient;
    private static bool _isRunning = true;

    static async Task Main(string[] args)
    {
        Console.WriteLine("⛏️  PRODUCTION CRYPTOCURRENCY MINER");
        Console.WriteLine("===================================");
        Console.WriteLine("Multi-threaded CPU miner for RandomX-based cryptocurrencies");
        Console.WriteLine("Supports: Monero (XMR) and other RandomX coins");
        Console.WriteLine("");

        // Load configuration
        LoadConfiguration();

        // Setup logging
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole().SetMinimumLevel(LogLevel.Information);
        });

        // Display startup banner
        DisplayStartupInfo();

        // Setup wallet if needed
        await SetupWalletAsync();

        // Initialize mining components
        InitializeMining();

        // Handle command line arguments
        if (args.Length > 0)
        {
            await HandleCommandLineArgs(args);
            return;
        }

        // Start interactive mode
        await RunInteractiveMode();
    }

    private static void LoadConfiguration()
    {
        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();

            configuration.GetSection("Mining").Bind(_miningConfig);
            configuration.GetSection("Network").Bind(_networkConfig);
            configuration.GetSection("Performance").Bind(_performanceConfig);

            Console.WriteLine("✅ Configuration loaded from appsettings.json");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Failed to load configuration: {ex.Message}");
            Console.WriteLine("Using default configuration...");
        }
    }

    private static void DisplayStartupInfo()
    {
        Console.WriteLine($"🎯 Target Currency: {_miningConfig.TargetCurrency}");
        Console.WriteLine($"⚙️  Mining Algorithm: {_miningConfig.Algorithm}");
        Console.WriteLine($"🧵 Max Threads: {(_miningConfig.MaxThreads == 0 ? "Auto" : _miningConfig.MaxThreads.ToString())}");
        Console.WriteLine($"🏊 Pool URL: {_miningConfig.PoolUrl}");
        Console.WriteLine($"👷 Worker Name: {_miningConfig.WorkerName}");
        Console.WriteLine($"💰 Wallet: {(!string.IsNullOrEmpty(_miningConfig.WalletAddress) ? $"{_miningConfig.WalletAddress[..8]}...{_miningConfig.WalletAddress[^8..]}" : "Not configured")}");
        Console.WriteLine("");
    }

    private static async Task SetupWalletAsync()
    {
        if (string.IsNullOrEmpty(_miningConfig.WalletAddress))
        {
            Console.WriteLine("💰 No wallet address configured. Let's set one up:");
            Console.WriteLine("");
            Console.WriteLine("Example Monero addresses:");
            Console.WriteLine("  Mainnet: 4AdkPJoxn7JCvAby9szgnt93MSEwdnxdhaASxbTBm6x5dCwmsDep2UYN4FhStDn5i11QMyoRHtNTGJBxHf8BJsYVJi2J");
            Console.WriteLine("  Testnet: 9sZABNdyWspcpsCPma1eXvYLgL8EFGNKFDaKtSRBN5bPP6qNz8tCgkVXzDvpCJjYqmBFgpgEeT9kGpYkRn7m8K9z3wN");
            Console.WriteLine("");

            while (true)
            {
                Console.Write("Enter your wallet address: ");
                var address = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(address))
                {
                    Console.WriteLine("❌ Wallet address cannot be empty");
                    continue;
                }

                var validation = WalletValidator.ValidateWalletAddress(address, _miningConfig.TargetCurrency);
                if (validation.IsValid)
                {
                    _miningConfig.WalletAddress = address;
                    _walletManager.AddWallet("default", address, _miningConfig.TargetCurrency);
                    _walletManager.SetActiveWallet("default");
                    
                    // Save to config
                    await SaveConfigurationAsync();
                    break;
                }
                else
                {
                    Console.WriteLine($"❌ {validation.Message}");
                    Console.WriteLine("Please try again or press Ctrl+C to exit");
                }
            }
        }
        else
        {
            _walletManager.AddWallet("default", _miningConfig.WalletAddress, _miningConfig.TargetCurrency);
            _walletManager.SetActiveWallet("default");
        }
    }

    private static async Task SaveConfigurationAsync()
    {
        try
        {
            var config = new
            {
                Mining = _miningConfig,
                Network = _networkConfig,
                Performance = _performanceConfig
            };

            var json = System.Text.Json.JsonSerializer.Serialize(config, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
            
            await File.WriteAllTextAsync("appsettings.json", json);
            Console.WriteLine("✅ Configuration saved to appsettings.json");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Failed to save configuration: {ex.Message}");
        }
    }

    private static void InitializeMining()
    {
        var algorithm = new RandomXAlgorithm();
        _miningEngine = new MiningEngine(_miningConfig, algorithm);
        
        // Setup event handlers
        _miningEngine.ShareFound += OnShareFound;
        _miningEngine.HashrateUpdated += OnHashrateUpdated;

        // Initialize pool client
        if (!string.IsNullOrEmpty(_miningConfig.PoolUrl) && !string.IsNullOrEmpty(_miningConfig.WalletAddress))
        {
            _stratumClient = new StratumClient(_networkConfig, _miningConfig.PoolUrl, 
                                            _miningConfig.WalletAddress, _miningConfig.WorkerName);
            _stratumClient.JobReceived += OnPoolJobReceived;
            _stratumClient.ConnectionStatusChanged += OnPoolConnectionChanged;
        }

        Console.WriteLine("✅ Mining engine initialized");
    }

    private static async Task HandleCommandLineArgs(string[] args)
    {
        switch (args[0].ToLowerInvariant())
        {
            case "start":
                await StartMiningAsync();
                Console.WriteLine("Press any key to stop mining...");
                Console.ReadKey();
                await StopMiningAsync();
                break;

            case "benchmark":
                await RunBenchmarkAsync();
                break;

            case "config":
                DisplayConfiguration();
                break;

            case "wallet":
                if (args.Length > 1)
                {
                    await HandleWalletCommand(args[1..]);
                }
                else
                {
                    _walletManager.ListWallets();
                }
                break;

            default:
                DisplayHelp();
                break;
        }
    }

    private static async Task RunInteractiveMode()
    {
        Console.WriteLine("🎮 Interactive Mode - Type 'help' for commands");
        Console.WriteLine("");

        while (_isRunning)
        {
            Console.Write("miner> ");
            var input = Console.ReadLine()?.Trim().ToLowerInvariant();
            
            if (string.IsNullOrEmpty(input)) continue;

            var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var command = parts[0];
            var args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();

            try
            {
                switch (command)
                {
                    case "start":
                        await StartMiningAsync();
                        break;

                    case "stop":
                        await StopMiningAsync();
                        break;

                    case "status":
                        DisplayMiningStatus();
                        break;

                    case "benchmark":
                        await RunBenchmarkAsync();
                        break;

                    case "config":
                        DisplayConfiguration();
                        break;

                    case "wallet":
                        if (args.Length > 0)
                        {
                            await HandleWalletCommand(args);
                        }
                        else
                        {
                            _walletManager.ListWallets();
                        }
                        break;

                    case "pool":
                        await HandlePoolCommand(args);
                        break;

                    case "help":
                        DisplayHelp();
                        break;

                    case "exit" or "quit":
                        await ExitAsync();
                        break;

                    default:
                        Console.WriteLine($"❌ Unknown command: {command}. Type 'help' for available commands.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error executing command: {ex.Message}");
            }
        }
    }

    private static async Task StartMiningAsync()
    {
        if (_miningEngine == null)
        {
            Console.WriteLine("❌ Mining engine not initialized");
            return;
        }

        if (_miningEngine.IsRunning)
        {
            Console.WriteLine("⚠️ Mining is already running");
            return;
        }

        // Connect to pool if configured
        if (_stratumClient != null && !_stratumClient.IsConnected)
        {
            Console.WriteLine("🔌 Connecting to mining pool...");
            var connected = await _stratumClient.ConnectAsync();
            if (!connected)
            {
                Console.WriteLine("⚠️ Failed to connect to pool, mining in solo mode");
            }
        }

        await _miningEngine.StartMiningAsync();
    }

    private static async Task StopMiningAsync()
    {
        if (_miningEngine == null)
        {
            Console.WriteLine("❌ Mining engine not initialized");
            return;
        }

        await _miningEngine.StopMiningAsync();

        if (_stratumClient?.IsConnected == true)
        {
            await _stratumClient.DisconnectAsync();
        }
    }

    private static void DisplayMiningStatus()
    {
        if (_miningEngine == null)
        {
            Console.WriteLine("❌ Mining engine not initialized");
            return;
        }

        Console.WriteLine("\n📊 MINING STATUS");
        Console.WriteLine(new string('-', 40));
        Console.WriteLine($"Status: {(_miningEngine.IsRunning ? "🟢 Running" : "🔴 Stopped")}");
        Console.WriteLine($"Hashrate: {_miningEngine.CurrentHashrate:F2} H/s");
        Console.WriteLine($"Active Threads: {_miningEngine.ActiveThreads}");
        Console.WriteLine($"Total Hashes: {_miningEngine.TotalHashes:N0}");
        Console.WriteLine($"Runtime: {_miningEngine.RunningTime:hh\\:mm\\:ss}");
        Console.WriteLine($"Pool Connected: {(_stratumClient?.IsConnected == true ? "✅ Yes" : "❌ No")}");
        Console.WriteLine();
    }

    private static async Task RunBenchmarkAsync()
    {
        Console.WriteLine("🏃 Running benchmark...");
        
        var algorithm = new RandomXAlgorithm();
        var testData = "benchmark_test_data_" + DateTime.UtcNow.Ticks;
        var target = "0000ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff";
        
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(30)); // 30 second benchmark
        
        var result = algorithm.Mine(testData, target, cancellationTokenSource.Token);
        
        Console.WriteLine($"\n📊 BENCHMARK RESULTS");
        Console.WriteLine(new string('-', 40));
        Console.WriteLine($"Duration: 30 seconds");
        Console.WriteLine($"Hashes: {result.Attempts:N0}");
        Console.WriteLine($"Hashrate: {result.HashRate:F2} H/s");
        Console.WriteLine($"Found Share: {(result.Success ? "✅ Yes" : "❌ No")}");
        Console.WriteLine();
    }

    private static void DisplayConfiguration()
    {
        Console.WriteLine("\n⚙️ CURRENT CONFIGURATION");
        Console.WriteLine(new string('-', 50));
        Console.WriteLine($"Target Currency: {_miningConfig.TargetCurrency}");
        Console.WriteLine($"Algorithm: {_miningConfig.Algorithm}");
        Console.WriteLine($"Max Threads: {(_miningConfig.MaxThreads == 0 ? "Auto" : _miningConfig.MaxThreads.ToString())}");
        Console.WriteLine($"Pool URL: {_miningConfig.PoolUrl}");
        Console.WriteLine($"Worker Name: {_miningConfig.WorkerName}");
        Console.WriteLine($"Donation Level: {_miningConfig.DonationLevel}%");
        Console.WriteLine($"Auto Start: {_miningConfig.AutoStart}");
        Console.WriteLine();
        
        _walletManager.ListWallets();
        Console.WriteLine();
    }

    private static async Task HandleWalletCommand(string[] args)
    {
        if (args.Length == 0)
        {
            _walletManager.ListWallets();
            return;
        }

        switch (args[0].ToLowerInvariant())
        {
            case "add":
                if (args.Length >= 3)
                {
                    try
                    {
                        _walletManager.AddWallet(args[1], args[2], _miningConfig.TargetCurrency);
                        await SaveConfigurationAsync();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ {ex.Message}");
                    }
                }
                else
                {
                    Console.WriteLine("Usage: wallet add <name> <address>");
                }
                break;

            case "remove":
                if (args.Length >= 2)
                {
                    _walletManager.RemoveWallet(args[1]);
                    await SaveConfigurationAsync();
                }
                else
                {
                    Console.WriteLine("Usage: wallet remove <name>");
                }
                break;

            case "set":
                if (args.Length >= 2)
                {
                    try
                    {
                        _walletManager.SetActiveWallet(args[1]);
                        _miningConfig.WalletAddress = _walletManager.GetActiveWalletAddress() ?? "";
                        await SaveConfigurationAsync();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ {ex.Message}");
                    }
                }
                else
                {
                    Console.WriteLine("Usage: wallet set <name>");
                }
                break;

            default:
                Console.WriteLine("Wallet commands: add, remove, set, list");
                break;
        }
    }

    private static async Task HandlePoolCommand(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine($"Current pool: {_miningConfig.PoolUrl}");
            Console.WriteLine($"Connection status: {(_stratumClient?.IsConnected == true ? "Connected" : "Disconnected")}");
            return;
        }

        switch (args[0].ToLowerInvariant())
        {
            case "connect":
                if (_stratumClient != null)
                {
                    await _stratumClient.ConnectAsync();
                }
                break;

            case "disconnect":
                if (_stratumClient != null)
                {
                    await _stratumClient.DisconnectAsync();
                }
                break;

            case "set":
                if (args.Length >= 2)
                {
                    _miningConfig.PoolUrl = args[1];
                    InitializeMining(); // Reinitialize with new pool
                    await SaveConfigurationAsync();
                    Console.WriteLine($"✅ Pool set to: {args[1]}");
                }
                else
                {
                    Console.WriteLine("Usage: pool set <url:port>");
                }
                break;

            default:
                Console.WriteLine("Pool commands: connect, disconnect, set");
                break;
        }
    }

    private static async Task ExitAsync()
    {
        Console.WriteLine("👋 Shutting down...");
        _isRunning = false;

        if (_miningEngine?.IsRunning == true)
        {
            await StopMiningAsync();
        }

        Environment.Exit(0);
    }

    private static void DisplayHelp()
    {
        Console.WriteLine("\n📖 AVAILABLE COMMANDS");
        Console.WriteLine(new string('-', 50));
        Console.WriteLine("  start         - Start mining");
        Console.WriteLine("  stop          - Stop mining");
        Console.WriteLine("  status        - Show mining status");
        Console.WriteLine("  benchmark     - Run 30-second benchmark");
        Console.WriteLine("  config        - Show current configuration");
        Console.WriteLine("  wallet        - Manage wallets");
        Console.WriteLine("    add <name> <address> - Add new wallet");
        Console.WriteLine("    remove <name>        - Remove wallet");
        Console.WriteLine("    set <name>           - Set active wallet");
        Console.WriteLine("  pool          - Manage pool connection");
        Console.WriteLine("    connect              - Connect to pool");
        Console.WriteLine("    disconnect           - Disconnect from pool");
        Console.WriteLine("    set <url:port>       - Set pool URL");
        Console.WriteLine("  help          - Show this help");
        Console.WriteLine("  exit/quit     - Exit the miner");
        Console.WriteLine();
    }

    // Event handlers
    private static void OnShareFound(object? sender, ShareFoundEventArgs e)
    {
        Console.WriteLine($"🎉 SHARE FOUND! Thread {e.ThreadId}");
        Console.WriteLine($"   Job: {e.JobId}");
        Console.WriteLine($"   Hash: {e.Hash}");
        Console.WriteLine($"   Nonce: {e.Nonce}");
        
        // Submit to pool if connected
        if (_stratumClient?.IsConnected == true)
        {
            _ = Task.Run(async () =>
            {
                await _stratumClient.SubmitShareAsync(e.JobId, e.Nonce.ToString(), e.Hash);
            });
        }
    }

    private static void OnHashrateUpdated(object? sender, HashrateUpdatedEventArgs e)
    {
        // Hashrate updates are already logged by the mining engine
    }

    private static void OnPoolJobReceived(object? sender, MiningJobEventArgs e)
    {
        Console.WriteLine($"📋 New job from pool: {e.Job.JobId}");
        
        // Convert pool job to mining engine job
        var miningJob = new Mining.MiningJob
        {
            JobId = e.Job.JobId,
            BlockData = e.Job.BlockData,
            Target = e.Job.Target,
            Timestamp = e.Job.Timestamp
        };
        
        _miningEngine?.AddMiningJob(miningJob);
    }

    private static void OnPoolConnectionChanged(object? sender, string status)
    {
        Console.WriteLine($"🔌 Pool connection: {status}");
    }
}