using System.Collections.Concurrent;

namespace BitcoinMiner;

/// <summary>
/// Represents a simplified blockchain
/// </summary>
public class Blockchain
{
    private readonly List<Block> _chain;
    private int _difficulty;

    public IReadOnlyList<Block> Chain => _chain.AsReadOnly();
    public int Difficulty => _difficulty;

    public Blockchain(int initialDifficulty = 4)
    {
        _difficulty = initialDifficulty;
        _chain = new List<Block> { CreateGenesisBlock() };
    }

    /// <summary>
    /// Creates the first block in the blockchain (Genesis Block)
    /// </summary>
    /// <returns>The genesis block</returns>
    private Block CreateGenesisBlock()
    {
        var genesisBlock = new Block
        {
            Index = 0,
            Timestamp = DateTime.UtcNow,
            PreviousHash = "0",
            Data = "Genesis Block - The beginning of our educational blockchain!",
            Nonce = 0
        };

        Console.WriteLine("Creating Genesis Block...");
        genesisBlock.MineBlock(_difficulty);
        return genesisBlock;
    }

    /// <summary>
    /// Gets the latest block in the chain
    /// </summary>
    /// <returns>The most recent block</returns>
    public Block GetLatestBlock()
    {
        return _chain[^1];
    }

    /// <summary>
    /// Adds a new block to the blockchain
    /// </summary>
    /// <param name="data">The data to store in the block</param>
    /// <returns>The newly added block</returns>
    public Block AddBlock(string data)
    {
        var previousBlock = GetLatestBlock();
        var newBlock = new Block
        {
            Index = previousBlock.Index + 1,
            Timestamp = DateTime.UtcNow,
            PreviousHash = previousBlock.Hash,
            Data = data,
            Nonce = 0
        };

        newBlock.MineBlock(_difficulty);
        _chain.Add(newBlock);

        // Simulate difficulty adjustment (every 3 blocks for demo purposes)
        if (_chain.Count % 3 == 0)
        {
            AdjustDifficulty();
        }

        return newBlock;
    }

    /// <summary>
    /// Validates the integrity of the entire blockchain
    /// </summary>
    /// <returns>True if the blockchain is valid, false otherwise</returns>
    public bool IsChainValid()
    {
        for (int i = 1; i < _chain.Count; i++)
        {
            var currentBlock = _chain[i];
            var previousBlock = _chain[i - 1];

            // Check if the current block's hash is valid
            if (currentBlock.Hash != currentBlock.CalculateHash())
            {
                Console.WriteLine($"❌ Invalid hash at block {i}");
                return false;
            }

            // Check if the current block points to the previous block
            if (currentBlock.PreviousHash != previousBlock.Hash)
            {
                Console.WriteLine($"❌ Invalid previous hash at block {i}");
                return false;
            }

            // Check if the hash meets the difficulty requirement
            var target = new string('0', _difficulty);
            if (!currentBlock.Hash.StartsWith(target))
            {
                Console.WriteLine($"❌ Block {i} doesn't meet difficulty requirement");
                return false;
            }
        }

        Console.WriteLine("✅ Blockchain is valid!");
        return true;
    }

    /// <summary>
    /// Simulates Bitcoin's difficulty adjustment algorithm
    /// </summary>
    private void AdjustDifficulty()
    {
        if (_chain.Count < 3) return;

        var lastThreeBlocks = _chain.TakeLast(3).ToList();
        var timeDifference = lastThreeBlocks.Last().Timestamp - lastThreeBlocks.First().Timestamp;
        var targetTime = TimeSpan.FromSeconds(30); // Target: 30 seconds for 3 blocks (10 sec per block)

        var oldDifficulty = _difficulty;

        if (timeDifference < targetTime)
        {
            // Blocks are being mined too fast, increase difficulty
            _difficulty++;
            Console.WriteLine($"📈 Difficulty increased from {oldDifficulty} to {_difficulty} (blocks too fast)");
        }
        else if (timeDifference > targetTime.Add(TimeSpan.FromSeconds(30)))
        {
            // Blocks are being mined too slow, decrease difficulty
            _difficulty = Math.Max(1, _difficulty - 1);
            Console.WriteLine($"📉 Difficulty decreased from {oldDifficulty} to {_difficulty} (blocks too slow)");
        }
        else
        {
            Console.WriteLine($"⚖️ Difficulty remains at {_difficulty} (timing is good)");
        }
    }

    /// <summary>
    /// Displays the entire blockchain
    /// </summary>
    public void DisplayChain()
    {
        Console.WriteLine("\n" + new string('=', 80));
        Console.WriteLine("BLOCKCHAIN OVERVIEW");
        Console.WriteLine(new string('=', 80));
        Console.WriteLine($"Total Blocks: {_chain.Count}");
        Console.WriteLine($"Current Difficulty: {_difficulty}");
        Console.WriteLine($"Is Valid: {(IsChainValid() ? "✅ Yes" : "❌ No")}");
        Console.WriteLine(new string('=', 80));

        foreach (var block in _chain)
        {
            Console.WriteLine($"\nBlock #{block.Index}:");
            Console.WriteLine($"  Timestamp: {block.Timestamp}");
            Console.WriteLine($"  Previous Hash: {block.PreviousHash}");
            Console.WriteLine($"  Data: {block.Data}");
            Console.WriteLine($"  Nonce: {block.Nonce:N0}");
            Console.WriteLine($"  Hash: {block.Hash}");
        }
        Console.WriteLine(new string('=', 80));
    }

    /// <summary>
    /// Calculates the total hash power used to mine all blocks
    /// </summary>
    /// <returns>Estimated total hash operations</returns>
    public long GetTotalHashPower()
    {
        return _chain.Sum(block => (long)block.Nonce);
    }
}