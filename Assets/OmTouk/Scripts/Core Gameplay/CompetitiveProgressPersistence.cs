using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmTouk.Gameplay
{
    public static class CompetitiveProgressStorageKeys
    {
        public const string PlayerPrefsKey = "OmTouk.CompetitiveProgress.v1";
    }

    public enum RaceMode
    {
        Competitive,
        Practice
    }

    public enum ProgressRejectReason
    {
        None,
        NotCompetitive,
        DuplicateRun,
        InvalidTime,
        InvalidPosition,
        StorageError
    }

    public interface ICompetitiveProgressStorage
    {
        bool TryRead(out string json);
        void Write(string json);
        void Clear();
    }

    public sealed class PlayerPrefsProgressStorage : ICompetitiveProgressStorage
    {
        readonly string _key;

        public PlayerPrefsProgressStorage(string key = CompetitiveProgressStorageKeys.PlayerPrefsKey)
        {
            _key = string.IsNullOrEmpty(key) ? CompetitiveProgressStorageKeys.PlayerPrefsKey : key;
        }

        public bool TryRead(out string json)
        {
            if (!PlayerPrefs.HasKey(_key))
            {
                json = string.Empty;
                return false;
            }

            json = PlayerPrefs.GetString(_key, string.Empty);
            return !string.IsNullOrEmpty(json);
        }

        public void Write(string json)
        {
            PlayerPrefs.SetString(_key, json ?? string.Empty);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            if (!PlayerPrefs.HasKey(_key)) return;
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }
    }

    public sealed class InMemoryProgressStorage : ICompetitiveProgressStorage
    {
        string _payload;
        bool _hasPayload;

        public string RawJson => _hasPayload ? _payload : string.Empty;
        public int WriteCount { get; private set; }

        public bool TryRead(out string json)
        {
            if (!_hasPayload || string.IsNullOrEmpty(_payload))
            {
                json = string.Empty;
                return false;
            }

            json = _payload;
            return true;
        }

        public void Write(string json)
        {
            _payload = json ?? string.Empty;
            _hasPayload = true;
            WriteCount++;
        }

        public void Clear()
        {
            _payload = null;
            _hasPayload = false;
        }
    }

    [Serializable]
    public sealed class SavedRaceRunRecord
    {
        public string runId = string.Empty;
        public int raceNumber;
        public float completionTimeSeconds;
        public int finishPosition;
        public int coinsCollected;
        public bool wasNewBest;

        public SavedRaceRunRecord Clone()
        {
            return new SavedRaceRunRecord
            {
                runId = runId ?? string.Empty,
                raceNumber = raceNumber,
                completionTimeSeconds = completionTimeSeconds,
                finishPosition = finishPosition,
                coinsCollected = coinsCollected,
                wasNewBest = wasNewBest
            };
        }
    }

    [Serializable]
    public sealed class CompetitiveProgressData
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxRecentRuns = 20;

        public int schemaVersion = CurrentSchemaVersion;
        public bool hasBestTime;
        public float bestTimeSeconds;
        public bool hasLastRace;
        public float lastRaceTimeSeconds;
        public int lastPosition;
        public int racesCompleted;
        public int totalCoins;
        public string lastCommittedRunId = string.Empty;
        public List<SavedRaceRunRecord> recentRuns = new List<SavedRaceRunRecord>();

        public CompetitiveProgressData Clone()
        {
            var clonedRuns = new List<SavedRaceRunRecord>(recentRuns != null ? recentRuns.Count : 0);
            if (recentRuns != null)
            {
                for (int i = 0; i < recentRuns.Count; i++)
                {
                    if (recentRuns[i] != null) clonedRuns.Add(recentRuns[i].Clone());
                }
            }

            return new CompetitiveProgressData
            {
                schemaVersion = schemaVersion,
                hasBestTime = hasBestTime,
                bestTimeSeconds = bestTimeSeconds,
                hasLastRace = hasLastRace,
                lastRaceTimeSeconds = lastRaceTimeSeconds,
                lastPosition = lastPosition,
                racesCompleted = racesCompleted,
                totalCoins = totalCoins,
                lastCommittedRunId = lastCommittedRunId ?? string.Empty,
                recentRuns = clonedRuns
            };
        }
    }

    public readonly struct CompetitiveProgressSnapshot
    {
        public const string NoTimeText = "--:--.--";
        public const string NoPositionText = "—";
        static readonly SavedRaceRunRecord[] EmptyRuns = Array.Empty<SavedRaceRunRecord>();

        public static CompetitiveProgressSnapshot Empty => default;

        readonly IReadOnlyList<SavedRaceRunRecord> _recentRuns;

        public bool HasBestTime { get; }
        public float BestTimeSeconds { get; }
        public bool HasLastRace { get; }
        public float LastRaceTimeSeconds { get; }
        public int LastPosition { get; }
        public int RacesCompleted { get; }
        public int TotalCoins { get; }
        public string LastCommittedRunId { get; }
        public IReadOnlyList<SavedRaceRunRecord> RecentRuns => _recentRuns ?? EmptyRuns;

        public CompetitiveProgressSnapshot(
            bool hasBestTime,
            float bestTimeSeconds,
            bool hasLastRace,
            float lastRaceTimeSeconds,
            int lastPosition,
            int racesCompleted,
            int totalCoins,
            string lastCommittedRunId,
            IReadOnlyList<SavedRaceRunRecord> recentRuns = null)
        {
            HasBestTime = hasBestTime && CompetitiveProgressService.IsValidTime(bestTimeSeconds);
            BestTimeSeconds = HasBestTime ? bestTimeSeconds : 0f;
            HasLastRace = hasLastRace && CompetitiveProgressService.IsValidTime(lastRaceTimeSeconds);
            LastRaceTimeSeconds = HasLastRace ? lastRaceTimeSeconds : 0f;
            RacesCompleted = Math.Max(0, racesCompleted);
            LastPosition = RacesCompleted > 0 && lastPosition >= 1 ? lastPosition : 0;
            TotalCoins = Math.Max(0, totalCoins);
            LastCommittedRunId = lastCommittedRunId ?? string.Empty;
            _recentRuns = recentRuns ?? EmptyRuns;
        }

        public string FormatBestTime() =>
            HasBestTime ? RaceManager.FormatRaceTime(BestTimeSeconds) : NoTimeText;

        public string FormatLastRaceTime() =>
            HasLastRace ? RaceManager.FormatRaceTime(LastRaceTimeSeconds) : NoTimeText;

        public string FormatLastPosition() =>
            LastPosition >= 1 ? FormatOrdinal(LastPosition) : NoPositionText;

        public static string FormatOrdinal(int place)
        {
            if (place < 1) return NoPositionText;
            int mod100 = place % 100;
            if (mod100 >= 11 && mod100 <= 13) return place + "TH";
            return place + (place % 10 == 1 ? "ST" : place % 10 == 2 ? "ND" : place % 10 == 3 ? "RD" : "TH");
        }
    }

    public readonly struct RaceCompletionSubmission
    {
        public string RunId { get; }
        public RaceMode Mode { get; }
        public float CompletionTimeSeconds { get; }
        public int FinishPosition { get; }
        public int TotalRacers { get; }
        public int CoinsCollected { get; }

        public RaceCompletionSubmission(
            string runId,
            RaceMode mode,
            float completionTimeSeconds,
            int finishPosition,
            int totalRacers,
            int coinsCollected)
        {
            RunId = runId;
            Mode = mode;
            CompletionTimeSeconds = completionTimeSeconds;
            FinishPosition = finishPosition;
            TotalRacers = totalRacers;
            CoinsCollected = coinsCollected;
        }
    }

    public readonly struct RaceCompletionCommitResult
    {
        public bool WasSaved { get; }
        public ProgressRejectReason RejectReason { get; }
        public bool IsNewBest { get; }
        public bool IsFirstRecord { get; }
        public CompetitiveProgressSnapshot Snapshot { get; }

        public RaceCompletionCommitResult(
            bool wasSaved,
            ProgressRejectReason rejectReason,
            bool isNewBest,
            bool isFirstRecord,
            CompetitiveProgressSnapshot snapshot)
        {
            WasSaved = wasSaved;
            RejectReason = rejectReason;
            IsNewBest = isNewBest;
            IsFirstRecord = isFirstRecord;
            Snapshot = snapshot;
        }
    }

    /// <summary>Centralized offline persistence for competitive race records and cumulative coins.</summary>
    public sealed class CompetitiveProgressService
    {
        static CompetitiveProgressService s_Shared;

        readonly ICompetitiveProgressStorage _storage;
        readonly HashSet<string> _committedRunIds = new HashSet<string>(StringComparer.Ordinal);
        CompetitiveProgressData _data = new CompetitiveProgressData();
        bool _loaded;

        public static CompetitiveProgressService Shared
        {
            get
            {
                if (s_Shared == null)
                {
                    s_Shared = new CompetitiveProgressService(new PlayerPrefsProgressStorage());
                }
                return s_Shared;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Shared = null;
        }

        public event Action<CompetitiveProgressSnapshot> OnProgressChanged;

        public CompetitiveProgressService(ICompetitiveProgressStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public CompetitiveProgressSnapshot Snapshot
        {
            get
            {
                EnsureLoaded();
                return ToSnapshot(_data);
            }
        }

        public static bool IsValidTime(float seconds) =>
            !float.IsNaN(seconds) && !float.IsInfinity(seconds) && seconds > 0f;

        public CompetitiveProgressSnapshot Load()
        {
            _loaded = true;
            _committedRunIds.Clear();

            CompetitiveProgressData loaded = new CompetitiveProgressData();
            bool hasRaw = false;
            string rawJson = string.Empty;

            try
            {
                hasRaw = _storage.TryRead(out rawJson);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OmTouk] Failed to read competitive progress: {ex.Message}");
                hasRaw = false;
            }

            if (hasRaw)
            {
                try
                {
                    CompetitiveProgressData parsed = JsonUtility.FromJson<CompetitiveProgressData>(rawJson);
                    loaded = Sanitize(parsed);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[OmTouk] Corrupted competitive progress data; using defaults: {ex.Message}");
                    loaded = new CompetitiveProgressData();
                }
            }

            _data = loaded;
            if (!string.IsNullOrEmpty(_data.lastCommittedRunId))
            {
                _committedRunIds.Add(_data.lastCommittedRunId);
            }
            if (_data.recentRuns != null)
            {
                for (int i = 0; i < _data.recentRuns.Count; i++)
                {
                    SavedRaceRunRecord run = _data.recentRuns[i];
                    if (run != null && !string.IsNullOrEmpty(run.runId))
                    {
                        _committedRunIds.Add(run.runId);
                    }
                }
            }

            return ToSnapshot(_data);
        }

        public RaceCompletionCommitResult TryCommitRaceResult(in RaceCompletionSubmission submission)
        {
            EnsureLoaded();

            if (submission.Mode != RaceMode.Competitive)
            {
                return Rejected(ProgressRejectReason.NotCompetitive);
            }

            if (string.IsNullOrEmpty(submission.RunId)
                || string.Equals(submission.RunId, _data.lastCommittedRunId, StringComparison.Ordinal)
                || _committedRunIds.Contains(submission.RunId))
            {
                return Rejected(ProgressRejectReason.DuplicateRun);
            }

            if (!IsValidTime(submission.CompletionTimeSeconds))
            {
                return Rejected(ProgressRejectReason.InvalidTime);
            }

            if (submission.FinishPosition < 1
                || (submission.TotalRacers > 0 && submission.FinishPosition > submission.TotalRacers))
            {
                return Rejected(ProgressRejectReason.InvalidPosition);
            }

            CompetitiveProgressData next = _data.Clone();
            bool hadPreviousBest = next.hasBestTime && IsValidTime(next.bestTimeSeconds);
            bool isNewBest = !hadPreviousBest || submission.CompletionTimeSeconds < next.bestTimeSeconds;
            bool isFirstRecord = !hadPreviousBest;

            if (isNewBest)
            {
                next.hasBestTime = true;
                next.bestTimeSeconds = submission.CompletionTimeSeconds;
            }

            int safeCoins = Math.Max(0, submission.CoinsCollected);
            next.schemaVersion = CompetitiveProgressData.CurrentSchemaVersion;
            next.hasLastRace = true;
            next.lastRaceTimeSeconds = submission.CompletionTimeSeconds;
            next.lastPosition = submission.FinishPosition;
            next.racesCompleted = SaturatingAdd(next.racesCompleted, 1);
            next.totalCoins = SaturatingAdd(next.totalCoins, safeCoins);
            next.lastCommittedRunId = submission.RunId;

            if (next.recentRuns == null)
            {
                next.recentRuns = new List<SavedRaceRunRecord>(CompetitiveProgressData.MaxRecentRuns);
            }
            next.recentRuns.Insert(0, new SavedRaceRunRecord
            {
                runId = submission.RunId,
                raceNumber = next.racesCompleted,
                completionTimeSeconds = submission.CompletionTimeSeconds,
                finishPosition = submission.FinishPosition,
                coinsCollected = safeCoins,
                wasNewBest = isNewBest
            });
            if (next.recentRuns.Count > CompetitiveProgressData.MaxRecentRuns)
            {
                next.recentRuns.RemoveRange(
                    CompetitiveProgressData.MaxRecentRuns,
                    next.recentRuns.Count - CompetitiveProgressData.MaxRecentRuns);
            }

            try
            {
                string json = JsonUtility.ToJson(next);
                _storage.Write(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OmTouk] Failed to save competitive progress: {ex.Message}");
                return Rejected(ProgressRejectReason.StorageError);
            }

            _data = next;
            _committedRunIds.Add(submission.RunId);
            CompetitiveProgressSnapshot snapshot = ToSnapshot(_data);
            OnProgressChanged?.Invoke(snapshot);

            return new RaceCompletionCommitResult(
                wasSaved: true,
                rejectReason: ProgressRejectReason.None,
                isNewBest: isNewBest,
                isFirstRecord: isFirstRecord,
                snapshot: snapshot);
        }

        public void ResetProgress()
        {
            _loaded = true;
            _committedRunIds.Clear();
            _data = new CompetitiveProgressData();

            try
            {
                _storage.Clear();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OmTouk] Failed to clear competitive progress: {ex.Message}");
            }

            OnProgressChanged?.Invoke(ToSnapshot(_data));
        }

        void EnsureLoaded()
        {
            if (!_loaded)
            {
                Load();
            }
        }

        RaceCompletionCommitResult Rejected(ProgressRejectReason reason)
        {
            return new RaceCompletionCommitResult(
                wasSaved: false,
                rejectReason: reason,
                isNewBest: false,
                isFirstRecord: false,
                snapshot: ToSnapshot(_data));
        }

        static CompetitiveProgressData Sanitize(CompetitiveProgressData raw)
        {
            if (raw == null)
            {
                return new CompetitiveProgressData();
            }

            if (raw.schemaVersion != CompetitiveProgressData.CurrentSchemaVersion)
            {
                Debug.LogWarning(
                    $"[OmTouk] Unsupported competitive progress schema version {raw.schemaVersion}; using defaults.");
                return new CompetitiveProgressData();
            }

            int races = Math.Max(0, raw.racesCompleted);
            int coins = Math.Max(0, raw.totalCoins);
            if (races == 0)
            {
                return new CompetitiveProgressData
                {
                    schemaVersion = CompetitiveProgressData.CurrentSchemaVersion,
                    racesCompleted = 0,
                    totalCoins = 0,
                    lastCommittedRunId = string.Empty
                };
            }

            bool hasBest = raw.hasBestTime && IsValidTime(raw.bestTimeSeconds);
            bool hasLast = raw.hasLastRace && IsValidTime(raw.lastRaceTimeSeconds);
            int lastPos = raw.lastPosition >= 1 ? raw.lastPosition : 0;

            var sanitizedRuns = new List<SavedRaceRunRecord>();
            if (raw.recentRuns != null)
            {
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < raw.recentRuns.Count && sanitizedRuns.Count < CompetitiveProgressData.MaxRecentRuns; i++)
                {
                    SavedRaceRunRecord entry = raw.recentRuns[i];
                    if (entry == null
                        || !IsValidTime(entry.completionTimeSeconds)
                        || entry.finishPosition < 1
                        || entry.raceNumber < 1)
                    {
                        continue;
                    }

                    string id = entry.runId ?? string.Empty;
                    if (!string.IsNullOrEmpty(id) && !seenIds.Add(id))
                    {
                        continue;
                    }

                    sanitizedRuns.Add(new SavedRaceRunRecord
                    {
                        runId = id,
                        raceNumber = entry.raceNumber,
                        completionTimeSeconds = entry.completionTimeSeconds,
                        finishPosition = entry.finishPosition,
                        coinsCollected = Math.Max(0, entry.coinsCollected),
                        wasNewBest = entry.wasNewBest
                    });
                }
            }

            return new CompetitiveProgressData
            {
                schemaVersion = CompetitiveProgressData.CurrentSchemaVersion,
                hasBestTime = hasBest,
                bestTimeSeconds = hasBest ? raw.bestTimeSeconds : 0f,
                hasLastRace = hasLast,
                lastRaceTimeSeconds = hasLast ? raw.lastRaceTimeSeconds : 0f,
                lastPosition = lastPos,
                racesCompleted = races,
                totalCoins = coins,
                lastCommittedRunId = raw.lastCommittedRunId ?? string.Empty,
                recentRuns = sanitizedRuns
            };
        }

        static int SaturatingAdd(int current, int add)
        {
            long safeCurrent = Math.Max(0, current);
            long safeAdd = Math.Max(0, add);
            long sum = safeCurrent + safeAdd;
            return sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        static CompetitiveProgressSnapshot ToSnapshot(CompetitiveProgressData data)
        {
            SavedRaceRunRecord[] runsCopy = Array.Empty<SavedRaceRunRecord>();
            if (data.recentRuns != null && data.recentRuns.Count > 0)
            {
                runsCopy = new SavedRaceRunRecord[data.recentRuns.Count];
                for (int i = 0; i < data.recentRuns.Count; i++)
                {
                    runsCopy[i] = data.recentRuns[i]?.Clone();
                }
            }

            return new CompetitiveProgressSnapshot(
                data.hasBestTime,
                data.bestTimeSeconds,
                data.hasLastRace,
                data.lastRaceTimeSeconds,
                data.lastPosition,
                data.racesCompleted,
                data.totalCoins,
                data.lastCommittedRunId,
                runsCopy);
        }
    }
}
