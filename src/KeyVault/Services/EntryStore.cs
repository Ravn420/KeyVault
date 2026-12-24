using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using KeyVault.Models;

namespace KeyVault.Services;

internal sealed class EntryStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };
    private readonly string _filePath;

    public EntryStore()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _filePath = Path.Combine(localAppData, "KeyVault", "entries.kv");
    }

    public IReadOnlyList<ProviderEntry> Load()
    {
        if (!File.Exists(_filePath))
        {
            return new List<ProviderEntry>();
        }

        byte[] encryptedData = File.ReadAllBytes(_filePath);
        byte[]? plainData = null;
        try
        {
            plainData = DpapiProtector.Unprotect(encryptedData);
            var entries = JsonSerializer.Deserialize<List<ProviderEntry>>(plainData, SerializerOptions) ?? new List<ProviderEntry>();
            foreach (var entry in entries)
            {
                if (entry.Id == Guid.Empty)
                {
                    entry.Id = Guid.NewGuid();
                }

                entry.Provider ??= string.Empty;
                entry.Endpoint ??= string.Empty;
                entry.ApiKey ??= string.Empty;
            }

            return entries;
        }
        finally
        {
            if (plainData is not null)
            {
                CryptographicOperations.ZeroMemory(plainData);
            }
        }
    }

    public void Save(IReadOnlyCollection<ProviderEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + ".tmp";
        byte[]? plainData = null;
        byte[]? encryptedData = null;
        try
        {
            plainData = JsonSerializer.SerializeToUtf8Bytes(entries, SerializerOptions);
            encryptedData = DpapiProtector.Protect(plainData);
            File.WriteAllBytes(tempPath, encryptedData);
            File.Move(tempPath, _filePath, true);
        }
        finally
        {
            if (plainData is not null)
            {
                CryptographicOperations.ZeroMemory(plainData);
            }

            if (encryptedData is not null)
            {
                CryptographicOperations.ZeroMemory(encryptedData);
            }

            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
