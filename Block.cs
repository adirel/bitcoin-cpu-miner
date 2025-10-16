using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BitcoinMiner;

/// <summary>
/// Represents a simplified Bitcoin block structure
/// </summary>
public class Block
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public string PreviousHash { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
    public int Nonce { get; set; }
    public string Hash { get; set; } = string.Empty;

    /// <summary>
    /// Calculates the SHA-256 hash of the block
    /// </summary>
    /// <returns>The hash as a hexadecimal string</returns>
    public string CalculateHash()
    {
        var input = $"{Index}{Timestamp:yyyy-MM-dd HH:mm:ss.fff}{PreviousHash}{Data}{Nonce}";
        var bytes = Encoding.UTF8.GetBytes(input);
        
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(bytes);
        
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <summary>
    /// Mines the block by finding a nonce that produces a hash with the required difficulty
    /// </summary>
    /// <param name="difficulty">Number of leading zeros required in the hash</param>
    /// <returns>Mining statistics</returns>
    public MiningResult MineBlock(int difficulty)
    {
        var target = new string('0', difficulty);
        var startTime = DateTime.UtcNow;
        var attempts = 0;

        Console.WriteLine($"Mining block {Index} with difficulty {difficulty}...");
        Console.WriteLine($"Target: {target}***");

        do
        {
            Nonce++;
            attempts++;
            Hash = CalculateHash();

            // Show progress every 100,000 attempts
            if (attempts % 100000 == 0)
            {
                Console.WriteLine($"Attempt {attempts:N0}: {Hash}");
            }

        } while (!Hash.StartsWith(target));

        var endTime = DateTime.UtcNow;
        var miningTime = endTime - startTime;

        Console.WriteLine($"✅ Block mined successfully!");
        Console.WriteLine($"Final Hash: {Hash}");
        Console.WriteLine($"Nonce: {Nonce:N0}");
        Console.WriteLine($"Attempts: {attempts:N0}");
        Console.WriteLine($"Mining Time: {miningTime.TotalSeconds:F2} seconds");
        Console.WriteLine($"Hash Rate: {attempts / miningTime.TotalSeconds:F0} hashes/second");
        Console.WriteLine(new string('-', 60));

        return new MiningResult
        {
            Success = true,
            Attempts = attempts,
            MiningTime = miningTime,
            HashRate = attempts / miningTime.TotalSeconds,
            FinalHash = Hash,
            Nonce = Nonce
        };
    }

    public override string ToString()
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
    }
}

/// <summary>
/// Contains the results of a mining operation
/// </summary>
public class MiningResult
{
    public bool Success { get; set; }
    public int Attempts { get; set; }
    public TimeSpan MiningTime { get; set; }
    public double HashRate { get; set; }
    public string FinalHash { get; set; } = string.Empty;
    public int Nonce { get; set; }
}