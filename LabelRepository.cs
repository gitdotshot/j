using Microsoft.Data.Sqlite;
using System;
using System.IO;
using System.Threading.Tasks;

namespace NetAnalyzer.Data
{
    public class LabelRepository
    {
        private readonly string _dbPath;
        public LabelRepository(string dbPath)
        {
            _dbPath = dbPath;
            if (!File.Exists(_dbPath))
            {
                Initialize();
            }
        }

        private void Initialize()
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText =
            @"CREATE TABLE IF NOT EXISTS Labels (
                ip TEXT PRIMARY KEY,
                label TEXT
            );";
            cmd.ExecuteNonQuery();
        }

        public async Task<string?> GetLabelForIpAsync(string ip)
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            await conn.OpenAsync();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT label FROM Labels WHERE ip = $ip";
            cmd.Parameters.AddWithValue("$ip", ip);
            var res = await cmd.ExecuteScalarAsync();
            return res == null ? null : res.ToString();
        }

        public async Task SetLabelForIpAsync(string ip, string label)
        {
            using var conn = new SqliteConnection($"Data Source={_dbPath}");
            await conn.OpenAsync();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Labels (ip, label) VALUES ($ip, $label)
                ON CONFLICT(ip) DO UPDATE SET label = $label;
            ";
            cmd.Parameters.AddWithValue("$ip", ip);
            cmd.Parameters.AddWithValue("$label", label);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}