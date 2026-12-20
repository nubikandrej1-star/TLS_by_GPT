using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TLS.Systems
{
    public sealed record JournalEntry(string Id, string Title, string Body, string Location);

    /// <summary>
    /// Stores discoveries independently from checkpoint saves so field notes survive
    /// loading an older checkpoint. Entries are append-only and identified by stable IDs.
    /// </summary>
    public sealed class InvestigationJournal
    {
        public const int CurrentVersion = 1;
        public const int MaximumEntries = 128;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        private readonly List<JournalEntry> _entries = new();
        private readonly IReadOnlyList<JournalEntry> _readOnlyEntries;

        public InvestigationJournal()
        {
            _readOnlyEntries = _entries.AsReadOnly();
        }

        public IReadOnlyList<JournalEntry> Entries => _readOnlyEntries;

        public bool Add(string id, string title, string body, string location)
        {
            var entry = new JournalEntry(
                id?.Trim() ?? string.Empty,
                title?.Trim() ?? string.Empty,
                body?.Trim() ?? string.Empty,
                location?.Trim() ?? string.Empty);

            if (!IsValid(entry) || _entries.Count >= MaximumEntries ||
                _entries.Any(existing => string.Equals(existing.Id, entry.Id, StringComparison.Ordinal)))
                return false;

            _entries.Add(entry);
            return true;
        }

        public bool TrySave(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            string temporaryPath = string.Empty;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? directory = Path.GetDirectoryName(fullPath);
                if (string.IsNullOrWhiteSpace(directory))
                    return false;

                Directory.CreateDirectory(directory);
                temporaryPath = fullPath + ".tmp";
                var document = new JournalDocument
                {
                    Version = CurrentVersion,
                    Entries = _entries.ToList()
                };

                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(document, JsonOptions));
                File.Move(temporaryPath, fullPath, overwrite: true);
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temporaryPath))
                {
                    try
                    {
                        if (File.Exists(temporaryPath))
                            File.Delete(temporaryPath);
                    }
                    catch (IOException)
                    {
                        // A failed cleanup must not hide the original save result.
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // A failed cleanup must not hide the original save result.
                    }
                }
            }
        }

        public static InvestigationJournal Load(string path, Action<string>? warning = null)
        {
            var journal = new InvestigationJournal();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return journal;

            try
            {
                JournalDocument? document =
                    JsonSerializer.Deserialize<JournalDocument>(File.ReadAllText(path), JsonOptions);

                if (document == null || document.Version != CurrentVersion || document.Entries == null)
                {
                    warning?.Invoke("The investigation journal has an unsupported or invalid format.");
                    return journal;
                }

                foreach (JournalEntry? entry in document.Entries)
                {
                    if (entry == null || !journal.Add(entry.Id, entry.Title, entry.Body, entry.Location))
                        warning?.Invoke("An invalid or duplicate investigation journal entry was ignored.");
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is JsonException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                warning?.Invoke("The investigation journal could not be read. A new journal was started.");
                return new InvestigationJournal();
            }

            return journal;
        }

        private static bool IsValid(JournalEntry entry) =>
            !string.IsNullOrWhiteSpace(entry.Id) && entry.Id.Length <= 80 &&
            !string.IsNullOrWhiteSpace(entry.Title) && entry.Title.Length <= 100 &&
            !string.IsNullOrWhiteSpace(entry.Body) && entry.Body.Length <= 400 &&
            !string.IsNullOrWhiteSpace(entry.Location) && entry.Location.Length <= 80;

        private sealed class JournalDocument
        {
            public int Version { get; set; }
            public List<JournalEntry>? Entries { get; set; }
        }
    }
}
