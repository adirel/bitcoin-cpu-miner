using BitcoinMiner.Configuration;
using BitcoinMiner.Mining;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace BitcoinMiner.Mining;

public class MiningEngine
{
    private readonly MiningConfig _config;
    private readonly IMiningAlgorithm _algorithm;
    private readonly ConcurrentQueue<MiningJob> _jobQueue;
    private readonly List<Task> _miningTasks;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly object _statsLock = new();
    
    private volatile bool _isRunning;
    private DateTime _startTime;
    private long _totalHashes;
    private int _activeThreads;
    private double _currentHashrate;
    
    public bool IsRunning => _isRunning;
    public double CurrentHashrate => _currentHashrate;
    public int ActiveThreads => _activeThreads;
    public TimeSpan RunningTime => _isRunning ? DateTime.UtcNow - _startTime : TimeSpan.Zero;
    public long TotalHashes => _totalHashes;

    public event EventHandler<ShareFoundEventArgs>? ShareFound;
    public event EventHandler<HashrateUpdatedEventArgs>? HashrateUpdated;

    public MiningEngine(MiningConfig config, IMiningAlgorithm algorithm)
    {
        _config = config;
        _algorithm = algorithm;
        _jobQueue = new ConcurrentQueue<MiningJob>();
        _miningTasks = new List<Task>();
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public async Task StartMiningAsync()
    {
        if (_isRunning)
        {
            Console.WriteLine("⚠️ Mining is already running");
            return;
        }

        _isRunning = true;
        _startTime = DateTime.UtcNow;
        _totalHashes = 0;

        var threadCount = _config.MaxThreads > 0 ? _config.MaxThreads : Environment.ProcessorCount;
        
        Console.WriteLine($"🚀 Starting mining with {threadCount} threads");
        Console.WriteLine($"   Algorithm: {_algorithm.Name}");
        Console.WriteLine($"   Target: {_algorithm.TargetCurrency}");
        Console.WriteLine($"   Worker: {_config.WorkerName}");

        // Create initial mining job
        AddMiningJob(CreateSampleJob());

        // Start mining threads
        for (int i = 0; i < threadCount; i++)
        {
            var threadId = i;
            var task = Task.Run(() => MiningWorker(threadId, _cancellationTokenSource.Token));
            _miningTasks.Add(task);
        }

        // Start statistics reporting
        _ = Task.Run(() => StatisticsReporter(_cancellationTokenSource.Token));

        await Task.Delay(1000); // Give threads time to start
        Console.WriteLine($"✅ Mining started with {_miningTasks.Count} threads");
    }

    public async Task StopMiningAsync()
    {
        if (!_isRunning)
        {
            Console.WriteLine("⚠️ Mining is not running");
            return;
        }

        Console.WriteLine("🛑 Stopping mining...");
        _isRunning = false;
        _cancellationTokenSource.Cancel();

        try
        {
            await Task.WhenAll(_miningTasks);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancelling
        }

        _miningTasks.Clear();
        Console.WriteLine("✅ Mining stopped");
        
        // Final statistics
        var totalTime = DateTime.UtcNow - _startTime;
        var avgHashrate = _totalHashes / totalTime.TotalSeconds;
        Console.WriteLine($"📊 Final Statistics:");
        Console.WriteLine($"   Total Runtime: {totalTime:hh\\:mm\\:ss}");
        Console.WriteLine($"   Total Hashes: {_totalHashes:N0}");
        Console.WriteLine($"   Average Hashrate: {avgHashrate:F2} H/s");
    }

    public void AddMiningJob(MiningJob job)
    {
        _jobQueue.Enqueue(job);
        Console.WriteLine($"📋 New mining job added: {job.JobId}");
    }

    private async Task MiningWorker(int threadId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _activeThreads);
        
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (_jobQueue.TryDequeue(out var job))
                {
                    Console.WriteLine($"⛏️ Thread {threadId} started job {job.JobId}");
                    
                    var result = _algorithm.Mine(job.BlockData, job.Target, cancellationToken);
                    
                    if (result.Success)
                    {
                        Console.WriteLine($"💎 Thread {threadId} found share!");
                        Console.WriteLine($"   Hash: {result.Hash}");
                        Console.WriteLine($"   Nonce: {result.Nonce}");
                        Console.WriteLine($"   Attempts: {result.Attempts:N0}");
                        Console.WriteLine($"   Hashrate: {result.HashRate:F2} H/s");
                        
                        ShareFound?.Invoke(this, new ShareFoundEventArgs
                        {
                            ThreadId = threadId,
                            JobId = job.JobId,
                            Hash = result.Hash,
                            Nonce = result.Nonce,
                            Hashrate = result.HashRate
                        });
                    }
                    
                    Interlocked.Add(ref _totalHashes, result.Attempts);
                }
                else
                {
                    // No jobs available, create a new sample job
                    AddMiningJob(CreateSampleJob());
                    await Task.Delay(1000, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when stopping
        }
        finally
        {
            Interlocked.Decrement(ref _activeThreads);
            Console.WriteLine($"🔄 Thread {threadId} stopped");
        }
    }

    private async Task StatisticsReporter(CancellationToken cancellationToken)
    {
        var lastHashes = 0L;
        var lastTime = DateTime.UtcNow;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(_config.CheckHashrateInterval * 1000, cancellationToken);

                var currentTime = DateTime.UtcNow;
                var currentHashes = _totalHashes;
                var timeDiff = (currentTime - lastTime).TotalSeconds;
                var hashDiff = currentHashes - lastHashes;

                if (timeDiff > 0)
                {
                    _currentHashrate = hashDiff / timeDiff;
                    
                    Console.WriteLine($"📈 Hashrate: {_currentHashrate:F2} H/s | " +
                                    $"Total: {currentHashes:N0} | " +
                                    $"Threads: {_activeThreads} | " +
                                    $"Runtime: {RunningTime:hh\\:mm\\:ss}");

                    HashrateUpdated?.Invoke(this, new HashrateUpdatedEventArgs
                    {
                        CurrentHashrate = _currentHashrate,
                        TotalHashes = currentHashes,
                        ActiveThreads = _activeThreads,
                        RunningTime = RunningTime
                    });
                }

                lastHashes = currentHashes;
                lastTime = currentTime;
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when stopping
        }
    }

    private static MiningJob CreateSampleJob()
    {
        var jobId = Guid.NewGuid().ToString("N")[..8];
        var blockData = $"Block_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Random.Shared.Next(1000, 9999)}";
        var target = "0000ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff";

        return new MiningJob
        {
            JobId = jobId,
            BlockData = blockData,
            Target = target,
            Timestamp = DateTime.UtcNow
        };
    }
}

public class MiningJob
{
    public string JobId { get; set; } = string.Empty;
    public string BlockData { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class ShareFoundEventArgs : EventArgs
{
    public int ThreadId { get; set; }
    public string JobId { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public long Nonce { get; set; }
    public double Hashrate { get; set; }
}

public class HashrateUpdatedEventArgs : EventArgs
{
    public double CurrentHashrate { get; set; }
    public long TotalHashes { get; set; }
    public int ActiveThreads { get; set; }
    public TimeSpan RunningTime { get; set; }
}